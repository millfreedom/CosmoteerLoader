using System;
using System.Collections.Generic;
using System.IO;

namespace Halfling.IO;

/// <summary>
/// Allows callbacks to be invoked when specific files are modified.
/// </summary>
public static class FileChangeWatcher
{
	private sealed class WatchedDirectory : IDisposable
	{
		internal readonly FileSystemWatcher Watcher;
		internal readonly Dictionary<AbsolutePath, List<FileSystemEventHandler>> Files = new();

		internal WatchedDirectory(FilePath directory)
		{
			Watcher = new FileSystemWatcher(directory)
			{
				NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
			};
			Watcher.Changed += NotifyCallbacks;
			Watcher.Created += NotifyCallbacks;
			Watcher.Renamed += NotifyCallbacks;
		}

		private void NotifyCallbacks(object sender, FileSystemEventArgs args)
		{
			FileSystemEventHandler[] callbacks;
			var path = new AbsolutePath(args.FullPath);
			lock (s_directories)
			{
				if (!Files.TryGetValue(path, out List<FileSystemEventHandler>? subscriptions))
					return;
				callbacks = subscriptions.ToArray();
			}
			foreach (var callback in callbacks)
				callback(sender, args);
		}

		public void Dispose()
		{
			Watcher.EnableRaisingEvents = false;
			Watcher.Dispose();
		}
	}

	private static readonly Dictionary<FilePath, WatchedDirectory> s_directories = new();

	/// <summary>
	/// The specified callback will be called whenever the specified file is modified.
	/// </summary>
	public static void Subscribe(AbsolutePath file, FileSystemEventHandler onChanged)
	{
		ArgumentNullException.ThrowIfNull(file);
		ArgumentNullException.ThrowIfNull(onChanged);
		FilePath directory = file.Directory;
		lock (s_directories)
		{
			if (!s_directories.TryGetValue(directory, out WatchedDirectory? watched))
			{
				watched = new WatchedDirectory(directory);
				watched.Files.Add(file, new List<FileSystemEventHandler> { onChanged });
				try
				{
					watched.Watcher.EnableRaisingEvents = true;
					s_directories.Add(directory, watched);
				}
				catch
				{
					watched.Dispose();
					throw;
				}
				return;
			}

			if (!watched.Files.TryGetValue(file, out List<FileSystemEventHandler>? callbacks))
			{
				callbacks = new List<FileSystemEventHandler>();
				watched.Files.Add(file, callbacks);
			}
			callbacks.Add(onChanged);
		}
	}

	/// <summary>
	/// The specified callback will no longer be called whenever the specified file is modified.
	/// </summary>
	public static void Unsubscribe(AbsolutePath file, FileSystemEventHandler onChanged)
	{
		ArgumentNullException.ThrowIfNull(file);
		ArgumentNullException.ThrowIfNull(onChanged);
		FilePath directory = file.Directory;
		WatchedDirectory? removed = null;
		lock (s_directories)
		{
			if (!s_directories.TryGetValue(directory, out WatchedDirectory? watched) ||
				!watched.Files.TryGetValue(file, out List<FileSystemEventHandler>? callbacks))
				throw new InvalidOperationException("The specified file is not being watched.");
			if (!callbacks.Remove(onChanged))
				throw new InvalidOperationException("The callback is not subscribed to the specified file.");
			if (callbacks.Count == 0)
				watched.Files.Remove(file);
			if (watched.Files.Count == 0)
			{
				s_directories.Remove(directory);
				removed = watched;
			}
		}
		removed?.Dispose();
	}
}
