using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Halfling;
using Halfling.Collections;
using Halfling.IO;
using Halfling.Logging;

namespace Cosmoteer.Data;

/// <summary>
/// Utility for removing unused files from the Data directory.
/// </summary>
internal static class DataCleaner
{
	private static readonly HashSet<AbsolutePath> s_usedFiles = (GameApp.IsDeveloperMode ? new HashSet<AbsolutePath>() : null);

	/// <summary>
	/// Marks the specified file as used so that it doesn't get cleaned.
	/// </summary>
	public static void MarkFileUsed(AbsolutePath filepath)
	{
		if (filepath == null)
		{
			throw new ArgumentNullException("filepath");
		}
		if (!GameApp.IsDeveloperMode)
		{
			return;
		}
		string sourcePath = App.Platform?.ResolveAssetPath(filepath) ?? filepath;
		AbsolutePath usedPath = string.Equals(sourcePath, filepath, StringComparison.Ordinal)
			? filepath
			: new AbsolutePath(sourcePath);
		lock (s_usedFiles)
		{
			s_usedFiles.Add(usedPath);
		}
	}

	/// <summary>
	/// Marks the specified file as used so that it doesn't get cleaned.
	/// </summary>
	public static void MarkFileUsed(FilePath filepath)
	{
		MarkFileUsed(filepath.AbsolutePath);
	}

	/// <summary>
	/// Marks the specified file as used so that it doesn't get cleaned.
	/// </summary>
	public static void MarkFileUsed(string filepath)
	{
		MarkFileUsed(new AbsolutePath(filepath));
	}

	/// <summary>
	/// Removes all unused files and directories from the Data folder.
	/// </summary>
	public static void CleanDataFolder()
	{
		if (!GameApp.IsDeveloperMode)
		{
			throw new InvalidOperationException("Cannot clean the data folder when not in developer mode.");
		}
		HashSet<AbsolutePath> excludePaths = new HashSet<AbsolutePath>();
		List<Regex> excludePatterns = new List<Regex>();
		_ExcludeFullPath(Paths.IconFile);
		_ExcludeFullPath(Paths.StringsFolder);
		_ExcludeFullPath(Paths.CreditsFile);
		_ExcludeFullPath(Paths.LoadingScreenFile);
		_ExcludeFullPath(Paths.UserInitFolder);
		_ExcludeFullPath(Paths.DataFolder / "common_effects");
		_ExcludeFullPath(Paths.DataFolder / "gui" / "loading_bg.jpg");
		_ExcludeFullPath(Paths.DataFolder / "gui" / "loading_bg_2x.jpg");
		_ExcludeGlobPattern("*.md");
		_ExcludeGlobPattern(".*");
		CleanPath(Paths.DataFolder, excludePaths, excludePatterns);
		Logger.Log("Done cleaning data folder!");
		void _ExcludeFullPath(AbsolutePath path)
		{
			excludePaths.Add(path);
		}
		void _ExcludeGlobPattern(string pattern)
		{
			_ExcludeRegex("[/\\\\]" + Regex.Escape(pattern).Replace("\\*", ".*").Replace("\\?", ".") + "$");
		}
		void _ExcludeRegex(string regex)
		{
			excludePatterns.Add(new Regex(regex, RegexOptions.Compiled));
		}
	}

	/// <summary>
	/// Cleans the specified file or folder if it's not being used.
	/// </summary>
	private static void CleanPath(AbsolutePath path, HashSet<AbsolutePath> excludePaths, List<Regex> excludePatterns)
	{
		if (s_usedFiles.Contains(path) || excludePaths.Contains(path) || excludePatterns.Any((Regex re) => re.IsMatch(path)))
		{
			return;
		}
		if (Directory.Exists(path))
		{
			string[] directories = Directory.GetDirectories(path);
			for (int num = 0; num < directories.Length; num++)
			{
				AbsolutePath subdir = (AbsolutePath?)directories[num];
				CleanPath(subdir, excludePaths, excludePatterns);
			}
			string[] files = Directory.GetFiles(path);
			for (int num2 = 0; num2 < files.Length; num2++)
			{
				AbsolutePath file = (AbsolutePath?)files[num2];
				CleanPath(file, excludePaths, excludePatterns);
			}
			if (!Directory.EnumerateFileSystemEntries(path).None())
			{
				return;
			}
			try
			{
				Directory.Delete(path);
				Logger.Log($"DELETED EMPTY DIRECTORY: {path}");
				return;
			}
			catch (Exception ex)
			{
				Logger.LogError($"FAILED TO DELETE: {path} ({ex.Message})");
				return;
			}
		}
		if (File.Exists(path))
		{
			try
			{
				File.Delete(path);
				Logger.Log($"DELETED FILE: {path}");
				return;
			}
			catch (Exception ex2)
			{
				Logger.LogError($"FAILED TO DELETE: {path} ({ex2.Message})");
				return;
			}
		}
		throw new InvalidOperationException($"Path {path} is neither a file or directory.");
	}
}
