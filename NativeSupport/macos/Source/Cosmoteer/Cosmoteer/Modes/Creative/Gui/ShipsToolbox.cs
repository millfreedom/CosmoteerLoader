using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Performance;
using Halfling.Pooling;

namespace Cosmoteer.Modes.Creative.Gui;

/// <summary>
/// The toolbox that contains all of the previously-designed ships that can be placed into the game.
/// </summary>
internal class ShipsToolbox : WindowBox, IDisposable
{
	private static readonly ConditionalWeakTable<ShipFile, string> s_authors = new ConditionalWeakTable<ShipFile, string>();

	private readonly GameRoot _game;

	private readonly DropList<ShipFolderItem> _folders;

	private readonly Dictionary<ShipFile, ImageListItem> _shipWidgets = new Dictionary<ShipFile, ImageListItem>();

	private readonly Dictionary<ShipFile, (int Cost, int Crew)> _shipStats = new Dictionary<ShipFile, (int, int)>();

	private readonly DropList _sortMode;

	private readonly DataBinder<SelectableButton, ShipSortMode> _sortModeBinder;

	private readonly TextEditField _filter;

	private readonly Label _emptyLbl;

	private ShipLibrary? _curLibrary;

	private ShipMetricsCache? _curCache;

	private ThreadedTaskQueue? _taskQueue;

	/// <summary>
	/// Creates the ShipsToolbox.
	/// </summary>
	public ShipsToolbox(GameRoot game)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TitleTextProvider = Strings.KeyString("CreativeMode/ShipLibrary");
		BoundsProvider = game.Gui.RootWidget;
		Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(10f, 10f);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown)
		{
			DockMode = DockMode.Right
		};
		TitleBox.DockedChildren.Add(menu);
		menu.AddItem(Strings.KeyString("ShipLibrary/OpenFolder"), null, OnOpenFolderClicked);
		menu.AddItem(Strings.KeyString("ShipLibrary/Organize"), null, OnOrganizeClicked);
		_folders = new DropList<ShipFolderItem>();
		_folders.DockMode = DockMode.Top;
		_folders.ListBox.SelectionManager.WidgetSelected += OnFolderSelected;
		_folders.ListBox.SelectionManager.WidgetDeselected += OnFolderDeselected;
		DockedChildren.Insert(1, _folders);
		_sortMode = new DropList();
		_sortMode.DockMode = DockMode.Top;
		_sortMode.ToolTips.TextProvider = Strings.KeyString("ShipLibrary/SortTip");
		_sortMode.StateNormalTextRenderer.XmlFormatting = true;
		_sortMode.StateHighlightedTextRenderer.XmlFormatting = true;
		_sortMode.StatePressedTextRenderer.XmlFormatting = true;
		_sortMode.StateDisabledTextRenderer.XmlFormatting = true;
		_sortModeBinder = _sortMode.ListBox.Children.BindToData((ShipSortMode[])Enum.GetValues(typeof(ShipSortMode)), (ShipSortMode ssm) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = Strings.KeyString("ShipLibrary/SortMode/" + ssm);
			listItem.ToolTips.TextProvider = Strings.KeyString("ShipLibrary/SortMode/" + ssm.ToString() + "Tip");
			listItem.StateNormalTextRenderer.XmlFormatting = true;
			listItem.StateHighlightedTextRenderer.XmlFormatting = true;
			listItem.StatePressedTextRenderer.XmlFormatting = true;
			listItem.StateDisabledTextRenderer.XmlFormatting = true;
			listItem.SelectedTextRenderer.XmlFormatting = true;
			return listItem;
		});
		_sortMode.SelectedWidget = _sortModeBinder.GetWidgetForData(ShipSortMode.Name);
		DockedChildren.Insert(2, _sortMode);
		_sortMode.ListBox.SelectionManager.WidgetSelected += delegate
		{
			Children.Sort(GetSortFunction());
		};
		_filter = new TextSearchField();
		_filter.DockMode = DockMode.Top;
		_filter.ToolTips.TextProvider = Strings.KeyString("ShipLibrary/SearchTip");
		_filter.BlockOtherInputWhileFocused = true;
		_filter.TextChanged += OnFilterTextChanged;
		DockedChildren.Insert(3, _filter);
		_emptyLbl = new Label();
		_emptyLbl.DockMode = DockMode.Top;
		_emptyLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_emptyLbl.SelfActive = false;
		DockedChildren.Insert(4, _emptyLbl);
		foreach (ShipLibrary.Params library in ShipLibrary.Libraries)
		{
			if (!library.ShowInLibrary)
			{
				continue;
			}
			if (library.Folder != null)
			{
				try
				{
					Directory.CreateDirectory(library.Folder);
				}
				catch (Exception ex)
				{
					Logger.Log(ex.ToString());
				}
				if (Directory.Exists(library.Folder))
				{
					_folders.AddChild(new ShipFolderItem(library, isRoot: true));
				}
			}
			else
			{
				_folders.AddChild(new ShipFolderItem(library, isRoot: true));
			}
		}
		Activated += OnActivated;
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
		game.MapShown += OnCloseClicked;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this ShipsToolbox.
	/// </summary>
	public void Dispose()
	{
		foreach (ShipFolderItem fi in _folders.ListBox.Children)
		{
			fi.Dispose();
		}
		foreach (Widget widget in Children)
		{
			ImageListItem ili = (ImageListItem)widget;
			ili.ImageSprite.Texture?.Dispose();
		}
		_taskQueue?.Dispose(wait: false);
		_curLibrary?.Dispose();
		_curCache?.SaveCacheFile();
	}

	/// <summary>
	/// Called when this toolbox is activated.
	/// </summary>
	private void OnActivated(object? sender, EventArgs e)
	{
		if (_folders.SelectedWidget == null)
		{
			_folders.ListBox.Children[0].IsSelected = true;
		}
	}

	/// <summary>
	/// Called when a folder has been selected.
	/// </summary>
	private void OnFolderSelected(object? sender, WidgetEventArgs e)
	{
		ShipLibrary.Params p = _folders.SelectedWidget.LibraryParams;
		if (!(p.Folder != null))
		{
			return;
		}
		_curLibrary = new ShipLibrary(p);
		_curLibrary.ShipAdded += OnShipAdded;
		_curLibrary.ShipRemoved += OnShipRemoved;
		_curCache = new ShipMetricsCache(p.Folder);
		_taskQueue = new ThreadedTaskQueue(1);
		if (_curLibrary.Count > 0)
		{
			_emptyLbl.SelfActive = false;
			{
				foreach (ShipFile ss in _curLibrary)
				{
					OnShipAdded(ss);
				}
				return;
			}
		}
		_emptyLbl.SelfActive = true;
		if (Directory.GetDirectories(p.Folder).Length != 0)
		{
			_emptyLbl.TextProvider = Strings.KeyString("ShipLibrary/FolderEmptyHasSubfolders");
		}
		else
		{
			_emptyLbl.TextProvider = Strings.KeyString("ShipLibrary/FolderEmpty");
		}
	}

	/// <summary>
	/// Called when a ship is added to the current folder.
	/// </summary>
	private async void OnShipAdded(ShipFile ss)
	{
		_emptyLbl.SelfActive = false;
		ImageListItem ili = new ImageListItem(WidgetRules.Instance.ToolButton);
		_shipWidgets.Add(ss, ili);
		int cost = 0;
		int crew = 0;
		string author = null;
		string description = null;
		Texture icon = null;
		try
		{
			await _taskQueue.Run((ThreadedTaskQueue ttq) =>
			{
				_curCache.GetShipMetrics(ss.FilePath.Filename, out int _, out cost, out int _, out crew, out author, out description);
				icon = LoadIcon(ttq, ss.FilePath);
			});
		}
		catch
		{
			return;
		}
		if (!_shipWidgets.TryGetValue(ss, out ImageListItem ili2) || ili != ili2)
		{
			return;
		}
		s_authors.AddOrUpdate(ss, author);
		ili.UserData = ss;
		ili.SelfActive = ShipMatchesFilter(ss.ShipName, author);
		ili.StateNormalNineSlice.Flags = NineSliceFlags.All;
		ili.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
		ili.StatePressedNineSlice.Flags = NineSliceFlags.All;
		ili.StateDisabledNineSlice.Flags = NineSliceFlags.All;
		ili.SelectedNineSlice.Flags = NineSliceFlags.All;
		ili.Size = new IntVector2(66, 66);
		ili.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		ili.ImageSprite.CopySpriteFrom(icon);
		ili.SelectionController.SelectionManager = _game.Gui.StateSelectionManager;
		ili.SelectionController.DeselectWhenDeactivated = true;
		ili.SelectionController.EnableDeselect = true;
		ili.ClickController.ClickMode = ClickMode.OnPress;
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(7, 1, stringBuilder);
			handler.AppendLiteral("<b>");
			handler.AppendFormatted(StringTools.EscapeForXml(ss.ShipName));
			handler.AppendLiteral("</b>");
			stringBuilder2.Append(ref handler);
			stringBuilder = sb;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(3, 2, stringBuilder);
			handler.AppendLiteral("\n");
			handler.AppendFormatted(cost.ToXmlCostString());
			handler.AppendLiteral(", ");
			handler.AppendFormatted(Strings.FormatText("CreativeMode/SavedShips/CrewCountFmt", crew));
			stringBuilder3.Append(ref handler);
			if (!string.IsNullOrWhiteSpace(description))
			{
				sb.Append("\n\n" + Strings.FormatText("ShipLibrary/DescriptionFmt", StringTools.EscapeForXml(description)));
			}
			if (!string.IsNullOrWhiteSpace(author))
			{
				sb.Append("\n\n" + Strings.FormatText("ShipLibrary/AuthorFmt", StringTools.EscapeForXml(author)));
			}
			ili.ToolTips.Text = sb.ToString();
			if (_curLibrary.Parameters.AllowModifications)
			{
				ili.ConfigureAltClick(Inputs.General.UIAltClick, delegate
				{
					ili.IsSelected = true;
					ContextMenu contextMenu = new ContextMenu();
					contextMenu.AddItem(Strings.KeyString("ShipLibrary/DeleteShip"), null, async delegate
					{
						bool flag = Inputs.General.SuppressConfirmation;
						bool flag2 = flag;
						if (!flag2)
						{
							flag2 = await TwoButtonDialog.Show(Strings.FormatText("ShipLibrary/ConfirmDeleteShipFmt", StringTools.EscapeForXml(ss.ShipName))) == TwoButtonDialog.DialogResponse.Option1;
						}
						if (flag2)
						{
							try
							{
								App.Platform.MoveFileToTrash(ss.FilePath);
							}
							catch (Exception ex)
							{
								OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
								return;
							}
							ili.SelfActive = false;
						}
					});
					contextMenu.AddItem(Strings.KeyString("ShipLibrary/RenameShip"), null, async delegate
					{
						string name = await TwoButtonTextEntryDialog.Show(Strings.GetText("ShipLibrary/RenameShipMsg"), ss.ShipName, null, null, (string str) => FilePath.IsValidFileName(str + ".ship.png"));
						if (name != null)
						{
							string newPath = Path.Combine(ss.FilePath.Directory, name) + ".ship.png";
							try
							{
								File.Move(ss.FilePath, ShipFile.CheckDestination(newPath, ss.FilePath));
							}
							catch (Exception ex)
							{
								OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
							}
						}
					});
					contextMenu.ShowNearCursor(Root);
				}, WidgetRules.Instance.RightClickCursor);
			}
			PlaceSavedShipState shipPlacer = new PlaceSavedShipState(_game, ss);
			ili.Parented += delegate
			{
				_game.Gui.SelectionStates.Add(ili, shipPlacer);
			};
			ili.Unparented += delegate
			{
				_game.Gui.SelectionStates.Remove(ili);
			};
			ili.Selected += delegate
			{
				if (_game.Gui.ShipGui.BuildToolbox.IsActive)
				{
					ili.IsSelected = false;
					_game.Gui.ShipGui.BuildToolbox.LoadFileIntoPasteMode(ss.FilePath);
				}
			};
			_shipStats.Add(ss, (cost, crew));
			Children.Insert(_GetInsertIndex(), ili);
			ili.ImageSprite.CopySpriteFrom(icon);
		}
		int _GetInsertIndex()
		{
			Comparison<Widget> comp = GetSortFunction();
			for (int i = 0; i < Children.Count; i++)
			{
				if (comp(ili, Children[i]) < 0)
				{
					return i;
				}
			}
			return Children.Count;
		}
	}

	/// <summary>
	/// Called when a ship is removed from the current folder.
	/// </summary>
	private void OnShipRemoved(ShipFile ss)
	{
		ImageListItem ili = _shipWidgets[ss];
		_shipWidgets.Remove(ss);
		if (ili.Parent != null)
		{
			Children.Remove(ili);
		}
		_shipStats.Remove(ss);
		ili.ImageSprite.Texture?.Dispose();
	}

	/// <summary>
	/// Loads the Bitmap for a ship along with its icon.
	/// </summary>
	private static Texture LoadIcon(ThreadedTaskQueue ttq, string filepath)
	{
		if (ttq.IsAborting)
		{
			throw new TaskCanceledException();
		}
		using TextureData td = TextureData.LoadFrom(filepath);
		if (ttq.IsAborting)
		{
			throw new TaskCanceledException();
		}
		td.Resize(128, 128, ResizeMode.Stretch);
		if (ttq.IsAborting)
		{
			throw new TaskCanceledException();
		}
		return App.Graphics.Textures.Create(td, TextureSampleMode.Point);
	}

	/// <summary>
	/// Returns the current sort function to use.
	/// </summary>
	private Comparison<Widget> GetSortFunction()
	{
		return _sortModeBinder.GetDataForWidget(_sortMode.SelectedWidget) switch
		{
			ShipSortMode.Name => (Comparison<Widget>)((Widget ili1, Widget ili2) =>
			{
				ShipFile shipFile = (ShipFile)ili1.UserData;
				ShipFile shipFile2 = (ShipFile)ili2.UserData;
				return StringComparer.CurrentCulture.Compare(shipFile.ShipName, shipFile2.ShipName);
			}), 
			ShipSortMode.CostLow => (Widget ili1, Widget ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Cost;
				int item2 = _shipStats[key2].Cost;
				return item.CompareTo(item2);
			}, 
			ShipSortMode.CostHigh => (Widget ili1, Widget ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Cost;
				int item2 = _shipStats[key2].Cost;
				return item2.CompareTo(item);
			}, 
			ShipSortMode.CrewLeast => (Widget ili1, Widget ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Crew;
				int item2 = _shipStats[key2].Crew;
				return item.CompareTo(item2);
			}, 
			ShipSortMode.CrewMost => (Widget ili1, Widget ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Crew;
				int item2 = _shipStats[key2].Crew;
				return item2.CompareTo(item);
			}, 
			ShipSortMode.Newest => (Widget ili1, Widget ili2) =>
			{
				ShipFile shipFile = (ShipFile)ili1.UserData;
				ShipFile shipFile2 = (ShipFile)ili2.UserData;
				int num = File.GetLastWriteTime(shipFile2.FilePath).CompareTo(File.GetLastWriteTime(shipFile.FilePath));
				return (num != 0) ? num : StringComparer.CurrentCulture.Compare(shipFile.ShipName, shipFile2.ShipName);
			}, 
			ShipSortMode.Oldest => (Widget ili1, Widget ili2) =>
			{
				ShipFile shipFile = (ShipFile)ili1.UserData;
				ShipFile shipFile2 = (ShipFile)ili2.UserData;
				int num = File.GetLastWriteTime(shipFile.FilePath).CompareTo(File.GetLastWriteTime(shipFile2.FilePath));
				return (num != 0) ? num : StringComparer.CurrentCulture.Compare(shipFile2.ShipName, shipFile.ShipName);
			}, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Called when a folder has been deselected.
	/// </summary>
	private void OnFolderDeselected(object? sender, WidgetEventArgs e)
	{
		if (_curLibrary != null)
		{
			foreach (ShipFile ss in _curLibrary)
			{
				OnShipRemoved(ss);
			}
			_curLibrary.ShipAdded -= OnShipAdded;
			_curLibrary.ShipRemoved -= OnShipRemoved;
			_curLibrary.Dispose();
			_curLibrary = null;
		}
		_taskQueue?.Dispose(wait: false);
		_taskQueue = null;
		_curCache?.SaveCacheFile();
		_curCache = null;
	}

	/// <summary>
	/// Called when the player clicks to open the currently-selected folder in the OS.
	/// </summary>
	private void OnOpenFolderClicked(object? sender, EventArgs e)
	{
		AbsolutePath folder = _folders.SelectedWidget?.LibraryParams.Folder;
		if (folder != null)
		{
			try
			{
				Util.ShellExecute(folder);
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(ex.Message);
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to organize the ship library.
	/// </summary>
	private static void OnOrganizeClicked(object? sender, EventArgs e)
	{
		ShipLibraryDialog.Show(ShipDialogMode.Organize);
	}

	/// <summary>
	/// Called when the Close button is clicked. If not overridden in a derived class, deactivates this WindowBox.
	/// </summary>
	protected override void OnCloseClicked(object? sender, EventArgs? args)
	{
		base.OnCloseClicked(sender, args);
		foreach (Widget widget in Children)
		{
			ImageListItem ili = (ImageListItem)widget;
			ili.IsSelected = false;
		}
	}

	/// <summary>
	/// Called when the user has changed the search filter text.
	/// </summary>
	private void OnFilterTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		foreach (Widget widget in Children)
		{
			ImageListItem ili = (ImageListItem)widget;
			ShipFile ss = (ShipFile)ili.UserData;
			ili.SelfActive = ShipMatchesFilter(ss.ShipName, s_authors.GetOrCreateValue(ss));
		}
	}

	/// <summary>
	/// Returns whether the specified ship matches the current search filter.
	/// </summary>
	private bool ShipMatchesFilter(string shipName, string author)
	{
		if (!(_filter.Text == "") && shipName.IndexOf(_filter.Text, StringComparison.CurrentCultureIgnoreCase) < 0)
		{
			return author.IndexOf(_filter.Text, StringComparison.CurrentCultureIgnoreCase) >= 0;
		}
		return true;
	}
}
