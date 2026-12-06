using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;

namespace ManagedGameHost;

internal sealed class MacGameRuntime
{
    private const string GameFile = "Cosmoteer.dll";
    private const string CoreFile = "HalflingCore.dll";
    private const string GameHash = "f9451fbed4a11396c816d3f44ebdd836e48bce68ba6aeae28c3e534e037207d4";
    private const string CoreHash = "80213c7c8182ce63b9075a48dfd80a7614b1fa2ab3bcd16a69d5363cf9a4b391";
    private const string GameSymbolsHash = "948444436436dce3f030c3c088d553aca182002202067e4b3c5d1c544f28a898";
    private const string CoreSymbolsHash = "a129d6da819a57ca710ae7eae3e7cbef411ed4be3a8c97a6cdac84850e113d5c";
    private const string PlatformFile = "HalflingPlatform.dll";
    private const string CacheSealFile = "assembly-digests";

    private sealed record PatchInput(string FileName, string OriginalPath, string OriginalHash, string PatchPath, string PatchHash);

    private readonly string cacheDirectory;
    private readonly AssemblyDependencyResolver dependencies;

    private MacGameRuntime(string supportDirectory, string resourceDirectory, string cacheDirectory)
    {
        SupportDirectory = supportDirectory;
        ResourceDirectory = resourceDirectory;
        this.cacheDirectory = cacheDirectory;
        dependencies = new AssemblyDependencyResolver(Path.Combine(supportDirectory, PlatformFile));
    }

    public string SupportDirectory { get; }
    public string ResourceDirectory { get; }
    public string GameAssemblyPath => Path.Combine(cacheDirectory, GameFile);

    public static MacGameRuntime Prepare(string supportDirectory)
    {
        string support = RequireDirectory(supportDirectory, "COSMOTEER_LOADER_MAC_SUPPORT");
        string installation = RequireDirectory(Environment.GetEnvironmentVariable("COSMOTEER_LOADER_GAME_INSTALLATION"),
            "COSMOTEER_LOADER_GAME_INSTALLATION");
        string resources = RequireDirectory(Environment.GetEnvironmentVariable("COSMOTEER_LOADER_GAME_RESOURCES"),
            "COSMOTEER_LOADER_GAME_RESOURCES");
        string bin = Path.Combine(installation, "Bin");
        if (!File.Exists(Path.Combine(bin, GameFile)) || !File.Exists(Path.Combine(bin, CoreFile)))
            bin = installation;

        RequireFile(Path.Combine(support, PlatformFile));
        RequireFile(Path.Combine(support, "HalflingPlatform.deps.json"));
        PatchInput[] inputs = [GetInput(bin, support, GameFile, GameHash), GetInput(bin, support, CoreFile, CoreHash)];
        string cache = PrepareCache(inputs);
        return new MacGameRuntime(support, resources, cache);
    }

    public static void PrepareCoreReference(string original, string patch, string output)
    {
        original = RequireFile(Path.GetFullPath(original));
        patch = RequireFile(Path.GetFullPath(patch));
        output = Path.GetFullPath(output);
        if (output.Equals(original, StringComparison.OrdinalIgnoreCase) || output.Equals(patch, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The macOS reference output must be separate from its inputs.", nameof(output));

        VerifyOriginal(original, CoreHash);
        string outputDirectory = Path.GetDirectoryName(output)!;
        Directory.CreateDirectory(outputDirectory);
        string staging = Path.Combine(outputDirectory, $".{Guid.NewGuid():N}.dll");
        try
        {
            MacGameAssemblyRewriter.Rewrite(original, staging, patch);
            VerifyOriginal(original, CoreHash);
            File.Move(staging, output, overwrite: true);
        }
        finally
        {
            File.Delete(staging);
        }
    }

    public static void VerifyStockBin(string directory, bool requireSymbols)
    {
        string bin = RequireDirectory(directory, "COSMOTEER_GAME_BIN");
        VerifyOriginal(RequireFile(Path.Combine(bin, GameFile)), GameHash);
        VerifyOriginal(RequireFile(Path.Combine(bin, CoreFile)), CoreHash);
        if (requireSymbols)
        {
            VerifyOriginal(RequireFile(Path.Combine(bin, "Cosmoteer.pdb")), GameSymbolsHash);
            VerifyOriginal(RequireFile(Path.Combine(bin, "HalflingCore.pdb")), CoreSymbolsHash);
        }
    }

    public string? ResolveAssembly(AssemblyName name)
    {
        if (string.Equals(name.Name, "Cosmoteer", StringComparison.OrdinalIgnoreCase))
            return GameAssemblyPath;
        if (string.Equals(name.Name, "HalflingCore", StringComparison.OrdinalIgnoreCase))
            return Path.Combine(cacheDirectory, CoreFile);
        return dependencies.ResolveAssemblyToPath(name);
    }

    public IntPtr LoadNativeLibrary(string name)
    {
        if (dependencies.ResolveUnmanagedDllToPath(name) is { } path)
            return NativeLibrary.Load(path);
        if (Path.GetFileName(name) != name || name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
            return IntPtr.Zero;

        // Some native helpers are copied into the signed bundle separately from NuGet assets.
        string fileName = name;
        if (!fileName.EndsWith(".dylib", StringComparison.OrdinalIgnoreCase))
        {
            if (!fileName.StartsWith("lib", StringComparison.Ordinal))
                fileName = "lib" + fileName;
            fileName += ".dylib";
        }
        path = Path.Combine(SupportDirectory, fileName);
        return File.Exists(path) ? NativeLibrary.Load(path) : IntPtr.Zero;
    }

    public Assembly LoadGame(AssemblyLoadContext context)
    {
        LoadExactAssembly(context, Path.Combine(cacheDirectory, CoreFile));
        return LoadExactAssembly(context, GameAssemblyPath);
    }

    public void RegisterPlatform(AssemblyLoadContext context)
    {
        Assembly platform = LoadExactAssembly(context, Path.Combine(SupportDirectory, PlatformFile));
        Type bootstrap = platform.GetType("Halfling.Platforms.PlatformBootstrap", throwOnError: true)!;
        MethodInfo register = bootstrap.GetMethod("Register", BindingFlags.Public | BindingFlags.Static, Type.EmptyTypes)
            ?? throw new MissingMethodException(bootstrap.FullName, "Register");
        register.CreateDelegate<Action>()();
    }

    private static Assembly LoadExactAssembly(AssemblyLoadContext context, string path)
    {
        Assembly assembly = context.LoadFromAssemblyPath(path);
        if (assembly.Location != path && (!File.Exists(assembly.Location) || HashFile(assembly.Location) != HashFile(path)))
            throw new FileLoadException($"A conflicting assembly was loaded for {path} from {assembly.Location}.", path);
        return assembly;
    }

    private static PatchInput GetInput(string bin, string support, string fileName, string originalHash)
    {
        string original = RequireFile(Path.Combine(bin, fileName));
        VerifyOriginal(original, originalHash);
        string patchName = Path.GetFileNameWithoutExtension(fileName) + ".patch.dll";
        string patch = RequireFile(Path.Combine(support, "Patches", patchName));
        return new PatchInput(fileName, original, originalHash, patch, HashFile(patch));
    }

    private static string PrepareCache(IReadOnlyList<PatchInput> inputs)
    {
        string architecture = RuntimeInformation.ProcessArchitecture switch
        {
            Architecture.X64 => "x64",
            Architecture.Arm64 => "arm64",
            _ => throw new PlatformNotSupportedException("The macOS game patches support x64 and ARM64.")
        };
        string fingerprint = string.Join('\n', inputs.SelectMany(input => new[] { input.OriginalHash, input.PatchHash })
            .Prepend(typeof(MacGameAssemblyRewriter).Module.ModuleVersionId.ToString()));
        string key = architecture + "-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(fingerprint)));
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            "Library", "Caches", "CosmoteerLoader", "PatchedAssemblies");
        Directory.CreateDirectory(root);
        string destination = Path.Combine(root, key);

        using FileStream cacheLock = OpenCacheLock(destination + ".lock");
        if (File.Exists(Path.Combine(destination, CacheSealFile)) && inputs.All(input => File.Exists(Path.Combine(destination, input.FileName)))
            && File.ReadAllText(Path.Combine(destination, CacheSealFile)) == MeasureAssemblies(destination, inputs))
            return destination;

        string staging = Directory.CreateDirectory(Path.Combine(root, $".{Guid.NewGuid():N}")).FullName;
        try
        {
            // Keep the original Bin as the metadata resolution scope for the rewriter.
            foreach (PatchInput input in inputs)
                MacGameAssemblyRewriter.Rewrite(input.OriginalPath, Path.Combine(staging, input.FileName), input.PatchPath);
            // A Steam or launcher update during the rewrite invalidates the output before it can be published.
            foreach (PatchInput input in inputs)
            {
                VerifyOriginal(input.OriginalPath, input.OriginalHash);
                if (HashFile(input.PatchPath) != input.PatchHash)
                    throw new IOException($"The macOS patch '{input.PatchPath}' changed while it was being prepared.");
            }
            File.WriteAllText(Path.Combine(staging, CacheSealFile), MeasureAssemblies(staging, inputs));
            if (Directory.Exists(destination))
                Directory.Delete(destination, recursive: true);
            Directory.Move(staging, destination);
            return destination;
        }
        finally
        {
            if (Directory.Exists(staging))
                Directory.Delete(staging, recursive: true);
        }
    }

    private static FileStream OpenCacheLock(string path)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            try { return File.Open(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) when (elapsed.Elapsed < TimeSpan.FromSeconds(30)) { Thread.Sleep(100); }
        }
    }

    private static string MeasureAssemblies(string directory, IReadOnlyList<PatchInput> inputs) =>
        string.Join('\n', inputs.Select(input => HashFile(Path.Combine(directory, input.FileName))));

    private static void VerifyOriginal(string path, string expected)
    {
        if (HashFile(path) != expected)
            throw new InvalidDataException($"{path} does not match the original Steam Cosmoteer 0.30.5a build supported by this macOS patch.");
    }

    private static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    private static string RequireDirectory(string? directory, string variable)
    {
        if (directory is null || !Path.IsPathFullyQualified(directory) || !Directory.Exists(directory))
            throw new DirectoryNotFoundException($"{variable} must name an existing absolute directory for the macOS game.");
        return Path.GetFullPath(directory);
    }

    private static string RequireFile(string path) => File.Exists(path)
        ? path
        : throw new FileNotFoundException($"A required macOS game file is missing: {path}.", path);
}
