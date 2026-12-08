using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace CosmoteerLoader;

public sealed partial class MainWindow : Window
{
    private readonly LoaderSettings settings;
    private readonly CancellationTokenSource closed = new();
    private LaunchOption? launchOption;
    private int activeSessions;
    private bool starting;
    private WindowState? stateBeforeLaunch;

    public MainWindow()
    {
        InitializeComponent();
        string version = typeof(MainWindow).Assembly.GetName().Version!.ToString(3);
        Title = $"Cosmoteer Loader {version}";
        LauncherHeading.Text = Title;

        settings = LoaderSettings.Read();
        AllowMultipleInstances.IsChecked = settings.AllowMultipleInstances;
        HideLauncherAfterStart.IsChecked = settings.HideLauncherAfterStart;
        AllowMultipleInstances.IsCheckedChanged += LaunchPreferenceChanged;
        HideLauncherAfterStart.IsCheckedChanged += LaunchPreferenceChanged;
        RefreshLaunchOption();
    }

    private void RefreshLaunchOption()
    {
        string? game = GameInstall.Find(settings.GameDirectory);
        GameLocationText.Text = game ?? "Game installation not found";
        ToolTip.SetTip(GameLocationText, game);
        launchOption = GameLauncher.GetOptions(game).FirstOrDefault();
        LaunchOptionTitle.Text = launchOption?.Title ?? "Launch unavailable";
        LaunchOptionDetail.Text = launchOption?.Detail ?? "This platform has no built-in Cosmoteer launch method.";
        UpdateLaunchControls();
    }

    private bool CanLaunch => launchOption?.CreateLaunch is not null && !starting
        && (activeSessions == 0 || settings.AllowMultipleInstances);

    private void UpdateLaunchControls()
    {
        LaunchButton.IsEnabled = CanLaunch;
        HideLauncherAfterStart.IsEnabled = !settings.AllowMultipleInstances;
    }

    private void LaunchPreferenceChanged(object? sender, RoutedEventArgs e)
    {
        settings.AllowMultipleInstances = AllowMultipleInstances.IsChecked == true;
        settings.HideLauncherAfterStart = HideLauncherAfterStart.IsChecked == true;
        if (settings.AllowMultipleInstances)
            RestoreLauncher();
        SaveSettings();
        UpdateLaunchControls();
    }

    private async void BrowseGame(object? sender, RoutedEventArgs e)
    {
        try
        {
            var folders = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = "Choose the Cosmoteer game installation"
            });
            string? path = folders.FirstOrDefault()?.TryGetLocalPath();
            if (path is null)
                return;
            if (!GameInstall.HasGameData(path))
                throw new InvalidDataException("Choose the folder containing Cosmoteer’s Data and Standard Mods folders.");
            settings.GameDirectory = path;
            RefreshLaunchOption();
            SaveSettings();
        }
        catch (Exception error)
        {
            StatusText.Text = error.Message;
        }
    }

    private void SaveSettings()
    {
        try
        {
            settings.Write();
            StatusText.Text = string.Empty;
        }
        catch (Exception error)
        {
            StatusText.Text = error.Message;
        }
    }

    private async void LaunchGame(object? sender, RoutedEventArgs e)
    {
        if (!CanLaunch || launchOption is not { } option)
            return;

        starting = true;
        UpdateLaunchControls();
        bool counted = false;
        var cancellation = closed.Token;
        try
        {
            bool disableMods = DisableGameMods.IsChecked == true;
            using var session = await Task.Run(() => GameSession.Start(option, disableMods), cancellation);
            cancellation.ThrowIfCancellationRequested();
            starting = false;
            activeSessions++;
            counted = true;
            UpdateLaunchControls();

            StatusText.Text = option.UsesSteam ? "Waiting for Steam to start Cosmoteer…" : "Cosmoteer is running.";
            await session.WaitForStartAsync(cancellation);
            if (settings.HideLauncherAfterStart && !settings.AllowMultipleInstances && stateBeforeLaunch is null)
            {
                stateBeforeLaunch = WindowState;
                WindowState = WindowState.Minimized;
            }

            StatusText.Text = "Cosmoteer is running.";
            await session.WaitForExitAsync(cancellation);
            StatusText.Text = activeSessions == 1 ? "Cosmoteer closed." : "Cosmoteer is running.";
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception error)
        {
            if (!cancellation.IsCancellationRequested)
                StatusText.Text = error.Message;
        }
        finally
        {
            if (counted)
                activeSessions--;
            else
                starting = false;

            if (!cancellation.IsCancellationRequested)
            {
                if (activeSessions == 0)
                    RestoreLauncher();
                UpdateLaunchControls();
            }
        }
    }

    private void RestoreLauncher()
    {
        if (stateBeforeLaunch is { } previousState && WindowState == WindowState.Minimized)
        {
            WindowState = previousState == WindowState.Minimized ? WindowState.Normal : previousState;
            Activate();
        }

        stateBeforeLaunch = null;
    }

    protected override void OnClosed(EventArgs e)
    {
        closed.Cancel();
        closed.Dispose();
        base.OnClosed(e);
    }
}
