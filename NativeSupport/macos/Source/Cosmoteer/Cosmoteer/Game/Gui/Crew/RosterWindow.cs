using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Crew;

/// <summary>
/// Displays a roster of all the crew on a ship.
/// </summary>
internal class RosterWindow : WindowBox
{
	/// <summary>
	/// Represents a single crew on a ship.
	/// </summary>
	private class CrewItem : ListItem
	{
		public const int HEIGHT = 48;

		private const int ICON_SIZE = 40;

		private readonly RosterWindow _window;

		private readonly WidgetTextRenderer _roleName;

		private readonly WidgetTextRenderer _taskName;

		private readonly Image _favorite;

		/// <summary>
		/// Gets the crew represented by this item.
		/// </summary>
		public CrewSoul Crew { get; private set; }

		/// <summary>
		/// Creates a CrewItem for the specified crew.
		/// </summary>
		public CrewItem(RosterWindow window, CrewSoul crew)
		{
			if (window == null)
			{
				throw new ArgumentNullException("window");
			}
			if (crew == null)
			{
				throw new ArgumentNullException("crew");
			}
			_window = window;
			StateNormalNineSlice.Flags = NineSliceFlags.None;
			Height = 48f;
			PercentileWidth = 100f;
			StateNormalTextRenderer.Padding = new Borders(50f, 5f, 0f, 0f);
			StateHighlightedTextRenderer.Padding = new Borders(50f, 5f, 0f, 0f);
			StatePressedTextRenderer.Padding = new Borders(50f, 5f, 0f, 0f);
			StateDisabledTextRenderer.Padding = new Borders(50f, 5f, 0f, 0f);
			SelectedTextRenderer.Padding = new Borders(50f, 5f, 0f, 0f);
			StateNormalTextRenderer.VAlignment = VAlignment.Top;
			StateHighlightedTextRenderer.VAlignment = VAlignment.Top;
			StatePressedTextRenderer.VAlignment = VAlignment.Top;
			StateDisabledTextRenderer.VAlignment = VAlignment.Top;
			SelectedTextRenderer.VAlignment = VAlignment.Top;
			SelectionController.EnableSelect = false;
			SelectionController.EnableDeselect = false;
			_roleName = new WidgetTextRenderer(StateNormalTextRenderer.RectProvider);
			_roleName.CopySettingsFrom(StateNormalTextRenderer);
			_roleName.FontSize = 14;
			_roleName.HAlignment = HAlignment.Right;
			_roleName.VAlignment = VAlignment.Top;
			_roleName.Padding = new Borders(0f, 9f, 10f, 0f);
			Components.Insert(Components.IndexOf(StateNormalTextRenderer), _roleName);
			_taskName = new WidgetTextRenderer(StateNormalTextRenderer.RectProvider);
			_taskName.CopySettingsFrom(StateNormalTextRenderer);
			_taskName.FontSize = 14;
			_taskName.Color = new Color(0.75f, 0.75f, 0.75f);
			_taskName.HAlignment = HAlignment.Left;
			_taskName.VAlignment = VAlignment.Bottom;
			_taskName.Padding = new Borders(50f, 0f, 10f, 5f);
			_taskName.XmlFormatting = true;
			Components.Insert(Components.IndexOf(StateNormalTextRenderer), _taskName);
			ISprite favoriteSprite = window.Rules.FavoriteSprite;
			_favorite = new Image(favoriteSprite);
			_favorite.Rect = new Rect(0f, 0f, favoriteSprite.Size.X, favoriteSprite.Size.Y);
			Components.Insert(Components.IndexOf(_roleName), new WidgetSingleChild<Image>(this, _favorite));
			Clicked += OnClicked;
			DoubleClicked += OnEditClicked;
			ConfigureAltClick(Inputs.General.UIAltClick, OnRightClicked);
			ConfigureAltClick(Inputs.General.UIFocusClick, OnFocusClicked, WidgetRules.Instance.RightClickCursor);
			Update(crew);
		}

		/// <summary>
		/// Should be called every frame while displayed to update the state of this widget.
		/// </summary>
		[MemberNotNull("Crew")]
		public void Update(CrewSoul crew)
		{
			if (crew == null)
			{
				throw new ArgumentNullException("crew");
			}
			Crew = crew;
			Text = crew.Name;
			IsSelected = _window.Game.Gui.ShipGui.CrewToolbox.IsSelectCrewStateActive && _window._selectCrewState.SelectedCrew.Contains(crew);
			_roleName.Text = crew.Role?.Name ?? "";
			_roleName.Color = SelectCrewState.GetReadableTextColor(crew.Role?.Color.Displayed ?? Color.White);
			Job job = crew.Job;
			if (job != null)
			{
				_taskName.Text = StringTools.EscapeForXml(job.GetJobName(crew));
			}
			else
			{
				_taskName.Text = Strings.GetText("Jobs/Idle");
			}
			_favorite.SelfActive = crew.IsFavorite;
		}

		/// <summary>
		/// Should be called every frame to draw the icon for the crew.
		/// </summary>
		public void GetQuad(out CrewQuadCombined quad)
		{
			Rect sr = ScreenRect;
			Rect r = new Rect(sr.Left + 5f, sr.Top + 4f, 40f, 40f);
			Crew.Form.GetQuad(out quad);
			Vector2 center = r.Center;
			quad.V1.Center = center;
			quad.V2.Center = center;
			quad.V3.Center = center;
			quad.V4.Center = center;
			quad.V1.FromOffset = Vector3.Zero;
			quad.V2.FromOffset = Vector3.Zero;
			quad.V3.FromOffset = Vector3.Zero;
			quad.V4.FromOffset = Vector3.Zero;
			quad.V1.VertexOffset = (r.TopRightCorner - center) * 1.5f;
			quad.V2.VertexOffset = (r.BottomRightCorner - center) * 1.5f;
			quad.V3.VertexOffset = (r.TopLeftCorner - center) * 1.5f;
			quad.V4.VertexOffset = (r.BottomLeftCorner - center) * 1.5f;
		}

		/// <summary>
		/// Called when this widget is clicked.
		/// </summary>
		private void OnClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship == null)
			{
				return;
			}
			_window.Game.Gui.ShipGui.CrewToolbox.IsSelectCrewStateActive = true;
			if ((bool)Inputs.Crew.AddToSelection)
			{
				if (!_window._selectCrewState.SelectedCrew.Add(Crew))
				{
					_window._selectCrewState.SelectedCrew.Remove(Crew);
				}
			}
			else if ((bool)Inputs.Crew.SelectRange && _window._lastCrewClicked != null)
			{
				using TempList<CrewSoul> list = TempList<CrewSoul>.Alloc();
				_window.GetCrewToShow(ship, list);
				int startIndex = list.IndexOf(_window._lastCrewClicked);
				int endIndex = list.IndexOf(Crew);
				if (startIndex >= 0 && endIndex >= 0)
				{
					if (startIndex > endIndex)
					{
						Util.Swap(ref startIndex, ref endIndex);
					}
					for (int i = startIndex; i <= endIndex; i++)
					{
						_window._selectCrewState.SelectedCrew.Add(list[i]);
					}
				}
			}
			else
			{
				_window._selectCrewState.SelectedCrew.Clear();
				_window._selectCrewState.SelectedCrew.Add(Crew);
			}
			_window._lastCrewClicked = Crew;
		}

		/// <summary>
		/// Called when the player right-clicks on this item.
		/// </summary>
		private void OnRightClicked(object? sender, EventArgs e)
		{
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				Halfling.Gui.ContextMenu menu = new Halfling.Gui.ContextMenu();
				Halfling.Gui.MenuItem editItem = menu.AddItem(Strings.KeyString("Roster/CustomizeCrew"), null, OnEditClicked);
				editItem.SelfInputActive = CrewEditWindow.GetOpenWindowCount(_window.Game) < 3;
				if (_window.Sim.Mode.AllowRemoveCrew(ship, automatic: false, out var _))
				{
					Halfling.Gui.MenuItem remove = menu.AddItem(Strings.KeyString("Roster/RemoveCrew"), null, OnRemoveClicked);
					remove.SelfInputActive = _window.Sim.Mode.GetConstructionLegality(ship) == ConstructionLegality.Legal;
				}
				menu.AddSeparator();
				menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("Roster/Favorite"), Crew.IsFavorite, null, delegate
				{
					_window.Game.NetManager.EnqueueInput(new MPSetCrewFavoriteInput(Crew, !Crew.IsFavorite));
				});
				menu.ShowNearCursor(Root);
				_window._selectCrewState.SelectedCrew.Clear();
				_window._selectCrewState.SelectedCrew.Add(Crew);
			}
		}

		/// <summary>
		/// Called when the player clicks to remove this crew.
		/// </summary>
		private async void OnRemoveClicked(object? sender, EventArgs e)
		{
			if (await TwoButtonDialog.Show(Strings.FormatText("Roster/RemoveCrewConfirmFmt", Crew.Name)) == TwoButtonDialog.DialogResponse.Option2)
			{
				return;
			}
			Ship ship = _window.Sim.PlayerInput.GetSingleSelectedShip();
			if (ship == null)
			{
				return;
			}
			using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
			sui.CrewIDsToFire.Add(Crew.UniqueID);
			_window.Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.ManualCrewUpdate));
		}

		/// <summary>
		/// Called when the player clicks to edit this crew.
		/// </summary>
		private void OnEditClicked(object? sender, EventArgs e)
		{
			if (CrewEditWindow.GetOpenWindowCount(_window.Game) < 3)
			{
				CrewEditWindow.OpenWindow(_window.Game, Crew);
			}
		}

		/// <summary>
		/// Called when the player clicks to focus on the crew that this item represents.
		/// </summary>
		private void OnFocusClicked(object? sender, EventArgs e)
		{
			_window.Sim.Camera.ViewController.FocusOn(Crew.Form, Inputs.Game.AppendSelection, playSound: true);
		}
	}

	/// <summary>
	/// Specifies how the crew will be sorted.
	/// </summary>
	private enum SortMode
	{
		Name,
		Favorite,
		Role,
		Job
	}

	private static readonly List<CopiedCrew> s_copiedCrew = new List<CopiedCrew>();

	private readonly SelectCrewState _selectCrewState;

	private readonly Halfling.Gui.Label _crewCountLbl;

	private readonly Halfling.Gui.Label _constructBedsLbl;

	private readonly ScrollBox _crewList;

	private readonly Widget _crewListHeightWidget;

	private readonly TextSearchField _search;

	private readonly DropList _sortMode;

	private readonly DataBinder<SelectableButton, SortMode> _sortModeBinder;

	private readonly DropButton _filtersDropper;

	private readonly LayoutBox _filtersBox;

	private readonly ToggleButton _filterFavorite;

	private readonly ToggleButton _filterSelected;

	private readonly ToggleButton _filterActive;

	private readonly ToggleButton _filterIdle;

	private readonly ToggleButton _filterOnBoard;

	private readonly ToggleButton _filterOffBoard;

	private readonly List<ToggleButton> _roleFilters = new List<ToggleButton>();

	private readonly Halfling.Gui.Button _clearFiltersBtn;

	private CrewSoul? _scrollTo;

	private CrewSoul? _lastCrewClicked;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the SimRoot.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the crew gui rules.
	/// </summary>
	public CrewGuiRules Rules => Game.Rules.GameGui.Crew;

	/// <summary>
	/// Creates the RosterWindow.
	/// </summary>
	public RosterWindow(GameRoot game, SelectCrewState selectCrewState)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (selectCrewState == null)
		{
			throw new ArgumentNullException("selectCrewState");
		}
		Game = game;
		_selectCrewState = selectCrewState;
		selectCrewState.CrewSelected += OnCrewSelected;
		TitleTextProvider = Strings.KeyString("Roster/Title");
		Rect = Rect.FromEdges(20f, game.Gui.MenuBar.ScreenRect.Bottom + 20f, 420f, game.Gui.ShipGui.CrewButton.ScreenRect.Top - 20f);
		ResizeController.MinSize = new Vector2(400f, 300f);
		ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_constructBedsLbl = new Halfling.Gui.Label();
		_constructBedsLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		_constructBedsLbl.DockMode = DockMode.Bottom;
		_constructBedsLbl.TextProvider = Strings.KeyString("Roster/ConstructBeds");
		_constructBedsLbl.TextRenderer.FontSize = 14;
		_constructBedsLbl.TextRenderer.Padding = new Borders(5f, 0f, 5f, 5f);
		_constructBedsLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		DockedChildren.Add(_constructBedsLbl);
		_crewCountLbl = new Halfling.Gui.Label();
		_crewCountLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		_crewCountLbl.DockMode = DockMode.Bottom;
		_crewCountLbl.TextRenderer.Padding = new Borders(5f);
		_crewCountLbl.TextRenderer.XmlFormatting = true;
		DockedChildren.Add(_crewCountLbl);
		_crewList = new ScrollBox();
		_crewList.NineSlice.Flags = NineSliceFlags.Bottom;
		_crewList.AnchorRect = AnchorPresets.Fill;
		_crewList.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		_crewList.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_crewList.VerticalScrollBar.ValueChanged += delegate
		{
			UpdateCrewList(out var _);
		};
		_crewList.AddChild(_crewListHeightWidget = new Widget());
		_crewList.Components.Add(new WidgetDelegatedRenderer(OnRenderCrewIcons, _crewList));
		AddChild(_crewList);
		SimpleBox sortFilterBox = new SimpleBox();
		sortFilterBox.NineSlice.Flags = NineSliceFlags.None;
		sortFilterBox.DockMode = DockMode.Top;
		sortFilterBox.Height = 32f;
		DockedChildren.Add(sortFilterBox);
		_sortMode = new DropList();
		_sortMode.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_sortMode.ToolTips.TextProvider = Strings.KeyString("Roster/SortTip");
		_sortMode.StateNormalTextRenderer.XmlFormatting = true;
		_sortMode.StateHighlightedTextRenderer.XmlFormatting = true;
		_sortMode.StatePressedTextRenderer.XmlFormatting = true;
		_sortMode.StateDisabledTextRenderer.XmlFormatting = true;
		_sortModeBinder = _sortMode.ListBox.Children.BindToData((SortMode[])Enum.GetValues(typeof(SortMode)), (SortMode ssm) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = Strings.KeyString("Roster/SortMode/" + ssm);
			listItem.StateNormalTextRenderer.XmlFormatting = true;
			listItem.StateHighlightedTextRenderer.XmlFormatting = true;
			listItem.StatePressedTextRenderer.XmlFormatting = true;
			listItem.StateDisabledTextRenderer.XmlFormatting = true;
			listItem.SelectedTextRenderer.XmlFormatting = true;
			return listItem;
		});
		_sortMode.SelectedWidget = _sortModeBinder.GetWidgetForData(SortMode.Name);
		sortFilterBox.AddChild(_sortMode);
		_filtersDropper = new DropButton();
		_filtersDropper.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		_filtersDropper.StateNormalTextRenderer.XmlFormatting = true;
		_filtersDropper.StateHighlightedTextRenderer.XmlFormatting = true;
		_filtersDropper.StatePressedTextRenderer.XmlFormatting = true;
		_filtersDropper.StateDisabledTextRenderer.XmlFormatting = true;
		sortFilterBox.AddChild(_filtersDropper);
		_filtersBox = new LayoutBox();
		_filtersBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		_filtersBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		WidgetRules.AddBlur(_filtersBox);
		_filtersDropper.DropTargetController.DropTarget = _filtersBox;
		_filterFavorite = new MenuToggleItem(ToggleButton.Style.Check);
		_filterFavorite.TextProvider = Strings.KeyString("Roster/FilterFavorite");
		_filtersBox.AddChild(_filterFavorite);
		_filterFavorite.SelectionChanged += delegate
		{
			OnFilterChanged();
		};
		_filterSelected = new MenuToggleItem(ToggleButton.Style.Check);
		_filterSelected.TextProvider = Strings.KeyString("Roster/FilterSelected");
		_filtersBox.AddChild(_filterSelected);
		_filterSelected.SelectionChanged += delegate
		{
			OnFilterChanged();
		};
		_filterActive = new MenuToggleItem(ToggleButton.Style.Check);
		_filterActive.TextProvider = Strings.KeyString("Roster/FilterActive");
		_filtersBox.AddChild(_filterActive);
		_filterActive.SelectionChanged += delegate
		{
			if (_filterActive.IsSelected)
			{
				_filterIdle.IsSelected = false;
			}
			OnFilterChanged();
		};
		_filterIdle = new MenuToggleItem(ToggleButton.Style.Check);
		_filterIdle.TextProvider = Strings.KeyString("Roster/FilterIdle");
		_filtersBox.AddChild(_filterIdle);
		_filterIdle.SelectionChanged += delegate
		{
			if (_filterIdle.IsSelected)
			{
				_filterActive.IsSelected = false;
			}
			OnFilterChanged();
		};
		_filterOnBoard = new MenuToggleItem(ToggleButton.Style.Check);
		_filterOnBoard.TextProvider = Strings.KeyString("Roster/FilterOnBoard");
		_filtersBox.AddChild(_filterOnBoard);
		_filterOnBoard.SelectionChanged += delegate
		{
			if (_filterOnBoard.IsSelected)
			{
				_filterOffBoard.IsSelected = false;
			}
			OnFilterChanged();
		};
		_filterOffBoard = new MenuToggleItem(ToggleButton.Style.Check);
		_filterOffBoard.TextProvider = Strings.KeyString("Roster/FilterOffBoard");
		_filtersBox.AddChild(_filterOffBoard);
		_filterOffBoard.SelectionChanged += delegate
		{
			if (_filterOffBoard.IsSelected)
			{
				_filterOnBoard.IsSelected = false;
			}
			OnFilterChanged();
		};
		_filtersBox.AddChild(new MenuSeparator());
		_filtersBox.AddChild(new MenuSeparator());
		_clearFiltersBtn = new Halfling.Gui.Button();
		_clearFiltersBtn.TextProvider = Strings.KeyString("Roster/ClearFilters");
		_clearFiltersBtn.Height = 32f;
		_filtersBox.AddChild(_clearFiltersBtn);
		_clearFiltersBtn.Clicked += delegate
		{
			_filterFavorite.IsSelected = false;
			_filterSelected.IsSelected = false;
			_filterActive.IsSelected = false;
			_filterIdle.IsSelected = false;
			_filterOnBoard.IsSelected = false;
			_filterOffBoard.IsSelected = false;
			foreach (ToggleButton current in _roleFilters)
			{
				current.IsSelected = false;
			}
		};
		_search = new TextSearchField();
		_search.DockMode = DockMode.Top;
		_search.BlockOtherInputWhileFocused = true;
		DockedChildren.Add(_search);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuDown)
		{
			DockMode = DockMode.Right
		};
		TitleBox.DockedChildren.Add(menu);
		Halfling.Gui.MenuItem addCrew = menu.AddItem(Strings.KeyString("CrewBox/AddCrew"), null, OnAddCrewClicked);
		menu.MenuBox.Activated += delegate
		{
			Ship singleSelectedShip = Sim.PlayerInput.GetSingleSelectedShip();
			if (singleSelectedShip != null)
			{
				addCrew.SelfActive = Sim.Mode.AllowAddCrew(singleSelectedShip, automatic: false);
				if (addCrew.SelfActive)
				{
					addCrew.SelfInputActive = singleSelectedShip.Crew.RemainingCrewCapacity > 0 && singleSelectedShip.IsConstructionLegal;
				}
			}
		};
		Halfling.Gui.MenuItem removeSelected = menu.AddItem(Strings.KeyString("CrewBox/RemoveSelected"), null, OnRemoveSelectedClicked);
		menu.MenuBox.Activated += delegate
		{
			Ship singleSelectedShip = Sim.PlayerInput.GetSingleSelectedShip();
			if (singleSelectedShip != null)
			{
				removeSelected.SelfActive = Sim.Mode.AllowRemoveCrew(singleSelectedShip, automatic: false, out var _);
				if (removeSelected.SelfActive)
				{
					removeSelected.SelfInputActive = _selectCrewState.SelectedCrew.Count > 0 && singleSelectedShip.IsConstructionLegal;
				}
			}
		};
		Halfling.Gui.MenuItem transferCrew = menu.AddItem(Strings.KeyString("ResourcesBox/TransferCrewOrResources"), null, OnTransferCrewClicked);
		menu.MenuBox.Activated += delegate
		{
			transferCrew.SelfInputActive = CrewAndResourceTransferWindow.HasValidShips(Sim);
		};
		menu.AddSeparator();
		menu.AddItem(Strings.KeyString("Roster/CopyAll"), null, OnCopyAllClicked);
		Halfling.Gui.MenuItem paste = menu.AddItem(Strings.KeyString("Roster/PasteAll"), null, OnPasteAllClicked);
		menu.MenuBox.Activated += delegate
		{
			paste.SelfInputActive = s_copiedCrew.Count > 0;
		};
		menu.AddSeparator();
		menu.AddItem(Strings.KeyString("Roster/RandomizeAll"), null, OnRandomizeAllClicked);
		if (!game.NetManager.RequiresNetworkedInputs)
		{
			menu.AddItem(Strings.KeyString("Roster/ImportNames"), null, OnImportNamesClicked);
		}
		WidgetRules.AddDialogTweens(this);
		WidgetRules.AddBlur(this);
		this.BeforeInputWhileActive(OnUpdatingUIState);
		RenderingDeactivated += OnRenderingDeactivated;
		OnFilterChanged();
	}

	/// <summary>
	/// Called when rendering is deactivated.
	/// </summary>
	private void OnRenderingDeactivated(object? sender, EventArgs e)
	{
		for (int i = _crewList.Children.Count - 2; i >= 0; i--)
		{
			_crewList.Children.RemoveAt(i);
		}
		_scrollTo = null;
		_lastCrewClicked = null;
	}

	/// <summary>
	/// Called every frame while this window is being shown.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			UpdateCrewList(out var count);
			UpdateRoleFilters(ship);
			if (count == ship.Crew.Assigned.Count)
			{
				_crewCountLbl.Text = Strings.FormatText("Roster/RosterCrewCountFmt", ship.Crew.Assigned.Count, ship.Crew.TotalCrewCapacity);
				_crewCountLbl.TextRenderer.Color = ((ship.Crew.Assigned.Count <= ship.Crew.TotalCrewCapacity) ? WidgetRules.Instance.GoodTextColor : WidgetRules.Instance.BadTextColor);
			}
			else
			{
				_crewCountLbl.Text = Strings.FormatText("Roster/RosterSearchCountFmt", count);
				_crewCountLbl.TextRenderer.Color = WidgetRules.Instance.Label.TextRenderer.Color;
			}
			_constructBedsLbl.SelfActive = ship.Crew.Assigned.Count >= ship.Crew.TotalCrewCapacity;
		}
	}

	/// <summary>
	/// Updates the list of crew.
	/// </summary>
	private void UpdateCrewList(out int count)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			for (int i = _crewList.Children.Count - 2; i >= 0; i--)
			{
				_crewList.Children.RemoveAt(i);
			}
			count = 0;
			return;
		}
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		GetCrewToShow(ship, crew);
		count = crew.Count;
		float totalHeight = crew.Count * 48;
		_crewListHeightWidget.Height = totalHeight;
		_crewList.VerticalScrollBar.MaxValue = Mathx.Max(totalHeight - _crewList.Children.ClientScreenRect.Height, 0f);
		_crewList.VerticalScrollBar.ClampValue();
		float scrollPos = 0f - _crewList.Children.OffsetProvider.Value.Y;
		int low = Mathx.Min((int)Mathx.Floor(scrollPos / 48f), crew.Count - 1);
		int high = Mathx.Min((int)Mathx.Floor((_crewList.Children.ClientScreenRect.Height + scrollPos) / 48f), crew.Count - 1);
		int shown = ((low >= 0 && high >= 0) ? (high - low + 1) : 0);
		for (int i2 = _crewList.Children.Count - 2; i2 >= shown; i2--)
		{
			_crewList.Children.RemoveAt(i2);
		}
		for (int j = 0; j < _crewList.Children.Count - 1; j++)
		{
			CrewItem item = (CrewItem)_crewList.Children[j];
			int crewIndex = j + low;
			item.Update(crew[crewIndex]);
			item.Y = crewIndex * 48;
		}
		for (int k = _crewList.Children.Count - 1; k < shown; k++)
		{
			int crewIndex2 = k + low;
			CrewItem item2 = new CrewItem(this, crew[crewIndex2]);
			item2.Y = crewIndex2 * 48;
			_crewList.Children.Insert(k, item2);
		}
		if (_scrollTo != null)
		{
			int index = crew.IndexOf(_scrollTo);
			if (index >= 0)
			{
				float scroll = ((float)index + 0.5f) * 48f - _crewList.Children.ClientScreenRect.Height / 2f;
				_crewList.VerticalScrollBar.Value = Mathx.Clamp(scroll, _crewList.VerticalScrollBar.MinValue, _crewList.VerticalScrollBar.MaxValue);
			}
			_scrollTo = null;
		}
	}

	/// <summary>
	/// Fills the specified list with the crew that should be shown, in the order that they should be shown in.
	/// </summary>
	private void GetCrewToShow(Ship ship, List<CrewSoul> list)
	{
		SortMode sortMode = _sortModeBinder.GetDataForWidget(_sortMode.SelectedWidget);
		TempHashSet<Role> showRoles = TempHashSet<Role>.Alloc();
		try
		{
			foreach (ToggleButton btn in _roleFilters)
			{
				if (btn.IsSelected)
				{
					showRoles.Add((Role)btn.UserData);
				}
			}
			list.AddRange(ship.Crew.Assigned.Where(_Filter));
			list.Sort(_Compare);
		}
		finally
		{
			if (showRoles != null)
			{
				((IDisposable)showRoles).Dispose();
			}
		}
		int _Compare(CrewSoul c1, CrewSoul c2)
		{
			switch (sortMode)
			{
			case SortMode.Name:
				return _CompareNames(c1, c2);
			case SortMode.Favorite:
			{
				int ret = c2.IsFavorite.CompareTo(c1.IsFavorite);
				if (ret == 0)
				{
					return _CompareNames(c1, c2);
				}
				return ret;
			}
			case SortMode.Role:
			{
				int ret = string.Compare(c1.Role?.Name, c2.Role?.Name, StringComparison.CurrentCulture);
				if (ret == 0)
				{
					return _CompareNames(c1, c2);
				}
				return ret;
			}
			case SortMode.Job:
			{
				bool c1Idle = c1.Job == null || c1.Job is IdleJob;
				bool c2Idle = c2.Job == null || c2.Job is IdleJob;
				if (c1Idle != c2Idle)
				{
					return c1Idle.CompareTo(c2Idle);
				}
				string job1 = c1.Job?.GetJobName(c1) ?? Strings.GetText("Jobs/Idle");
				string job2 = c2.Job?.GetJobName(c2) ?? Strings.GetText("Jobs/Idle");
				int ret = string.Compare(job1, job2, StringComparison.CurrentCulture);
				if (ret == 0)
				{
					return _CompareNames(c1, c2);
				}
				return ret;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		static int _CompareNames(CrewSoul c1, CrewSoul c2)
		{
			return string.Compare(c1.Name, c2.Name, StringComparison.CurrentCulture);
		}
		bool _Filter(CrewSoul c)
		{
			if (_search.Text.Length > 0 && !c.Name.Contains(_search.Text, StringComparison.CurrentCultureIgnoreCase))
			{
				return false;
			}
			if (_filterFavorite.IsSelected && !c.IsFavorite)
			{
				return false;
			}
			if (_filterSelected.IsSelected && !_selectCrewState.SelectedCrew.Contains(c))
			{
				return false;
			}
			bool idle = c.Job == null || c.Job is IdleJob;
			if (_filterActive.IsSelected & idle)
			{
				return false;
			}
			if (_filterIdle.IsSelected && !idle)
			{
				return false;
			}
			bool onBoard = c.IsOnHomeShip;
			if (_filterOnBoard.IsSelected && !onBoard)
			{
				return false;
			}
			if (_filterOffBoard.IsSelected & onBoard)
			{
				return false;
			}
			if (showRoles.Count > 0 && !showRoles.Contains(c.Role))
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Called every frame when the crew icons should be rendered.
	/// </summary>
	private void OnRenderCrewIcons(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		using (App.Graphics.PushClipper((IntRect)ILSpyHelper_AsRefReadOnly(Root.TransformToPixels(_crewList.Children.ClientScreenRect))))
		{
			App.Graphics.SetToMaterial(GameApp.Rules.Crew.ShipCrewAtlasMaterial);
			for (int i = 0; i < _crewList.Children.Count - 1; i++)
			{
				CrewItem item = (CrewItem)_crewList.Children[i];
				if (item.Crew.HomeShip == ship)
				{
					item.GetQuad(out var quad);
					App.Graphics.Draw(in quad);
				}
			}
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	/// <summary>
	/// Called when a crew is selected via the SelectCrewState (i.e., not via clicking their item in this window).
	/// </summary>
	private void OnCrewSelected(object? sender, CrewSoul c)
	{
		_scrollTo = c;
	}

	/// <summary>
	/// Updates the available role filters.
	/// </summary>
	private void UpdateRoleFilters(Ship ship)
	{
		using TempDictionary<Role, bool> toggleStates = TempDictionary<Role, bool>.Alloc();
		foreach (ToggleButton btn in _roleFilters)
		{
			toggleStates.Add((Role)btn.UserData, btn.IsSelected);
		}
		for (int i = 0; i < ship.Roles.Count; i++)
		{
			Role role = ship.Roles[i];
			ToggleButton btn2;
			if (i >= _roleFilters.Count)
			{
				btn2 = new MenuToggleItem(ToggleButton.Style.Check);
				btn2.SelectionChanged += delegate
				{
					OnFilterChanged();
				};
				_filtersBox.Children.Insert(_filtersBox.Children.Count - 2, btn2);
				_roleFilters.Add(btn2);
			}
			else
			{
				btn2 = _roleFilters[i];
			}
			btn2.UserData = role;
			btn2.Text = role.Name;
			Color c = SelectCrewState.GetReadableTextColor(role.Color.Displayed);
			btn2.StateNormalTextRenderer.Color = c;
			btn2.StateHighlightedTextRenderer.Color = c;
			btn2.StatePressedTextRenderer.Color = c;
			btn2.StateDisabledTextRenderer.Color = c;
			if (toggleStates.TryGetValue(role, out var selected))
			{
				btn2.IsSelected = selected;
			}
			else
			{
				btn2.IsSelected = false;
			}
		}
		for (int i2 = _roleFilters.Count - 1; i2 >= ship.Roles.Count; i2--)
		{
			int removeIndex = _filtersBox.Children.Count - 3;
			_filtersBox.Children.RemoveAt(removeIndex);
			_roleFilters.RemoveAt(i2);
		}
	}

	/// <summary>
	/// Called when a filter has changed.
	/// </summary>
	private void OnFilterChanged()
	{
		int count = _filtersBox.Children.OfType<SelectableButton>().Count((SelectableButton b) => b.IsSelected);
		DropButton filtersDropper = _filtersDropper;
		ITextProvider textProvider2;
		if (count <= 0)
		{
			ITextProvider textProvider = Strings.KeyString("Roster/FiltersNone");
			textProvider2 = textProvider;
		}
		else
		{
			ITextProvider textProvider = Strings.KeyStringFmt("Roster/FiltersFmt", count);
			textProvider2 = textProvider;
		}
		filtersDropper.TextProvider = textProvider2;
		_clearFiltersBtn.SelfInputActive = count > 0;
	}

	/// <summary>
	/// Called when the player clicks to add crew to the ship.
	/// </summary>
	private void OnAddCrewClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			App.Director.PushState(new HireCrewDialog(Game, ship));
		}
	}

	/// <summary>
	/// Called when the player clicks to remove all of the selected crew.
	/// </summary>
	private void OnRemoveSelectedClicked(object? sender, EventArgs e)
	{
		_selectCrewState.PromptToDeleteSelectedCrew();
	}

	/// <summary>
	/// Called when the player clicks to transfer crew between ships.
	/// </summary>
	private void OnTransferCrewClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			CrewAndResourceTransferWindow.OpenWindow(Game, ship, null, _selectCrewState);
		}
	}

	/// <summary>
	/// Called when the player clicks to copy the names and appearances of the listed crew.
	/// </summary>
	private void OnCopyAllClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		s_copiedCrew.Clear();
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		GetCrewToShow(ship, crew);
		foreach (CrewSoul c in crew)
		{
			s_copiedCrew.Add(new CopiedCrew(c));
		}
	}

	/// <summary>
	/// Called when the player clicks to paste the names and appearances onto the listed crew.
	/// </summary>
	private async void OnPasteAllClicked(object? sender, EventArgs e)
	{
		if (await TwoButtonDialog.Show(Strings.GetText("Roster/PasteAllMsg")) == TwoButtonDialog.DialogResponse.Option2)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		GetCrewToShow(ship, crew);
		for (int i = 0; i < Mathx.Min(crew.Count, s_copiedCrew.Count); i++)
		{
			Game.NetManager.EnqueueInput(new MPSetCrewNameInput(crew[i], s_copiedCrew[i].Name));
			Game.NetManager.EnqueueInput(new MPSetCrewAppearanceSeedInput(crew[i], s_copiedCrew[i].AppearanceSeed));
		}
	}

	/// <summary>
	/// Called when the player clicks to randomize all crew on the ship.
	/// </summary>
	private async void OnRandomizeAllClicked(object? sender, EventArgs e)
	{
		if (await TwoButtonDialog.Show(Strings.GetText("Roster/RandomizeAllMsg")) == TwoButtonDialog.DialogResponse.Option2)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		GetCrewToShow(ship, crew);
		foreach (CrewSoul c in crew)
		{
			string name = c.Rules.NameGenerator.GenerateName(App.Rand, 30);
			Game.NetManager.EnqueueInput(new MPSetCrewNameInput(c, name));
			Game.NetManager.EnqueueInput(new MPSetCrewAppearanceSeedInput(c, App.Rand.UInt32()));
		}
	}

	/// <summary>
	/// Called when the player clicks to import crew names from a text file.
	/// </summary>
	private async void OnImportNamesClicked(object? sender, EventArgs e)
	{
		if (await TwoButtonDialog.Show(Strings.GetText("Roster/ImportNamesMsg")) == TwoButtonDialog.DialogResponse.Option2)
		{
			return;
		}
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship == null)
		{
			return;
		}
		string? selectedPath = DesktopFileDialog.Open("Text files (*.txt)|*.txt");
		if (selectedPath == null)
		{
			return;
		}
		string[] names = File.ReadAllLines(selectedPath);
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		GetCrewToShow(ship, crew);
		for (int i = 0; i < Mathx.Min(names.Length, crew.Count); i++)
		{
			string name = names[i].Substring(0, Mathx.Min(names[i].Length, 30));
			Game.NetManager.EnqueueInput(new MPSetCrewNameInput(crew[i], name));
		}
	}
}
