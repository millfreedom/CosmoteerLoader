using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.DragAndDrop;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.IO;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the user to select a folder or sub-folder.
/// </summary>
internal class ShipFolderItem : TreeItem<ShipFolderItem>, IDisposable
{
	private readonly bool _isRoot;

	private readonly FileSystemWatcher? _fsw;

	/// <summary>
	/// Gets the ShipLibrary parameters for this item.
	/// </summary>
	public ShipLibrary.Params LibraryParams { get; }

	/// <summary>
	/// Creates a new ShipFolderItem.
	/// </summary>
	public ShipFolderItem(ShipLibrary.Params libraryParams, bool isRoot)
	{
		LibraryParams = libraryParams;
		TextProvider = libraryParams.Name;
		ToolTips.TextProvider = libraryParams.Tooltip;
		_isRoot = isRoot;
		ManualShowToggle = true;
		ToggleButton showToggle = ShowToggle;
		int selfInputActive;
		if (!(libraryParams.Folder != null) || Directory.GetDirectories(libraryParams.Folder).Length == 0)
		{
			IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders = libraryParams.VirtualSubFolders;
			selfInputActive = ((virtualSubFolders != null && virtualSubFolders.Count > 0) ? 1 : 0);
		}
		else
		{
			selfInputActive = 1;
		}
		showToggle.SelfInputActive = (byte)selfInputActive != 0;
		ShowToggle.Selected += OnExpanded;
		ShowToggle.Deselected += OnCollapsed;
		int selfActive;
		if (!(libraryParams.Folder != null))
		{
			IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders2 = libraryParams.VirtualSubFolders;
			selfActive = ((virtualSubFolders2 != null && virtualSubFolders2.Count > 0) ? 1 : 0);
		}
		else
		{
			selfActive = 1;
		}
		SelfActive = (byte)selfActive != 0;
		if (LibraryParams.Folder != null)
		{
			_fsw = new FileSystemWatcher(LibraryParams.Folder);
			_fsw.NotifyFilter = NotifyFilters.DirectoryName;
			_fsw.Created += OnSubFolderCreated;
			_fsw.Deleted += OnSubFolderDeleted;
			_fsw.Renamed += OnSubFolderRenamed;
			_fsw.EnableRaisingEvents = true;
		}
		if (LibraryParams.VirtualSubFolders != null)
		{
			LibraryParams.VirtualSubFolders.DataRangeAdded += OnVirtualSubFoldersCreated;
			LibraryParams.VirtualSubFolders.DataRangeRemoving += OnVirtualSubFoldersDeleting;
			LibraryParams.VirtualSubFolders.DataRangeRemoved += OnVirtualSubFoldersDeleted;
		}
		if (libraryParams.AllowModifications)
		{
			WidgetDragAndDropTarget dndTarget = new WidgetDragAndDropTarget();
			dndTarget.DropCondition = CanReceiveDragAndDrop;
			dndTarget.DropSound = WidgetRules.Instance.DragAndDropCompleteSoundEffect;
			dndTarget.ReceivedDrop += OnReceivedDragAndDrop;
			Item.Components.Add(dndTarget);
			WidgetNineSlice dragCandidateNineSlice = new WidgetNineSlice(Item);
			dragCandidateNineSlice.CopySettingsFrom(WidgetRules.Instance.DragCandidateNineSlice);
			Item.Components.Insert(0, dragCandidateNineSlice);
			Item.ComponentToggles[dragCandidateNineSlice] = new DragAndDropStateToggle(dndTarget, DragAndDropState.Dragging);
			WidgetNineSlice dragHoverNineSlice = new WidgetNineSlice(Item);
			dragHoverNineSlice.CopySettingsFrom(WidgetRules.Instance.DragHoverNineSlice);
			Item.Components.Insert(1, dragHoverNineSlice);
			Item.ComponentToggles[dragHoverNineSlice] = new DragAndDropStateToggle(dndTarget, DragAndDropState.Hovering);
			if (!isRoot)
			{
				WidgetDragAndDropSource dndSource = new WidgetDragAndDropSource(libraryParams);
				Label label = new Label();
				label.Location = new Vector2(24f, 24f);
				label.TextProvider = libraryParams.Name;
				label.TextRenderer.HAlignment = HAlignment.Left;
				label.TextRenderer.VAlignment = VAlignment.Top;
				label.TextRenderer.BackgroundColor = new Color(0f, 0f, 0f, 0.5f);
				label.TextRenderer.OversizeMode = OversizeMode.None;
				dndSource.DragWidget = label;
				dndSource.ColorScaleWhileDragging = new Color(1f, 1f, 1f, 0.25f);
				Item.Components.Add(dndSource);
			}
		}
		Item.ConfigureAltClick(Inputs.General.UIAltClick, cursor: WidgetRules.Instance.RightClickCursor, onAltClicked: OnRightClicked);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this
	/// </summary>
	public void Dispose()
	{
		if (_fsw != null)
		{
			_fsw.EnableRaisingEvents = false;
			_fsw.Dispose();
		}
		if (LibraryParams.VirtualSubFolders != null)
		{
			LibraryParams.VirtualSubFolders.DataRangeAdded -= OnVirtualSubFoldersCreated;
			LibraryParams.VirtualSubFolders.DataRangeRemoving -= OnVirtualSubFoldersDeleting;
			LibraryParams.VirtualSubFolders.DataRangeRemoved -= OnVirtualSubFoldersDeleted;
		}
		ShowToggle.IsSelected = false;
	}

	/// <summary>
	/// Called when this folder is expanded to view its sub-folders.
	/// </summary>
	private void OnExpanded(object? sender, EventArgs e)
	{
		if (LibraryParams.Folder != null)
		{
			string[] directories = Directory.GetDirectories(LibraryParams.Folder);
			foreach (string dir in directories)
			{
				ShipFolderItem subFolder = new ShipFolderItem(LibraryParams.ForSubFolder(new AbsolutePath(dir)), isRoot: false);
				AddChild(subFolder);
			}
		}
		if (LibraryParams.VirtualSubFolders == null)
		{
			return;
		}
		foreach (ShipLibrary.VirtualSubFolder vsf in LibraryParams.VirtualSubFolders)
		{
			ShipFolderItem subFolder2 = new ShipFolderItem(LibraryParams.ForSubFolder(vsf.Path, vsf.Name, vsf.WorkshopID), isRoot: false);
			AddChild(subFolder2);
		}
	}

	/// <summary>
	/// Called when this folder is collapsed.
	/// </summary>
	private void OnCollapsed(object? sender, EventArgs e)
	{
		foreach (ShipFolderItem fi in Children)
		{
			fi.Dispose();
		}
		Children.Clear();
	}

	/// <summary>
	/// Called when a sub-folder is created.
	/// </summary>
	private void OnSubFolderCreated(object? sender, FileSystemEventArgs e)
	{
		if (!Directory.Exists(e.FullPath))
		{
			return;
		}
		App.Director.ExecuteOnMainThread(() =>
		{
			ToggleButton showToggle = ShowToggle;
			int selfInputActive;
			if (!(LibraryParams.Folder != null) || Directory.GetDirectories(LibraryParams.Folder).Length == 0)
			{
				IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders = LibraryParams.VirtualSubFolders;
				selfInputActive = ((virtualSubFolders != null && virtualSubFolders.Count > 0) ? 1 : 0);
			}
			else
			{
				selfInputActive = 1;
			}
			showToggle.SelfInputActive = (byte)selfInputActive != 0;
			ShipFolderItem shipFolderItem = this;
			int selfActive;
			if (!(LibraryParams.Folder != null))
			{
				IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders2 = LibraryParams.VirtualSubFolders;
				selfActive = ((virtualSubFolders2 != null && virtualSubFolders2.Count > 0) ? 1 : 0);
			}
			else
			{
				selfActive = 1;
			}
			shipFolderItem.SelfActive = (byte)selfActive != 0;
			if (ShowToggle.IsSelected)
			{
				AbsolutePath path = new AbsolutePath(e.FullPath);
				if (Children.All((ShipFolderItem fi2) => fi2.LibraryParams.Folder != path))
				{
					ShipFolderItem child = new ShipFolderItem(LibraryParams.ForSubFolder(path), isRoot: false);
					int num = Children.FindIndex((ShipFolderItem shipFolderItem2) => shipFolderItem2.LibraryParams.Folder.CompareTo(path) > 0);
					if (num >= 0)
					{
						Children.Insert(num, child);
					}
					else
					{
						Children.Add(child);
					}
				}
			}
		});
	}

	/// <summary>
	/// Called when a sub-folder is deleted.
	/// </summary>
	private void OnSubFolderDeleted(object? sender, FileSystemEventArgs e)
	{
		if (Directory.Exists(e.FullPath))
		{
			return;
		}
		App.Director.ExecuteOnMainThread(() =>
		{
			ToggleButton showToggle = ShowToggle;
			int selfInputActive;
			if (!Directory.Exists(LibraryParams.Folder) || Directory.GetDirectories(LibraryParams.Folder).Length == 0)
			{
				IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders = LibraryParams.VirtualSubFolders;
				selfInputActive = ((virtualSubFolders != null && virtualSubFolders.Count > 0) ? 1 : 0);
			}
			else
			{
				selfInputActive = 1;
			}
			showToggle.SelfInputActive = (byte)selfInputActive != 0;
			ShipFolderItem shipFolderItem = this;
			int selfActive;
			if (!(LibraryParams.Folder != null))
			{
				IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders2 = LibraryParams.VirtualSubFolders;
				selfActive = ((virtualSubFolders2 != null && virtualSubFolders2.Count > 0) ? 1 : 0);
			}
			else
			{
				selfActive = 1;
			}
			shipFolderItem.SelfActive = (byte)selfActive != 0;
			if (ShowToggle.IsSelected)
			{
				AbsolutePath path = new AbsolutePath(e.FullPath);
				ShipFolderItem shipFolderItem2 = Children.FirstOrDefault((ShipFolderItem fi2) => fi2.LibraryParams.Folder == path);
				if (shipFolderItem2 != null)
				{
					Children.Remove(shipFolderItem2);
					shipFolderItem2.Dispose();
				}
			}
		});
	}

	/// <summary>
	/// Called when a sub-folder is renamed.
	/// </summary>
	private void OnSubFolderRenamed(object? sender, RenamedEventArgs e)
	{
		OnSubFolderDeleted(sender, new FileSystemEventArgs(WatcherChangeTypes.Deleted, Path.GetDirectoryName(e.OldFullPath), e.OldName));
		OnSubFolderCreated(sender, new FileSystemEventArgs(WatcherChangeTypes.Created, Path.GetDirectoryName(e.FullPath), e.Name));
	}

	/// <summary>
	/// Called when one or more virtual sub-folders are created.
	/// </summary>
	private void OnVirtualSubFoldersCreated(object? sender, DataRangeEventArgs e)
	{
		for (int i = e.StartIndex; i < e.StartIndex + e.Count; i++)
		{
			ShipLibrary.VirtualSubFolder vsf = LibraryParams.VirtualSubFolders[i];
			App.Director.ExecuteOnMainThread(() =>
			{
				ToggleButton showToggle = ShowToggle;
				int selfInputActive;
				if (!(LibraryParams.Folder != null) || Directory.GetDirectories(LibraryParams.Folder).Length == 0)
				{
					IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders = LibraryParams.VirtualSubFolders;
					selfInputActive = ((virtualSubFolders != null && virtualSubFolders.Count > 0) ? 1 : 0);
				}
				else
				{
					selfInputActive = 1;
				}
				showToggle.SelfInputActive = (byte)selfInputActive != 0;
				ShipFolderItem shipFolderItem = this;
				int selfActive;
				if (!(LibraryParams.Folder != null))
				{
					IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders2 = LibraryParams.VirtualSubFolders;
					selfActive = ((virtualSubFolders2 != null && virtualSubFolders2.Count > 0) ? 1 : 0);
				}
				else
				{
					selfActive = 1;
				}
				shipFolderItem.SelfActive = (byte)selfActive != 0;
				if (ShowToggle.IsSelected)
				{
					AbsolutePath path = new AbsolutePath(vsf.Path);
					if (Children.All((ShipFolderItem fi2) => fi2.LibraryParams.Folder != path))
					{
						ShipFolderItem child = new ShipFolderItem(LibraryParams.ForSubFolder(path, vsf.Name, vsf.WorkshopID), isRoot: false);
						int num = Children.FindIndex((ShipFolderItem shipFolderItem2) => string.Compare(shipFolderItem2.LibraryParams.Name.Text, vsf.Name, StringComparison.CurrentCulture) > 0);
						if (num >= 0)
						{
							Children.Insert(num, child);
						}
						else
						{
							Children.Add(child);
						}
					}
				}
			});
		}
	}

	/// <summary>
	/// Called before when one or more virtual sub-folders are deleted.
	/// </summary>
	private void OnVirtualSubFoldersDeleting(object? sender, DataRangeEventArgs e)
	{
		for (int i = e.StartIndex; i < e.StartIndex + e.Count; i++)
		{
			ShipLibrary.VirtualSubFolder vsf = LibraryParams.VirtualSubFolders[i];
			App.Director.ExecuteOnMainThread(() =>
			{
				ToggleButton showToggle = ShowToggle;
				int selfInputActive;
				if (!Directory.Exists(LibraryParams.Folder) || Directory.GetDirectories(LibraryParams.Folder).Length == 0)
				{
					IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders = LibraryParams.VirtualSubFolders;
					selfInputActive = ((virtualSubFolders != null && virtualSubFolders.Count > 0) ? 1 : 0);
				}
				else
				{
					selfInputActive = 1;
				}
				showToggle.SelfInputActive = (byte)selfInputActive != 0;
				ShipFolderItem shipFolderItem = this;
				int selfActive;
				if (!(LibraryParams.Folder != null))
				{
					IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders2 = LibraryParams.VirtualSubFolders;
					selfActive = ((virtualSubFolders2 != null && virtualSubFolders2.Count > 0) ? 1 : 0);
				}
				else
				{
					selfActive = 1;
				}
				shipFolderItem.SelfActive = (byte)selfActive != 0;
				if (ShowToggle.IsSelected)
				{
					AbsolutePath path = new AbsolutePath(vsf.Path);
					ShipFolderItem shipFolderItem2 = Children.FirstOrDefault((ShipFolderItem fi2) => fi2.LibraryParams.Folder == path);
					if (shipFolderItem2 != null)
					{
						Children.Remove(shipFolderItem2);
						shipFolderItem2.Dispose();
					}
				}
			});
		}
	}

	/// <summary>
	/// Called when one or more virtual sub-folders are deleted.
	/// </summary>
	private void OnVirtualSubFoldersDeleted(object? sender, DataRangeEventArgs e)
	{
		App.Director.ExecuteOnMainThread(() =>
		{
			ToggleButton showToggle = ShowToggle;
			int selfInputActive;
			if (!Directory.Exists(LibraryParams.Folder) || Directory.GetDirectories(LibraryParams.Folder).Length == 0)
			{
				IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders = LibraryParams.VirtualSubFolders;
				selfInputActive = ((virtualSubFolders != null && virtualSubFolders.Count > 0) ? 1 : 0);
			}
			else
			{
				selfInputActive = 1;
			}
			showToggle.SelfInputActive = (byte)selfInputActive != 0;
			int selfActive;
			if (!(LibraryParams.Folder != null))
			{
				IDataSource<ShipLibrary.VirtualSubFolder>? virtualSubFolders2 = LibraryParams.VirtualSubFolders;
				selfActive = ((virtualSubFolders2 != null && virtualSubFolders2.Count > 0) ? 1 : 0);
			}
			else
			{
				selfActive = 1;
			}
			SelfActive = (byte)selfActive != 0;
		});
	}

	/// <summary>
	/// Called when this folder is right-clicked.
	/// </summary>
	private void OnRightClicked(object? sender, EventArgs e)
	{
		AbsolutePath? folder = LibraryParams.Folder;
		if (folder == null)
		{
			return;
		}
		ContextMenu menu = new ContextMenu();
		if (LibraryParams.AllowModifications)
		{
			menu.AddItem(Strings.KeyString("ShipLibrary/NewFolder"), null, async delegate
			{
				TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(Strings.GetText("ShipLibrary/NewFolderMsg"), null, null, null,
					name => ShipFile.CanUseFolderName(folder, name));
				dialog.TextEditField.MaxTextLength = 32;
				await App.Director.PushState(dialog);
				string name = dialog.Text;
				if (name != null)
				{
					try
					{
						string destination = ShipFile.CheckDestination(folder / name);
						Directory.CreateDirectory(destination);
					}
					catch (Exception ex)
					{
						OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
					}
					ShowToggle.IsSelected = true;
				}
			});
			if (!_isRoot)
			{
				menu.AddItem(Strings.KeyString("ShipLibrary/RenameFolder"), null, async delegate
				{
					TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(Strings.GetText("ShipLibrary/RenameFolderMsg"), folder.Filename, null, null,
						name => ShipFile.CanUseFolderName(folder.Directory, name, folder));
					dialog.TextEditField.MaxTextLength = 32;
					await App.Director.PushState(dialog);
					string name = dialog.Text;
					if (name != null && name != folder.Filename)
					{
						try
						{
							string destination = ShipFile.CheckDestination(new AbsolutePath(folder.Directory, name), folder);
							Directory.Move(folder, destination);
						}
						catch (Exception ex)
						{
							OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
						}
					}
				});
				menu.AddItem(Strings.KeyString("ShipLibrary/DeleteFolder"), null, async delegate
				{
					if (await TwoButtonDialog.Show(Strings.FormatText("ShipLibrary/DeleteFolderFmt", StringTools.EscapeForXml(LibraryParams.Folder.Filename))) == TwoButtonDialog.DialogResponse.Option1)
					{
						try
						{
							Directory.Delete(LibraryParams.Folder);
						}
						catch (Exception ex)
						{
							OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
						}
					}
				});
			}
			menu.AddSeparator();
		}
		menu.AddItem(Strings.KeyString("ShipLibrary/OpenFolder"), null, delegate
		{
			try
			{
				Util.ShellExecute(LibraryParams.Folder);
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
			}
		});
		if (Steam.IsInitialized)
		{
			if (LibraryParams.WorkshopID != null)
			{
				menu.AddItem(Strings.KeyString("ShipLibrary/ViewInWorkshop"), null, delegate
				{
					Steam.OpenURL("steam://url/CommunityFilePage/" + LibraryParams.WorkshopID, out var _);
				});
			}
			if (LibraryParams.AllowWorkshopUpload == ShipLibrary.WorkshopUpload.Allow)
			{
				menu.AddSeparator();
				menu.AddItem(Strings.KeyString("ShipLibrary/WorkshopUpload"), null, delegate
				{
					App.Director.PushState(new WorkshopUploaderDialog(LibraryParams));
				});
			}
		}
		if ((bool)App.Keyboard.ViShift && (bool)App.Keyboard.ViTildeBacktick)
		{
			menu.AddItem("Process Unnamed Ships", null, OnProcessUnnamedShips);
		}
		menu.ShowNearCursor(Root);
	}

	/// <summary>
	/// Returns whether this folder can receive the specified drag-and-drop action.
	/// </summary>
	private bool CanReceiveDragAndDrop(Widget source, object? data)
	{
		if (LibraryParams.Folder == null)
		{
			return false;
		}
		if (source == Item)
		{
			return false;
		}
		if (data is ShipFile ss && ss.FilePath.Directory != LibraryParams.Folder)
		{
			return true;
		}
		if (data is ShipLibrary.Params p && p.Folder != null && p.Folder.Directory != LibraryParams.Folder && !LibraryParams.Folder.IsSubPathOf(p.Folder))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when this folder receives a drag-and-drop from another widget.
	/// </summary>
	private void OnReceivedDragAndDrop(object? sender, DragAndDropEventArgs e)
	{
		if (LibraryParams.Folder == null)
		{
			return;
		}
		if (e.Data is ShipFile ss)
		{
			string newPath = Path.Combine(LibraryParams.Folder, ss.FilePath.Filename);
			try
			{
				File.Move(ss.FilePath, ShipFile.CheckDestination(newPath, ss.FilePath));
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
			}
		}
		if (!(e.Data is ShipLibrary.Params p) || !(p.Folder != null))
		{
			return;
		}
		string newPath2 = Path.Combine(LibraryParams.Folder, p.Folder.Filename);
		try
		{
			Directory.Move(p.Folder, ShipFile.CheckDestination(newPath2, p.Folder));
		}
		catch (Exception ex2)
		{
			OneButtonDialog.Show(StringTools.EscapeForXml(ex2.Message));
		}
	}

	/// <summary>
	/// Scans for any files ending with .png (instead of .ship.png), loads them, and renames them to the underlying name.
	/// </summary>
	private async void OnProcessUnnamedShips(object? sender, EventArgs e)
	{
		if (LibraryParams.Folder == null)
		{
			return;
		}
		ZeroButtonDialog dialog = new ZeroButtonDialog("Processing unnamed ships...");
		App.Director.PushState(dialog);
		await Task.Run(() =>
		{
			string[] files = Directory.GetFiles(LibraryParams.Folder, "*.png");
			foreach (string text in files)
			{
				if (!text.EndsWith(".ship.png", StringComparison.Ordinal))
				{
					try
					{
						Ship ship = Ship.Load(text, 0, blueprintsOnly: true);
						string destFileName = GetNewFilepath(ship.Metadata.PlainShipName);
						File.Move(text, destFileName);
					}
					catch
					{
						Directory.CreateDirectory(LibraryParams.Folder / "ERRORS");
						string fileName = Path.GetFileName(text);
						File.Move(text, LibraryParams.Folder / "ERRORS" / fileName);
					}
				}
			}
		});
		App.Director.PopState(dialog);
		string GetNewFilepath(string shipName)
		{
			FilePath p = LibraryParams.Folder / (shipName + ".ship.png");
			int i = 2;
			while (File.Exists(p))
			{
				p = LibraryParams.Folder / (shipName + " " + i + ".ship.png");
				i++;
			}
			return p;
		}
	}
}
