using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Halfling.Platforms.Mac;

internal static class MacAssetPaths
{
    internal static string RuntimeDirectory { get; } = Path.GetDirectoryName(typeof(MacAssetPaths).Assembly.Location);

    internal static string Resolve(string path)
    {
        if (string.IsNullOrEmpty(path) || Path.Exists(path))
            return path;

        try
        {
            string fullPath = Path.GetFullPath(path);
            string current = Path.GetPathRoot(fullPath);
            string[] components = fullPath[current.Length..]
                .Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
            foreach (string component in components)
            {
                string exact = Path.Combine(current, component);
                if (Path.Exists(exact))
                {
                    current = exact;
                    continue;
                }

                string match = null;
                foreach (string entry in Directory.EnumerateFileSystemEntries(current))
                {
                    if (!string.Equals(Path.GetFileName(entry), component, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (match != null)
                        return path;
                    match = entry;
                }
                if (match == null)
                    return path;
                current = match;
            }

            if (Path.EndsInDirectorySeparator(fullPath))
                return Directory.Exists(current) ? current + Path.DirectorySeparatorChar : path;
            FileSystemInfo target = File.ResolveLinkTarget(current, returnFinalTarget: true);
            return Path.Exists(target?.FullName ?? current) ? current : path;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return path;
        }
    }

    internal static unsafe string ResolveShaderPath(string path)
    {
        string resolved = Resolve(path);
        // DXC's virtual includes need one spelling per file for #pragma once.
        // Keep the include's containing directory when realpath follows symlinks.
        nint nativePath = RealPath(resolved, 0);
        if (nativePath == 0)
            return resolved;
        try
        {
            string spelling = Marshal.PtrToStringUTF8(nativePath);
            return string.Equals(spelling, resolved, StringComparison.OrdinalIgnoreCase) ? spelling : resolved;
        }
        finally
        {
            NativeMemory.Free((void*)nativePath);
        }
    }

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "realpath$DARWIN_EXTSN")]
    private static extern nint RealPath([MarshalAs(UnmanagedType.LPUTF8Str)] string path, nint buffer);
}
