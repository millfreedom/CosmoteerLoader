using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Cosmoteer.Gui;
using Halfling;
using Halfling.IO;
using Halfling.Logging;
using JetBrains.Profiler.Api;

namespace Cosmoteer;

/// <summary>
/// Assists in running the DotTrace command-line profiler on the current process and getting snapshots.
/// </summary>
internal static class DotTraceRunner
{
	/// <summary>
	/// Attaches the profiler to the current process.
	/// </summary>
	public static void Attach()
	{
		AbsolutePath dotTracePath = GetDotTracePath();
		if ((object)dotTracePath != null)
		{
			Logger.Log($"dotTrace located at {dotTracePath}");
			string snapshotDirectory = OperatingSystem.IsWindows()
				? dotTracePath.Directory / "Cosmoteer"
				: Paths.LogsFolder / "Profiler";
			string snapshotPath = Path.Combine(snapshotDirectory, $"snapshot {DateTime.Now:yyyy-MM-dd HH_mm_ss}.dtt");
			Directory.CreateDirectory(snapshotDirectory);
			ProcessStartInfo psi = new ProcessStartInfo(dotTracePath);
			psi.ArgumentList.Add("attach");
			psi.ArgumentList.Add($"--save-to={snapshotPath}");
			psi.ArgumentList.Add("--profiling-type=Timeline");
			psi.ArgumentList.Add(Environment.ProcessId.ToString());
			psi.ArgumentList.Add("--use-api");
			using Process? profiler = Process.Start(psi);
			App.Keyboard.ViTildeBacktick.Pressed += delegate
			{
				MeasureProfiler.StartCollectingData();
			};
			App.Keyboard.ViTildeBacktick.Released += delegate
			{
				MeasureProfiler.SaveData();
			};
		}
	}

	/// <summary>
	/// Returns the path of the DotTrace executable.
	/// </summary>
	private static AbsolutePath? GetDotTracePath()
	{
		if (OperatingSystem.IsWindows())
		{
			AbsolutePath cwdPath = new AbsolutePath("dottrace.exe");
			if (File.Exists(cwdPath))
				return cwdPath;
		}
		else
		{
			string? path = Environment.GetEnvironmentVariable("PATH");
			foreach (string directory in new[] { Directory.GetCurrentDirectory() }
				.Concat((path ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)))
			{
				foreach (string filename in new[] { "dottrace", "dotTrace.sh" })
				{
					string executable = Path.Combine(directory, filename);
					if (File.Exists(executable))
						return new AbsolutePath(executable);
				}
			}
		}
		string filter = OperatingSystem.IsWindows() ? "dotTrace|dottrace.exe" : "dotTrace|dottrace;dotTrace.sh";
		string? selectedPath = DesktopFileDialog.Open(filter, restoreDirectory: true);
		if (selectedPath != null)
		{
			return new AbsolutePath(selectedPath);
		}
		return null;
	}
}
