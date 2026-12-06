using Mono.Cecil;
using Mono.Cecil.Cil;

namespace ManagedGameHost;

internal sealed class MacGameAssemblyOverlay(ModuleDefinition target, ModuleDefinition donor)
{
    private readonly Dictionary<string, TypeDefinition> targetTypes = target.GetTypes().ToDictionary(type => type.FullName);
    private readonly Dictionary<(string Name, int Arity), MethodDefinition> targetMethods = target.GetTypes()
        .SelectMany(type => type.Methods).ToDictionary(MethodIdentity);
    private readonly Dictionary<string, FieldDefinition> targetFields = target.GetTypes().SelectMany(type => type.Fields)
        .ToDictionary(field => field.FullName);
    private readonly Dictionary<string, TypeDefinition> types = new();
    private readonly Dictionary<(string Name, int Arity), MethodDefinition> selectedMethodNames = new();
    private readonly HashSet<(string Type, string Method, int Arity)> relocatedMethods = new();
    private readonly Dictionary<string, FieldDefinition> selectedFieldNames = new();
    private readonly Dictionary<MethodDefinition, MethodDefinition> methods = new();
    private readonly Dictionary<FieldDefinition, FieldDefinition> fields = new();
    private readonly Dictionary<GenericParameter, GenericParameter> parameters = new();
    private readonly Dictionary<MethodReference, MethodReference> methodReferences = new();

    internal static void Apply(ModuleDefinition target, ModuleDefinition donor, MacGameAssemblyRewriter.PatchManifest manifest) =>
        new MacGameAssemblyOverlay(target, donor).Apply(manifest);

    private void Apply(MacGameAssemblyRewriter.PatchManifest manifest)
    {
        TypeDefinition[] donorTypes = donor.GetTypes().ToArray();
        var wholeTypes = Select(donorTypes, manifest.Types).SelectMany(WithNestedTypes).ToHashSet();
        var selectedTypes = donorTypes.Where(wholeTypes.Contains).ToArray();
        var selectedProperties = Select(donorTypes.SelectMany(type => type.Properties), manifest.Properties)
            .Concat(selectedTypes.SelectMany(type => type.Properties)).Distinct().ToArray();
        var selectedEvents = Select(donorTypes.SelectMany(type => type.Events), manifest.Events)
            .Concat(selectedTypes.SelectMany(type => type.Events)).Distinct().ToArray();
        var selectedMethods = Select(donorTypes.SelectMany(type => type.Methods), manifest.Methods)
            .Concat(selectedTypes.SelectMany(type => type.Methods))
            .Concat(selectedProperties.SelectMany(Accessors))
            .Concat(selectedEvents.SelectMany(Accessors)).Distinct().ToArray();
        var selectedFields = Select(donorTypes.SelectMany(type => type.Fields), manifest.Fields)
            .Concat(selectedTypes.SelectMany(type => type.Fields)).Distinct().ToArray();
        if (selectedTypes.Length + selectedMethods.Length + selectedFields.Length + selectedProperties.Length + selectedEvents.Length == 0)
            throw new InvalidDataException($"'{donor.Name}' has an empty patch manifest.");

        // Allocate definitions before importing signatures. A new type or method may be referenced
        // by other patch members that appear earlier in the donor's metadata.
        foreach (TypeDefinition type in selectedTypes)
            DefineType(type);
        foreach (MethodDefinition method in selectedMethods)
            DefineMethod(method);
        foreach (FieldDefinition field in selectedFields)
            DefineField(field);

        foreach (TypeDefinition source in selectedTypes)
            CopyTypeMetadata(source, types[source.FullName]);
        foreach (FieldDefinition source in selectedFields)
            CopyFieldMetadata(source, fields[source]);
        foreach (MethodDefinition source in selectedMethods)
            CopyMethodMetadata(source, methods[source]);
        foreach (PropertyDefinition source in selectedProperties)
            CopyProperty(source);
        foreach (EventDefinition source in selectedEvents)
            CopyEvent(source);
        foreach (MethodDefinition source in selectedMethods)
            CopyBody(source, methods[source]);
    }

    private static IEnumerable<T> Select<T>(IEnumerable<T> available, string[] names) where T : MemberReference
    {
        var byName = available.ToLookup(member => member.FullName, StringComparer.Ordinal);
        foreach (string name in names.Distinct(StringComparer.Ordinal))
        {
            if (name is null || byName[name].SingleOrDefault() is not { } member)
                throw new InvalidDataException($"The patch assembly is missing {typeof(T).Name} '{name}'.");
            yield return member;
        }
    }

    private static IEnumerable<TypeDefinition> WithNestedTypes(TypeDefinition type)
    {
        yield return type;
        foreach (TypeDefinition nested in type.NestedTypes.SelectMany(WithNestedTypes))
            yield return nested;
    }

    private static IEnumerable<MethodDefinition> Accessors(PropertyDefinition property) =>
        new[] { property.GetMethod, property.SetMethod }.OfType<MethodDefinition>().Concat(property.OtherMethods);

    private static IEnumerable<MethodDefinition> Accessors(EventDefinition definition) =>
        new[] { definition.AddMethod, definition.RemoveMethod, definition.InvokeMethod }.OfType<MethodDefinition>()
            .Concat(definition.OtherMethods);

    private void DefineType(TypeDefinition source)
    {
        TypeDefinition? parent = source.DeclaringType is { } owner ? GetTargetType(owner) : null;
        TypeDefinition? type = targetTypes.GetValueOrDefault(source.FullName);
        bool parentRelocated = parent?.FullName != source.DeclaringType?.FullName;
        bool nameCollision = type is not null && IsGenerated(source) && !parentRelocated;
        if (type is null || parentRelocated || nameCollision)
        {
            string name = nameCollision ? UniqueAlias(source.Name, IsTaken) : source.Name;
            type = new TypeDefinition(source.Namespace, name, source.Attributes);
            if (parent is not null)
                parent.NestedTypes.Add(type);
            else
                target.Types.Add(type);
            AddGenericParameters(source, type);

            bool IsTaken(string candidate) => parent is null
                ? target.Types.Any(type => type.Namespace == source.Namespace && type.Name == candidate)
                : parent.NestedTypes.Any(type => type.Name == candidate);
        }
        BindGenericParameters(source, type);
        types.Add(source.FullName, type);
    }

    private void DefineMethod(MethodDefinition source)
    {
        TypeDefinition type = GetTargetType(source.DeclaringType);
        var identity = MethodIdentity(source);
        MethodDefinition? method = targetMethods.GetValueOrDefault(identity);
        bool typeRelocated = type.FullName != source.DeclaringType.FullName;
        bool generatedNameCollision = method is not null && !typeRelocated && !IsGenerated(source.DeclaringType)
            && source.Name.StartsWith('<') && (source.Name.Contains(">b__", StringComparison.Ordinal)
                || source.Name.Contains(">g__", StringComparison.Ordinal));
        if (method is null || typeRelocated || generatedNameCollision)
        {
            string name = generatedNameCollision ? UniqueAlias(source.Name, candidate => type.Methods.Any(item => item.Name == candidate))
                : source.Name;
            if (generatedNameCollision)
                relocatedMethods.Add((source.DeclaringType.FullName, source.Name, source.GenericParameters.Count));
            method = new MethodDefinition(name, source.Attributes, target.TypeSystem.Void);
            foreach (ParameterDefinition parameter in source.Parameters)
                method.Parameters.Add(new ParameterDefinition(parameter.Name, parameter.Attributes, target.TypeSystem.Object));
            AddGenericParameters(source, method);
            type.Methods.Add(method);
        }
        BindGenericParameters(source, method);
        methods.Add(source, method);
        selectedMethodNames.Add(identity, method);
    }

    private void DefineField(FieldDefinition source)
    {
        TypeDefinition type = GetTargetType(source.DeclaringType);
        FieldDefinition? field = type.FullName == source.DeclaringType.FullName
            ? targetFields.GetValueOrDefault(source.FullName) ?? type.Fields.SingleOrDefault(candidate => candidate.Name == source.Name)
            : null;
        if (field is null)
        {
            field = new FieldDefinition(source.Name, source.Attributes, target.TypeSystem.Object);
            type.Fields.Add(field);
        }
        fields.Add(source, field);
        selectedFieldNames.Add(source.FullName, field);
    }

    private static void AddGenericParameters(IGenericParameterProvider source, IGenericParameterProvider destination)
    {
        foreach (GenericParameter parameter in source.GenericParameters)
            destination.GenericParameters.Add(new GenericParameter(parameter.Name, destination));
    }

    private void BindGenericParameters(IGenericParameterProvider source, IGenericParameterProvider destination)
    {
        if (source.GenericParameters.Count != destination.GenericParameters.Count)
            throw new InvalidDataException($"The patch changes the generic arity of '{source}'.");
        for (int i = 0; i < source.GenericParameters.Count; i++)
            parameters[source.GenericParameters[i]] = destination.GenericParameters[i];
    }

    private void CopyTypeMetadata(TypeDefinition source, TypeDefinition destination)
    {
        destination.Attributes = source.Attributes;
        destination.BaseType = source.BaseType is null ? null : ImportType(source.BaseType);
        destination.PackingSize = source.PackingSize;
        destination.ClassSize = source.ClassSize;
        destination.Interfaces.Clear();
        foreach (InterfaceImplementation sourceInterface in source.Interfaces)
        {
            var implementation = new InterfaceImplementation(ImportType(sourceInterface.InterfaceType));
            CopyAttributes(sourceInterface, implementation);
            destination.Interfaces.Add(implementation);
        }
        CopyGenerics(source, destination);
        CopyAttributes(source, destination);
    }

    private void CopyFieldMetadata(FieldDefinition source, FieldDefinition destination)
    {
        destination.Attributes = source.Attributes;
        destination.FieldType = ImportType(source.FieldType);
        destination.Offset = source.Offset;
        if (source.HasConstant)
            destination.Constant = source.Constant;
        if (source.RVA != 0)
            destination.InitialValue = source.InitialValue;
        destination.MarshalInfo = ImportMarshalInfo(source.MarshalInfo);
        CopyAttributes(source, destination);
    }

    private void CopyMethodMetadata(MethodDefinition source, MethodDefinition destination)
    {
        destination.Attributes = source.Attributes;
        destination.ImplAttributes = source.ImplAttributes;
        destination.SemanticsAttributes = source.SemanticsAttributes;
        destination.HasThis = source.HasThis;
        destination.ExplicitThis = source.ExplicitThis;
        destination.CallingConvention = source.CallingConvention;
        destination.ReturnType = ImportType(source.ReturnType);
        CopyAttributes(source.MethodReturnType, destination.MethodReturnType);
        destination.MethodReturnType.MarshalInfo = ImportMarshalInfo(source.MethodReturnType.MarshalInfo);
        for (int i = 0; i < source.Parameters.Count; i++)
            CopyParameter(source.Parameters[i], destination.Parameters[i]);
        CopyGenerics(source, destination);
        CopyAttributes(source, destination);
        destination.Overrides.Clear();
        foreach (MethodReference reference in source.Overrides)
            destination.Overrides.Add(ImportMethod(reference));
        if (source.HasPInvokeInfo)
        {
            PInvokeInfo info = source.PInvokeInfo;
            ModuleReference? module = target.ModuleReferences.FirstOrDefault(candidate => candidate.Name == info.Module.Name);
            if (module is null)
            {
                module = new ModuleReference(info.Module.Name);
                target.ModuleReferences.Add(module);
            }
            destination.PInvokeInfo = new PInvokeInfo(info.Attributes, info.EntryPoint, module);
        }
    }

    private void CopyParameter(ParameterDefinition source, ParameterDefinition destination)
    {
        destination.Name = source.Name;
        destination.Attributes = source.Attributes;
        destination.ParameterType = ImportType(source.ParameterType);
        if (source.HasConstant)
            destination.Constant = source.Constant;
        destination.MarshalInfo = ImportMarshalInfo(source.MarshalInfo);
        CopyAttributes(source, destination);
    }

    private void CopyGenerics(IGenericParameterProvider source, IGenericParameterProvider destination)
    {
        for (int i = 0; i < source.GenericParameters.Count; i++)
        {
            GenericParameter from = source.GenericParameters[i];
            GenericParameter to = destination.GenericParameters[i];
            to.Attributes = from.Attributes;
            to.Constraints.Clear();
            foreach (GenericParameterConstraint constraint in from.Constraints)
            {
                var imported = new GenericParameterConstraint(ImportType(constraint.ConstraintType));
                CopyAttributes(constraint, imported);
                to.Constraints.Add(imported);
            }
            CopyAttributes(from, to);
        }
    }

    private void CopyProperty(PropertyDefinition source)
    {
        TypeDefinition type = GetTargetType(source.DeclaringType);
        PropertyDefinition? property = type.Properties.FirstOrDefault(candidate => candidate.FullName == source.FullName);
        if (property is null)
        {
            property = new PropertyDefinition(source.Name, source.Attributes, ImportType(source.PropertyType));
            type.Properties.Add(property);
        }
        property.Attributes = source.Attributes;
        property.GetMethod = source.GetMethod is null ? null : FindMethod(source.GetMethod);
        property.SetMethod = source.SetMethod is null ? null : FindMethod(source.SetMethod);
        property.OtherMethods.Clear();
        foreach (MethodDefinition method in source.OtherMethods)
            property.OtherMethods.Add(FindMethod(method));
        if (source.HasConstant)
            property.Constant = source.Constant;
        CopyAttributes(source, property);
    }

    private void CopyEvent(EventDefinition source)
    {
        TypeDefinition type = GetTargetType(source.DeclaringType);
        EventDefinition? definition = type.Events.FirstOrDefault(candidate => candidate.FullName == source.FullName);
        if (definition is null)
        {
            definition = new EventDefinition(source.Name, source.Attributes, ImportType(source.EventType));
            type.Events.Add(definition);
        }
        definition.Attributes = source.Attributes;
        definition.AddMethod = source.AddMethod is null ? null : FindMethod(source.AddMethod);
        definition.RemoveMethod = source.RemoveMethod is null ? null : FindMethod(source.RemoveMethod);
        definition.InvokeMethod = source.InvokeMethod is null ? null : FindMethod(source.InvokeMethod);
        definition.OtherMethods.Clear();
        foreach (MethodDefinition method in source.OtherMethods)
            definition.OtherMethods.Add(FindMethod(method));
        CopyAttributes(source, definition);
    }

    private void CopyBody(MethodDefinition source, MethodDefinition destination)
    {
        if (!source.HasBody)
        {
            destination.Body = null;
            return;
        }

        MethodBody body = destination.Body = new MethodBody(destination)
        {
            InitLocals = source.Body.InitLocals,
            MaxStackSize = source.Body.MaxStackSize
        };
        foreach (VariableDefinition variable in source.Body.Variables)
            body.Variables.Add(new VariableDefinition(ImportType(variable.VariableType)));

        var instructions = new Dictionary<Instruction, Instruction>();
        foreach (Instruction instruction in source.Body.Instructions)
        {
            var copy = Instruction.Create(OpCodes.Nop);
            copy.OpCode = instruction.OpCode;
            instructions.Add(instruction, copy);
            body.Instructions.Add(copy);
        }
        foreach (Instruction instruction in source.Body.Instructions)
        {
            instructions[instruction].Operand = instruction.Operand switch
            {
                Instruction branch => instructions[branch],
                Instruction[] branches => branches.Select(branch => instructions[branch]).ToArray(),
                TypeReference type => ImportType(type),
                MethodReference method => ImportMethod(method),
                FieldReference field => ImportField(field),
                CallSite signature => ImportCallSite(signature),
                VariableDefinition variable => body.Variables[variable.Index],
                ParameterDefinition parameter => parameter.Index < 0 ? body.ThisParameter : destination.Parameters[parameter.Index],
                null or string or sbyte or byte or int or long or float or double => instruction.Operand,
                object operand => throw new InvalidDataException($"Unsupported IL operand '{operand}' in '{source.FullName}'.")
            };
        }

        foreach (ExceptionHandler handler in source.Body.ExceptionHandlers)
        {
            body.ExceptionHandlers.Add(new ExceptionHandler(handler.HandlerType)
            {
                CatchType = handler.CatchType is null ? null : ImportType(handler.CatchType),
                TryStart = Remap(handler.TryStart),
                TryEnd = Remap(handler.TryEnd),
                HandlerStart = Remap(handler.HandlerStart),
                HandlerEnd = Remap(handler.HandlerEnd),
                FilterStart = Remap(handler.FilterStart)
            });
        }
        Instruction? Remap(Instruction? instruction) => instruction is null ? null : instructions[instruction];
    }

    private TypeReference ImportType(TypeReference type) => type switch
    {
        GenericParameter parameter => ImportParameter(parameter),
        GenericInstanceType instance => ImportGenericType(instance),
        ArrayType array => ImportArray(array),
        ByReferenceType byReference => new ByReferenceType(ImportType(byReference.ElementType)),
        PointerType pointer => new PointerType(ImportType(pointer.ElementType)),
        PinnedType pinned => new PinnedType(ImportType(pinned.ElementType)),
        SentinelType sentinel => new SentinelType(ImportType(sentinel.ElementType)),
        RequiredModifierType required => new RequiredModifierType(ImportType(required.ModifierType), ImportType(required.ElementType)),
        OptionalModifierType optional => new OptionalModifierType(ImportType(optional.ModifierType), ImportType(optional.ElementType)),
        FunctionPointerType pointer => ImportFunctionPointer(pointer),
        TypeSpecification => throw Missing(type),
        _ => IsDonorType(type) ? GetTargetType(type) : target.ImportReference(type)
    };

    private TypeReference ImportParameter(GenericParameter parameter)
    {
        if (parameters.TryGetValue(parameter, out GenericParameter? existing))
            return existing;
        IGenericParameterProvider owner = parameter.Owner switch
        {
            TypeReference type => ImportType(type),
            MethodReference method => ImportMethod(method),
            _ => throw Missing(parameter)
        };
        return owner.GenericParameters[parameter.Position];
    }

    private GenericInstanceType ImportGenericType(GenericInstanceType type)
    {
        var result = new GenericInstanceType(ImportType(type.ElementType));
        foreach (TypeReference argument in type.GenericArguments)
            result.GenericArguments.Add(ImportType(argument));
        return result;
    }

    private ArrayType ImportArray(ArrayType array)
    {
        TypeReference element = ImportType(array.ElementType);
        if (array.IsVector)
            return new ArrayType(element);
        var result = new ArrayType(element, array.Rank);
        for (int i = 0; i < array.Rank; i++)
            result.Dimensions[i] = array.Dimensions[i];
        return result;
    }

    private FunctionPointerType ImportFunctionPointer(FunctionPointerType signature)
    {
        var result = new FunctionPointerType();
        CopySignature(signature, result);
        return result;
    }

    private CallSite ImportCallSite(CallSite signature)
    {
        var result = new CallSite(target.TypeSystem.Void);
        CopySignature(signature, result);
        return result;
    }

    private void CopySignature(IMethodSignature signature, IMethodSignature destination)
    {
        destination.ReturnType = ImportType(signature.ReturnType);
        destination.HasThis = signature.HasThis;
        destination.ExplicitThis = signature.ExplicitThis;
        destination.CallingConvention = signature.CallingConvention;
        foreach (ParameterDefinition parameter in signature.Parameters)
            destination.Parameters.Add(new ParameterDefinition(ImportType(parameter.ParameterType)));
    }

    private MethodReference ImportMethod(MethodReference method)
    {
        if (method is GenericInstanceMethod instance)
        {
            var result = new GenericInstanceMethod(ImportMethod(instance.ElementMethod));
            foreach (TypeReference argument in instance.GenericArguments)
                result.GenericArguments.Add(ImportType(argument));
            return result;
        }
        if (IsDonorType(method.DeclaringType) && method.DeclaringType is not TypeSpecification)
            return FindMethod(method);
        if (methodReferences.TryGetValue(method, out MethodReference? existing))
            return existing;

        var reference = new MethodReference(ImportMethodName(method), target.TypeSystem.Void, ImportType(method.DeclaringType));
        methodReferences.Add(method, reference);
        AddGenericParameters(method, reference);
        BindGenericParameters(method, reference);
        CopySignature(method, reference);
        return reference;
    }

    private string ImportMethodName(MethodReference method)
    {
        if (method.DeclaringType is not GenericInstanceType instance || !IsDonorType(instance)
            || !relocatedMethods.Contains((instance.ElementType.FullName, method.Name, method.GenericParameters.Count)))
            return method.Name;

        // Keep the constructed declaring type, but take the alias for the exact donor overload.
        MethodDefinition definition = method.Resolve() ?? throw Missing(method);
        return methods.TryGetValue(definition, out MethodDefinition? mapped) ? mapped.Name : method.Name;
    }

    private FieldReference ImportField(FieldReference field)
    {
        if (field is FieldDefinition definition && fields.TryGetValue(definition, out FieldDefinition? existing))
            return existing;
        if (IsDonorType(field.DeclaringType) && field.DeclaringType is not TypeSpecification)
            return selectedFieldNames.GetValueOrDefault(field.FullName) ?? targetFields.GetValueOrDefault(field.FullName)
                ?? throw Missing(field);
        return new FieldReference(field.Name, ImportType(field.FieldType), ImportType(field.DeclaringType));
    }

    private TypeDefinition GetTargetType(TypeReference source) =>
        types.GetValueOrDefault(source.FullName) ?? targetTypes.GetValueOrDefault(source.FullName) ?? throw Missing(source);

    private MethodDefinition FindMethod(MethodReference source)
    {
        if (source is MethodDefinition definition && methods.TryGetValue(definition, out MethodDefinition? existing))
            return existing;
        var identity = MethodIdentity(source);
        return selectedMethodNames.GetValueOrDefault(identity) ?? targetMethods.GetValueOrDefault(identity) ?? throw Missing(source);
    }

    private static (string Name, int Arity) MethodIdentity(MethodReference method) =>
        (method.FullName, method.GenericParameters.Count);

    private static bool IsGenerated(TypeDefinition type) => type.Name.StartsWith('<');

    private static string UniqueAlias(string name, Func<string, bool> nameExists)
    {
        int generic = name.LastIndexOf('`');
        string suffix = generic < 0 ? "" : name[generic..];
        string baseName = (generic < 0 ? name : name[..generic]) + "__CosmoteerMac";
        string candidate = baseName + suffix;
        for (int index = 2; nameExists(candidate); index++)
            candidate = baseName + index.ToString(System.Globalization.CultureInfo.InvariantCulture) + suffix;
        return candidate;
    }

    private bool IsDonorType(TypeReference type)
    {
        IMetadataScope scope = type.GetElementType().Scope;
        return scope == donor || scope is AssemblyNameReference name && name.Name == donor.Assembly.Name.Name;
    }

    private void CopyAttributes(ICustomAttributeProvider source, ICustomAttributeProvider destination)
    {
        destination.CustomAttributes.Clear();
        foreach (CustomAttribute attribute in source.CustomAttributes)
            destination.CustomAttributes.Add(ImportAttribute(attribute));
    }

    private CustomAttribute ImportAttribute(CustomAttribute attribute)
    {
        MethodReference constructor = ImportMethod(attribute.Constructor);
        if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.AsyncStateMachineAttribute"
            or "System.Runtime.CompilerServices.AsyncIteratorStateMachineAttribute"
            or "System.Runtime.CompilerServices.IteratorStateMachineAttribute")
        {
            CustomAttributeArgument argument = attribute.ConstructorArguments[0];
            if (argument.Value is TypeReference source && IsDonorType(source))
            {
                var imported = new CustomAttribute(constructor);
                imported.ConstructorArguments.Add(new CustomAttributeArgument(ImportType(argument.Type), ImportType(source)));
                return imported;
            }
        }
        return new CustomAttribute(constructor, attribute.GetBlob());
    }

    private MarshalInfo? ImportMarshalInfo(MarshalInfo? info) => info is CustomMarshalInfo custom
        ? new CustomMarshalInfo
        {
            Guid = custom.Guid,
            UnmanagedType = custom.UnmanagedType,
            ManagedType = custom.ManagedType is null ? null : ImportType(custom.ManagedType),
            Cookie = custom.Cookie
        }
        : info;

    private static InvalidDataException Missing(MemberReference member) =>
        new($"Patch dependency '{member.FullName}' is missing from the selected game assembly and patch manifest.");
}
