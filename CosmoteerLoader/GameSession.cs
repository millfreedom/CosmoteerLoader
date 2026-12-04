using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using ManagedGameHost;

namespace CosmoteerLoader;

internal sealed class GameSession(Process launchProcess, string? registrationDirectory) : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);
    private static readonly TimeSpan SteamStartupTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan RestartWindow = TimeSpan.FromSeconds(2);

    private bool UsesSteam => registrationDirectory is null;

    public static GameSession Start(LaunchOption option, bool disableMods)
    {
        var start = option.CreateLaunch!(disableMods);
        string? directory = null;
        try
        {
            if (!option.UsesSteam)
            {
                directory = Directory.CreateTempSubdirectory("cosmoteer-game-").FullName;
                start.Environment[GameProcessRegistration.DirectoryVariable] = directory;
            }

            var process = Process.Start(start)
                ?? throw new InvalidOperationException("The operating system could not start Cosmoteer.");
            return new GameSession(process, directory);
        }
        catch
        {
            RemoveRegistration(directory);
            throw;
        }
    }

    public async Task WaitForStartAsync(CancellationToken cancellationToken)
    {
        if (!UsesSteam)
            return;

        // Steam can accept a launch request and exit while its client continues starting the game.
        var timer = Stopwatch.StartNew();
        while (!IsSteamGameRunning())
        {
            if (launchProcess.HasExited && launchProcess.ExitCode != 0)
                throw new InvalidOperationException($"Steam's launch command exited with status {launchProcess.ExitCode}.");
            if (timer.Elapsed >= SteamStartupTimeout)
                throw new TimeoutException("Steam did not start Cosmoteer within two minutes.");

            await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task WaitForExitAsync(CancellationToken cancellationToken)
    {
        if (UsesSteam)
        {
            var stopped = Stopwatch.StartNew();
            while (stopped.Elapsed < RestartWindow)
            {
                if (IsSteamGameRunning())
                    stopped.Restart();
                await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
            }
            return;
        }

        await launchProcess.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
        int previousProcessId = launchProcess.Id;
        while (await FindReplacementAsync(previousProcessId, cancellationToken).ConfigureAwait(false) is { } replacement)
        {
            using (replacement)
            {
                previousProcessId = replacement.Id;
                await replacement.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<Process?> FindReplacementAsync(int previousProcessId, CancellationToken cancellationToken)
    {
        // GameApp starts a replacement process when applying changes that require a restart.
        var timer = Stopwatch.StartNew();
        do
        {
            if (FindRegisteredProcess(previousProcessId) is { } process)
                return process;
            await Task.Delay(PollInterval, cancellationToken).ConfigureAwait(false);
        } while (timer.Elapsed < RestartWindow);
        return null;
    }

    private Process? FindRegisteredProcess(int previousProcessId)
    {
        Process? process = null;
        try
        {
            string path = Path.Combine(registrationDirectory!, GameProcessRegistration.FileName);
            using var stream = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            using var reader = new StreamReader(stream);
            string[] data = reader.ReadToEnd().Split(' ');
            if (data.Length != 2 || !int.TryParse(data[0], CultureInfo.InvariantCulture, out int id) || id == previousProcessId
                || !long.TryParse(data[1], CultureInfo.InvariantCulture, out long startTicks))
                return null;

            process = Process.GetProcessById(id);
            if (!process.HasExited && Math.Abs(process.StartTime.ToUniversalTime().Ticks - (double)startTicks) < TimeSpan.TicksPerSecond)
            {
                var registered = process;
                process = null;
                return registered;
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException
            or InvalidOperationException or Win32Exception)
        {
            // A registered process can exit before the launcher opens its handle.
        }
        finally
        {
            process?.Dispose();
        }
        return null;
    }

    private static bool IsSteamGameRunning()
    {
        var processes = Process.GetProcessesByName(OperatingSystem.IsLinux() ? "Cosmoteer.exe" : "Cosmoteer");
        try
        {
            return processes.Any(process => !process.HasExited);
        }
        finally
        {
            foreach (Process process in processes)
                process.Dispose();
        }
    }

    public void Dispose()
    {
        launchProcess.Dispose();
        RemoveRegistration(registrationDirectory);
    }

    private static void RemoveRegistration(string? directory)
    {
        if (directory is null)
            return;

        try { Directory.Delete(directory, recursive: true); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
