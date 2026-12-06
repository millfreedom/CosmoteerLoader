using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using HarmonyLib;

namespace ManagedGameHost;

public static class Program
{
    private static string? gameResources;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--verify-macos-game-bin", ..])
        {
            if (args.Length is < 2 or > 3 || (args.Length == 3 && args[2] != "--with-symbols"))
                throw new ArgumentException("Expected --verify-macos-game-bin <original game Bin> [--with-symbols].");
            MacGameRuntime.VerifyStockBin(args[1], requireSymbols: args.Length == 3);
            return 0;
        }
        if (args is ["--prepare-macos-core-reference", ..])
        {
            if (args is not [_, var original, var patch, var output])
                throw new ArgumentException("Expected --prepare-macos-core-reference <original HalflingCore.dll> <patch DLL> <output DLL>.");
            MacGameRuntime.PrepareCoreReference(original, patch, output);
            return 0;
        }
        if (args is ["--pack-macos-patch", ..])
        {
            if (args is not [_, var donor, var manifest, var patchOutput])
                throw new ArgumentException("Expected --pack-macos-patch <donor DLL> <manifest JSON> <output DLL>.");
            MacGamePatchPayload.Pack(donor, manifest, patchOutput);
            return 0;
        }

        string? macSupport = OperatingSystem.IsMacOS() ? Environment.GetEnvironmentVariable("COSMOTEER_LOADER_MAC_SUPPORT") : null;

        if (macSupport is null && (args.Length == 0 || !Path.IsPathFullyQualified(args[0]) || !File.Exists(args[0])))
            throw new ArgumentException("The managed game host requires the absolute path to Cosmoteer.dll.");

        if (!args.Contains("--freezelog", StringComparer.Ordinal))
            GameProcessRegistration.Register();

        MacGameRuntime? macRuntime = macSupport is null ? null : MacGameRuntime.Prepare(macSupport);
        string? startDirectory = Environment.GetEnvironmentVariable("COSMOTEER_LOADER_START_DIRECTORY");
        if (macRuntime is not null)
        {
            gameResources = macRuntime.ResourceDirectory;
            Directory.SetCurrentDirectory(gameResources);
        }
        else if (startDirectory is not null)
            Directory.SetCurrentDirectory(startDirectory);

        var gamePath = macRuntime?.GameAssemblyPath ?? Path.GetFullPath(args[0]);
        var gameDirectory = macRuntime?.SupportDirectory ?? Path.GetDirectoryName(gamePath)!;
        var dependencies = macRuntime is null ? new AssemblyDependencyResolver(gamePath) : null;
        var context = AssemblyLoadContext.Default;
        string? ResolveAssembly(AssemblyName name) => macRuntime?.ResolveAssembly(name) ?? dependencies?.ResolveAssemblyToPath(name);

        // The Mac cache only holds game assemblies. Keep native payload files discoverable beside the platform assembly.
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", Path.EndsInDirectorySeparator(gameDirectory)
            ? gameDirectory : gameDirectory + Path.DirectorySeparatorChar);

        var hostDirectory = Path.GetDirectoryName(typeof(Program).Assembly.Location)!;
        context.LoadFromAssemblyPath(Path.Combine(hostDirectory, "0Harmony.dll"));
        context.Resolving += (_, name) => ResolveAssembly(name) is { } path
            ? context.LoadFromAssemblyPath(path) : null;
        if (macRuntime is not null)
            context.ResolvingUnmanagedDll += (_, name) => macRuntime.LoadNativeLibrary(name);
        else
            context.ResolvingUnmanagedDll += (_, name) => dependencies!.ResolveUnmanagedDllToPath(name) is { } path
                && NativeLibrary.TryLoad(path, out var handle) ? handle : IntPtr.Zero;

        var game = macRuntime?.LoadGame(context) ?? context.LoadFromAssemblyPath(gamePath);
        var entryPoint = game.EntryPoint;
        if (entryPoint is null || entryPoint.DeclaringType?.FullName != "Cosmoteer.GameApp"
            || entryPoint.ReturnType != typeof(void)
            || entryPoint.GetParameters() is not [{ ParameterType: var argumentType }] || argumentType != typeof(string[]))
            throw new InvalidDataException($"{gamePath} does not have the expected Cosmoteer game entry point.");

        Assembly.SetEntryAssembly(game);
        if (macRuntime is not null)
            macRuntime.RegisterPlatform(context);
        else if (startDirectory is not null)
        {
            gameResources = Environment.GetEnvironmentVariable("COSMOTEER_LOADER_GAME_RESOURCES")
                ?? throw new InvalidOperationException("The managed game host needs the selected game data directory.");
            InstallWorkingDirectoryHook(entryPoint.DeclaringType);
        }
        try
        {
            GameHooks.Install(game, name => ResolveAssembly(new AssemblyName { Name = name }) is not null);
            Console.WriteLine("CosmoteerLoader installed managed hooks before GameApp.Main.");
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"CosmoteerLoader could not install its hooks. Starting the game with stock mod support. {error.GetBaseException()}");
        }

        string[] gameArgs = macRuntime is not null ? args : args[1..];
        GameHooks.LoadBeforeMain(gameArgs, gameResources);
        try
        {
            entryPoint.Invoke(null, [gameArgs]);
            return Environment.ExitCode;
        }
        catch (TargetInvocationException error) when (error.InnerException is { } inner)
        {
            ExceptionDispatchInfo.Throw(inner);
            throw;
        }
    }

    private static void InstallWorkingDirectoryHook(Type gameApp)
    {
        var setup = AccessTools.DeclaredMethod(gameApp, "SetupDirectories", Type.EmptyTypes)
            ?? throw new MissingMethodException(gameApp.FullName, "SetupDirectories");
        var prefix = new HarmonyMethod(typeof(Program), nameof(UseGameResources));
        new Harmony("CosmoteerLoader.GameResources").Patch(setup, prefix: prefix);
    }

    private static void UseGameResources() => Directory.SetCurrentDirectory(gameResources!);
}
