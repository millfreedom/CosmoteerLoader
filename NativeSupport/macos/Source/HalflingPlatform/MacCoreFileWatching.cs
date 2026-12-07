#nullable enable

using System;
using System.Collections.Generic;
using System.IO;
using Halfling.IO;
using Halfling.Platforms.Mac;

namespace Halfling.Platforms;

internal static class MacCoreFileWatching
{
    private static readonly Dictionary<FilePath, DirectoryWatch> Directories = new();
    private static readonly Dictionary<(AbsolutePath File, FileSystemEventHandler Callback), Registration> Registrations = new();

    internal static void Subscribe(AbsolutePath file, FileSystemEventHandler callback)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(callback);
        var request = (file, callback);
        AbsolutePath observedFile = new(MacPlatform.ResolveAssetPath(file));

        lock (Directories)
        {
            if (Registrations.TryGetValue(request, out Registration? registration))
                observedFile = registration.ObservedFile;

            FilePath directory = observedFile.Directory;
            if (Directories.TryGetValue(directory, out DirectoryWatch? existing))
            {
                if (!existing.Files.TryGetValue(observedFile, out List<FileSystemEventHandler>? callbacks))
                    existing.Files.Add(observedFile, callbacks = new List<FileSystemEventHandler>());
                callbacks.Add(callback);
            }
            else
            {
                var watch = new DirectoryWatch(directory);
                watch.Files.Add(observedFile, [callback]);
                try
                {
                    watch.Watcher.EnableRaisingEvents = true;
                    Directories.Add(directory, watch);
                }
                catch
                {
                    watch.Watcher.Dispose();
                    throw;
                }
            }

            if (registration is null)
                Registrations.Add(request, new Registration(observedFile));
            else
                registration.Count++;
        }
    }

    internal static void Unsubscribe(AbsolutePath file, FileSystemEventHandler callback)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(callback);
        var request = (file, callback);
        FileSystemWatcher? removed = null;
        lock (Directories)
        {
            if (!Registrations.TryGetValue(request, out Registration? registration))
                return;

            if (--registration.Count == 0)
                Registrations.Remove(request);
            AbsolutePath observedFile = registration.ObservedFile;
            FilePath directory = observedFile.Directory;
            DirectoryWatch watch = Directories[directory];
            List<FileSystemEventHandler> callbacks = watch.Files[observedFile];
            callbacks.Remove(callback);
            if (callbacks.Count == 0)
                watch.Files.Remove(observedFile);
            if (watch.Files.Count == 0)
            {
                Directories.Remove(directory);
                removed = watch.Watcher;
            }
        }

        removed?.Dispose();
    }

    private sealed class Registration(AbsolutePath observedFile)
    {
        internal AbsolutePath ObservedFile { get; } = observedFile;
        internal int Count { get; set; } = 1;
    }

    private sealed class DirectoryWatch
    {
        internal readonly FileSystemWatcher Watcher;
        internal readonly Dictionary<AbsolutePath, List<FileSystemEventHandler>> Files = new();

        internal DirectoryWatch(FilePath directory)
        {
            Watcher = new FileSystemWatcher(directory)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
            };
            Watcher.Changed += Notify;
            Watcher.Created += Notify;
            Watcher.Renamed += Notify;
        }

        private void Notify(object sender, FileSystemEventArgs args)
        {
            FileSystemEventHandler[] callbacks;
            lock (Directories)
            {
                if (!Files.TryGetValue(new AbsolutePath(args.FullPath), out List<FileSystemEventHandler>? subscriptions))
                    return;
                callbacks = subscriptions.ToArray();
            }
            foreach (FileSystemEventHandler callback in callbacks)
                callback(sender, args);
        }
    }
}
