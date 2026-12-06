using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Ships;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.DragAndDrop;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.ObjectBits;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Windows;
using Steamworks;

namespace Cosmoteer.Gui;

/// <summary>
/// Allows the player to select a ship to save or load.
/// </summary>
internal class ShipLibraryDialog : DialogBase, IDisposable
{
	/// <summary>
	/// Specifies the user's response to the dialog.
	/// </summary>
	public enum DialogResponse
	{
		None,
		Confirmed,
		Canceled
	}

	private const int DEFAULT_WIDTH = 792;

	private const int DEFAULT_HEIGHT = 600;

	private static readonly Vector2 SMALL_ICON_SIZE = new Vector2(130f, 130f);

	private static readonly Vector2 LARGE_ICON_SIZE = new Vector2(265f, 265f);

	private static AbsolutePath? s_defaultFolder;

	private static ShipSortMode s_defaultSortMode = ShipSortMode.Name;

	private static string s_defaultFilter = "";

	private static float s_defaultScroll;

	private static readonly ConditionalWeakTable<ShipFile, string> s_authors = new ConditionalWeakTable<ShipFile, string>();

	private readonly ShipDialogMode _mode;

	private readonly WindowBox _window;

	private readonly LayoutBox _lowerBox;

	private readonly Halfling.Gui.Button _okayBtn;

	private readonly TextEditField _shipName;

	private readonly ListBox<ShipFolderItem> _folders;

	private readonly ListBox<ImageListItem> _shipsBox;

	private readonly Halfling.Gui.Label _emptyLbl;

	private readonly Dictionary<ShipFile, ImageListItem> _shipWidgets = new Dictionary<ShipFile, ImageListItem>();

	private readonly DropList _sortMode;

	private readonly DataBinder<SelectableButton, ShipSortMode> _sortModeBinder;

	private readonly TextEditField _filter;

	private readonly MenuToggleItem _smallIcons;

	private readonly MenuToggleItem _largeIcons;

	private readonly int _minCost;

	private readonly int _maxCost;

	private readonly bool _includeTechsCost;

	private ShipLibrary? _curLibrary;

	private ShipMetricsCache? _curCache;

	private ThreadedTaskQueue? _taskQueue;

	private readonly Dictionary<ShipFile, (int Cost, int Crew)> _shipStats = new Dictionary<ShipFile, (int, int)>();

	private string? _overrideFilename;

	private bool _updatingSelectedName;

	/// <summary>
	/// Gets the user's response to this dialog.
	/// </summary>
	public DialogResponse Response { get; private set; }

	/// <summary>
	/// Gets the filename of the selected ship to save or load.
	/// </summary>
	public string? ShipFilename
	{
		get
		{
			if (_overrideFilename != null)
			{
				return _overrideFilename;
			}
			if (_shipsBox.SelectedWidget?.UserData is ShipFile ship)
			{
				return ship.FilePath;
			}
			AbsolutePath folder = _folders.SelectedWidget?.LibraryParams.Folder;
			if (folder == null || string.IsNullOrEmpty(_shipName.Text))
			{
				return null;
			}
			return folder / (_shipName.Text + ".ship.png");
		}
	}

	/// <summary>
	/// Invoked when loading or saving a ship is canceled by the player and the dialog has been popped off the stack.
	/// </summary>
	public event EventHandler<EventArgs>? Canceled;

	/// <summary>
	/// Invoked when the user has selected a ship to save or load and clicked the okay button and the dialog has been popped off the stack.
	/// </summary>
	public event EventHandler<EventArgs>? Confirmed;

	/// <summary>
	/// Creates a new ShipLibraryDialog.
	/// </summary>
	public ShipLibraryDialog(ShipDialogMode mode, string? defaultShipName = null, int minCost = 0, int maxCost = int.MaxValue, bool includeTechsCost = false)
	{
		_mode = mode;
		_minCost = minCost;
		_maxCost = maxCost;
		_includeTechsCost = includeTechsCost;
		ToolTipBox toolTip = new ToolTipBox();
		toolTip.TooltipLabel.TextRenderer.XmlFormatting = true;
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		_window = new WindowBox();
		_window.Size = new IntVector2(792, 600);
		_window.ResizeController.MinSize = _window.Size;
		_window.BoundsProvider = RootWidget;
		_window.TitleTextProvider = GetTitleText(mode);
		_window.CloseButton.Clicked += OnCanceled;
		_window.AutoClose = false;
		_window.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_window.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		AddChild(_window);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown)
		{
			DockMode = DockMode.Right
		};
		_window.TitleBox.DockedChildren.Add(menu);
		_smallIcons = menu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("ShipLibrary/SmallIcons"), !Settings.ShipLibraryLargeIcons);
		_largeIcons = menu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("ShipLibrary/LargeIcons"), Settings.ShipLibraryLargeIcons);
		_smallIcons.Clicked += OnSmallIconsClicked;
		_largeIcons.Clicked += OnLargeIconsClicked;
		menu.AddSeparator();
		menu.AddItem(Strings.KeyString("ShipLibrary/OpenFolder"), null, OnOpenFolderClicked);
		if (GameApp.IsDeveloperMode)
		{
			if ((mode == ShipDialogMode.Load || (uint)(mode - 2) <= 1u) ? true : false)
			{
				menu.AddItem("Load From File", null, delegate
				{
					string? selectedPath = DesktopFileDialog.Open(
						"Cosmoteer Saved Ship (*.ship.png)|*.ship.png|Plain Ship File (*.ship)|*.ship", restoreDirectory: true);
					if (selectedPath != null)
					{
						_overrideFilename = selectedPath;
						OnConfirmed(null, null);
					}
				});
			}
			else if (mode == ShipDialogMode.Save)
			{
				menu.AddItem("Save To File", null, delegate
				{
					string? selectedPath = DesktopFileDialog.Save(
						"Cosmoteer Saved Ship (*.ship.png)|*.ship.png|Plain Ship File (*.ship)|*.ship", restoreDirectory: true)?.Filename;
					if (selectedPath != null)
					{
						_overrideFilename = selectedPath;
						OnConfirmed(null, null);
					}
				});
			}
		}
		_lowerBox = new LayoutBox();
		_lowerBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		_lowerBox.SelfInputActive = false;
		_lowerBox.DockMode = DockMode.Bottom;
		_lowerBox.Height = 70f;
		_lowerBox.NineSlice.Flags = NineSliceFlags.Top;
		_lowerBox.Children.BorderPadding = new Borders(0f, 0f, 10f, 10f);
		_lowerBox.DockedChildren.BorderPadding = new Borders(10f);
		_lowerBox.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		_window.DockedChildren.Add(_lowerBox);
		Halfling.Gui.Button cancelBtn = new Halfling.Gui.Button();
		cancelBtn.DockMode = DockMode.Right;
		cancelBtn.Width = 150f;
		cancelBtn.TextProvider = Strings.KeyString("Misc/Cancel");
		cancelBtn.Hotkey = Inputs.General.Cancel;
		cancelBtn.Clicked += OnCanceled;
		_lowerBox.DockedChildren.Add(cancelBtn);
		_okayBtn = new Halfling.Gui.Button(WidgetRules.Instance.OkayButton);
		_okayBtn.DockMode = DockMode.Right;
		_okayBtn.Width = 150f;
		_okayBtn.TextProvider = GetOkayBtnText(mode);
		_okayBtn.StateNormalTextRenderer.XmlFormatting = true;
		_okayBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_okayBtn.StatePressedTextRenderer.XmlFormatting = true;
		_okayBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_okayBtn.Hotkey = Inputs.General.Confirm;
		_okayBtn.SelfInputActive = false;
		_okayBtn.SelfActive = mode != ShipDialogMode.Organize;
		_okayBtn.Clicked += OnConfirmed;
		_lowerBox.DockedChildren.Add(_okayBtn);
		_shipName = new TextEditField(TextEditField.Style.SingleLine);
		_shipName.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_shipName.SelfActive = mode == ShipDialogMode.Save;
		_shipName.StateEnabledTextRenderer.FontSize = 28;
		_shipName.StateDisabledTextRenderer.FontSize = 28;
		_shipName.TextEditController.CharFilter = CharFilters.FileName;
		_shipName.MaxTextLength = 32;
		_lowerBox.AddChild(_shipName);
		_shipName.TextChanged += OnShipNameChanged;
		if (mode == ShipDialogMode.Buy && maxCost < int.MaxValue)
		{
			Halfling.Gui.Label budget = new Halfling.Gui.Label();
			budget.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			budget.TextProvider = Strings.KeyStringFmt("ShipLibrary/BudgetFmt", maxCost.ToXmlCostString());
			budget.TextRenderer.XmlFormatting = true;
			budget.TextRenderer.VAlignment = VAlignment.Top;
			_lowerBox.AddChild(budget);
		}
		if (!GameApp.IsDemo && mode != ShipDialogMode.Save && Steam.IsInitialized)
		{
			Halfling.Gui.Button browseWorkshop = new Halfling.Gui.Button
			{
				DockMode = DockMode.Left,
				Width = 250f,
				TextProvider = Strings.KeyString("ShipLibrary/BrowseWorkshop")
			};
			_lowerBox.DockedChildren.Add(browseWorkshop);
			browseWorkshop.Clicked += delegate
			{
				if (SteamUtils.IsOverlayEnabled())
				{
					SteamFriends.ActivateGameOverlayToWebPage($"http://steamcommunity.com/workshop/browse?appid={Steam.AppID}&requiredtags%5B%5D=Ships");
				}
				else
				{
					Util.ShellExecute($"steam://url/SteamWorkshopPage/{Steam.AppID}");
				}
			};
		}
		_lowerBox.SelfActive = _lowerBox.Children.Union(_lowerBox.DockedChildren).Any((Widget w) => w.SelfActive);
		WindowBox folderWindow = new WindowBox();
		folderWindow.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		folderWindow.DockMode = DockMode.Left;
		folderWindow.Width = 200f;
		folderWindow.ResizeController.InnerRectProvider = new PaddedRectProvider(folderWindow.ResizeController.InnerRectProvider, new Borders(0f, 0f, 5f, 0f));
		folderWindow.ResizeController.MinSize = new Vector2(200f, 0f);
		folderWindow.ResizeController.MaxSize = new Vector2(400f, float.MaxValue);
		folderWindow.NineSlice.Flags = NineSliceFlags.Right | NineSliceFlags.Center;
		folderWindow.TitleBox.SelfActive = false;
		folderWindow.RaiseController.SelfActive = false;
		_window.DockedChildren.Add(folderWindow);
		_folders = new ListBox<ShipFolderItem>();
		_folders.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_folders.NineSlice.Flags = NineSliceFlags.None;
		_folders.Children.BorderPadding = new Borders(5f);
		_folders.SelectionManager.WidgetSelected += OnFolderSelected;
		_folders.SelectionManager.WidgetDeselected += OnFolderDeselected;
		folderWindow.AddChild(_folders);
		if (Steam.IsInitialized)
		{
			CloudStorageDisplay cloud = new CloudStorageDisplay();
			cloud.DockMode = DockMode.Bottom;
			cloud.Height = 58f;
			cloud.Children.BorderPadding = new Borders(10f, 10f, 10f, 0f);
			folderWindow.DockedChildren.Add(cloud);
			_folders.SelectionManager.WidgetSelected += delegate
			{
				cloud.SelfActive = _folders.SelectedWidget.LibraryParams.UsesCloud;
			};
		}
		SimpleBox filterBox = new SimpleBox();
		filterBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		filterBox.NineSlice.Flags = NineSliceFlags.Bottom;
		filterBox.DockMode = DockMode.Top;
		filterBox.Height = 48f;
		filterBox.Children.BorderPadding = new Borders(10f);
		_window.DockedChildren.Add(filterBox);
		_sortMode = new DropList();
		_sortMode.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_sortMode.Right = -5f;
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
		_sortMode.SelectedWidget = _sortModeBinder.GetWidgetForData(s_defaultSortMode);
		filterBox.AddChild(_sortMode);
		_sortMode.ListBox.SelectionManager.WidgetSelected += OnSortModeChanged;
		_filter = new TextSearchField();
		_filter.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		_filter.Left = 5f;
		_filter.ToolTips.TextProvider = Strings.KeyString("ShipLibrary/SearchTip");
		_filter.Text = s_defaultFilter;
		_filter.TextChanged += OnFilterTextChanged;
		filterBox.AddChild(_filter);
		_shipsBox = new ListBox<ImageListItem>();
		_shipsBox.AnchorRect = AnchorPresets.Fill;
		_shipsBox.NineSlice.Flags = NineSliceFlags.None;
		_shipsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_shipsBox.Children.BorderPadding = new Borders(10f);
		_shipsBox.Children.WidgetPadding = new Vector2(5f, 5f);
		_shipsBox.SelectionManager.WidgetSelected += OnSelectedShipChanged;
		_shipsBox.VerticalScrollBar.ValueChanged += OnScrollChanged;
		_window.AddChild(_shipsBox);
		_emptyLbl = new Halfling.Gui.Label();
		_emptyLbl.PercentileRect = new Rect(10f, 0f, 80f, 100f);
		_emptyLbl.SelfActive = false;
		_window.AddChild(_emptyLbl);
		if (includeTechsCost)
		{
			Halfling.Gui.Label techCostLbl = new Halfling.Gui.Label();
			techCostLbl.DockMode = DockMode.Bottom;
			techCostLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			techCostLbl.TextProvider = Strings.KeyString("ShipLibrary/TechCostsAdded");
			techCostLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
			techCostLbl.TextRenderer.VAlignment = VAlignment.Bottom;
			_shipsBox.DockedChildren.Add(techCostLbl);
		}
		foreach (ShipLibrary.Params library in ShipLibrary.Libraries)
		{
			if (!library.ShowInLibrary || (!library.AllowModifications && mode == ShipDialogMode.Save))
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
		if (defaultShipName != null)
		{
			_shipName.MaxTextLength = int.MaxValue;
			_shipName.Text = defaultShipName;
			SelectShipWithName(defaultShipName);
		}
		WidgetRules.AddDialogTweens(this, _window);
		WidgetRules.AddBlur(_window);
	}

	/// <summary>
	/// Stops the ship library threads.
	/// </summary>
	public void Dispose()
	{
		_shipsBox.SelectedWidget = null;
		foreach (ShipFolderItem fi in _folders.Children)
		{
			fi.Dispose();
		}
		foreach (ImageListItem ili in _shipsBox.Children)
		{
			ili.ImageSprite.Texture?.Dispose();
		}
		_taskQueue?.Dispose(wait: false);
		_curLibrary?.Dispose();
		_curCache?.SaveCacheFile();
	}

	/// <summary>
	/// Shows a ShipLibraryDialog in the specified mode to the user.
	/// </summary>
	/// <returns>The filename of the ship selected by the user, or null if no ship was selected.</returns>
	public static async Task<string?> Show(ShipDialogMode mode, string? defaultShipName = null, int minCost = 0, int maxCost = int.MaxValue, bool includeTechsCost = false)
	{
		ShipLibraryDialog sd = new ShipLibraryDialog(mode, defaultShipName, minCost, maxCost, includeTechsCost);
		await App.Director.PushState(sd);
		if (!sd.RootWidget.IsRenderingActive)
		{
			sd.Dispose();
		}
		else
		{
			sd.RootWidget.RenderingDeactivated += delegate
			{
				sd.Dispose();
			};
		}
		return (sd.Response == DialogResponse.Confirmed) ? sd.ShipFilename : null;
	}

	/// <summary>
	/// Called soon after this state becomes the top state in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void ActivatedDelayed()
	{
		base.ActivatedDelayed();
		App.Window.DragEnter += OnDragEnter;
		App.Window.DragDrop += OnDragDrop;
	}

	/// <summary>
	/// Called soon after this state loses its top position in the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void DeactivatedDelayed()
	{
		base.DeactivatedDelayed();
		App.Window.DragEnter -= OnDragEnter;
		App.Window.DragDrop -= OnDragDrop;
	}

	/// <summary>
	/// Called when the user drags a ship into the library.
	/// </summary>
	private void OnDragEnter(object? sender, Halfling.Windows.DragEventArgs e)
	{
		e.Accept = e.Text != null && _curLibrary?.Folder != null && _curLibrary.Parameters.AllowModifications;
	}

	/// <summary>
	/// Called when the user drops a ship into the library.
	/// </summary>
	private async void OnDragDrop(object? sender, Halfling.Windows.DragEventArgs e)
	{
		if (e.Text == null || _curLibrary?.Folder == null || !_curLibrary.Parameters.AllowModifications)
		{
			e.Accept = false;
			return;
		}
		e.Accept = true;
		try
		{
			await using MemoryStream ms = new MemoryStream();
			await Util.DownloadFileAsync(Ship.FixShipDownloadURL(e.Text), ms);
			ms.Position = 0L;
			string shipName;
			if (e.Text.EndsWith(".ship.png", StringComparison.OrdinalIgnoreCase))
			{
				shipName = Ship.GetNameFromFilename(e.Text);
			}
			else
			{
				OBNode obNode;
				using (TextureData data = TextureData.LoadFrom(ms))
				{
					obNode = Ship.LoadOBNode(data);
				}
				if (obNode.ContainsChild("Name"))
				{
					shipName = App.ObjectBitsSerializer.ReadFromPath<string>(obNode, "Name");
				}
				else
				{
					shipName = await TwoButtonTextEntryDialog.Show(Strings.GetText("ShipLibrary/ImportCustomName"), Path.GetFileNameWithoutExtension(e.Text), null, null, FilePath.IsValidFileName);
					if (shipName == null)
					{
						return;
					}
				}
			}
			string path = ShipFile.ResolveImportDestination(string.Concat(_curLibrary.Folder / shipName, ".ship.png"));
			bool flag = !File.Exists(path);
			bool flag2 = flag;
			if (!flag2)
			{
				flag2 = await TwoButtonDialog.Show(Strings.GetText("ShipLibrary/ConfirmOverwrite")) == TwoButtonDialog.DialogResponse.Option1;
			}
			if (flag2)
			{
				ms.Position = 0L;
				using BinaryReader reader = new BinaryReader(ms);
				File.WriteAllBytes(path, reader.ReadBytes((int)ms.Length));
			}
		}
		catch (Exception ex)
		{
			OneButtonDialog.Show(Strings.FormatText("ShipLibrary/ImportError", ex.Message));
		}
	}

	/// <summary>
	/// Called when a folder has been selected.
	/// </summary>
	private void OnFolderSelected(object? sender, WidgetEventArgs e)
	{
		_lowerBox.SelfInputActive = true;
		ShipLibrary.Params p = _folders.SelectedWidget.LibraryParams;
		if (p.Folder != null)
		{
			_curLibrary = new ShipLibrary(p);
			_curLibrary.ShipAdded += OnShipAdded;
			_curLibrary.ShipRemoved += OnShipRemoved;
			_curCache = new ShipMetricsCache(_curLibrary.Folder);
			s_defaultFolder = _curLibrary.Parameters.Folder;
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
		else
		{
			_emptyLbl.SelfActive = true;
			if (p.VirtualSubFolders != null && p.VirtualSubFolders.Count > 0)
			{
				_emptyLbl.TextProvider = Strings.KeyString("ShipLibrary/FolderEmptyHasSubfolders");
			}
			else
			{
				_emptyLbl.TextProvider = Strings.KeyString("ShipLibrary/FolderEmpty");
			}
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
				_curCache.GetShipMetrics(ss.FilePath.Filename, out int _, out cost, out int techsCost, out crew, out author, out description);
				if (_includeTechsCost)
				{
					cost += techsCost;
				}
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
		ili.Size = (Settings.ShipLibraryLargeIcons ? LARGE_ICON_SIZE : SMALL_ICON_SIZE);
		ili.Text = ss.ShipName;
		ili.SelfActive = ShipMatchesFilter(ss.ShipName, author);
		ili.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		ili.StateNormalTextRenderer.HAlignment = HAlignment.Center;
		ili.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		ili.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
		ili.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		ili.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
		ili.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		ili.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
		ili.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		ili.StatePressedTextRenderer.HAlignment = HAlignment.Center;
		ili.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		ili.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
		ili.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		ili.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
		ili.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		ili.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
		ili.SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		ili.SelectedTextRenderer.HAlignment = HAlignment.Center;
		ili.SelectedTextRenderer.VAlignment = VAlignment.Bottom;
		ili.SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
		ili.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		ili.ImageSprite.CopySpriteFrom(icon);
		ili.DoubleClicked += OnConfirmed;
		if (!string.IsNullOrWhiteSpace(author) || !string.IsNullOrWhiteSpace(description))
		{
			StringBuilder sb;
			using (TempStringBuilder.Alloc(out sb))
			{
				if (!string.IsNullOrWhiteSpace(description))
				{
					sb.Append(Strings.FormatText("ShipLibrary/DescriptionFmt", StringTools.EscapeForXml(description)));
				}
				if (!string.IsNullOrWhiteSpace(author))
				{
					if (sb.Length > 0)
					{
						sb.Append("\n\n");
					}
					sb.Append(Strings.FormatText("ShipLibrary/AuthorFmt", StringTools.EscapeForXml(author)));
				}
				ili.ToolTips.Text = sb.ToString();
			}
		}
		if (_curLibrary.Parameters.AllowModifications)
		{
			ili.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ili.IsSelected = true;
				Halfling.Gui.ContextMenu contextMenu = new Halfling.Gui.ContextMenu();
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
						_shipName.Text = "";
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
				contextMenu.ShowNearCursor(this);
			}, WidgetRules.Instance.RightClickCursor);
			WidgetDragAndDropSource dndSource = new WidgetDragAndDropSource(ss);
			dndSource.ColorScaleWhileDragging = new Color(1f, 1f, 1f, 0.25f);
			dndSource.DragWidget = new Image(ili.ImageSprite)
			{
				Size = new Vector2(64f, 64f)
			};
			ili.Components.Add(dndSource);
		}
		WidgetTextRenderer costAndCrew = new WidgetTextRenderer(ili.StateNormalNineSlice);
		costAndCrew.CopySettingsFrom(Halfling.Gui.Label.Default.TextRenderer);
		costAndCrew.Text = $"{cost.ToXmlCostString(_minCost, _maxCost)}\n{Strings.KeyStringFmt("ShipLibrary/CrewCountFmt", crew)}";
		costAndCrew.Font = WidgetRules.Instance.ShadowFont;
		costAndCrew.Padding = new Borders(3f);
		costAndCrew.XmlFormatting = true;
		costAndCrew.HAlignment = HAlignment.Left;
		costAndCrew.VAlignment = VAlignment.Top;
		costAndCrew.FontSize = 14;
		ili.Components.Add(costAndCrew);
		_shipStats.Add(ss, (cost, crew));
		_shipsBox.Children.Insert(_GetInsertIndex(), ili);
		int _GetInsertIndex()
		{
			Comparison<ImageListItem> comp = GetSortFunction();
			for (int i = 0; i < _shipsBox.Children.Count; i++)
			{
				if (comp(ili, _shipsBox.Children[i]) < 0)
				{
					return i;
				}
			}
			return _shipsBox.Children.Count;
		}
	}

	/// <summary>
	/// Called when a ship is removed from the current folder.
	/// </summary>
	private void OnShipRemoved(ShipFile ss)
	{
		ImageListItem ili = _shipWidgets[ss];
		if (ili.IsSelected)
		{
			_shipName.Text = "";
		}
		_shipWidgets.Remove(ss);
		if (ili.Parent != null)
		{
			_shipsBox.Children.Remove(ili);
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
		td.Resize(256, 256, ResizeMode.Stretch);
		if (ttq.IsAborting)
		{
			throw new TaskCanceledException();
		}
		return App.Graphics.Textures.Create(td, TextureSampleMode.Point);
	}

	/// <summary>
	/// Returns the current sort function to use.
	/// </summary>
	private Comparison<ImageListItem> GetSortFunction()
	{
		return _sortModeBinder.GetDataForWidget(_sortMode.SelectedWidget) switch
		{
			ShipSortMode.Name => (Comparison<ImageListItem>)((ImageListItem ili1, ImageListItem ili2) =>
			{
				ShipFile shipFile = (ShipFile)ili1.UserData;
				ShipFile shipFile2 = (ShipFile)ili2.UserData;
				return StringComparer.CurrentCulture.Compare(shipFile.ShipName, shipFile2.ShipName);
			}), 
			ShipSortMode.CostLow => (ImageListItem ili1, ImageListItem ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Cost;
				int item2 = _shipStats[key2].Cost;
				return item.CompareTo(item2);
			}, 
			ShipSortMode.CostHigh => (ImageListItem ili1, ImageListItem ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Cost;
				int item2 = _shipStats[key2].Cost;
				return item2.CompareTo(item);
			}, 
			ShipSortMode.CrewLeast => (ImageListItem ili1, ImageListItem ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Crew;
				int item2 = _shipStats[key2].Crew;
				return item.CompareTo(item2);
			}, 
			ShipSortMode.CrewMost => (ImageListItem ili1, ImageListItem ili2) =>
			{
				ShipFile key = (ShipFile)ili1.UserData;
				ShipFile key2 = (ShipFile)ili2.UserData;
				int item = _shipStats[key].Crew;
				int item2 = _shipStats[key2].Crew;
				return item2.CompareTo(item);
			}, 
			ShipSortMode.Newest => (ImageListItem ili1, ImageListItem ili2) =>
			{
				ShipFile shipFile = (ShipFile)ili1.UserData;
				ShipFile shipFile2 = (ShipFile)ili2.UserData;
				int num = File.GetLastWriteTime(shipFile2.FilePath).CompareTo(File.GetLastWriteTime(shipFile.FilePath));
				return (num != 0) ? num : StringComparer.CurrentCulture.Compare(shipFile.ShipName, shipFile2.ShipName);
			}, 
			ShipSortMode.Oldest => (ImageListItem ili1, ImageListItem ili2) =>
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
		_lowerBox.SelfInputActive = false;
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
		if (_mode != ShipDialogMode.Save)
		{
			_shipName.Text = "";
		}
	}

	/// <summary>
	/// Called when a ship has been selected.
	/// </summary>
	private void OnSelectedShipChanged(object? sender, WidgetEventArgs e)
	{
		_shipName.MaxTextLength = int.MaxValue;
		string newName = _shipsBox.SelectedWidget?.Text ?? "";
		_updatingSelectedName = true;
		try
		{
			_shipName.Text = newName;
		}
		finally
		{
			_updatingSelectedName = false;
		}
		UpdateConfirmButton();
	}

	/// <summary>
	/// Called when the name typed into the ship name box is changed.
	/// </summary>
	private void OnShipNameChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		_shipName.MaxTextLength = ((_shipName.Text.Length <= 32) ? 32 : int.MaxValue);
		if (!_updatingSelectedName)
		{
			SelectShipWithName(_shipName.Text);
			UpdateConfirmButton();
		}
	}

	private void UpdateConfirmButton()
	{
		ShipFile? ship = _shipsBox.SelectedWidget?.UserData as ShipFile;
		if (_mode != ShipDialogMode.Save)
		{
			if (ship != null && _shipStats.TryGetValue(ship, out var stats))
			{
				int cost = stats.Cost;
				_okayBtn.SelfInputActive = cost >= _minCost && cost <= _maxCost;
				if (_mode == ShipDialogMode.Buy)
				{
					_okayBtn.Text = GetOkayBtnText(_mode)?.ToString() + "\n" + cost.ToXmlCostString(_minCost, _maxCost);
				}
				else
				{
					_okayBtn.TextProvider = GetOkayBtnText(_mode);
				}
			}
			else
			{
				_okayBtn.SelfInputActive = false;
				_okayBtn.TextProvider = GetOkayBtnText(_mode);
			}
		}
		else
		{
			_okayBtn.SelfInputActive = ship != null || _shipName.Text.Length > 0;
		}
	}

	/// <summary>
	/// Called when the player changes the ship sort mode.
	/// </summary>
	private void OnSortModeChanged(object? sender, WidgetEventArgs e)
	{
		_shipsBox.Children.Sort(GetSortFunction());
		s_defaultSortMode = _sortModeBinder.GetDataForWidget(_sortMode.SelectedWidget);
	}

	/// <summary>
	/// Called when the player scrolls the ships list.
	/// </summary>
	private void OnScrollChanged(object? sender, ValueChangedEventArgs<float> e)
	{
		s_defaultScroll = _shipsBox.VerticalScrollBar.Value;
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		ShipFolderItem defaultFolder = GetFolderMatchingPath(s_defaultFolder, expandTree: true) ?? _folders.Children[0];
		defaultFolder.IsSelected = true;
		_window.Location = RootWidget.ScreenRect.Center - _window.Size / 2f;
		AddOneTimePreInputOrDrawCallback(delegate
		{
			_shipsBox.VerticalScrollBar.Value = s_defaultScroll;
		}, int.MaxValue);
	}

	/// <summary>
	/// Returns the ShipFolderItem matching the specified path.
	/// </summary>
	private ShipFolderItem? GetFolderMatchingPath(AbsolutePath? path, bool expandTree)
	{
		if (!Directory.Exists(path))
		{
			return null;
		}
		return _GetFolderMatchingPath(_folders.Children);
		ShipFolderItem? _GetFolderMatchingPath(IEnumerable<ShipFolderItem> folders)
		{
			foreach (ShipFolderItem folder in folders)
			{
				if (folder.LibraryParams.Folder == path)
				{
					return folder;
				}
				if (expandTree && folder.LibraryParams.Folder != null && path.IsSubPathOf(folder.LibraryParams.Folder))
				{
					folder.ShowToggle.IsSelected = true;
					return _GetFolderMatchingPath(folder.Children);
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Called when the user cancels loading or saving a ship.
	/// </summary>
	private void OnCanceled(object? sender, EventArgs e)
	{
		Response = DialogResponse.Canceled;
		App.Director.PopState(this);
		Canceled?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the user confirms the selected ship to load or save.
	/// </summary>
	private async void OnConfirmed(object? sender, EventArgs? e)
	{
		if ((!_okayBtn.SelfInputActive || !_okayBtn.SelfActive) && _overrideFilename == null)
		{
			return;
		}
		string? filename = ShipFilename;
		if (filename == null)
		{
			return;
		}
		bool flag = _mode != ShipDialogMode.Save || !File.Exists(filename);
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("ShipLibrary/ConfirmOverwrite")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			_overrideFilename = filename;
			Response = DialogResponse.Confirmed;
			App.Director.PopState(this);
			Confirmed?.Invoke(this, EventArgs.Empty);
		}
		if (_mode != ShipDialogMode.PlayTest)
		{
			return;
		}
		Ship ship = Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, !Inputs.CreativeMode.SpawnNotReady, builtByPlayer: true);
		if (ship != null)
		{
			bool flag3 = ship.UpdateBlueprintValidity();
			bool flag4 = flag3;
			if (!flag4)
			{
				flag4 = await TwoButtonDialog.Show(Strings.GetText("CreativeMode/IllegalShipWarning")) == TwoButtonDialog.DialogResponse.Option1;
			}
			if (flag4)
			{
				CreativeInit init = new CreativeInit(null, 0, SimGenerationFlags.None, App.Rand.UInt64());
				GameRoot game = init.CreateGame(SPManager.Create);
				game.Sim.Ships.Add(ship);
				game.Sim.PlayerInput.SelectShip(ship);
				App.Director.PushState(game);
			}
		}
	}

	/// <summary>
	/// Returns the title bar text to display for the specified mode.
	/// </summary>
	private static ITextProvider GetTitleText(ShipDialogMode mode)
	{
		switch (mode)
		{
		case ShipDialogMode.Load:
			return Strings.KeyString("ShipLibrary/TitleLoad");
		case ShipDialogMode.Save:
			return Strings.KeyString("ShipLibrary/TitleSave");
		case ShipDialogMode.Buy:
			return Strings.KeyString("ShipLibrary/TitleBuy");
		case ShipDialogMode.PlayTest:
		case ShipDialogMode.Organize:
			return Strings.KeyString("ShipLibrary/TitleLibrary");
		default:
			throw new NotSupportedException($"ShipDialogMode '{mode}' is not supported.");
		}
	}

	/// <summary>
	/// Returns the text to display on the okay button for the specified mode.
	/// </summary>
	private static ITextProvider? GetOkayBtnText(ShipDialogMode mode)
	{
		return mode switch
		{
			ShipDialogMode.Load => (ITextProvider?)Strings.KeyString("ShipLibrary/OkayLoad"), 
			ShipDialogMode.Save => Strings.KeyString("ShipLibrary/OkaySave"), 
			ShipDialogMode.Buy => Strings.KeyString("ShipLibrary/OkayBuy"), 
			ShipDialogMode.PlayTest => Strings.KeyString("ShipLibrary/OkayPlaytest"), 
			ShipDialogMode.Organize => null, 
			_ => throw new NotSupportedException($"ShipDialogMode '{mode}' is not supported."), 
		};
	}

	/// <summary>
	/// Selects the ship with the specified name, or clears the selection if no such ship was found.
	/// </summary>
	private void SelectShipWithName(string name)
	{
		if (_shipsBox.SelectedWidget?.Text == name)
		{
			return;
		}
		ImageListItem? alternate = null;
		foreach (ImageListItem item in _shipsBox.Children)
		{
			if (item.Text == name)
			{
				_shipsBox.SelectedWidget = item;
				return;
			}
			if (alternate == null && item.Text.Equals(name, StringComparison.CurrentCultureIgnoreCase))
			{
				alternate = item;
			}
		}
		_shipsBox.SelectedWidget = alternate;
	}

	/// <summary>
	/// Called when the user has changed the search filter text.
	/// </summary>
	private void OnFilterTextChanged(object? sender, ValueChangedEventArgs<string> e)
	{
		s_defaultFilter = _filter.Text;
		foreach (ImageListItem ili in _shipsBox.Children)
		{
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

	/// <summary>
	/// Called when the player clicks to view ships as small icons.
	/// </summary>
	private void OnSmallIconsClicked(object? sender, EventArgs e)
	{
		Settings.ShipLibraryLargeIcons = false;
		_smallIcons.IsSelected = true;
		_largeIcons.IsSelected = false;
		foreach (ImageListItem ili in _shipsBox.Children)
		{
			ili.Size = SMALL_ICON_SIZE;
		}
	}

	/// <summary>
	/// Called when the player clicks to view ships as large icons.
	/// </summary>
	/// <param name="sender"></param>
	/// <param name="e"></param>
	private void OnLargeIconsClicked(object? sender, EventArgs e)
	{
		Settings.ShipLibraryLargeIcons = true;
		_smallIcons.IsSelected = false;
		_largeIcons.IsSelected = true;
		foreach (ImageListItem ili in _shipsBox.Children)
		{
			ili.Size = LARGE_ICON_SIZE;
		}
	}

	/// <summary>
	/// Called when the player clicks to open the folder.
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
}
