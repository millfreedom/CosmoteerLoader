using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using Mono.Cecil;

namespace ManagedGameHost;

internal sealed class MacGameRuntime
{
    private const string GameFile = "Cosmoteer.dll";
    private const string CoreFile = "HalflingCore.dll";
    private const string GameHash = "f9451fbed4a11396c816d3f44ebdd836e48bce68ba6aeae28c3e534e037207d4";
    private const string CoreHash = "80213c7c8182ce63b9075a48dfd80a7614b1fa2ab3bcd16a69d5363cf9a4b391";
    private const string PlatformFile = "HalflingPlatform.dll";

    // Harmony resolves the original IL operands before a transpiler replaces Windows-only calls.
    private static readonly HashSet<string> StockMetadataDependencies = new(StringComparer.OrdinalIgnoreCase)
    {
        "Accessibility", "Microsoft.Win32.SystemEvents", "NAudio.WinMM", "SixLabors.ImageSharp",
        "System.Drawing.Common", "System.Private.Windows.Core", "System.Private.Windows.GdiPlus",
        "System.Windows.Forms", "System.Windows.Forms.Primitives"
    };

    private readonly string gameBin;
    private readonly AssemblyDependencyResolver dependencies;
    private Assembly? gameAssembly;
    private Assembly? coreAssembly;

    private MacGameRuntime(string supportDirectory, string resourceDirectory, string gameBin)
    {
        SupportDirectory = supportDirectory;
        ResourceDirectory = resourceDirectory;
        this.gameBin = gameBin;
        dependencies = new AssemblyDependencyResolver(Path.Combine(supportDirectory, PlatformFile));
    }

    public string SupportDirectory { get; }
    public string ResourceDirectory { get; }
    public string GameAssemblyPath => Path.Combine(gameBin, GameFile);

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
        VerifyStockBin(bin);
        return new MacGameRuntime(support, resources, bin);
    }

    public static void VerifyStockBin(string directory)
    {
        string bin = RequireDirectory(directory, "COSMOTEER_GAME_BIN");
        VerifyOriginal(RequireFile(Path.Combine(bin, GameFile)), GameHash);
        VerifyOriginal(RequireFile(Path.Combine(bin, CoreFile)), CoreHash);
    }

    public Assembly? ResolveAssembly(AssemblyLoadContext context, AssemblyName name)
    {
        if (string.Equals(name.Name, "Cosmoteer", StringComparison.OrdinalIgnoreCase))
            return gameAssembly;
        if (string.Equals(name.Name, "HalflingCore", StringComparison.OrdinalIgnoreCase))
            return coreAssembly;
        if (ResolveDependency(name) is not { } path)
            return null;
        return RuntimeInformation.ProcessArchitecture == Architecture.Arm64 &&
            string.Equals(Path.GetDirectoryName(path), gameBin, StringComparison.Ordinal) &&
            !string.Equals(name.Name, "Accessibility", StringComparison.OrdinalIgnoreCase)
            ? LoadIlImage(context, path)
            : LoadExactAssembly(context, path);
    }

    public bool HasAssembly(AssemblyName name) =>
        string.Equals(name.Name, "Cosmoteer", StringComparison.OrdinalIgnoreCase)
        || string.Equals(name.Name, "HalflingCore", StringComparison.OrdinalIgnoreCase)
        || ResolveDependency(name) is not null;

    private string? ResolveDependency(AssemblyName name)
    {
        string? path = dependencies.ResolveAssemblyToPath(name);
        if (path is not null)
            return path;

        if (name.Name is not { } simpleName || !StockMetadataDependencies.Contains(simpleName))
            return null;
        path = Path.Combine(gameBin, simpleName + ".dll");
        return File.Exists(path) ? path : null;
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
        string corePath = Path.Combine(gameBin, CoreFile);
        switch (RuntimeInformation.ProcessArchitecture)
        {
            case Architecture.X64:
                coreAssembly = LoadExactAssembly(context, corePath);
                gameAssembly = LoadExactAssembly(context, GameAssemblyPath);
                break;
            case Architecture.Arm64:
                coreAssembly = LoadIlImage(context, corePath, CoreHash);
                gameAssembly = LoadIlImage(context, GameAssemblyPath, GameHash);
                break;
            default:
                throw new PlatformNotSupportedException("The macOS game runtime supports x64 and ARM64.");
        }
        return gameAssembly;
    }

    public void InstallPatches(AssemblyLoadContext context, Assembly game)
    {
        Assembly platform = LoadExactAssembly(context, Path.Combine(SupportDirectory, PlatformFile));
        Type bootstrap = platform.GetType("Halfling.Platforms.PlatformBootstrap", throwOnError: true)!;
        MethodInfo install = bootstrap.GetMethod("Install", BindingFlags.Public | BindingFlags.Static,
            [typeof(Assembly), typeof(Assembly)])
            ?? throw new MissingMethodException(bootstrap.FullName, "Install");
        install.CreateDelegate<Action<Assembly, Assembly>>()(game, coreAssembly!);
    }

    private static Assembly LoadIlImage(AssemblyLoadContext context, string path, string? expectedHash = null)
    {
        // The Windows ReadyToRun container is x64. ARM64 JITs its managed code
        // from an AnyCPU container kept entirely in memory.
        byte[] bytes = File.ReadAllBytes(path);
        if (expectedHash is not null)
            VerifyHash(path, expectedHash, SHA256.HashData(bytes));
        using var resolver = new DefaultAssemblyResolver();
        foreach (string directory in resolver.GetSearchDirectories())
            resolver.RemoveSearchDirectory(directory);
        resolver.AddSearchDirectory(Path.GetDirectoryName(path)!);
        resolver.AddSearchDirectory(RuntimeEnvironment.GetRuntimeDirectory());
        using var original = new MemoryStream(bytes, writable: false);
        using var assembly = AssemblyDefinition.ReadAssembly(original, new ReaderParameters { AssemblyResolver = resolver });
        assembly.MainModule.Architecture = TargetArchitecture.I386;
        assembly.MainModule.Attributes &= ~(ModuleAttributes.Required32Bit | ModuleAttributes.Preferred32Bit);
        assembly.MainModule.Attributes |= ModuleAttributes.ILOnly;
        using var image = new MemoryStream();
        assembly.Write(image);
        image.Position = 0;
        return context.LoadFromStream(image);
    }

    private static Assembly LoadExactAssembly(AssemblyLoadContext context, string path)
    {
        Assembly assembly = context.LoadFromAssemblyPath(path);
        if (assembly.Location != path && (!File.Exists(assembly.Location) || !SameFileContents(assembly.Location, path)))
            throw new FileLoadException($"A conflicting assembly was loaded for {path} from {assembly.Location}.", path);
        return assembly;
    }

    private static void VerifyOriginal(string path, string expected)
    {
        using var stream = File.OpenRead(path);
        VerifyHash(path, expected, SHA256.HashData(stream));
    }

    private static void VerifyHash(string path, string expected, byte[] digest)
    {
        if (!Convert.ToHexStringLower(digest).Equals(expected, StringComparison.Ordinal))
            throw new InvalidDataException($"{path} does not match the original Steam Cosmoteer 0.30.5a build supported by this macOS runtime.");
    }

    private static bool SameFileContents(string firstPath, string secondPath)
    {
        using var first = File.OpenRead(firstPath);
        using var second = File.OpenRead(secondPath);
        return SHA256.HashData(first).AsSpan().SequenceEqual(SHA256.HashData(second));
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
