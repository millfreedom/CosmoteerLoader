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
            if (args is not [_, var directory])
                throw new ArgumentException("Expected --verify-macos-game-bin <original game Bin>.");
            MacGameRuntime.VerifyStockBin(directory);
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
        // Native payload files are beside the platform assembly.
        AppContext.SetData("APP_CONTEXT_BASE_DIRECTORY", Path.EndsInDirectorySeparator(gameDirectory)
            ? gameDirectory : gameDirectory + Path.DirectorySeparatorChar);

        var hostDirectory = Path.GetDirectoryName(typeof(Program).Assembly.Location)!;
        context.LoadFromAssemblyPath(Path.Combine(hostDirectory, "0Harmony.dll"));
        if (macRuntime is not null)
        {
            context.Resolving += macRuntime.ResolveAssembly;
            context.ResolvingUnmanagedDll += (_, name) => macRuntime.LoadNativeLibrary(name);
        }
        else
        {
            context.Resolving += (_, name) => dependencies!.ResolveAssemblyToPath(name) is { } path
                ? context.LoadFromAssemblyPath(path) : null;
            context.ResolvingUnmanagedDll += (_, name) => dependencies!.ResolveUnmanagedDllToPath(name) is { } path
                && NativeLibrary.TryLoad(path, out var handle) ? handle : IntPtr.Zero;
        }

        var game = macRuntime?.LoadGame(context) ?? context.LoadFromAssemblyPath(gamePath);
        var entryPoint = game.EntryPoint;
        if (entryPoint is null || entryPoint.DeclaringType?.FullName != "Cosmoteer.GameApp"
            || entryPoint.ReturnType != typeof(void)
            || entryPoint.GetParameters() is not [{ ParameterType: var argumentType }] || argumentType != typeof(string[]))
            throw new InvalidDataException($"{gamePath} does not have the expected Cosmoteer game entry point.");

        Assembly.SetEntryAssembly(game);
        if (macRuntime is not null)
            macRuntime.InstallPatches(context, game);
        else if (startDirectory is not null)
        {
            gameResources = Environment.GetEnvironmentVariable("COSMOTEER_LOADER_GAME_RESOURCES")
                ?? throw new InvalidOperationException("The managed game host needs the selected game data directory.");
            InstallWorkingDirectoryHook(entryPoint.DeclaringType);
        }
        try
        {
            GameHooks.Install(game, name =>
            {
                var assemblyName = new AssemblyName { Name = name };
                return macRuntime?.HasAssembly(assemblyName) ?? dependencies!.ResolveAssemblyToPath(assemblyName) is not null;
            });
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
