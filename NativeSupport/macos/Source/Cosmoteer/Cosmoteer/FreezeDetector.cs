using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using Cosmoteer.Gui;
using Halfling.Logging;
using Halfling.Performance;
using Halfling.Platforms;
using Microsoft.Diagnostics.Runtime;

namespace Cosmoteer;

/// <summary>
/// Detects application stalls and captures diagnostic stacks.
/// </summary>
internal class FreezeDetector
{
	private static readonly TimeSpan FREEZE_TIMEOUT = TimeSpan.FromSeconds(10L);

	private DateTime _lastNotFrozen;

	private DateTime? _freezeStartedAt;

	private volatile bool _stop;

	/// <summary>
	/// Creates and starts a new FreezeDetector.
	/// </summary>
	public FreezeDetector()
	{
		_lastNotFrozen = DateTime.Now;
		Thread thread = new Thread(FreezeCheckThread);
		thread.IsBackground = true;
		thread.Start();
	}

	/// <summary>
	/// Should be called every frame on the main thread to indicate that the app is not frozen.
	/// </summary>
	public void OnNotFrozen()
	{
		DateTime now = DateTime.Now;
		DateTime? freezeStartedAt;
		lock (this)
		{
			_lastNotFrozen = now;
			freezeStartedAt = _freezeStartedAt;
			_freezeStartedAt = null;
		}
		if (freezeStartedAt.HasValue)
		{
			Logger.Log($"Game resumed after being frozen for {(now - freezeStartedAt.Value).TotalSeconds:n1} seconds.");
		}
	}

	/// <summary>
	/// Stops the freezelog from running.
	/// </summary>
	public void Stop()
	{
		_stop = true;
	}

	/// <summary>
	/// Returns the text of the freezelog for the specified process.
	/// </summary>
	public static string GetFreezeLog(int processID)
	{
		string? platformLog = Platform.CaptureFreezeLog(processID);
		if (platformLog != null)
		{
			return platformLog;
		}
		StringBuilder sb = new StringBuilder();
		using (DataTarget target = DataTarget.AttachToProcess(processID, suspend: true))
		{
			using ClrRuntime runtime = target.ClrVersions[0].CreateRuntime();
			foreach (ClrThread thread in runtime.Threads)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(58, 4, stringBuilder);
				handler.AppendLiteral("ManagedThreadId: ");
				handler.AppendFormatted(thread.ManagedThreadId);
				handler.AppendLiteral(", OSThreadId: ");
				handler.AppendFormatted(thread.OSThreadId);
				handler.AppendLiteral(", IsAlive: ");
				handler.AppendFormatted(thread.IsAlive);
				handler.AppendLiteral(", IsBackground: ");
				handler.AppendFormatted(thread.State.HasFlag(ClrThreadState.TS_Background));
				stringBuilder2.AppendLine(ref handler);
				int stackFrames = 0;
				foreach (ClrStackFrame frame in thread.EnumerateStackTrace())
				{
					stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(4, 1, stringBuilder);
					handler.AppendLiteral("  | ");
					handler.AppendFormatted(frame.Method);
					stringBuilder3.AppendLine(ref handler);
					stackFrames++;
					if (stackFrames >= 100)
					{
						break;
					}
				}
			}
		}
		return sb.ToString();
	}

	/// <summary>
	/// Returns the ID of a *different* Cosmoteer process that is not the current process.
	/// </summary>
	public static int? GetOtherCosmoteerProcessID()
	{
		int curProcessID = Process.GetCurrentProcess().Id;
		Process[] processesByName = Process.GetProcessesByName("Cosmoteer");
		foreach (Process p in processesByName)
		{
			if (p.Id != curProcessID)
			{
				return p.Id;
			}
		}
		return null;
	}

	/// <summary>
	/// Writes the freezelog of the specified process to the specified file.
	/// </summary>
	public static void WriteFreezeLogToFile(int processID, string filename)
	{
		Console.WriteLine($"Getting freezelog for process {processID}...");
		string freezelog = GetFreezeLog(processID);
		Console.WriteLine("Writing freezelog to " + filename + "...");
		File.WriteAllText(filename, freezelog);
		Console.WriteLine("Done!");
	}

	/// <summary>
	/// Writes the freezelog of the specified process to an anonymous pipe.
	/// </summary>
	public static void WriteFreezeLogToAnonPipe(int processID, string clientHandle)
	{
		string freezelog = GetFreezeLog(processID);
		using AnonymousPipeClientStream stream = new AnonymousPipeClientStream(PipeDirection.Out, clientHandle);
		using StreamWriter writer = new StreamWriter(stream);
		writer.Write(freezelog);
	}

	/// <summary>
	/// Continuously checks to see if the app has been frozen for too long.
	/// </summary>
	private void FreezeCheckThread()
	{
		while (!_stop)
		{
			if (DesktopFileDialog.IsOpen)
			{
				OnNotFrozen();
				Thread.Sleep(1000);
				continue;
			}

			DateTime lastNotFrozen;
			lock (this)
			{
				lastNotFrozen = _lastNotFrozen;
			}
			TimeSpan elapsed = DateTime.Now - lastNotFrozen;
			if (elapsed >= FREEZE_TIMEOUT && !Debugger.IsAttached)
			{
				Logger.Log($"Game froze for longer than {FREEZE_TIMEOUT.TotalSeconds} seconds. Writing thread stacks to the run log.");
				lock (this)
				{
					_freezeStartedAt = lastNotFrozen;
					_lastNotFrozen = DateTime.MaxValue;
				}
				try
				{
					Logger.Log(FastParallel.GetDebugState());
				}
				catch (Exception value)
				{
					Logger.Log($"Exception trying to get FastParallel state: {value}");
				}
				if (Platform.IsProton)
				{
					Logger.Log("PROCESS IS RUNNING ON PROTON. FREEZE LOG NOT AVAILABLE.");
					Thread.Sleep(1000);
					continue;
				}
				try
				{
					using Process p = Process.GetCurrentProcess();
					p.Refresh();
					long memoryUsage = p.PrivateMemorySize64 > 0 ? p.PrivateMemorySize64 : p.WorkingSet64;
					Logger.Log($"Memory usage at time of freeze detection: {memoryUsage:n0}");
				}
				catch (Exception value2)
				{
					Logger.Log($"Exception trying to get memory usage: {value2}");
					break;
				}
				try
				{
					using AnonymousPipeServerStream server = new AnonymousPipeServerStream(PipeDirection.In, HandleInheritability.Inheritable);
					string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Cannot locate the application host.");
					ProcessStartInfo startInfo = new(executable);
					if (Path.GetFileNameWithoutExtension(executable) == "dotnet")
					{
						startInfo.ArgumentList.Add(Environment.GetCommandLineArgs()[0]);
					}
					startInfo.ArgumentList.Add("--freezelog");
					startInfo.ArgumentList.Add(Environment.ProcessId.ToString());
					startInfo.ArgumentList.Add(server.GetClientHandleAsString());
					using Process helper = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start the freeze log helper.");
					server.DisposeLocalCopyOfClientHandle();
					using StreamReader reader = new StreamReader(server);
				while (reader.ReadLine() is string line)
				{
					Logger.LogOutputOnly(line);
				}
				}
				catch (Exception ex)
				{
					Logger.Log("Exception trying to get freezelog: " + ex);
					break;
				}
			}
			Thread.Sleep(1000);
		}
	}
}
