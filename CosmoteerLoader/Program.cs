using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;

namespace CosmoteerLoader;

internal static class Program
{
    internal const string ManagedGameArgument = "--host-managed-game";

    [STAThread]
    public static int Main(string[] args)
        => args is [ManagedGameArgument, .. var gameArgs]
            ? ManagedGameHost.Program.Main(gameArgs)
            : RunLauncher(args);

    // The Avalonia previewer uses this factory without starting the desktop lifetime.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<LoaderApplication>().UsePlatformDetect();

    private static int RunLauncher(string[] args)
        => BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
}

public sealed class LoaderApplication : Application
{
    public override void Initialize() => Styles.Add(new FluentTheme());

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();

        base.OnFrameworkInitializationCompleted();
    }
}
