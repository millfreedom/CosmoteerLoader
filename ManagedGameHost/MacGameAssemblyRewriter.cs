using System.Runtime.InteropServices;
using System.Text.Json;
using Mono.Cecil;

namespace ManagedGameHost;

internal static class MacGameAssemblyRewriter
{
    internal const string ManifestName = "CosmoteerLoader.PatchManifest.json";

    internal static void Rewrite(string sourcePath, string destinationPath, string? patchAssembly = null)
    {
        string destination = Path.GetFullPath(destinationPath);
        if (destination.Equals(Path.GetFullPath(sourcePath), StringComparison.OrdinalIgnoreCase)
            || (patchAssembly is not null && destination.Equals(Path.GetFullPath(patchAssembly), StringComparison.OrdinalIgnoreCase)))
            throw new ArgumentException("The rewritten game assembly must have a separate destination.", nameof(destinationPath));

        using var resolver = new DefaultAssemblyResolver();
        foreach (string directory in resolver.GetSearchDirectories())
            resolver.RemoveSearchDirectory(directory);
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(sourcePath))!);
        resolver.AddSearchDirectory(RuntimeEnvironment.GetRuntimeDirectory());
        var reader = new ReaderParameters { AssemblyResolver = resolver };
        using var original = AssemblyDefinition.ReadAssembly(sourcePath, reader);
        ModuleDefinition module = original.MainModule;
        module.Architecture = TargetArchitecture.I386;
        module.Attributes &= ~(ModuleAttributes.Required32Bit | ModuleAttributes.Preferred32Bit);
        module.Attributes |= ModuleAttributes.ILOnly;

        string temporary = $"{destination}.{Guid.NewGuid():N}.tmp";
        try
        {
            if (patchAssembly is null)
            {
                original.Write(temporary, new WriterParameters { DeterministicMvid = true });
            }
            else
            {
                using var donor = AssemblyDefinition.ReadAssembly(patchAssembly, reader);
                MacGameAssemblyOverlay.Apply(module, donor.MainModule, ReadManifest(donor.MainModule, original.Name.Name));
                original.Write(temporary, new WriterParameters { DeterministicMvid = true });
            }

            File.Move(temporary, destination, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private static PatchManifest ReadManifest(ModuleDefinition donor, string target)
    {
        var manifest = donor.Resources.OfType<EmbeddedResource>().SingleOrDefault(resource => resource.Name == ManifestName)
            ?? throw new InvalidDataException($"'{donor.Name}' does not contain '{ManifestName}'.");
        using var stream = manifest.GetResourceStream();
        return ReadManifest(stream, target, donor.Name);
    }

    internal static PatchManifest ReadManifest(Stream input, string target, string sourceName)
    {
        var selection = JsonSerializer.Deserialize<PatchManifest>(input, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (selection is null || selection.Assembly != target || selection.Types is null || selection.Methods is null
            || selection.Fields is null || selection.Properties is null || selection.Events is null)
            throw new InvalidDataException($"'{sourceName}' does not contain a valid patch manifest for '{target}'.");

        return selection;
    }

    internal sealed class PatchManifest
    {
        public PatchManifest() { }
        public string? Assembly { get; init; }
        public string[] Types { get; init; } = [];
        public string[] Methods { get; init; } = [];
        public string[] Fields { get; init; } = [];
        public string[] Properties { get; init; } = [];
        public string[] Events { get; init; } = [];
    }
}
