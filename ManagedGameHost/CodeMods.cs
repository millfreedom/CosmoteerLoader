using System.Buffers.Binary;
using System.Reflection;
using System.Reflection.Emit;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HarmonyLib;

namespace ManagedGameHost;

internal sealed class CodeMods(Func<string> profilePath, Action<string> log, Func<string, bool>? isGameDependency,
    ModSettingsRegistry modSettings)
{
    internal sealed record Mod(string Folder, string Id, string Name);

    internal sealed record Library(string RelativePath, string Name, string Hash);

    internal sealed record NativeLibrary(string RelativePath, string Hash);

    internal sealed record Review(Library[] Libraries)
    {
        public NativeLibrary[] NativeLibraries { get; init; } = [];
        public string[] Messages { get; init; } = [];
        public string[] IgnoredBinaries { get; init; } = [];

        public IEnumerable<string> Files => Libraries.Select(library => library.RelativePath)
            .Concat(NativeLibraries.Select(library => library.RelativePath));

        public string Fingerprint => Hash(NativeLibraries.Length == 0
            ? JsonSerializer.SerializeToUtf8Bytes(Libraries)
            : JsonSerializer.SerializeToUtf8Bytes(new { Libraries, NativeLibraries }));
    }

    private sealed record LoadedMod(Mod Mod, string Fingerprint, Assembly[] Assemblies)
    {
        public string[] LibraryPaths { get; init; } = [];
        public bool AssemblyInitialized { get; set; }
        public bool GameInitialized { get; set; }
    }

    private static readonly EnumerationOptions ModFiles = new()
    {
        RecurseSubdirectories = true,
        AttributesToSkip = FileAttributes.ReparsePoint
    };

    private readonly HashSet<string> inspected = new(PathComparer);
    private readonly HashSet<string> blocked = new(PathComparer);
    private readonly Dictionary<string, LoadedMod> loaded = new(PathComparer);
    private readonly Dictionary<string, HashSet<string>> messages = new(PathComparer);

    private static StringComparer PathComparer => OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    public IReadOnlyList<string> GetMessages(string modFolder) =>
        messages.TryGetValue(Path.GetFullPath(modFolder), out var reported) ? [.. reported] : [];

    public IReadOnlyList<string> GetLoadedLibraries(string modFolder) =>
        loaded.TryGetValue(Path.GetFullPath(modFolder), out var mod) ? mod.LibraryPaths : [];

    public void LoadLibraries(IEnumerable<Mod> enabled)
    {
        // Reserve the bundled Harmony and all assemblies the host can resolve.
        var reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { typeof(Harmony).Assembly.GetName().Name! };
        foreach (Assembly assembly in AssemblyLoadContext.Default.Assemblies)
        {
            if (assembly.GetName().Name is { } name)
                reserved.Add(name);
        }
        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string platformAssemblies)
        {
            reserved.UnionWith(platformAssemblies.Split(Path.PathSeparator)
                .Select(path => Path.GetFileNameWithoutExtension(path)!));
        }

        foreach (Mod mod in enabled)
        {
            string folder = Path.GetFullPath(mod.Folder);
            if (inspected.Contains(folder))
                continue;

            try
            {
                Review review = Inspect(folder);
                foreach (string message in review.Messages)
                    Report(folder, mod.Id, message);
                if (review.Libraries.Length == 0)
                {
                    ClearBlock(folder, review);
                    continue;
                }

                if (!IsApproved(mod, review))
                {
                    blocked.Add(folder);
                    Report(folder, mod.Id, "Requires code approval in the Mods menu.");
                    continue;
                }

                string[] names = review.Libraries.Select(library => library.Name).ToArray();
                string? duplicate = names.GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault(group => group.Count() > 1)?.Key;
                if (duplicate is not null)
                    throw new InvalidDataException($"Assembly '{duplicate}' appears more than once in this mod.");
                string? conflict = names.FirstOrDefault(name => reserved.Contains(name) || isGameDependency?.Invoke(name) == true);
                if (conflict is not null)
                    throw new InvalidDataException($"Assembly '{conflict}' is already supplied by the game, loader, or another approved mod.");

                string directory = StageLibraries(folder, review);
                // A later Workshop scan can revisit pending folders until code begins loading.
                inspected.Add(folder);
                reserved.UnionWith(names);
                var assemblies = review.Libraries.Select(library => AssemblyLoadContext.Default.LoadFromAssemblyPath(
                    Path.Combine(directory, library.RelativePath))).ToArray();
                loaded.Add(folder, new LoadedMod(mod, review.Fingerprint, assemblies)
                {
                    LibraryPaths = review.Libraries.Select(library => library.RelativePath).ToArray()
                });
                ClearBlock(folder, review);
            }
            catch (Exception error)
            {
                Block(folder, mod.Id, error);
            }
        }
    }

    public void RunAssemblyInitializers()
    {
        foreach (var (folder, mod) in loaded.ToArray())
        {
            if (mod.AssemblyInitialized || blocked.Contains(folder))
                continue;
            mod.AssemblyInitialized = true;
            TryRunInitializers(folder, mod, "AssemblyLoadInitializer");
        }
    }

    public void RunGameInitializers()
    {
        foreach (var (folder, mod) in loaded.ToArray())
        {
            if (!mod.AssemblyInitialized || mod.GameInitialized || blocked.Contains(folder))
                continue;
            mod.GameInitialized = true;
            TryRunInitializers(folder, mod, "GameLoadInitializer");
        }
    }

    public bool CanReadActions(string modFolder)
    {
        string folder = Path.GetFullPath(modFolder);
        if (blocked.Contains(folder))
            return false;

        try
        {
            Review review = Inspect(folder);
            if (!loaded.TryGetValue(folder, out LoadedMod? mod))
                return review.Libraries.Length == 0;
            if (!mod.GameInitialized)
                return false;
            if (mod.Fingerprint == review.Fingerprint)
                return true;
            Report(folder, mod.Mod.Id, "Code files changed since startup. Restart to review the current files.");
            return false;
        }
        catch (Exception error)
        {
            Block(folder, modFolder, error);
            return false;
        }
    }

    public static Review Inspect(string folder)
    {
        var libraries = new List<Library>();
        var nativeLibraries = new List<NativeLibrary>();
        var warnings = new List<string>();
        var ignored = new List<string>();
        foreach (string path in Directory.EnumerateFiles(folder, "*", ModFiles))
        {
            string relativePath = Path.GetRelativePath(folder, path);
            try
            {
                using var stream = File.OpenRead(path);
                switch (ReadBinaryKind(stream))
                {
                    case BinaryKind.PortableExecutable:
                        using (var pe = new PEReader(stream, PEStreamOptions.LeaveOpen))
                        {
                            if (pe.PEHeaders.PEHeader is null)
                                throw new BadImageFormatException();
                            if (pe.HasMetadata && pe.GetMetadataReader() is { IsAssembly: true } metadata)
                            {
                                string name = metadata.GetString(metadata.GetAssemblyDefinition().Name);
                                if (string.IsNullOrWhiteSpace(name))
                                    throw new BadImageFormatException();
                                if (name.Equals("0Harmony", StringComparison.OrdinalIgnoreCase))
                                    ignored.Add(relativePath);
                                else
                                    libraries.Add(new Library(relativePath, name, HashFile(stream)));
                                break;
                            }
                            nativeLibraries.Add(new NativeLibrary(relativePath, HashFile(stream)));
                        }
                        break;
                    case BinaryKind.NativeExecutable:
                        nativeLibraries.Add(new NativeLibrary(relativePath, HashFile(stream)));
                        break;
                    default:
                        if (HasBinaryExtension(path))
                            throw new BadImageFormatException();
                        break;
                }
            }
            catch (BadImageFormatException)
            {
                ignored.Add(relativePath);
                warnings.Add($"Skipped malformed binary '{relativePath}'.");
            }
        }

        return new Review(libraries.OrderBy(library => library.RelativePath, StringComparer.Ordinal).ToArray())
        {
            NativeLibraries = nativeLibraries.OrderBy(library => library.RelativePath, StringComparer.Ordinal).ToArray(),
            Messages = warnings.Order(StringComparer.Ordinal).ToArray(),
            IgnoredBinaries = ignored.ToArray()
        };
    }

    private enum BinaryKind
    {
        Other,
        PortableExecutable,
        NativeExecutable
    }

    private static BinaryKind ReadBinaryKind(Stream stream)
    {
        Span<byte> header = stackalloc byte[4];
        int count = stream.ReadAtLeast(header, header.Length, false);
        stream.Position = 0;
        if (count >= 2 && header[0] == (byte)'M' && header[1] == (byte)'Z')
            return BinaryKind.PortableExecutable;
        if (count != header.Length)
            return BinaryKind.Other;

        // ELF and Mach-O, including both byte orders and universal Mach-O binaries.
        return BinaryPrimitives.ReadUInt32BigEndian(header) switch
        {
            0x7F454C46 or 0xFEEDFACE or 0xCEFAEDFE or 0xFEEDFACF or 0xCFFAEDFE
                or 0xCAFEBABE or 0xBEBAFECA or 0xCAFEBABF or 0xBFBAFECA => BinaryKind.NativeExecutable,
            _ => BinaryKind.Other
        };
    }

    private static bool HasBinaryExtension(string path) =>
        Path.GetExtension(path).ToLowerInvariant() is ".dll" or ".dylib" or ".exe" or ".so"
        || Path.GetFileName(path).Contains(".so.", StringComparison.OrdinalIgnoreCase);

    private static string HashFile(Stream stream)
    {
        stream.Position = 0;
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    public bool IsApproved(Mod mod, Review review)
    {
        string path = ApprovalFile(mod);
        return File.Exists(path) && File.ReadAllText(path).Trim() == review.Fingerprint;
    }

    public void Revoke(Mod mod) => File.Delete(ApprovalFile(mod));

    public void Approve(Mod mod, Review review)
    {
        string path = ApprovalFile(mod);
        string directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        string temporary = Path.Combine(directory, Path.GetRandomFileName());
        try
        {
            File.WriteAllText(temporary, review.Fingerprint);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    private string ApprovalFile(Mod mod) =>
        Path.Combine(profilePath(), "ApprovedCodeMods", Hash(Encoding.UTF8.GetBytes(mod.Folder)));

    private static string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    private static string StageLibraries(string source, Review review)
    {
        // Keep Assembly.Location usable for mods that load config or images beside their DLL.
        string stage = Directory.CreateTempSubdirectory("cosmoteer-code-mod-").FullName;
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try { Directory.Delete(stage, recursive: true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        };

        var approvedBinaries = review.Libraries.Select(library => (library.RelativePath, library.Hash))
            .Concat(review.NativeLibraries.Select(library => (library.RelativePath, library.Hash)))
            .ToDictionary(library => library.RelativePath, library => library.Hash, PathComparer);
        var knownBinaries = new HashSet<string>(approvedBinaries.Keys, PathComparer);
        knownBinaries.UnionWith(review.IgnoredBinaries);
        foreach (var (relativePath, hash) in approvedBinaries)
        {
            string destination = Path.Combine(stage, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(Path.Combine(source, relativePath), destination);
            using var stream = File.OpenRead(destination);
            if (HashFile(stream) != hash)
                throw new IOException($"Binary changed before loading: {relativePath}");
        }

        foreach (string path in Directory.EnumerateFiles(source, "*", ModFiles))
        {
            string relativePath = Path.GetRelativePath(source, path);
            if (knownBinaries.Contains(relativePath) || HasBinaryExtension(path))
                continue;

            string destination = Path.Combine(stage, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(path, destination);
            using var stream = File.OpenRead(destination);
            if (ReadBinaryKind(stream) != BinaryKind.Other)
                throw new IOException($"An unapproved executable binary appeared while staging '{relativePath}'.");
        }

        return stage;
    }

    private void TryRunInitializers(string folder, LoadedMod mod, string initializer)
    {
        bool gamePhase = initializer == "GameLoadInitializer";
        try
        {
            foreach (Assembly assembly in mod.Assemblies)
            {
                foreach (Type type in assembly.GetTypes())
                {
                    if (type.ContainsGenericParameters)
                        continue;
                    foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic
                                 | BindingFlags.Static | BindingFlags.DeclaredOnly))
                    {
                        bool eml = gamePhase && method.Name == "InitializePatches";
                        if ((!eml && method.Name != initializer) || method.ContainsGenericParameters || method.IsAbstract
                            || method.GetParameters().Length != 0
                            || (!eml && method.ReturnType != typeof(void)))
                            continue;

                        try
                        {
                            CosmoteerLoader.ModSettings.RunInitializer(modSettings, mod.Mod, () => InvokeInitializer(method));
                            log($"Code mod {mod.Mod.Id}: ran {type.FullName}.{method.Name} from {assembly.GetName().Name}.");
                        }
                        catch (Exception error) when (gamePhase)
                        {
                            blocked.Add(folder);
                            Report(folder, mod.Mod.Id, $"{type.FullName}.{method.Name}: {error.GetBaseException().Message}", error);
                        }
                    }
                }
            }
        }
        catch (Exception error)
        {
            Block(folder, mod.Mod.Id, error);
        }
    }

    private static void InvokeInitializer(MethodInfo method)
    {
        if (method.GetCustomAttribute<UnmanagedCallersOnlyAttribute>() is not { } unmanaged)
        {
            method.Invoke(null, null);
            return;
        }

        CallingConvention convention = unmanaged.CallConvs switch
        {
            null or [] => OperatingSystem.IsWindows() ? CallingConvention.Winapi : CallingConvention.Cdecl,
            [var type] when type == typeof(CallConvCdecl) => CallingConvention.Cdecl,
            [var type] when type == typeof(CallConvStdcall) && OperatingSystem.IsWindows() => CallingConvention.StdCall,
            _ => throw new NotSupportedException($"Unmanaged calling convention is unsupported on this platform ({string.Join(", ", unmanaged.CallConvs.Select(type => type.Name))}).")
        };
        Type returnType = method.ReturnType;
        if (returnType != typeof(void) && !IsBlittableReturnType(returnType))
            throw new NotSupportedException($"Unmanaged return type {returnType} is unsupported.");

        // Use the declared return ABI, including the hidden return buffer for large structs.
        var thunk = new DynamicMethod("InvokeModInitializer", typeof(void), [typeof(nint)]);
        ILGenerator il = thunk.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.EmitCalli(OpCodes.Calli, convention, returnType, Type.EmptyTypes);
        if (returnType != typeof(void))
            il.Emit(OpCodes.Pop);
        il.Emit(OpCodes.Ret);
        thunk.CreateDelegate<Action<nint>>()(method.MethodHandle.GetFunctionPointer());
    }

    private static bool IsBlittableReturnType(Type type)
    {
        if (type.IsPointer)
            return true;
        if (type.IsEnum)
            return IsBlittableReturnType(type.GetEnumUnderlyingType());
        if (type.IsPrimitive)
            return type != typeof(bool) && type != typeof(char);
        return type.IsValueType && !type.IsByRefLike && !type.IsAutoLayout
            && type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .All(field => IsBlittableReturnType(field.FieldType));
    }

    private void ClearBlock(string folder, Review review)
    {
        blocked.Remove(folder);
        if (review.Messages.Length == 0)
            messages.Remove(folder);
        else
            messages[folder] = new HashSet<string>(review.Messages, StringComparer.Ordinal);
    }

    private void Report(string folder, string id, string message, Exception? details = null)
    {
        if (!messages.TryGetValue(folder, out var reported))
            messages[folder] = reported = new HashSet<string>(StringComparer.Ordinal);
        if (reported.Add(message))
            log($"Code mod {id}: {message}{(details is null ? "" : $"\n{details.GetBaseException()}")}");
    }

    private void Block(string folder, string id, Exception error)
    {
        blocked.Add(folder);
        Report(folder, id, $"Could not initialize: {error.GetBaseException().Message}", error);
    }
}
