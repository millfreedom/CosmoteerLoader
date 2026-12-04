using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Text;
using Halfling.IO;

namespace Cosmoteer.Ships;

/// <summary>
/// Scans for and maintains a continuously-updated list of ships in a single folder.
/// </summary>
internal class ShipLibrary : IDisposable, IDataSource<ShipFile>, IEnumerable<ShipFile>, IEnumerable
{
	/// <summary>
	/// Stores parameters needed to create a ShipLibrary.
	/// </summary>
	public class Params
	{
		/// <summary>
		/// Gets the human-readable name for the ShipLibrary.
		/// </summary>
		public ITextProvider Name { get; }

		/// <summary>
		/// Gets the tooltip to display when hovering the mouse cursor over this library.
		/// </summary>
		public ITextProvider? Tooltip { get; }

		/// <summary>
		/// Gets the folder which the ShipLibrary will scan.
		/// </summary>
		public AbsolutePath? Folder { get; }

		/// <summary>
		/// Gets the object that provides the virtual sub-folders, if any.
		/// </summary>
		public IDataSource<VirtualSubFolder>? VirtualSubFolders { get; }

		/// <summary>
		/// Gets whether the ShipLibrary should show as a folder in the ship library.
		/// </summary>
		public bool ShowInLibrary { get; }

		/// <summary>
		/// Gets whether ships in the ShipLibrary can be modified by the user.
		/// </summary>
		public bool AllowModifications { get; }

		/// <summary>
		/// Gets whether this folder can be uploaded to the Steam Workshop.
		/// If null, workshop uploads will only be all
		/// </summary>
		public WorkshopUpload AllowWorkshopUpload { get; }

		/// <summary>
		/// Gets whether ships in this folder use cloud storage.
		/// </summary>
		public bool UsesCloud { get; }

		/// <summary>
		/// Gets the Steam Workshop ID of this folder.
		/// </summary>
		public string? WorkshopID { get; init; }

		/// <summary>
		/// Creates a new ShipLibrary parameters object with the specified parameters.
		/// </summary>
		/// <param name="name">The human-readable name for the ShipLibrary.</param>
		/// <param name="folder">The folder which the ShipLibrary will scan.</param>
		/// <param name="showInLibrary">Whether the ShipLibrary should show as a folder in the ShipLibraryDialog.</param>
		/// <param name="allowModifications">Whether ships in the ShipLibrary can be modified by the user..</param>
		/// <param name="allowWorkshopUpload">Whether this folder can be uploaded to the Steam Workshop.</param>
		/// <param name="usesCloud">Whether ships in this folder use cloud storage.</param>
		public Params(ITextProvider name, ITextProvider? tooltip, FilePath? folder, bool showInLibrary, bool allowModifications, WorkshopUpload allowWorkshopUpload, bool usesCloud, IDataSource<VirtualSubFolder>? virtualSubFolders = null)
		{
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			Name = name;
			Tooltip = tooltip;
			Folder = folder?.AbsolutePath;
			ShowInLibrary = showInLibrary;
			AllowModifications = allowModifications;
			AllowWorkshopUpload = allowWorkshopUpload;
			UsesCloud = usesCloud;
			VirtualSubFolders = virtualSubFolders;
		}

		/// <summary>
		/// Creates a new ShipLibrary parameters object by cloning this object and replacing the folder.
		/// </summary>
		public Params ForSubFolder(AbsolutePath folder, string? overrideName = null, string? workshopID = null)
		{
			ITextProvider name = new SimpleTextProvider(overrideName ?? ((string?)folder.Filename), null);
			bool showInLibrary = ShowInLibrary;
			bool allowModifications = AllowModifications;
			WorkshopUpload allowWorkshopUpload = AllowWorkshopUpload;
			bool flag = ((allowWorkshopUpload == WorkshopUpload.Allow || allowWorkshopUpload == WorkshopUpload.SubfoldersOnly) ? true : false);
			return new Params(name, null, folder, showInLibrary, allowModifications, (!flag) ? WorkshopUpload.Disallow : WorkshopUpload.Allow, UsesCloud)
			{
				WorkshopID = workshopID
			};
		}
	}

	/// <summary>
	/// Stores information about a virtual sub-folder.
	/// </summary>
	public record VirtualSubFolder(AbsolutePath Path, string Name, string? WorkshopID);

	/// <summary>
	/// Specifies whether workshop uploads will be allowed.
	/// </summary>
	public enum WorkshopUpload
	{
		Allow,
		Disallow,
		SubfoldersOnly
	}

	public static readonly Params SavedShips;

	public static readonly Params ClassicShips;

	public static readonly Params LostShips;

	public static readonly Params BuiltIn;

	public static readonly Params SteamWorkshop;

	/// <summary>
	/// An array of all of the ship libraries.
	/// </summary>
	public static readonly List<Params> Libraries;

	private static readonly IComparer<ShipFile> s_shipComparer = Comparer<ShipFile>.Create((first, second) =>
	{
		int nameOrder = first.CompareTo(second);
		return nameOrder != 0 ? nameOrder : string.CompareOrdinal(first.FilePath, second.FilePath);
	});

	private readonly List<ShipFile> _ships = new List<ShipFile>();

	private readonly FileSystemWatcher _fsw;

	/// <summary>
	/// Gets the number of saved ships currently in this ShipLibrary.
	/// </summary>
	public int Count => _ships.Count;

	/// <summary>
	/// Gets the ShipFile at the specified index. Ships are sorted in alphabetical order by name.
	/// </summary>
	public ShipFile this[int index] => _ships[index];

	/// <summary>
	/// Gets the parameters used to create this ShipLibrary.
	/// </summary>
	public Params Parameters { get; }

	/// <summary>
	/// Gets the folder represented by this ShipLibrary.
	/// </summary>
	public AbsolutePath Folder => Parameters.Folder;

	/// <summary>
	/// Invoked when a saved ship has been added to the library.
	/// </summary>
	public event Action<ShipFile>? ShipAdded;

	/// <summary>
	/// Invoked when a saved ship has been removed from the library.
	/// </summary>
	public event Action<ShipFile>? ShipRemoved;

	/// <summary>
	/// Invoked when a range of data elements is about to be added to the collection.
	/// </summary>
	event EventHandler<DataRangeEventArgs> IDataSource<ShipFile>.DataRangeAdding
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
	event EventHandler<DataRangeEventArgs> IDataSource<ShipFile>.DataRangeAdded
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
	event EventHandler<DataRangeEventArgs> IDataSource<ShipFile>.DataRangeUpdating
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
	event EventHandler<DataRangeEventArgs> IDataSource<ShipFile>.DataRangeUpdated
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
	event EventHandler<DataRangeEventArgs> IDataSource<ShipFile>.DataRangeRemoving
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
	event EventHandler<DataRangeEventArgs> IDataSource<ShipFile>.DataRangeRemoved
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
	/// Static initializer.
	/// </summary>
	static ShipLibrary()
	{
		SavedShips = new Params(Strings.KeyString("ShipLibraries/Saved"), Strings.KeyString("ShipLibraries/SavedTip"), Paths.SavedShipsFolder.AbsolutePath, showInLibrary: true, allowModifications: true, WorkshopUpload.SubfoldersOnly, usesCloud: true);
		ClassicShips = new Params(Strings.KeyString("ShipLibraries/Classic"), Strings.KeyString("ShipLibraries/ClassicTip"), Paths.ClassicShipsFolder.AbsolutePath, showInLibrary: true, allowModifications: false, WorkshopUpload.Disallow, usesCloud: false);
		LostShips = new Params(Strings.KeyString("ShipLibraries/Lost"), Strings.KeyString("ShipLibraries/LostTip"), Paths.LostShipsFolder.AbsolutePath, showInLibrary: true, allowModifications: true, WorkshopUpload.Disallow, usesCloud: false);
		AbsolutePath builtInShipsFolder = GameApp.Rules.BuiltInShipsFolder;
		string sourceFolder = App.Platform?.ResolveAssetPath(builtInShipsFolder) ?? builtInShipsFolder;
		BuiltIn = new Params(Strings.KeyString("ShipLibraries/BuiltIn"), Strings.KeyString("ShipLibraries/BuiltInTip"), new AbsolutePath(sourceFolder), showInLibrary: true, GameApp.IsDeveloperMode, WorkshopUpload.Disallow, usesCloud: false);
		SteamWorkshop = new Params(Strings.KeyString("ShipLibraries/SteamWorkshop"), Strings.KeyString("ShipLibraries/SteamWorkshopTip"), null, showInLibrary: true, allowModifications: false, WorkshopUpload.Disallow, usesCloud: false, new WorkshopFleetFolders());
		Libraries = new List<Params> { SavedShips, LostShips, BuiltIn };
		if (Directory.Exists(ClassicShips.Folder))
		{
			Libraries.Insert(1, ClassicShips);
		}
		if (!GameApp.IsDemo)
		{
			Libraries.Add(SteamWorkshop);
		}
	}

	/// <summary>
	/// Creates a new ShipLibrary and immediately starts scanning for saved ships.
	/// </summary>
	public ShipLibrary(Params parameters)
	{
		if (parameters == null)
		{
			throw new ArgumentNullException("parameters");
		}
		if (parameters.Folder == null)
		{
			throw new ArgumentException("parameters.Folder cannot be null", "parameters");
		}
		Parameters = parameters;
		Directory.CreateDirectory(Folder);
		string[] files = Directory.GetFiles(Folder, "*.ship.png");
		foreach (string path in files)
		{
			_ships.Add(new ShipFile(new AbsolutePath(path)));
		}
		_ships.Sort(s_shipComparer);
		_fsw = new FileSystemWatcher(Folder);
		_fsw.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite;
		_fsw.Filter = "*.ship.png";
		_fsw.Created += OnShipAdded;
		_fsw.Deleted += OnShipRemoved;
		_fsw.Renamed += OnShipRenamed;
		_fsw.Changed += OnShipChanged;
		_fsw.EnableRaisingEvents = true;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this ShipLibrary.
	/// </summary>
	public void Dispose()
	{
		_fsw.EnableRaisingEvents = false;
		_fsw.Dispose();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the saved ships found by this ShipLibrary.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the saved ships found by this ShipLibrary.
	/// </summary>
	public IEnumerator<ShipFile> GetEnumerator()
	{
		return _ships.GetEnumerator();
	}

	/// <summary>
	/// Called when a ship has been added to the folder.
	/// </summary>
	private void OnShipAdded(object? sender, FileSystemEventArgs e)
	{
		App.Director.ExecuteOnMainThread(() =>
		{
			if (File.Exists(e.FullPath))
			{
				ShipFile shipFile = new ShipFile(new AbsolutePath(e.FullPath));
				int num = _ships.BinarySearch(shipFile, s_shipComparer);
				if (num < 0)
				{
					num = ~num;
					e_dataRangeAdding?.Invoke(this, new DataRangeEventArgs(num, 1));
					_ships.Insert(num, shipFile);
					ShipAdded?.Invoke(shipFile);
					e_dataRangeAdded?.Invoke(this, new DataRangeEventArgs(num, 1));
				}
			}
		});
	}

	/// <summary>
	/// Called when a ship has been removed from the folder.
	/// </summary>
	private void OnShipRemoved(object? sender, FileSystemEventArgs e)
	{
		App.Director.ExecuteOnMainThread(() =>
		{
			int num = _ships.FindIndex(ss => string.Equals(ss.FilePath, e.FullPath, StringComparison.Ordinal));
			if (num >= 0)
			{
				e_dataRangeRemoving?.Invoke(this, new DataRangeEventArgs(num, 1));
				ShipFile obj = _ships[num];
				_ships.RemoveAt(num);
				ShipRemoved?.Invoke(obj);
				e_dataRangeRemoved?.Invoke(this, new DataRangeEventArgs(num, 1));
			}
		});
	}

	/// <summary>
	/// Called when a ship has been renamed.
	/// </summary>
	private void OnShipRenamed(object? sender, RenamedEventArgs e)
	{
		if (e.OldName.EndsWith(".ship.png", StringComparison.OrdinalIgnoreCase))
		{
			OnShipRemoved(sender, new FileSystemEventArgs(WatcherChangeTypes.Deleted, Path.GetDirectoryName(e.OldFullPath), e.OldName));
		}
		if (e.Name.EndsWith(".ship.png", StringComparison.OrdinalIgnoreCase))
		{
			OnShipAdded(sender, new FileSystemEventArgs(WatcherChangeTypes.Created, Path.GetDirectoryName(e.FullPath), e.Name));
		}
	}

	/// <summary>
	/// Called when a ship has been modified.
	/// </summary>
	private void OnShipChanged(object? sender, FileSystemEventArgs e)
	{
		if (File.GetLastWriteTimeUtc(e.FullPath) > File.GetCreationTimeUtc(e.FullPath))
		{
			OnShipRemoved(sender, new FileSystemEventArgs(WatcherChangeTypes.Deleted, Path.GetDirectoryName(e.FullPath), e.Name));
			OnShipAdded(sender, new FileSystemEventArgs(WatcherChangeTypes.Created, Path.GetDirectoryName(e.FullPath), e.Name));
		}
	}
}
