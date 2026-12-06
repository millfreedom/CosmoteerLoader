using System.Security.Cryptography;
using Mono.Cecil;

namespace NativeSupport.Inventory;

internal sealed class PatchInventory(IAssemblyResolver stockResolver, IAssemblyResolver nativeResolver) : IDisposable
{
    private readonly Dictionary<string, AssemblySymbols> assemblies = new(StringComparer.Ordinal);
    private readonly Queue<IMemberDefinition> pending = new();

    public void Add(string stockPath, string nativePath)
    {
        var stock = AssemblyDefinition.ReadAssembly(stockPath, new ReaderParameters { AssemblyResolver = stockResolver });
        AssemblyDefinition? native = null;
        try
        {
            native = AssemblyDefinition.ReadAssembly(nativePath, new ReaderParameters
            {
                AssemblyResolver = nativeResolver,
                ReadSymbols = true,
                SymbolReaderProvider = new Mono.Cecil.Cil.PortablePdbReaderProvider()
            });
            if (native.Name.Name != stock.Name.Name)
                throw new InvalidDataException($"Cannot compare {stock.Name.Name} with {native.Name.Name}.");
            assemblies.Add(native.Name.Name, new AssemblySymbols(stock, native, stockPath, nativePath));
        }
        catch
        {
            stock.Dispose();
            native?.Dispose();
            throw;
        }
    }

    public InventoryReport Build(SourceDelta delta)
    {
        foreach (AssemblySymbols assembly in assemblies.Values)
        {
            foreach (TypeDefinition type in assembly.NativeTypes.Values)
            {
                if (!GeneratedName(type) && delta.Mentions(type))
                {
                    assembly.ChangedSourceTypes.Add(type);
                    SelectDeclarations(assembly, type);
                }
                foreach (MethodDefinition method in type.Methods)
                {
                    bool intersects = false;
                    foreach (var point in method.DebugInformation.SequencePoints)
                        intersects |= delta.Impacts(point);
                    if (intersects && !assembly.HasEquivalentBody(method))
                        SelectMethod(method, "source");
                }
            }
        }

        while (pending.TryDequeue(out IMemberDefinition? member))
        {
            switch (member)
            {
                case TypeDefinition type:
                    VisitType(type);
                    break;
                case MethodDefinition method:
                    VisitMethod(method);
                    break;
                case FieldDefinition field:
                    RequireType(field.FieldType);
                    break;
            }
        }

        return new InventoryReport(assemblies.Values.OrderBy(assembly => assembly.Name, StringComparer.Ordinal)
            .Select(assembly => assembly.CreatePlan()).ToArray(), delta.UnmatchedDocuments, delta.FilteredHunks);
    }

    public IEnumerable<MigrationSpec> MigrationSpecs() => assemblies.Values
        .OrderBy(assembly => assembly.Name, StringComparer.Ordinal).Select(assembly => assembly.CreateSpec());

    private void SelectDeclarations(AssemblySymbols assembly, TypeDefinition type)
    {
        if (!assembly.StockTypes.TryGetValue(type.FullName, out TypeDefinition? original))
        {
            SelectType(type);
            return;
        }

        foreach (MethodDefinition method in type.Methods)
        {
            if (!GeneratedName(method) && (!assembly.StockMethods.TryGetValue(method.FullName, out MethodDefinition? prior) ||
                !MethodBodies.SameShape(method, prior)))
                SelectMethod(method, "declaration");
        }
        var oldFields = original.Fields.ToDictionary(field => field.FullName, StringComparer.Ordinal);
        foreach (FieldDefinition field in type.Fields)
        {
            if (GeneratedName(field))
                continue;
            if (!oldFields.TryGetValue(field.FullName, out FieldDefinition? prior) || field.Attributes != prior.Attributes ||
                field.Offset != prior.Offset || !Equals(field.Constant, prior.Constant))
                SelectField(field);
        }
    }

    private void VisitType(TypeDefinition type)
    {
        RequireType(type.BaseType);
        foreach (InterfaceImplementation entry in type.Interfaces)
            RequireType(entry.InterfaceType);
        foreach (FieldDefinition field in type.Fields)
            SelectField(field);
        foreach (MethodDefinition method in type.Methods)
            SelectMethod(method, "complete type");
        foreach (TypeDefinition nested in type.NestedTypes)
            SelectType(nested);
    }

    private void VisitMethod(MethodDefinition method)
    {
        RequireType(method.ReturnType);
        foreach (ParameterDefinition parameter in method.Parameters)
            RequireType(parameter.ParameterType);
        foreach (MethodReference implementation in method.Overrides)
            RequireMethod(implementation);
        foreach (GenericParameter parameter in method.GenericParameters)
            foreach (GenericParameterConstraint constraint in parameter.Constraints)
                RequireType(constraint.ConstraintType);
        if (!method.HasBody)
            return;

        foreach (var variable in method.Body.Variables)
            RequireType(variable.VariableType);
        foreach (var handler in method.Body.ExceptionHandlers)
            RequireType(handler.CatchType);
        foreach (var instruction in method.Body.Instructions)
        {
            switch (instruction.Operand)
            {
                case MethodReference reference:
                    RequireMethod(reference);
                    break;
                case FieldReference reference:
                    RequireField(reference);
                    break;
                case TypeReference reference:
                    RequireType(reference);
                    break;
                case CallSite signature:
                    RequireType(signature.ReturnType);
                    foreach (ParameterDefinition parameter in signature.Parameters)
                        RequireType(parameter.ParameterType);
                    break;
            }
        }
    }

    private void SelectType(TypeDefinition type)
    {
        var assembly = GetAssembly(type);
        if (assembly.StockTypes.TryGetValue(type.FullName, out TypeDefinition? original) &&
            (!GeneratedName(type) || SameTypeShape(type, original)))
            return;
        // When a generated symbol changes layout, the patcher needs the complete donor type
        // to allocate a separate alias without changing the layout of the stock definition.
        if (!assembly.Types.Add(type))
            return;
        if (type.DeclaringType is { } parent)
            SelectType(parent);
        pending.Enqueue(type);
    }

    private void SelectMethod(MethodDefinition method, string reason)
    {
        SelectType(method.DeclaringType);
        var assembly = GetAssembly(method.DeclaringType);
        if (!assembly.Methods.TryAdd(method, reason))
        {
            if (reason == "source")
                assembly.Methods[method] = reason;
            return;
        }
        pending.Enqueue(method);

        // Portable PDBs map the authored async or iterator body to MoveNext.
        // The original method must enter the donor's state machine.
        if (method.DebugInformation.StateMachineKickOffMethod is { } kickoff)
            SelectMethod(kickoff, "state machine kickoff");

        TypeDefinition owner = method.DeclaringType;
        if (assembly.StockMethods.ContainsKey(method.FullName) &&
            (method.Name.Contains(">g__", StringComparison.Ordinal) || method.Name.Contains(">b__", StringComparison.Ordinal)))
            SelectLexicalCallers(method);

        if (method.SemanticsAttributes == MethodSemanticsAttributes.None)
            return;
        foreach (PropertyDefinition property in owner.Properties)
        {
            if ((property.GetMethod == method || property.SetMethod == method || property.OtherMethods.Contains(method))
                && !assembly.StockProperties.Contains(property.FullName) && assembly.Properties.Add(property))
            {
                if (property.GetMethod is { } getter)
                    SelectMethod(getter, "related accessor");
                if (property.SetMethod is { } setter)
                    SelectMethod(setter, "related accessor");
                foreach (MethodDefinition other in property.OtherMethods)
                    SelectMethod(other, "related accessor");
            }
        }
        foreach (EventDefinition entry in owner.Events)
        {
            if ((entry.AddMethod == method || entry.RemoveMethod == method || entry.InvokeMethod == method ||
                 entry.OtherMethods.Contains(method)) && !assembly.StockEvents.Contains(entry.FullName) &&
                 assembly.Events.Add(entry))
            {
                if (entry.AddMethod is { } add)
                    SelectMethod(add, "related accessor");
                if (entry.RemoveMethod is { } remove)
                    SelectMethod(remove, "related accessor");
                if (entry.InvokeMethod is { } invoke)
                    SelectMethod(invoke, "related accessor");
                foreach (MethodDefinition other in entry.OtherMethods)
                    SelectMethod(other, "related accessor");
            }
        }
    }

    private void SelectLexicalCallers(MethodDefinition method)
    {
        TypeDefinition outer = method.DeclaringType;
        while (outer.DeclaringType is { } parent)
            outer = parent;
        foreach (MethodDefinition candidate in LexicalTypes(outer).SelectMany(type => type.Methods))
        {
            if (candidate == method || !candidate.HasBody)
                continue;
            if (candidate.Body.Instructions.Any(instruction =>
                instruction.Operand is MethodReference operand && Calls(operand, method)))
                SelectMethod(candidate, "generated caller");
        }
    }

    private static IEnumerable<TypeDefinition> LexicalTypes(TypeDefinition type)
    {
        yield return type;
        foreach (TypeDefinition nested in type.NestedTypes.SelectMany(LexicalTypes))
            yield return nested;
    }

    private static bool Calls(MethodReference operand, MethodDefinition method)
    {
        MethodReference reference = operand is GenericInstanceMethod generic ? generic.ElementMethod : operand;
        return reference.Name == method.Name && (reference.FullName == method.FullName ||
            reference.DeclaringType.GetElementType().FullName == method.DeclaringType.FullName &&
            TryResolve(reference.Resolve)?.FullName == method.FullName);
    }

    private void SelectField(FieldDefinition field)
    {
        SelectType(field.DeclaringType);
        if (GetAssembly(field.DeclaringType).Fields.Add(field))
            pending.Enqueue(field);
    }

    private void RequireMethod(MethodReference reference)
    {
        RequireType(reference.DeclaringType);
        if (reference is GenericInstanceMethod generic)
        {
            foreach (TypeReference argument in generic.GenericArguments)
                RequireType(argument);
            reference = generic.ElementMethod;
        }
        if (FindType(reference.DeclaringType) is not { } owner)
            return;

        MethodDefinition? method = reference as MethodDefinition ??
            owner.Methods.FirstOrDefault(method => method.FullName == reference.FullName) ??
            TryResolve(reference.Resolve);
        if (method is null)
        {
            GetAssembly(owner).Unresolved.Add(reference.FullName);
            return;
        }

        var assembly = GetAssembly(owner);
        if (!assembly.StockMethods.ContainsKey(method.FullName))
            SelectMethod(method, "referenced new method");
        else if (GeneratedName(method) && !assembly.HasEquivalentBody(method))
            SelectMethod(method, "referenced generated method");
    }

    private void RequireField(FieldReference reference)
    {
        RequireType(reference.DeclaringType);
        RequireType(reference.FieldType);
        if (FindType(reference.DeclaringType) is not { } owner)
            return;

        FieldDefinition? field = reference as FieldDefinition ??
            owner.Fields.FirstOrDefault(field => field.FullName == reference.FullName) ??
            TryResolve(reference.Resolve);
        if (field is null)
        {
            GetAssembly(owner).Unresolved.Add(reference.FullName);
            return;
        }

        if (!GetAssembly(owner).StockFields.Contains(field.FullName))
            SelectField(field);
        // Cached lambdas and newly introduced initialized static fields can have an existing
        // declaring type. A matching stock .cctor still needs the donor initialization.
        if (field.IsStatic && (GeneratedName(field) || !GetAssembly(owner).StockFields.Contains(field.FullName)))
        {
            var initializer = owner.Methods.FirstOrDefault(method => method.IsConstructor && method.IsStatic);
            if (initializer is not null && !GetAssembly(owner).HasEquivalentBody(initializer))
                SelectMethod(initializer, "referenced static initialization");
        }
    }

    private void RequireType(TypeReference? reference)
    {
        if (reference is null || reference is GenericParameter)
            return;
        if (reference is GenericInstanceType generic)
            foreach (TypeReference argument in generic.GenericArguments)
                RequireType(argument);
        if (reference is IModifierType modifier)
            RequireType(modifier.ModifierType);
        if (reference is FunctionPointerType function)
        {
            RequireType(function.ReturnType);
            foreach (ParameterDefinition parameter in function.Parameters)
                RequireType(parameter.ParameterType);
            return;
        }

        if (FindType(reference) is { } type)
            SelectType(type);
    }

    private TypeDefinition? FindType(TypeReference reference)
    {
        TypeReference element = reference.GetElementType();
        string? name = element.Scope switch
        {
            AssemblyNameReference scope => scope.Name,
            ModuleDefinition owner => owner.Assembly.Name.Name,
            _ => null
        };
        return name is not null && assemblies.TryGetValue(name, out AssemblySymbols? assembly)
            ? assembly.NativeTypes.GetValueOrDefault(element.FullName)
            : null;
    }

    private AssemblySymbols GetAssembly(TypeDefinition type) => assemblies[type.Module.Assembly.Name.Name];

    private static T? TryResolve<T>(Func<T?> resolve) where T : class
    {
        try { return resolve(); }
        catch (AssemblyResolutionException) { return null; }
    }

    private static bool GeneratedName(IMemberDefinition member)
        => member.Name.StartsWith('<') || member.DeclaringType?.Name.StartsWith('<') == true;

    private static bool SameTypeShape(TypeDefinition first, TypeDefinition second)
        => first.Attributes == second.Attributes &&
           first.BaseType?.FullName == second.BaseType?.FullName &&
           first.PackingSize == second.PackingSize &&
           first.ClassSize == second.ClassSize &&
           first.Interfaces.Select(entry => entry.InterfaceType.FullName)
               .SequenceEqual(second.Interfaces.Select(entry => entry.InterfaceType.FullName));

    public void Dispose()
    {
        foreach (AssemblySymbols assembly in assemblies.Values)
            assembly.Dispose();
    }

    private sealed class AssemblySymbols(AssemblyDefinition stock, AssemblyDefinition native,
        string stockPath, string nativePath) : IDisposable
    {
        public string Name => native.Name.Name;
        public Dictionary<string, TypeDefinition> StockTypes { get; } = stock.MainModule.GetTypes()
            .ToDictionary(type => type.FullName, StringComparer.Ordinal);
        public Dictionary<string, TypeDefinition> NativeTypes { get; } = native.MainModule.GetTypes()
            .ToDictionary(type => type.FullName, StringComparer.Ordinal);
        public Dictionary<string, MethodDefinition> StockMethods { get; } = stock.MainModule.GetTypes()
            .SelectMany(type => type.Methods).ToDictionary(method => method.FullName, StringComparer.Ordinal);
        public HashSet<string> StockFields { get; } = stock.MainModule.GetTypes().SelectMany(type => type.Fields)
            .Select(field => field.FullName).ToHashSet(StringComparer.Ordinal);
        public HashSet<string> StockProperties { get; } = stock.MainModule.GetTypes().SelectMany(type => type.Properties)
            .Select(property => property.FullName).ToHashSet(StringComparer.Ordinal);
        public HashSet<string> StockEvents { get; } = stock.MainModule.GetTypes().SelectMany(type => type.Events)
            .Select(entry => entry.FullName).ToHashSet(StringComparer.Ordinal);
        public HashSet<TypeDefinition> Types { get; } = new();
        public Dictionary<MethodDefinition, string> Methods { get; } = new();
        public HashSet<FieldDefinition> Fields { get; } = new();
        public HashSet<PropertyDefinition> Properties { get; } = new();
        public HashSet<EventDefinition> Events { get; } = new();
        public HashSet<TypeDefinition> ChangedSourceTypes { get; } = new();
        public HashSet<string> Unresolved { get; } = new(StringComparer.Ordinal);
        private readonly Dictionary<MethodDefinition, bool> equivalentBodies = new();

        public bool HasEquivalentBody(MethodDefinition method)
        {
            if (!equivalentBodies.TryGetValue(method, out bool equivalent))
            {
                equivalent = StockMethods.TryGetValue(method.FullName, out MethodDefinition? other) &&
                    MethodBodies.Equivalent(method, other);
                equivalentBodies.Add(method, equivalent);
            }
            return equivalent;
        }

        public AssemblyPlan CreatePlan()
        {
            var parents = Methods.Keys.Select(method => method.DeclaringType).Union(ChangedSourceTypes);
            var typeShapeChanges = parents.Where(type => StockTypes.TryGetValue(type.FullName, out var other) &&
                !SameTypeShape(type, other))
                .Select(type => type.FullName);
            var methodShapeChanges = Methods.Keys.Where(method => StockMethods.TryGetValue(method.FullName, out var other) &&
                !MethodBodies.SameShape(method, other))
                .Select(method => method.FullName);
            var replacedFields = Fields.Where(field => StockFields.Contains(field.FullName)).Select(field => field.FullName);
            var generatedMatches = Methods.Keys.Where(method => GeneratedName(method) && StockMethods.ContainsKey(method.FullName))
                .Select(method => method.FullName);

            return new AssemblyPlan(Name, Sha256(stockPath), Sha256(nativePath),
                Sort(Types.Where(type => !Contains(type.DeclaringType)).Select(type => type.FullName)),
                Sort(Methods.Keys.Where(method => !Contains(method.DeclaringType)).Select(method => method.FullName)),
                Sort(Fields.Where(field => !Contains(field.DeclaringType)).Select(field => field.FullName)),
                Sort(Properties.Where(property => !Contains(property.DeclaringType)).Select(property => property.FullName)),
                Sort(Events.Where(entry => !Contains(entry.DeclaringType)).Select(entry => entry.FullName)),
                Sort(Methods.Where(entry => entry.Value == "source").Select(entry => entry.Key.FullName)),
                Sort(typeShapeChanges), Sort(methodShapeChanges), Sort(replacedFields), Sort(generatedMatches), Sort(Unresolved),
                Sort(native.MainModule.AssemblyReferences.Select(reference => reference.FullName)),
                Sort(stock.MainModule.AssemblyReferences.Select(reference => reference.FullName)));
        }

        public MigrationSpec CreateSpec() => new(Name,
            Tokens(Types.Where(type => !Contains(type.DeclaringType))),
            Tokens(Methods.Keys.Where(method => !Contains(method.DeclaringType))),
            Tokens(Fields.Where(field => !Contains(field.DeclaringType))),
            Tokens(Properties.Where(property => !Contains(property.DeclaringType))),
            Tokens(Events.Where(entry => !Contains(entry.DeclaringType))));

        private static string[] Tokens(IEnumerable<IMetadataTokenProvider> members) => members
            .Select(member => member.MetadataToken.ToUInt32()).Distinct().Order()
            .Select(token => $"0x{token:X8}").ToArray();

        private bool Contains(TypeDefinition? type)
            => type is not null && (Types.Contains(type) || Contains(type.DeclaringType));

        private static string[] Sort(IEnumerable<string> values) => values.Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal).ToArray();

        private static string Sha256(string path)
        {
            using var file = File.OpenRead(path);
            return Convert.ToHexString(SHA256.HashData(file));
        }

        public void Dispose()
        {
            stock.Dispose();
            native.Dispose();
        }
    }
}

internal sealed record InventoryReport(AssemblyPlan[] Assemblies, string[] UnmatchedDocuments, int FilteredHunks);

internal sealed record MigrationSpec(string Assembly, string[] Types, string[] Methods, string[] Fields,
    string[] Properties, string[] Events);

internal sealed record AssemblyPlan(string Name, string OriginalSha256, string NativeSha256, string[] Types,
    string[] Methods, string[] Fields, string[] Properties, string[] Events, string[] SourceMethods,
    string[] ChangedTypeShapes, string[] ChangedMethodShapes, string[] ChangedExistingFields, string[] GeneratedIdentityCollisions,
    string[] UnresolvedReferences, string[] NativeAssemblyReferences, string[] OriginalAssemblyReferences);
