using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Halfling;
using Halfling.Gui.Components.DataBinding;
using Halfling.IO;

namespace Cosmoteer.Game;

/// <summary>
/// Scans for and maintains a continuously-updated list of saved games in a single folder.
/// </summary>
internal class SavedGameLibrary : IDisposable, IEnumerable<AbsolutePath>, IEnumerable, IDataSource<AbsolutePath>
{
	private static readonly IComparer<AbsolutePath> s_comparer = Comparer<AbsolutePath>.Create(CompareSaves);

	private readonly List<AbsolutePath> _saves = new List<AbsolutePath>();

	private readonly FileSystemWatcher _fsw;

	/// <summary>
	/// Gets the number of saved games currently in this SaveGameLibrary.
	/// </summary>
	public int Count => _saves.Count;

	/// <summary>
	/// Gets the saved game at the specified index. Saves are sorted most-recent-first.
	/// </summary>
	public AbsolutePath this[int index] => _saves[index];

	/// <summary>
	/// Gets the folder that is monitored by this SavedGameLibrary.
	/// </summary>
	public AbsolutePath Folder { get; }

	/// <summary>
	/// Invoked when a saved game has been added to the library.
	/// </summary>
	public event Action<AbsolutePath>? SaveAdded;

	/// <summary>
	/// Invoked when a saved game has been removed from the library.
	/// </summary>
	public event Action<AbsolutePath>? SaveRemoved;

	/// <summary>
	/// Invoked when a range of data elements is about to be added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<AbsolutePath>.DataRangeAdding
	{
		add
		{
			e_dataRangeAdding += value;
		}
		remove
		{
			e_dataRangeAdding -= value;
		}
	}

	private event EventHandler<DataRangeEventArgs>? e_dataRangeAdding;

	/// <summary>
	/// Invoked when a range of data elements has been added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<AbsolutePath>.DataRangeAdded
	{
		add
		{
			e_dataRangeAdded += value;
		}
		remove
		{
			e_dataRangeAdded -= value;
		}
	}

	private event EventHandler<DataRangeEventArgs>? e_dataRangeAdded;

	/// <summary>
	/// Invoked when a range of data elements is about to be updated.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<AbsolutePath>.DataRangeUpdating
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Invoked when a range of data elements have been updated.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<AbsolutePath>.DataRangeUpdated
	{
		add
		{
		}
		remove
		{
		}
	}

	/// <summary>
	/// Invoked when a range of data elements is about to be removed.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<AbsolutePath>.DataRangeRemoving
	{
		add
		{
			e_dataRangeRemoving += value;
		}
		remove
		{
			e_dataRangeRemoving -= value;
		}
	}

	private event EventHandler<DataRangeEventArgs>? e_dataRangeRemoving;

	/// <summary>
	/// Invoked when a range of data elements have been removed.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<AbsolutePath>.DataRangeRemoved
	{
		add
		{
			e_dataRangeRemoved += value;
		}
		remove
		{
			e_dataRangeRemoved -= value;
		}
	}

	private event EventHandler<DataRangeEventArgs>? e_dataRangeRemoved;

	/// <summary>
	/// Creates a new SavedGameLibrary and immediately starts scanning for saved games.
	/// </summary>
	public SavedGameLibrary(AbsolutePath folder)
	{
		if (folder == null)
		{
			throw new ArgumentNullException("folder");
		}
		Folder = folder;
		Directory.CreateDirectory(folder);
		foreach (string path in EnumerateSaveFiles(folder))
		{
			_saves.Add(new AbsolutePath(path));
		}
		_saves.Sort(s_comparer);
		_fsw = new FileSystemWatcher(folder);
		_fsw.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite;
		_fsw.Created += OnSaveAdded;
		_fsw.Deleted += OnSaveRemoved;
		_fsw.Renamed += OnSaveRenamed;
		_fsw.Changed += OnSaveChanged;
		_fsw.EnableRaisingEvents = true;
	}

	internal static IEnumerable<string> EnumerateSaveFiles(string folder) => Directory.EnumerateFiles(folder, "*.savedgame",
		new EnumerationOptions { MatchCasing = MatchCasing.CaseInsensitive, AttributesToSkip = 0, IgnoreInaccessible = false });

	private static bool IsSaveFile(string? path) => path?.EndsWith(".savedgame", StringComparison.OrdinalIgnoreCase) == true;

	/// <summary>
	/// Releases the unmanaged resources allocated by this SavedGameLibrary.
	/// </summary>
	public void Dispose()
	{
		_fsw.EnableRaisingEvents = false;
		_fsw.Dispose();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the saved games found by this SavedGameLibrary.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the saved games found by this SavedGameLibrary.
	/// </summary>
	public IEnumerator<AbsolutePath> GetEnumerator()
	{
		return _saves.GetEnumerator();
	}

	/// <summary>
	/// Called when a save has been added to the folder.
	/// </summary>
	private void OnSaveAdded(object? sender, FileSystemEventArgs e)
	{
		if (!IsSaveFile(e.Name))
		{
			return;
		}
		App.Director.ExecuteOnMainThread(() =>
		{
			if (!File.Exists(e.FullPath) || _saves.Exists(path => string.Equals(path, e.FullPath, StringComparison.Ordinal)))
			{
				return;
			}
			AbsolutePath absolutePath = new AbsolutePath(e.FullPath);
			int num = _saves.BinarySearch(absolutePath, s_comparer);
			if (num >= 0)
			{
				return;
			}
			num = ~num;
			e_dataRangeAdding?.Invoke(this, new DataRangeEventArgs(num, 1));
			_saves.Insert(num, absolutePath);
			SaveAdded?.Invoke(absolutePath);
			e_dataRangeAdded?.Invoke(this, new DataRangeEventArgs(num, 1));
		});
	}

	/// <summary>
	/// Called when a save has been removed from the folder.
	/// </summary>
	private void OnSaveRemoved(object? sender, FileSystemEventArgs e)
	{
		if (!IsSaveFile(e.Name))
		{
			return;
		}
		App.Director.ExecuteOnMainThread(() =>
		{
			int num = _saves.FindIndex(path => string.Equals(path, e.FullPath, StringComparison.Ordinal));
			if (num >= 0)
			{
				AbsolutePath removed = _saves[num];
				e_dataRangeRemoving?.Invoke(this, new DataRangeEventArgs(num, 1));
				_saves.RemoveAt(num);
				SaveRemoved?.Invoke(removed);
				e_dataRangeRemoved?.Invoke(this, new DataRangeEventArgs(num, 1));
			}
		});
	}

	/// <summary>
	/// Called when a save has been renamed.
	/// </summary>
	private void OnSaveRenamed(object? sender, RenamedEventArgs e)
	{
		if (IsSaveFile(e.OldName))
		{
			OnSaveRemoved(sender, new FileSystemEventArgs(WatcherChangeTypes.Deleted, Path.GetDirectoryName(e.OldFullPath), e.OldName));
		}
		if (IsSaveFile(e.Name))
		{
			OnSaveAdded(sender, new FileSystemEventArgs(WatcherChangeTypes.Created, Path.GetDirectoryName(e.FullPath), e.Name));
		}
	}

	/// <summary>
	/// Called when a save has been modified.
	/// </summary>
	private void OnSaveChanged(object? sender, FileSystemEventArgs e)
	{
		if (IsSaveFile(e.Name) && File.GetLastWriteTimeUtc(e.FullPath) > File.GetCreationTimeUtc(e.FullPath))
		{
			OnSaveRemoved(sender, new FileSystemEventArgs(WatcherChangeTypes.Deleted, Path.GetDirectoryName(e.FullPath), e.Name));
			OnSaveAdded(sender, new FileSystemEventArgs(WatcherChangeTypes.Created, Path.GetDirectoryName(e.FullPath), e.Name));
		}
	}

	/// <summary>
	/// Compares the last-modified time of the specified save files.
	/// </summary>
	private static int CompareSaves(AbsolutePath path1, AbsolutePath path2)
	{
		int ret = File.GetLastWriteTime(path2).CompareTo(File.GetLastWriteTime(path1));
		if (ret != 0)
		{
			return ret;
		}
		ret = File.GetCreationTime(path2).CompareTo(File.GetCreationTime(path1));
		if (ret != 0)
		{
			return ret;
		}
		return string.CompareOrdinal(path1, path2);
	}
}
