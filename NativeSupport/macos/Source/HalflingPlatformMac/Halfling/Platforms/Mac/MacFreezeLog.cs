using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Diagnostics.NETCore.Client;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Etlx;

namespace Halfling.Platforms.Mac;

public static class MacFreezeLog
{
	private const string SampleProvider = "Microsoft-DotNETCore-SampleProfiler";
	private const int MaxUnixSocketPathBytes = 103;

	public static string Capture(int processId)
	{
		string workDirectory = Directory.CreateTempSubdirectory("halfling-freeze-").FullName;
		try
		{
			string failure;
			try
			{
				string tracePath = Path.Combine(workDirectory, "threads.nettrace");
				CollectTrace(processId, tracePath).GetAwaiter().GetResult();
				string stacks = FormatTrace(tracePath, Path.Combine(workDirectory, "threads.etlx"));
				if (stacks.Length != 0)
					return stacks;
				failure = "The runtime returned no managed stack samples.";
			}
			catch (Exception ex)
			{
				failure = "Managed stack collection failed: " + ex.Message;
			}
			return failure + Environment.NewLine + CollectNativeStacks(processId, Path.Combine(workDirectory, "sample.txt"));
		}
		finally
		{
			Directory.Delete(workDirectory, recursive: true);
		}
	}

	private static async Task CollectTrace(int processId, string path)
	{
		using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(8));
		CancellationToken token = timeout.Token;
		string truncatedPort = FindTruncatedDiagnosticPort(processId);
		if (truncatedPort == null)
		{
			await CollectTrace(new DiagnosticsClient(processId), path, token).ConfigureAwait(false);
			return;
		}

		// The diagnostic client parses the alias as a URI. Use Darwin's per-user
		// temporary directory because the target's TMPDIR can be long or contain Unicode.
		string temporaryDirectory = MacSystem.GetUserTemporaryDirectory()
			?? throw new IOException("macOS did not return a usable per-user temporary directory.");
		string aliasDirectoryPath = Path.Combine(temporaryDirectory, "halfling-ipc-" + Path.GetRandomFileName());
		string alias = Path.Combine(aliasDirectoryPath, "socket");
		if (Encoding.UTF8.GetByteCount(alias) > MaxUnixSocketPathBytes || alias.Contains(',') ||
			!Uri.TryCreate(alias, UriKind.Absolute, out Uri parsedAlias) || parsedAlias.AbsolutePath != alias)
		{
			throw new IOException("The macOS temporary directory cannot hold a diagnostic socket alias.");
		}
		DirectoryInfo aliasDirectory = Directory.CreateDirectory(aliasDirectoryPath,
			UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
		try
		{
			File.CreateSymbolicLink(alias, truncatedPort);
			await using var connector = await DiagnosticsClientConnector.FromDiagnosticPort(alias + ",connect", token).ConfigureAwait(false);
			await CollectTrace(connector.Instance, path, token).ConfigureAwait(false);
		}
		finally
		{
			aliasDirectory.Delete(recursive: true);
		}
	}

	private static async Task CollectTrace(DiagnosticsClient client, string path, CancellationToken token)
	{
		var provider = new EventPipeProvider(SampleProvider, EventLevel.Informational);
		using EventPipeSession session = await client.StartEventPipeSessionAsync(new[] { provider },
			requestRundown: true, circularBufferMB: 16, token: token).ConfigureAwait(false);
		using FileStream output = File.Create(path);
		Task writing = session.EventStream.CopyToAsync(output, token);
		await Task.Delay(100, token).ConfigureAwait(false);
		await session.StopAsync(token).ConfigureAwait(false);
		await writing.ConfigureAwait(false);
	}

	private static string FindTruncatedDiagnosticPort(int processId)
	{
		using Process process = Process.GetProcessById(processId);
		long startTime = new DateTimeOffset(process.StartTime).ToUnixTimeSeconds();
		string socketPrefix = Path.Combine(Path.GetTempPath(),
			FormattableString.Invariant($"dotnet-diagnostic-{processId}-{startTime}"));
		const string suffix = "-socket";
		int suffixBytes = MaxUnixSocketPathBytes - Encoding.UTF8.GetByteCount(socketPrefix);
		// CoreCLR can shorten the suffix to fit Darwin's sockaddr_un path. Require
		// the complete process start time to disambiguate a reused PID.
		if (suffixBytes < 0 || suffixBytes >= suffix.Length)
			return null;
		string port = socketPrefix + suffix[..suffixBytes];
		return File.Exists(port) ? port : null;
	}

	private static string FormatTrace(string tracePath, string logPath)
	{
		TraceLog.CreateFromEventPipeDataFile(tracePath, logPath);
		using var trace = new TraceLog(logPath);
		var visited = new HashSet<int>();
		var result = new StringBuilder();
		foreach (TraceEvent sample in trace.Events)
		{
			if (sample.ProviderName != SampleProvider || sample.CallStack() is not { } stack || visited.Contains(sample.ThreadID))
				continue;
			var frames = new StringBuilder();
			for (int frame = 0; frame < 100 && stack != null; frame++, stack = stack.Caller)
			{
				string method = stack.CodeAddress.FullMethodName;
				if (!string.IsNullOrEmpty(method))
					frames.Append("  | ").AppendLine(method);
			}
			if (frames.Length > 0)
			{
				visited.Add(sample.ThreadID);
				result.AppendLine($"OSThreadId: {sample.ThreadID}");
				result.Append(frames);
			}
		}
		return result.ToString();
	}

	private static string CollectNativeStacks(int processId, string path)
	{
		ProcessStartInfo start = new("/usr/bin/sample");
		start.ArgumentList.Add(processId.ToString(System.Globalization.CultureInfo.InvariantCulture));
		start.ArgumentList.Add("1");
		start.ArgumentList.Add("10");
		start.ArgumentList.Add("-file");
		start.ArgumentList.Add(path);
		using Process sample = Process.Start(start) ?? throw new InvalidOperationException("Could not run the macOS sampler.");
		if (!sample.WaitForExit(8000))
		{
			sample.Kill();
			sample.WaitForExit();
			return "The macOS sampler timed out.";
		}
		return sample.ExitCode == 0 && File.Exists(path) ? File.ReadAllText(path)
			: $"The macOS sampler exited with status {sample.ExitCode}.";
	}
}
