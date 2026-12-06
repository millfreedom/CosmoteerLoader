using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace ManagedGameHost;

internal static class MacGamePatchPayload
{
    private static readonly JsonSerializerOptions ManifestOptions = new(JsonSerializerDefaults.Web);

    internal static void Pack(string donorPath, string manifestPath, string destinationPath)
    {
        string destination = Path.GetFullPath(destinationPath);
        if (destination.Equals(Path.GetFullPath(donorPath), StringComparison.OrdinalIgnoreCase)
            || destination.Equals(Path.GetFullPath(manifestPath), StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The patch payload must have a separate destination.", nameof(destinationPath));

        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(donorPath))!);
        resolver.AddSearchDirectory(RuntimeEnvironment.GetRuntimeDirectory());
        using var donor = AssemblyDefinition.ReadAssembly(donorPath, new ReaderParameters { AssemblyResolver = resolver });
        ModuleDefinition module = donor.MainModule;
        using var manifest = File.OpenRead(manifestPath);
        var selection = MacGameAssemblyRewriter.ReadManifest(manifest, donor.Name.Name, manifestPath);

        TypeDefinition[] allTypes = GetTypes(module.Types).ToArray();
        var types = Select(module, allTypes, selection.Types);
        var methods = Select(module, allTypes.SelectMany(type => type.Methods), selection.Methods);
        var fields = Select(module, allTypes.SelectMany(type => type.Fields), selection.Fields);
        var properties = Select(module, allTypes.SelectMany(type => type.Properties), selection.Properties);
        var events = Select(module, allTypes.SelectMany(type => type.Events), selection.Events);

        var retainedBodies = new HashSet<MethodDefinition>(methods);
        foreach (TypeDefinition type in GetTypes(types))
            retainedBodies.UnionWith(type.Methods);
        foreach (PropertyDefinition property in properties)
        {
            AddAccessor(property.GetMethod);
            AddAccessor(property.SetMethod);
            retainedBodies.UnionWith(property.OtherMethods);
        }
        foreach (EventDefinition @event in events)
        {
            AddAccessor(@event.AddMethod);
            AddAccessor(@event.RemoveMethod);
            AddAccessor(@event.InvokeMethod);
            retainedBodies.UnionWith(@event.OtherMethods);
        }

        foreach (MethodDefinition method in allTypes.SelectMany(type => type.Methods))
        {
            if (!method.HasBody || retainedBodies.Contains(method))
                continue;

            // Keep signature metadata for operand resolution. Only selected methods carry implementation IL.
            method.Body = new MethodBody(method);
            ILProcessor processor = method.Body.GetILProcessor();
            processor.Emit(OpCodes.Ldnull);
            processor.Emit(OpCodes.Throw);
        }

        var resolved = new MacGameAssemblyRewriter.PatchManifest
        {
            Assembly = selection.Assembly,
            Types = Names(types),
            Methods = Names(methods),
            Fields = Names(fields),
            Properties = Names(properties),
            Events = Names(events)
        };
        module.Resources.Clear();
        module.Resources.Add(new EmbeddedResource(MacGameAssemblyRewriter.ManifestName,
            ManifestResourceAttributes.Private, JsonSerializer.SerializeToUtf8Bytes(resolved, ManifestOptions)));
        module.Kind = ModuleKind.Dll;
        module.EntryPoint = null;

        string temporary = $"{destination}.{Guid.NewGuid():N}.tmp";
        try
        {
            donor.Write(temporary, new WriterParameters { DeterministicMvid = true });
            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }

        void AddAccessor(MethodDefinition? accessor)
        {
            if (accessor is not null)
                retainedBodies.Add(accessor);
        }
    }

    private static HashSet<T> Select<T>(ModuleDefinition module, IEnumerable<T> definitions, IEnumerable<string> selectors)
        where T : MemberReference
    {
        T[] members = definitions.ToArray();
        var byName = members.ToLookup(member => member.FullName, StringComparer.Ordinal);
        var byToken = members.ToDictionary(member => member.MetadataToken.ToInt32());
        var selected = new HashSet<T>();
        foreach (string selector in selectors)
        {
            T? definition = selector.StartsWith("0x", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(selector.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int token)
                ? byToken.GetValueOrDefault(token)
                : byName[selector].SingleOrDefault();
            if (definition is null)
                throw new InvalidDataException($"'{module.Name}' has no {typeof(T).Name} matching '{selector}'.");
            selected.Add(definition);
        }
        return selected;
    }

    private static string[] Names<T>(IEnumerable<T> members) where T : MemberReference =>
        members.Select(member => member.FullName).Order(StringComparer.Ordinal).ToArray();

    private static IEnumerable<TypeDefinition> GetTypes(IEnumerable<TypeDefinition> roots)
    {
        foreach (TypeDefinition type in roots)
        {
            yield return type;
            foreach (TypeDefinition nested in GetTypes(type.NestedTypes))
                yield return nested;
        }
    }
}
