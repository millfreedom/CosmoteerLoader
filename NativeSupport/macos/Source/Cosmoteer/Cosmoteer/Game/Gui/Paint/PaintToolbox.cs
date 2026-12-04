using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Paint;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DragAndDrop;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Layout;
using Halfling.Gui.Triggers;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// The toolbox that contains all of the ship exterior aesthetic options.
/// </summary>
internal class PaintToolbox : LayoutBox, IPaintModeProvider, IShipToolbox
{
	/// <summary>
	/// Represents a selectable layer item.
	/// </summary>
	private class LayerItem : SimpleBox, ISelectableWidget
	{
		private readonly ListItem _item;

		private readonly ToggledImageButton? _visibleToggle;

		/// <summary>
		/// Gets the index of the layer that this LayerItem represents.
		/// </summary>
		public int Layer { get; set; }

		/// <summary>
		/// Sets the text displayed on this LayerItem.
		/// </summary>
		public ITextProvider TextProvider
		{
			set
			{
				_item.TextProvider = value;
			}
		}

		/// <summary>
		/// Gets or sets whether this item is selected.
		/// </summary>
		public bool IsSelected
		{
			get
			{
				return _item.IsSelected;
			}
			set
			{
				_item.IsSelected = value;
			}
		}

		/// <summary>
		/// Sets whether the layer visibility is toggled on or off.
		/// </summary>
		public bool IsLayerVisible
		{
			set
			{
				_visibleToggle.IsSelected = value;
			}
		}

		/// <summary>
		/// Gets the settings for how and when the user can click to select this widget.
		/// </summary>
		public WidgetSelectionController SelectionController => _item.SelectionController;

		/// <summary>
		/// Sets the ISelectionManager object that is used to manage the selection state of the attached Widget.
		/// If null, then the selection state of the Widget will be managed by itself.
		/// </summary>
		ISelectionManager? ISelectableWidget.SelectionManager
		{
			set
			{
				_item.SelectionController.SelectionManager = value;
			}
		}

		/// <summary>
		/// Invoked when the player toggles layer visibility on.
		/// </summary>
		public event EventHandler<EventArgs> LayerVisibilityOn
		{
			add
			{
				_visibleToggle.Selected += value;
			}
			remove
			{
				_visibleToggle.Selected -= value;
			}
		}

		/// <summary>
		/// Invoked when the player toggles layer visibility off.
		/// </summary>
		public event EventHandler<EventArgs> LayerVisibilityOff
		{
			add
			{
				_visibleToggle.Deselected += value;
			}
			remove
			{
				_visibleToggle.Deselected -= value;
			}
		}

		/// <summary>
		/// Creates a new LayerItem.
		/// </summary>
		public LayerItem(int layer, ITextProvider text, bool hasVisibilityToggle, bool allowDrag)
		{
			Layer = layer;
			Height = 32f;
			NineSlice.Flags = NineSliceFlags.None;
			_item = new ListItem();
			_item.TextProvider = text;
			_item.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_item.StateNormalTextRenderer.Clip = true;
			_item.StateNormalTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StateHighlightedTextRenderer.Clip = true;
			_item.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StatePressedTextRenderer.Clip = true;
			_item.StatePressedTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.StateDisabledTextRenderer.Clip = true;
			_item.StateDisabledTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.SelectedTextRenderer.Clip = true;
			_item.SelectedTextRenderer.OversizeMode = OversizeMode.Ellipses;
			_item.Components.Remove(_item.SelectionController);
			Components.Add(_item.SelectionController);
			AddChild(_item);
			if (hasVisibilityToggle)
			{
				_visibleToggle = new ToggledImageButton(GameApp.Rules.Game.GameGui.Paint.LayerOnIcon);
				_visibleToggle.PercentileRect = new Rect(100f, 0f, 0f, 100f);
				_visibleToggle.Left = -32f;
				_visibleToggle.StateNormalNineSlice.Flags = NineSliceFlags.None;
				_visibleToggle.StateHighlightedNineSlice.CopySettingsFrom(ListItem.Default.StateHighlightedNineSlice);
				_visibleToggle.StatePressedNineSlice.CopySettingsFrom(ListItem.Default.StatePressedNineSlice);
				_visibleToggle.StateDisabledNineSlice.Flags = NineSliceFlags.None;
				_visibleToggle.StateNormalSelectedNineSlice.Flags = NineSliceFlags.None;
				_visibleToggle.StateHighlightedSelectedNineSlice.CopySettingsFrom(ListItem.Default.StateHighlightedNineSlice);
				_visibleToggle.StatePressedSelectedNineSlice.CopySettingsFrom(ListItem.Default.StatePressedNineSlice);
				_visibleToggle.StateDisabledSelectedNineSlice.Flags = NineSliceFlags.None;
				_visibleToggle.IsSelected = true;
				_visibleToggle.SelectionController.EnableDeselect = true;
				_visibleToggle.ClickAudio.CopySettingsFrom(ListItem.Default.ClickAudio);
				AddChild(_visibleToggle);
				_visibleToggle.Selected += delegate
				{
					_visibleToggle.ImageSprite.CopySpriteFrom(GameApp.Rules.Game.GameGui.Paint.LayerOnIcon);
				};
				_visibleToggle.Deselected += delegate
				{
					_visibleToggle.ImageSprite.CopySpriteFrom(GameApp.Rules.Game.GameGui.Paint.LayerOffIcon);
				};
			}
			if (allowDrag)
			{
				Label dragLbl = new Label();
				dragLbl.TextProvider = text;
				dragLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
				dragLbl.TextRenderer.HAlignment = HAlignment.Left;
				dragLbl.TextRenderer.VAlignment = VAlignment.Bottom;
				dragLbl.TextRenderer.OversizeMode = OversizeMode.None;
				dragLbl.TextRenderer.Clip = false;
				WidgetDragAndDropSource dragSource = new WidgetDragAndDropSource
				{
					DragWidget = dragLbl
				};
				Components.Add(dragSource);
			}
		}
	}

	private record struct DecalTypeInfo(ID<Decal> ID, IntVector2? Rot0Size, bool? Invert);

	private readonly Dictionary<ShipRules, List<ScrollBox<TexturePicker.TextureItem>>> _groupBoxes = new Dictionary<ShipRules, List<ScrollBox<TexturePicker.TextureItem>>>();

	private readonly ListBox<LayerItem> _layersBox;

	private readonly CenterlineAdjuster _centerlineX;

	private readonly CenterlineAdjuster _centerlineY;

	private readonly CenterlineAdjuster _centerlineNESW;

	private readonly CenterlineAdjuster _centerlineNWSE;

	private readonly LayoutBox _contextBox;

	private ImageButton _undoBtn;

	private ImageButton _redoBtn;

	private MenuItem _clearAllBtn;

	private readonly ColorPicker _colorPicker;

	private AlphaPicker _baseTextureAlphaPicker;

	private readonly Dictionary<ShipRules, ListBox> _groupButtonsBoxes = new Dictionary<ShipRules, ListBox>();

	private bool _wasInDirectControlMode;

	private Direction _prevCameraTargetRot;

	private float _prevCameraTargetZoom;

	private Action? _updatingUIState;

	private bool _isDecalTabSelected;

	private Ship? _ship;

	/// <summary>
	/// Gets the GameRoot that owns this PaintToolbox.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this PaintToolbox.
	/// </summary>
	public PaintGuiRules Rules => Game.Rules.GameGui.Paint;

	/// <summary>
	/// Gets the primary widget that should be used for determining placement of the tool buttons.
	/// </summary>
	public Widget PrimaryWidget { get; }

	/// <summary>
	/// Gets the current brush to use when adding decals to the ship.
	/// </summary>
	public TileBrush Brush { get; private set; }

	/// <summary>
	/// Gets whether the mouse cursor is over any of the context buttons.
	/// </summary>
	public bool IsMouseOverContextButtons => _contextBox.Children.Any((Widget w) => w.IsMouseOver);

	/// <summary>
	/// Creates the paint toolbox.
	/// </summary>
	public PaintToolbox(GameRoot game, GameGui gameGui)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		Game = game;
		AnchorRect = AnchorPresets.Fill;
		NineSlice.Flags = NineSliceFlags.None;
		InputBlockMode = InputBlockMode.Auto;
		SelfActive = false;
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(0f, 50f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Triggers.Add(new WidgetActivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.OpenPaintMenuSound, AudioGroups.Interface);
		}));
		Triggers.Add(new WidgetDeactivatedTrigger((Widget w) =>
		{
			App.Audio.Play(Game.Gui.Rules.CloseNonCommsMenuSound, AudioGroups.Interface);
		}));
		ToolTipDisplay = gameGui.ToolTipAbove;
		_centerlineX = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.PaintX, () => _ship);
		_centerlineX.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineX.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineX);
		_centerlineY = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.PaintY, () => _ship);
		_centerlineY.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineY.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineY);
		_centerlineNESW = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.PaintNESW, () => _ship);
		_centerlineNESW.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNESW.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNESW);
		_centerlineNWSE = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.PaintNWSE, () => _ship);
		_centerlineNWSE.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNWSE.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNWSE);
		WindowBox windowBox = new WindowBox(WidgetRules.Instance.FixedWindowBox);
		windowBox.TitleTextProvider = Strings.KeyString("PaintBox/Title");
		windowBox.TitleLabel.TextRenderer.HAlignment = HAlignment.Left;
		windowBox.TitleLabel.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		windowBox.Height = 207f;
		windowBox.DockMode = DockMode.Bottom;
		windowBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		windowBox.ResizeController.SelfActive = false;
		windowBox.DragController.SelfActive = false;
		windowBox.Children.ClipChildren = false;
		windowBox.Children.ClipPadding = new Borders(0f, -34f, 0f, 0f);
		windowBox.DockedChildren.ClipChildren = false;
		windowBox.TitleBox.DockedChildren.BorderPadding = new Borders(2f, 0f, 2f, 0f);
		windowBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		windowBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		windowBox.HorizontalScrollBar.SelfActive = false;
		windowBox.VerticalScrollBar.SelfActive = false;
		windowBox.RaiseController.SelfActive = false;
		windowBox.AutoClose = false;
		windowBox.ChildMask.SelfActive = false;
		windowBox.CloseButton.Clicked += OnCloseClicked;
		windowBox.CloseButton.Hotkey = Inputs.Design.PaintOpenClose;
		DockedChildren.Add(windowBox);
		gameGui.IndicatorBlockers.Add(windowBox);
		PrimaryWidget = windowBox;
		AddMenus(windowBox.TitleBox);
		_contextBox = new LayoutBox();
		_contextBox.AnchorRect = AnchorPresets.BottomStretch;
		_contextBox.Top = -60f;
		_contextBox.NineSlice.Flags = NineSliceFlags.None;
		_contextBox.InputBlockMode = InputBlockMode.Auto;
		_contextBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterBottom;
		_contextBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		_contextBox.Children.WidgetPadding = new Vector2(10f);
		_contextBox.Children.ClipChildren = false;
		_contextBox.DockedChildren.ClipChildren = false;
		_contextBox.DockedChildren.CullChildren = false;
		AddChild(_contextBox);
		LayoutBox leftBox = new LayoutBox();
		leftBox.NineSlice.Flags = NineSliceFlags.None;
		leftBox.DockMode = DockMode.Left;
		leftBox.Width = 200f;
		leftBox.DockedChildren.BorderPadding = new Borders(10f);
		leftBox.DockedChildren.RemainderPadding = new Borders(0f, 3f, 0f, 0f);
		leftBox.Children.ClipChildren = false;
		windowBox.DockedChildren.Add(leftBox);
		Label layersLbl = new Label();
		layersLbl.DockMode = DockMode.Top;
		layersLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		layersLbl.TextProvider = Strings.KeyString("PaintBox/Layers");
		layersLbl.TextRenderer.FontStyle = FontStyle.Bold;
		leftBox.DockedChildren.Add(layersLbl);
		_layersBox = new ListBox<LayerItem>(WidgetRules.Instance.MaskedListBox);
		_layersBox.AnchorRect = AnchorPresets.Fill;
		_layersBox.SelectionManager.SelectionChangeOrder = SelectionChangeOrder.SelectThenDeselect;
		WidgetDragAndDropTarget dragTarget = new WidgetDragAndDropTarget();
		dragTarget.DropCondition = (Widget source, object? _) => source is LayerItem;
		dragTarget.ReceivedDrop += OnLayerMoved;
		_layersBox.Components.Add(dragTarget);
		WidgetDelegatedRenderer dragLineRenderer = new WidgetDelegatedRenderer(OnRenderDragLine, _layersBox);
		_layersBox.ComponentToggles[dragLineRenderer] = new DragAndDropStateToggle(dragTarget, DragAndDropState.Hovering);
		_layersBox.Components.Add(dragLineRenderer);
		leftBox.AddChild(_layersBox);
		SimpleBox colorPickerBox = new SimpleBox();
		colorPickerBox.DockMode = DockMode.Left;
		colorPickerBox.Width = windowBox.NineSlice.InnerScreenRect.Height - windowBox.TitleBox.Height + 20f;
		colorPickerBox.NineSlice.Flags = NineSliceFlags.None;
		colorPickerBox.Children.BorderPadding = new Borders(10f);
		windowBox.DockedChildren.Add(colorPickerBox);
		_colorPicker = new ColorPicker(Game, Color.White);
		_colorPicker.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_colorPicker.NineSlice.Flags = NineSliceFlags.None;
		colorPickerBox.AddChild(_colorPicker);
		AddDecalsLayers(gameGui, windowBox);
		AddBasePaintLayer(windowBox);
		WidgetRules.AddBlur(windowBox);
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		this.BeforeInputWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Adjusts the GUI-relative viewing rect to take this toolbox into consideration.
	/// </summary>
	public void AdjustViewingRect(ref Rect viewRect)
	{
		viewRect.Bottom = PrimaryWidget.ScreenRect.Top;
	}

	/// <summary>
	/// Selects the button for the specified type of decal.
	/// </summary>
	public bool SelectDecalType(ShipRules shipRules, ID<Decal> id, IntVector2 rot0Size, bool invert)
	{
		if (shipRules == null)
		{
			throw new ArgumentNullException("shipRules");
		}
		List<ScrollBox<TexturePicker.TextureItem>> groupBoxes = _groupBoxes[shipRules];
		ScrollBox<TexturePicker.TextureItem> box = groupBoxes.FirstOrDefault((ScrollBox<TexturePicker.TextureItem> gb) => gb.IsActive);
		if (box != null && _TrySelectButtonIn(box))
		{
			return true;
		}
		foreach (ScrollBox<TexturePicker.TextureItem> groupBox in groupBoxes)
		{
			if (_TrySelectButtonIn(groupBox))
			{
				return true;
			}
		}
		return false;
		bool _IsTypeMatch(DecalTypeInfo dti)
		{
			if (dti.ID == id)
			{
				if (dti.Rot0Size.HasValue)
				{
					IntVector2? rot0Size2 = dti.Rot0Size;
					IntVector2 v = rot0Size;
					if (!rot0Size2.HasValue || !(rot0Size2.GetValueOrDefault() == v))
					{
						goto IL_008a;
					}
				}
				if (dti.Invert.HasValue)
				{
					return dti.Invert == invert;
				}
				return true;
			}
			goto IL_008a;
			IL_008a:
			return false;
		}
		static void _SelectButton(SelectableButton btn)
		{
			if (btn.Parent.Widget.UserData is SelectableButton sb)
			{
				sb.IsSelected = true;
			}
			btn.IsSelected = true;
		}
		bool _TrySelectButtonIn(ScrollBox<TexturePicker.TextureItem> parent)
		{
			foreach (TexturePicker.TextureItem item in parent.Children)
			{
				SelectableButton sb = item;
				if (sb != null && sb.UserData is DecalTypeInfo dti && _IsTypeMatch(dti))
				{
					_SelectButton(sb);
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Replaces the ship's current paint design with that loaded from the specified ship.
	/// </summary>
	public static void LoadPaintFromShip(Ship prototype, Ship intoShip)
	{
		using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(intoShip);
		pui.CopyAestheticsFromShip(prototype);
		intoShip.PaintHistory.RegisterUpdate(pui);
		intoShip.Game.NetManager.EnqueueInput(new MPUpdatePaintInput(pui));
		intoShip.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(intoShip.Game.Rules.GameGui.Paint.PaintSound, AudioGroups.Effects);
	}

	/// <summary>
	/// Adds the various menus and top-level options to the specified box.
	/// </summary>
	[MemberNotNull("_undoBtn")]
	[MemberNotNull("_redoBtn")]
	[MemberNotNull("_clearAllBtn")]
	private void AddMenus(LayoutBox box)
	{
		_undoBtn = new ImageButton(WidgetRules.Instance.UndoButton);
		_undoBtn.DockMode = DockMode.Left;
		_undoBtn.Clicked += OnUndoClicked;
		_undoBtn.InputActivated += delegate
		{
			_undoBtn.ImageSprite.Shader = null;
		};
		_undoBtn.InputDeactivated += delegate
		{
			_undoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		box.DockedChildren.Add(_undoBtn);
		_redoBtn = new ImageButton(WidgetRules.Instance.RedoButton);
		_redoBtn.DockMode = DockMode.Left;
		_redoBtn.Clicked += OnRedoClicked;
		_redoBtn.InputActivated += delegate
		{
			_redoBtn.ImageSprite.Shader = null;
		};
		_redoBtn.InputDeactivated += delegate
		{
			_redoBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		box.DockedChildren.Add(_redoBtn);
		MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuUp);
		menu.DockMode = DockMode.Left;
		box.DockedChildren.Add(menu);
		_clearAllBtn = menu.AddItem(Strings.KeyString("PaintBox/ClearAll"));
		_clearAllBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/ClearAllTip");
		_clearAllBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/NothingToClear");
		_clearAllBtn.Clicked += OnClearAllClicked;
		menu.AddSeparator();
		MenuItem saveBtn = menu.AddItem(Strings.KeyString("Hud/SaveShip"));
		saveBtn.ToolTips.TextProvider = Strings.KeyString("Hud/SaveShipTip");
		saveBtn.Clicked += OnSaveClicked;
		MenuItem loadBtn = menu.AddItem(Strings.KeyString("PaintBox/LoadPaint"));
		loadBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/LoadPaintTip");
		loadBtn.Clicked += OnLoadClicked;
		menu.AddSeparator();
		MenuItem saveSchemeBtn = menu.AddItem(Strings.KeyString("PaintBox/SavePaintScheme"));
		saveSchemeBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/SavePaintSchemeTip");
		saveSchemeBtn.Clicked += OnSaveSchemeClicked;
		MenuItem loadSchemeBtn = menu.AddItem(Strings.KeyString("PaintBox/LoadPaintScheme"));
		loadSchemeBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/LoadPaintSchemeTip");
		loadSchemeBtn.Clicked += OnLoadSchemeClicked;
		menu.AddSeparator();
		MenuItem saveDefaultSchemeBtn = menu.AddItem(Strings.KeyString("PaintBox/SaveDefaultPaintScheme"));
		saveDefaultSchemeBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/SaveDefaultPaintSchemeTip");
		saveDefaultSchemeBtn.Clicked += OnSaveDefaultSchemeClicked;
		MenuItem loadDefaultSchemeBtn = menu.AddItem(Strings.KeyString("PaintBox/LoadDefaultPaintScheme"));
		loadDefaultSchemeBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/LoadDefaultPaintSchemeTip");
		loadDefaultSchemeBtn.Clicked += OnLoadDefaultSchemeClicked;
		loadDefaultSchemeBtn.BeforeInputWhileActive(delegate
		{
			loadDefaultSchemeBtn.SelfInputActive = Settings.DefaultPaintScheme != null;
		});
	}

	/// <summary>
	/// Creates the tab that allows the player to adjust their ship's base color and texture.
	/// </summary>
	[MemberNotNull("_baseTextureAlphaPicker")]
	private void AddBasePaintLayer(WindowBox parent)
	{
		LayerItem item = new LayerItem(-1, Strings.KeyString("PaintBox/PaintLayer"), hasVisibilityToggle: false, allowDrag: false);
		WidgetRules.AddWidgetLocationTweens(item);
		_layersBox.AddChild(item);
		LayoutBox box = new LayoutBox();
		box.NineSlice.Flags = NineSliceFlags.None;
		box.AnchorRect = AnchorPresets.Fill;
		box.InputBlockMode = InputBlockMode.Auto;
		parent.AddChild(box);
		item.ComponentToggles[box] = new SelectionStateToggle(item.SelectionController, onWhenSelected: true);
		_colorPicker.ColorChangeStarted += (object? sender, ColorEventArgs args) =>
		{
			if (item.IsSelected && _ship != null)
			{
				args.InitColor = _ship.Metadata.RoofBaseColor;
			}
		};
		_colorPicker.ColorChanged += (object? sender, ColorEventArgs args) =>
		{
			if (item.IsSelected && _ship != null)
			{
				Color roofBaseColor = _ship.Metadata.RoofBaseColor;
				roofBaseColor.RGB = args.NewColor.RGB;
				_ship.Metadata.RoofBaseColor = roofBaseColor;
			}
		};
		_colorPicker.ColorChangeCommitted += (object? sender, ColorEventArgs args) =>
		{
			if (item.IsSelected && _ship != null)
			{
				float a = _ship.Metadata.RoofBaseColor.A;
				Color initColor = args.InitColor;
				initColor.A = a;
				_ship.Metadata.RoofBaseColor = initColor;
				Color newColor = args.NewColor;
				newColor.A = a;
				if (args.InitColor != args.NewColor)
				{
					using (PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship))
					{
						paintUpdateInfo.SetRoofBaseColor(newColor);
						_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
						Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
						_ship.Metadata.HasUnsavedChanges = true;
						App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
					}
				}
			}
		};
		box.BeforeDrawWhileActive(delegate
		{
			if (_ship != null)
			{
				_colorPicker.Color = _ship.Metadata.RoofBaseColor.RGB;
				_colorPicker.SaturationRange = _ship.Rules.Roofs.BaseColorSRange;
				_colorPicker.ValueRange = _ship.Rules.Roofs.BaseColorVRange;
			}
		});
		AddBaseTextureAlphaPicker(box);
		ShipRules[] ships = GameApp.Rules.Ships;
		foreach (ShipRules shipRules in ships)
		{
			AddBaseTexturePicker(shipRules, box);
		}
		item.IsSelected = true;
	}

	/// <summary>
	/// Creates the base texture picker for the specified ship type and adds it to the specified box.
	/// </summary>
	private void AddBaseTexturePicker(ShipRules shipRules, LayoutBox box)
	{
		TexturePicker baseTexture = new TexturePicker(shipRules.Roofs.RoofTextures.Values, null);
		baseTexture.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		baseTexture.Top = 34f;
		baseTexture.NineSlice.Flags = NineSliceFlags.None;
		baseTexture.ChildMask.SelfActive = false;
		baseTexture.DockedChildren.ClipChildren = false;
		baseTexture.Children.BorderPadding = new Borders(10f, 10f, 10f, 0f);
		box.AddChild(baseTexture);
		baseTexture.SelectionManager.WidgetSelected += delegate
		{
			if (_ship != null)
			{
				using (PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship))
				{
					Texture texture = baseTexture.Texture;
					paintUpdateInfo.SetRoofBaseTexture(texture);
					if (paintUpdateInfo.HasModifications)
					{
						_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
						Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
						_ship.Metadata.HasUnsavedChanges = true;
						App.Audio.Play(Rules.SetBasePaintSound, AudioGroups.Effects);
					}
				}
			}
		};
		_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
		{
			baseTexture.SelfActive = shipRules == _ship?.Rules;
		}));
		baseTexture.BeforeDrawWhileActive(delegate
		{
			if (_ship != null)
			{
				baseTexture.Texture = _ship.Metadata.RoofBaseTexture;
			}
			foreach (TexturePicker.TextureItem current in baseTexture.Children)
			{
				Color color = _colorPicker.Color;
				current.BackgroundSprite.VertexColor = color;
				color.A = _baseTextureAlphaPicker.Alpha;
				current.ImageSprite.VertexColor = color;
			}
		});
	}

	/// <summary>
	/// Creates the base texture's alpha picker and adds it to the specified box.
	/// </summary>
	[MemberNotNull("_baseTextureAlphaPicker")]
	private void AddBaseTextureAlphaPicker(LayoutBox box)
	{
		SimpleBox container = new SimpleBox();
		container.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		container.NineSlice.Flags = NineSliceFlags.Right;
		container.NineSlice.RectProvider = new OffsetRectProvider(container.NineSlice.RectProvider, 0f, 34f);
		container.DockMode = DockMode.Left;
		container.Width = 44f;
		container.Children.BorderPadding = new Borders(10f);
		box.DockedChildren.Add(container);
		_baseTextureAlphaPicker = new AlphaPicker(Game, 1f);
		_baseTextureAlphaPicker.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_baseTextureAlphaPicker.NineSlice.Flags = NineSliceFlags.None;
		container.AddChild(_baseTextureAlphaPicker);
		_baseTextureAlphaPicker.AlphaChangeStarted += (object? sender, AlphaEventArgs args) =>
		{
			if (_ship != null)
			{
				args.InitAlpha = _ship.Metadata.RoofBaseColor.A;
				App.Audio.Play(Rules.SetBasePaintSound, AudioGroups.Effects);
			}
		};
		_baseTextureAlphaPicker.AlphaChanged += (object? sender, AlphaEventArgs args) =>
		{
			if (_ship != null)
			{
				Color roofBaseColor = _ship.Metadata.RoofBaseColor;
				roofBaseColor.A = args.NewAlpha;
				_ship.Metadata.RoofBaseColor = roofBaseColor;
			}
		};
		_baseTextureAlphaPicker.AlphaChangeCommitted += (object? sender, AlphaEventArgs args) =>
		{
			if (_ship != null)
			{
				Vector3 v = _ship.Metadata.RoofBaseColor.RGB;
				Color roofBaseColor = v;
				roofBaseColor.A = args.InitAlpha;
				_ship.Metadata.RoofBaseColor = roofBaseColor;
				Color roofBaseColor2 = v;
				roofBaseColor2.A = args.NewAlpha;
				using PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship);
				paintUpdateInfo.SetRoofBaseColor(roofBaseColor2);
				_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
				Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
				_ship.Metadata.HasUnsavedChanges = true;
			}
		};
		_baseTextureAlphaPicker.BeforeDrawWhileActive(delegate
		{
			if (_ship != null)
			{
				_baseTextureAlphaPicker.Alpha = _ship.Metadata.RoofBaseColor.A;
				_baseTextureAlphaPicker.AlphaRange = _ship.Rules.Roofs.BaseTextureARange;
			}
		});
	}

	/// <summary>
	/// Creates the layers that allows the player add decals to the ship.
	/// </summary>
	[MemberNotNull("Brush")]
	private void AddDecalsLayers(GameGui gameGui, WindowBox parent)
	{
		HashSet<LayerItem> layerItems = new HashSet<LayerItem>();
		for (int l = 0; l < GameApp.Rules.DecalLayers; l++)
		{
			LayerItem item = new LayerItem(l, Strings.KeyStringFmt("PaintBox/DecalsLayerFmt", l + 1), hasVisibilityToggle: true, allowDrag: true);
			WidgetRules.AddWidgetLocationTweens(item);
			_layersBox.Children.Insert(0, item);
			layerItems.Add(item);
			item.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ContextMenu contextMenu = new ContextMenu();
				MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("PaintBox/ClearLayer"), null, delegate
				{
					if (_ship != null)
					{
						using (PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship))
						{
							paintUpdateInfo.ClearDecals(item.Layer);
							_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
							Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
							_ship.Metadata.HasUnsavedChanges = true;
							App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
						}
					}
				});
				menuItem.ToolTips.TextProvider = Strings.KeyString("PaintBox/ClearLayerTip");
				menuItem.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/NothingToClear");
				Ship? ship = _ship;
				menuItem.SelfInputActive = ship != null && ship.DecalLayers[item.Layer].Count > 0;
				contextMenu.ShowNearCursor(Root);
			}, WidgetRules.Instance.RightClickCursor);
			item.LayerVisibilityOn += delegate
			{
				if (_ship != null)
				{
					Color color = _ship.Metadata.RoofDecalColors[item.Layer];
					color.A = 1f;
					using PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship);
					paintUpdateInfo.SetRoofDecalColor(item.Layer, color);
					_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
					Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
					_ship.Metadata.HasUnsavedChanges = true;
				}
			};
			item.LayerVisibilityOff += delegate
			{
				if (_ship != null)
				{
					Color color = _ship.Metadata.RoofDecalColors[item.Layer];
					color.A = 0f;
					using PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship);
					paintUpdateInfo.SetRoofDecalColor(item.Layer, color);
					_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
					Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
					_ship.Metadata.HasUnsavedChanges = true;
				}
			};
		}
		LayoutBox box = new LayoutBox();
		box.NineSlice.Flags = NineSliceFlags.None;
		box.AnchorRect = AnchorPresets.Fill;
		box.InputBlockMode = InputBlockMode.Auto;
		parent.AddChild(box);
		box.ComponentToggles[box] = new OrToggle(layerItems.Select((LayerItem t) => new SelectionStateToggle(t.SelectionController, onWhenSelected: true)).Cast<IToggle>().ToArray());
		box.Activated += delegate
		{
			_isDecalTabSelected = true;
		};
		box.Deactivated += delegate
		{
			_isDecalTabSelected = false;
		};
		_colorPicker.ColorChangeStarted += (object? sender, ColorEventArgs args) =>
		{
			foreach (LayerItem current in layerItems)
			{
				if (current.IsSelected && _ship != null)
				{
					args.InitColor = _ship.Metadata.RoofDecalColors[current.Layer];
					break;
				}
			}
		};
		_colorPicker.ColorChanged += (object? sender, ColorEventArgs args) =>
		{
			foreach (LayerItem current in layerItems)
			{
				if (current.IsSelected && _ship != null)
				{
					_ship.Metadata.RoofDecalColors[current.Layer] = args.NewColor;
					break;
				}
			}
		};
		_colorPicker.ColorChangeCommitted += (object? sender, ColorEventArgs args) =>
		{
			foreach (LayerItem current in layerItems)
			{
				if (current.IsSelected && _ship != null)
				{
					_ship.Metadata.RoofDecalColors[current.Layer] = args.InitColor;
					if (!(args.InitColor != args.NewColor))
					{
						break;
					}
					using PaintUpdateInfo paintUpdateInfo = PaintUpdateInfo.Alloc(_ship);
					paintUpdateInfo.SetRoofDecalColor(current.Layer, args.NewColor);
					_ship.PaintHistory.RegisterUpdate(paintUpdateInfo);
					Game.NetManager.EnqueueInput(new MPUpdatePaintInput(paintUpdateInfo));
					_ship.Metadata.HasUnsavedChanges = true;
					App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
					break;
				}
			}
		};
		box.BeforeDrawWhileActive(delegate
		{
			if (_ship != null)
			{
				_colorPicker.SaturationRange = _ship.Rules.Roofs.DecalsSRange;
				_colorPicker.ValueRange = _ship.Rules.Roofs.DecalsVRange;
				foreach (LayerItem current in layerItems)
				{
					if (current.IsSelected)
					{
						_colorPicker.Color = _ship.Metadata.RoofDecalColors[current.Layer];
					}
				}
			}
		});
		_layersBox.BeforeDrawWhileActive(delegate
		{
			if (_ship != null)
			{
				foreach (LayerItem current in layerItems)
				{
					current.IsLayerVisible = _ship.Metadata.RoofDecalColors[current.Layer].A > 0f;
				}
			}
		});
		LayoutBox toolsBox = new LayoutBox();
		toolsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		toolsBox.DockMode = DockMode.Left;
		toolsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		toolsBox.NineSlice.Flags = NineSliceFlags.Right;
		toolsBox.NineSlice.RectProvider = new OffsetRectProvider(toolsBox.NineSlice.RectProvider, 0f, 34f);
		toolsBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopRightHorizontal, wrap: false, 3);
		toolsBox.Children.BorderPadding = new Borders(10f);
		toolsBox.Children.WidgetPadding = new Vector2(10f);
		box.DockedChildren.Add(toolsBox);
		AddRemoveDecalButton(gameGui, toolsBox, _GetSelectedLayer);
		AddSelectDecalsButton(gameGui, toolsBox, _GetSelectedLayer);
		AddGrabDecalButton(gameGui, toolsBox, _GetSelectedLayer);
		AddBrushButton(gameGui, toolsBox);
		AddMirrorModeButton(toolsBox);
		ShipRules[] ships = GameApp.Rules.Ships;
		foreach (ShipRules shipRules in ships)
		{
			AddDecalPicker(shipRules, gameGui, box, _GetSelectedLayer);
		}
		int _GetSelectedLayer()
		{
			foreach (LayerItem item2 in layerItems)
			{
				if (item2.IsSelected)
				{
					return item2.Layer;
				}
			}
			throw new Exception("No layer is selected!");
		}
	}

	/// <summary>
	/// Creates the grab decals tool and adds it to the specified box.
	/// </summary>
	private void AddGrabDecalButton(GameGui gameGui, LayoutBox toolsBox, Func<int> getLayer)
	{
		ImageListItem grabBtn = new ImageListItem(Rules.GrabDecalSprite, WidgetRules.Instance.ToolButton);
		grabBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		grabBtn.Size = new Vector2(50f, 50f);
		grabBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/GrabTip");
		grabBtn.Hotkey = Inputs.Design.GrabTool;
		grabBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		grabBtn.SelectionController.DeselectWhenDeactivated = true;
		toolsBox.AddChild(grabBtn);
		GrabDecalState grabState = new GrabDecalState(Game, this, (Ship ship) => ship.Metadata.RoofDecalColors[getLayer()], getLayer, () => Settings.DefaultDecalTool != DefaultDecalTool.Grab);
		gameGui.SelectionStates.Add(grabBtn, grabState);
		grabBtn.BeforeInputWhileActive(delegate
		{
			if (Settings.DefaultDecalTool == DefaultDecalTool.Grab && Game.Gui.StateSelectionManager.SelectedCount == 0)
			{
				grabBtn.IsSelected = true;
			}
		});
	}

	/// <summary>
	/// Creates the select decals tool and adds it to the specified box.
	/// </summary>
	private void AddSelectDecalsButton(GameGui gameGui, LayoutBox toolsBox, Func<int> getLayer)
	{
		ImageListItem selectBtn = new ImageListItem(Rules.SelectDecalsSprite, WidgetRules.Instance.ToolButton);
		selectBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		selectBtn.Size = new Vector2(50f, 50f);
		selectBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/SelectTip");
		selectBtn.Hotkey = Inputs.Design.SelectionTool;
		selectBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		selectBtn.SelectionController.DeselectWhenDeactivated = true;
		selectBtn.SelectionController.EnableDeselect = true;
		toolsBox.AddChild(selectBtn);
		SelectDecalsState selectionState = new SelectDecalsState(Game, this, getLayer, () => Settings.DefaultDecalTool != DefaultDecalTool.Select, (Ship ship) => ship.Metadata.RoofDecalColors[getLayer()]);
		gameGui.SelectionStates.Add(selectBtn, selectionState);
		selectBtn.BeforeInputWhileActive(delegate
		{
			if (Settings.DefaultDecalTool == DefaultDecalTool.Select && Game.Gui.StateSelectionManager.SelectedCount == 0)
			{
				selectBtn.IsSelected = true;
			}
			if ((bool)Inputs.Design.SelectAll)
			{
				selectBtn.IsSelected = true;
				selectionState.SelectAll();
			}
			if (Inputs.Design.Paste.WasPressed && selectionState.SwitchToPasteMode())
			{
				selectBtn.IsSelected = true;
			}
		});
	}

	/// <summary>
	/// Creates the remove decals tool and adds it to the specified box.
	/// </summary>
	private void AddRemoveDecalButton(GameGui gameGui, LayoutBox toolsBox, Func<int> getLayer)
	{
		ImageListItem eraseBtn = new ImageListItem(Rules.RemoveDecalSprite, WidgetRules.Instance.ToolButton);
		eraseBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		eraseBtn.Size = new Vector2(50f, 50f);
		eraseBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/RemoveTip");
		eraseBtn.Hotkey = Inputs.Design.EraseTool;
		eraseBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		eraseBtn.SelectionController.DeselectWhenDeactivated = true;
		toolsBox.AddChild(eraseBtn);
		RemoveDecalState removeState = new RemoveDecalState(Game, this, getLayer);
		gameGui.SelectionStates.Add(eraseBtn, removeState);
	}

	/// <summary>
	/// Creates and adds the mirror mode button to the specified box.
	/// </summary>
	private void AddMirrorModeButton(LayoutBox toolsBox)
	{
		ToggledImageButton mirrorBtn = new ToggledImageButton(Rules.MirrorOffSprite, WidgetRules.Instance.FlatSwitchButton);
		mirrorBtn.Size = new Vector2(50f, 50f);
		mirrorBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/MirrorToggleTip");
		mirrorBtn.Hotkey = Inputs.Design.ToggleMirrorMode;
		mirrorBtn.SelectionController.EnableSelect = true;
		mirrorBtn.SelectionController.EnableDeselect = true;
		toolsBox.AddChild(mirrorBtn);
		mirrorBtn.Activated += delegate
		{
			mirrorBtn.IsSelected = _ship?.Metadata.PaintMirrorEnabled ?? false;
		};
		mirrorBtn.Selected += delegate
		{
			if (_ship != null)
			{
				_ship.Metadata.PaintMirrorEnabled = true;
			}
			mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOnSprite);
		};
		mirrorBtn.Deselected += delegate
		{
			if (_ship != null)
			{
				_ship.Metadata.PaintMirrorEnabled = false;
			}
			mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOffSprite);
		};
		mirrorBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			SelectionManager selectionManager = new SelectionManager();
			foreach (MirrorAxis axis in Enum.GetValues(typeof(MirrorAxis)))
			{
				MenuToggleItem menuToggleItem = contextMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("MirrorAxis/" + axis));
				menuToggleItem.SelectionController.SelectionManager = selectionManager;
				Ship? ship = _ship;
				menuToggleItem.IsSelected = ship != null && ship.Metadata.PaintMirrorAxis == axis;
				menuToggleItem.Selected += delegate
				{
					if (_ship != null)
					{
						_ship.Metadata.PaintMirrorAxis = axis;
					}
				};
			}
			contextMenu.AddSeparator();
			MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("PaintBox/ResetMirrorLines"));
			menuItem.ToolTips.TextProvider = Strings.KeyString("PaintBox/ResetMirrorLinesTip");
			menuItem.SelfInputActive = _ship != null && (_ship.Metadata.PaintCenterlineX.HasValue || _ship.Metadata.PaintCenterlineY.HasValue || _ship.Metadata.PaintCenterlineNESW.HasValue || _ship.Metadata.PaintCenterlineNWSE.HasValue);
			menuItem.Clicked += delegate
			{
				if (_ship != null)
				{
					_ship.Metadata.PaintCenterlineX = null;
					_ship.Metadata.PaintCenterlineY = null;
					_ship.Metadata.PaintCenterlineNESW = null;
					_ship.Metadata.PaintCenterlineNWSE = null;
				}
			};
			contextMenu.ShowNear(Root, mirrorBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		}, WidgetRules.Instance.RightClickCursor);
	}

	/// <summary>
	/// Creates and adds the brush selector to the specified box.
	/// </summary>
	[MemberNotNull("Brush")]
	private void AddBrushButton(GameGui gameGui, LayoutBox toolsBox)
	{
		ImageButton brushBtn = new ImageButton(WidgetRules.Instance.FlatPopoutButton);
		brushBtn.Size = new Vector2(50f, 50f);
		brushBtn.ToolTips.TextProvider = Strings.KeyString("PaintBox/BrushTip");
		brushBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("PaintBox/BrushDisabledTip");
		brushBtn.StateNormalTextRenderer.FontSize = 12;
		brushBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		brushBtn.StateNormalTextRenderer.HAlignment = HAlignment.Right;
		brushBtn.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		brushBtn.StateNormalTextRenderer.Padding = new Borders(3f);
		brushBtn.StateHighlightedTextRenderer.FontSize = 12;
		brushBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		brushBtn.StateHighlightedTextRenderer.HAlignment = HAlignment.Right;
		brushBtn.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		brushBtn.StateHighlightedTextRenderer.Padding = new Borders(3f);
		brushBtn.StatePressedTextRenderer.FontSize = 12;
		brushBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		brushBtn.StatePressedTextRenderer.HAlignment = HAlignment.Right;
		brushBtn.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		brushBtn.StatePressedTextRenderer.Padding = new Borders(3f);
		brushBtn.StateDisabledTextRenderer.FontSize = 12;
		brushBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		brushBtn.StateDisabledTextRenderer.HAlignment = HAlignment.Right;
		brushBtn.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		brushBtn.StateDisabledTextRenderer.Padding = new Borders(3f);
		toolsBox.AddChild(brushBtn);
		brushBtn.SelfInputActivated += delegate
		{
			brushBtn.ImageSprite.Shader = null;
		};
		brushBtn.SelfInputDeactivated += delegate
		{
			brushBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		LayoutBox brushBox = new LayoutBox();
		brushBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		brushBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		brushBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		brushBox.RenderSettings.TransformAnchor = new Vector2(0f, 1f);
		WidgetRules.AddBlur(brushBox);
		brushBox.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			if (Settings.UIAnimations)
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new ScaleInfluencer(new Vector2(0f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			}
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
		Image popoutConnector = new Image(WidgetRules.Instance.PopoutConnector);
		brushBox.Components.Add(new WidgetSingleChild<Image>(brushBox, popoutConnector));
		WidgetRelativeRectController brushBoxRectController = new WidgetRelativeRectController(brushBtn);
		brushBoxRectController.RestrictAutoSizeBounds = true;
		brushBoxRectController.SourceCorner = Corner.TopLeft;
		brushBoxRectController.TargetCorner = Corner.BottomLeft;
		brushBoxRectController.PositionOffset = new Vector2(0f, -10f);
		brushBox.Components.Add(brushBoxRectController);
		WidgetMenuFocusController brushBoxFocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), brushBox.Children);
		brushBoxFocusController.ToggleTrigger = brushBtn;
		brushBoxFocusController.EnableClickInsideToFocus = false;
		brushBoxFocusController.EnableClickOutsideToDefocus = true;
		brushBoxFocusController.EnableClickInsideToDefocus = false;
		brushBoxFocusController.EnableChainedWidgetChecking = true;
		brushBtn.Components.Add(brushBoxFocusController);
		WidgetDropTargetController brushBoxDropTargetController = new WidgetDropTargetController(brushBoxFocusController);
		brushBoxDropTargetController.DropTarget = brushBox;
		brushBtn.Components.Add(brushBoxDropTargetController);
		SelectionManager brushSelectionManager = new SelectionManager();
		for (int brushGroup = 0; brushGroup < gameGui.Rules.Brushes.Length; brushGroup++)
		{
			if (brushGroup > 0)
			{
				brushBox.AddChild(new MenuSeparator());
			}
			LayoutBox groupBox = new LayoutBox();
			groupBox.NineSlice.Flags = NineSliceFlags.None;
			groupBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			groupBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			groupBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftHorizontal, wrap: false, 5);
			groupBox.Children.BorderPadding = new Borders(10f);
			groupBox.Children.WidgetPadding = new Vector2(10f, 10f);
			brushBox.AddChild(groupBox);
			BrushRules[] array = gameGui.Rules.Brushes[brushGroup];
			foreach (BrushRules brush in array)
			{
				ImageListItem item = new ImageListItem(brush.Icon, WidgetRules.Instance.ToolButton);
				item.StateNormalNineSlice.Flags = NineSliceFlags.All;
				item.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
				item.StatePressedNineSlice.Flags = NineSliceFlags.All;
				item.StateDisabledNineSlice.Flags = NineSliceFlags.All;
				item.SelectedNineSlice.Flags = NineSliceFlags.All;
				item.StateNormalTextRenderer.FontSize = 12;
				item.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				item.StateNormalTextRenderer.HAlignment = HAlignment.Right;
				item.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
				item.StateHighlightedTextRenderer.FontSize = 12;
				item.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				item.StateHighlightedTextRenderer.HAlignment = HAlignment.Right;
				item.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
				item.StatePressedTextRenderer.FontSize = 12;
				item.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				item.StatePressedTextRenderer.HAlignment = HAlignment.Right;
				item.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
				item.StateDisabledTextRenderer.FontSize = 12;
				item.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				item.StateDisabledTextRenderer.HAlignment = HAlignment.Right;
				item.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
				item.SelectedTextRenderer.FontSize = 12;
				item.SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				item.SelectedTextRenderer.HAlignment = HAlignment.Right;
				item.SelectedTextRenderer.VAlignment = VAlignment.Bottom;
				item.Size = new Vector2(50f, 50f);
				if (brush.IconNameKey != null)
				{
					item.TextProvider = brush.IconNameKey;
				}
				item.ToolTips.TextProvider = brush.GetTooltipText();
				item.SelectionController.SelectionManager = brushSelectionManager;
				groupBox.AddChild(item);
				item.Selected += delegate
				{
					Brush = brush.Brush;
					if (brush.IconNameKey != null)
					{
						brushBtn.TextProvider = brush.IconNameKey;
					}
					brushBtn.ImageSprite.CopySpriteFrom(brush.Icon);
					brushBtn.ImageSprite.Shader = (brushBtn.IsInputActive ? null : WidgetRules.Instance.DisabledIconShader);
					brushBoxFocusController.RelinquishFocus();
				};
				item.Clicked += delegate
				{
					if (item.IsSelected)
					{
						brushBoxFocusController.RelinquishFocus();
					}
				};
				brushBtn.BeforeInputWhileActive(delegate
				{
					if (Inputs.GetBrushHotkey(brush).WasPressed)
					{
						item.IsSelected = true;
					}
				});
				item.IsSelected = brushGroup == 0 && groupBox.Children.Count == 1;
			}
		}
		brushBtn.BeforeInputWhileActive(delegate
		{
			brushBtn.SelfInputActive = (Game.Gui.GetSelectionState() as BaseDecalState)?.IsBrushCompatible ?? false;
		});
	}

	/// <summary>
	/// Creates the decal picker for the specified ship type and adds it to the specified box.
	/// </summary>
	private void AddDecalPicker(ShipRules shipRules, GameGui gameGui, LayoutBox box, Func<int> getLayer)
	{
		if (shipRules.Roofs.RoofDecalGroups == null)
		{
			return;
		}
		List<ScrollBox<TexturePicker.TextureItem>> groupBoxes = new List<ScrollBox<TexturePicker.TextureItem>>();
		_groupBoxes.Add(shipRules, groupBoxes);
		TabBox<ScrollBox<TexturePicker.TextureItem>> tabBox = new TabBox<ScrollBox<TexturePicker.TextureItem>>();
		tabBox.NineSlice.Flags = NineSliceFlags.None;
		tabBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		tabBox.DockedChildren.BorderPadding = new Borders(10f, 10f, 10f, 0f);
		tabBox.InputBlockMode = InputBlockMode.Auto;
		tabBox.TabsListBox.InputBlockMode = InputBlockMode.Auto;
		box.AddChild(tabBox);
		_groupButtonsBoxes.Add(shipRules, tabBox.TabsListBox);
		Dictionary<int, ScrollBox<TexturePicker.TextureItem>> favoriteDecalGroups = new Dictionary<int, ScrollBox<TexturePicker.TextureItem>>();
		Dictionary<int, ImageListItem> favoriteDecalGroupButtons = new Dictionary<int, ImageListItem>();
		Dictionary<Settings.FavoriteDecalArgs, TexturePicker.TextureItem> favoriteDecalButtons = new Dictionary<Settings.FavoriteDecalArgs, TexturePicker.TextureItem>();
		for (int group = 0; group < Rules.FavoriteDecalsGroups.Length; group++)
		{
			DecalGroupRules groupRules = Rules.FavoriteDecalsGroups[group];
			ScrollBox<TexturePicker.TextureItem> favoriteDecalsGroup = AddDecalsGroup(shipRules, gameGui, getLayer, groupRules, null, tabBox, group, out ImageListItem favoriteDecalsGroupBtn);
			favoriteDecalGroups.Add(group, favoriteDecalsGroup);
			favoriteDecalGroupButtons.Add(group, favoriteDecalsGroupBtn);
			favoriteDecalsGroupBtn.SelfActive = false;
			groupBoxes.Insert(group, favoriteDecalsGroup);
			foreach (Settings.FavoriteDecal fav in Settings.GetFavoriteDecals(group))
			{
				_OnFavoriteDecalAdded(null, new Settings.FavoriteDecalArgs(group, fav));
			}
		}
		WeakEventHandler.SubscribeStatic<Settings.FavoriteDecalArgs>(typeof(Settings), "FavoriteDecalAdded", _OnFavoriteDecalAdded);
		WeakEventHandler.SubscribeStatic<Settings.FavoriteDecalArgs>(typeof(Settings), "FavoriteDecalRemoved", _OnFavoriteDecalRemoved);
		DecalGroupRules[] roofDecalGroups = shipRules.Roofs.RoofDecalGroups;
		foreach (DecalGroupRules group2 in roofDecalGroups)
		{
			if (shipRules.Roofs.RoofDecalsByGroup.TryGetValue(group2, out List<ID<Decal>> decals))
			{
				ScrollBox<TexturePicker.TextureItem> groupBox = AddDecalsGroup(shipRules, gameGui, getLayer, group2, decals, tabBox, null, out ImageListItem _);
				groupBoxes.Add(groupBox);
			}
		}
		SelectableButton firstGroupBtn = tabBox.TabsListBox.Children.FirstOrDefault((SelectableButton w) => w.SelfActive);
		if (firstGroupBtn != null)
		{
			firstGroupBtn.IsSelected = true;
		}
		_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
		{
			tabBox.SelfActive = shipRules == _ship?.Rules;
		}));
		void _OnFavoriteDecalAdded(object? sender, Settings.FavoriteDecalArgs fd)
		{
			if (shipRules.Roofs.RoofDecals.TryGetValue(fd.Decal.ID, out var info))
			{
				Settings.FavoriteDecal decal = fd.Decal;
				IntVector2 rot0Size = ((decal.Rot0Size == IntVector2.Zero) ? info.DefaultBrushSize : fd.Decal.Rot0Size);
				TexturePicker.TextureItem btn = AddDecalButton(shipRules, gameGui, getLayer, fd.Decal.ID, rot0Size, fd.Decal.Invert, favoriteDecalGroups[fd.Group], null, allowFavorite: true, fd.Group);
				WidgetRules.AddWidgetLocationTweens(btn);
				favoriteDecalButtons.Add(fd, btn);
				favoriteDecalGroupButtons[fd.Group].SelfActive = true;
			}
		}
		void _OnFavoriteDecalRemoved(object? sender, Settings.FavoriteDecalArgs fd)
		{
			if (favoriteDecalButtons.Remove(fd, out TexturePicker.TextureItem btn))
			{
				favoriteDecalGroups[fd.Group].Children.Remove(btn);
				favoriteDecalGroupButtons[fd.Group].SelfActive = Enumerable.Count(favoriteDecalButtons.Keys, (Settings.FavoriteDecalArgs k) => k.Group == fd.Group) > 0;
			}
		}
	}

	/// <summary>
	/// Creates a decals tab group.
	/// </summary>
	private ScrollBox<TexturePicker.TextureItem> AddDecalsGroup(ShipRules shipRules, GameGui gameGui, Func<int> getLayer, DecalGroupRules group, List<ID<Decal>>? decals, TabBox<ScrollBox<TexturePicker.TextureItem>> tabBox, int? favGroup, out ImageListItem groupButton)
	{
		groupButton = new ImageListItem(group.Icon, null);
		groupButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
		groupButton.Size = new Vector2(50f, 50f);
		groupButton.AutoSize.AutoWidthMode = AutoSizeMode.Disable;
		groupButton.ToolTips.TextProvider = new ReloadableFuncString(() => StringTools.EscapeForXml(group.NameKey.ToString()));
		groupButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		groupButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		WidgetRules.AddWidgetLocationTweens(groupButton);
		if (group.IconTextKey != null)
		{
			groupButton.TextProvider = group.IconTextKey;
			groupButton.StateNormalTextRenderer.HAlignment = HAlignment.Right;
			groupButton.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
			groupButton.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			groupButton.StateNormalTextRenderer.XmlFormatting = true;
			groupButton.StateHighlightedTextRenderer.HAlignment = HAlignment.Right;
			groupButton.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
			groupButton.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			groupButton.StateHighlightedTextRenderer.XmlFormatting = true;
			groupButton.StatePressedTextRenderer.HAlignment = HAlignment.Right;
			groupButton.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
			groupButton.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			groupButton.StatePressedTextRenderer.XmlFormatting = true;
			groupButton.StateDisabledTextRenderer.HAlignment = HAlignment.Right;
			groupButton.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
			groupButton.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			groupButton.StateDisabledTextRenderer.XmlFormatting = true;
			groupButton.SelectedTextRenderer.HAlignment = HAlignment.Right;
			groupButton.SelectedTextRenderer.VAlignment = VAlignment.Bottom;
			groupButton.SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			groupButton.SelectedTextRenderer.XmlFormatting = true;
		}
		ScrollBox<TexturePicker.TextureItem> decalsBox = new ScrollBox<TexturePicker.TextureItem>();
		decalsBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		decalsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		decalsBox.Children.WidgetPadding = new Vector2(4f);
		decalsBox.NineSlice.Flags = NineSliceFlags.None;
		decalsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		decalsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		decalsBox.HorizontalScrollBar.SelfActive = false;
		decalsBox.VerticalScrollBar.SelfActive = false;
		decalsBox.UserData = groupButton;
		if (decals != null)
		{
			foreach (ID<Decal> id in decals)
			{
				AddDecalButton(shipRules, gameGui, getLayer, id, null, null, decalsBox, groupButton, allowFavorite: true);
			}
		}
		if (favGroup.HasValue)
		{
			WidgetDragAndDropTarget dragTarget = new WidgetDragAndDropTarget();
			dragTarget.DropCondition = (Widget _, object? data) => data is Settings.FavoriteDecal && (!Settings.ShiftClickToDragPartsAndDecals || (bool)Inputs.Game.AppendSelection);
			dragTarget.ReceivedDrop += _OnFavDecalMoved;
			decalsBox.Components.Add(dragTarget);
			WidgetDelegatedRenderer dragLineRenderer = new WidgetDelegatedRenderer(_OnRenderDragLine, decalsBox);
			decalsBox.ComponentToggles[dragLineRenderer] = new DragAndDropStateToggle(dragTarget, DragAndDropState.Hovering);
			decalsBox.Components.Add(dragLineRenderer);
		}
		decalsBox.BeforeDrawWhileActive(delegate
		{
			for (int i = 0; i < shipRules.Roofs.AtlasTextures.Length; i++)
			{
				shipRules.Roofs.AtlasTextures[i].SampleMode = TextureSampleMode.Linear;
			}
			foreach (TexturePicker.TextureItem current in decalsBox.Children)
			{
				Color vertexColor = current.ImageSprite.VertexColor;
				vertexColor.RGB = _colorPicker.Color.RGB;
				current.ImageSprite.VertexColor = vertexColor;
				if (_ship != null)
				{
					current.BackgroundSprite.VertexColor = _ship.Metadata.RoofBaseColor.RGB;
				}
			}
		});
		decalsBox.AfterDrawWhileActive(delegate
		{
			for (int i = 0; i < shipRules.Roofs.AtlasTextures.Length; i++)
			{
				shipRules.Roofs.AtlasTextures[i].SampleMode = shipRules.Roofs.DecalsAtlasParams.GetSampleMode();
			}
		});
		tabBox.AddTab(groupButton, decalsBox);
		return decalsBox;
		int GetRoleDragIndex()
		{
			float closestDist = float.MaxValue;
			Widget closestWidget = null;
			int closestWidgetIndex = -1;
			for (int i = 0; i < decalsBox.Children.Count; i++)
			{
				Widget w = decalsBox.Children[i];
				float dist = w.ScreenRect.DistanceTo(Root.UIMouseLocation);
				if (dist < closestDist)
				{
					closestDist = dist;
					closestWidget = w;
					closestWidgetIndex = i;
				}
			}
			Rect r = closestWidget.ScreenRect;
			if (Root.UIMouseLocation.X < r.Center.X)
			{
				return closestWidgetIndex;
			}
			return Mathx.Min(closestWidgetIndex + 1, decalsBox.Children.Count);
		}
		void _OnFavDecalMoved(object? sender, DragAndDropEventArgs e)
		{
			int newIndex = GetRoleDragIndex();
			int curIndex = decalsBox.Children.IndexOf((TexturePicker.TextureItem)e.SourceWidget);
			if (newIndex > curIndex)
			{
				newIndex--;
			}
			if (Settings.TryMoveFavoriteDecal(favGroup.Value, (Settings.FavoriteDecal)e.Data, newIndex))
			{
				decalsBox.Children.MoveChild((TexturePicker.TextureItem)e.SourceWidget, newIndex);
			}
		}
		void _OnRenderDragLine(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			using (App.Graphics.PushClipper(null))
			{
				int index = GetRoleDragIndex();
				float x;
				float y1;
				float y2;
				if (index < decalsBox.Children.Count)
				{
					Widget w = decalsBox.Children[index];
					Rect r = w.ScreenRect;
					x = r.Left - decalsBox.Children.WidgetPadding.X / 2f;
					y1 = r.Top;
					y2 = r.Bottom;
				}
				else
				{
					Widget w2 = decalsBox.Children[index - 1];
					Rect r2 = w2.ScreenRect;
					x = r2.Right + decalsBox.Children.WidgetPadding.X / 2f;
					y1 = r2.Top;
					y2 = r2.Bottom;
				}
				GameApp.Rules.Game.GameGui.Crew.RoleDragLine.Draw(new Vector2(x, y1), new Vector2(x, y2), Color.White);
			}
		}
	}

	/// <summary>
	/// Adds the specified decal to a group.
	/// </summary>
	private TexturePicker.TextureItem AddDecalButton(ShipRules shipRules, GameGui gameGui, Func<int> getLayer, ID<Decal> id, IntVector2? rot0Size, bool? invert, ScrollBox<TexturePicker.TextureItem> decalsBox, ImageListItem? groupButton, bool allowFavorite, int? favGroup = null)
	{
		DecalBrushState brushState = new DecalBrushState(Game, shipRules, id, this, (Ship ship) => ship.Metadata.RoofDecalColors[getLayer()], getLayer);
		if (rot0Size.HasValue)
		{
			brushState.Rot0Size = rot0Size.Value;
		}
		if (invert.HasValue)
		{
			brushState.Invert = invert.Value;
		}
		RoofDecalInfo info = shipRules.Roofs.RoofDecals[id];
		Texture tex = shipRules.Roofs.AtlasTextures[info.SubLayerIndex];
		TexturePicker.TextureItem item = new TexturePicker.TextureItem(tex);
		item.Size = new Vector2(52f, 52f);
		float deflateX = (float)info.Rot0MaxSize.X / 2f;
		float deflateY = (float)info.Rot0MaxSize.Y / 2f;
		item.ImageSprite.UVRect = info.UVRect.Inflate((0f - deflateX) / (float)tex.ActualSize.X, (0f - deflateY) / (float)tex.ActualSize.Y);
		item.ImageSprite.DesiredSize = brushState.Rot0Size;
		item.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		item.ImageSprite.Shader = shipRules.Roofs.DecalsShader;
		item.ImageSprite.VertexColor = new Color(1f, 1f, 1f, (!brushState.Invert) ? 1 : 0);
		item.ToolTips.Text = StringTools.EscapeForXml(id.ToString());
		item.TextProvider = ((brushState.Rot0Size != info.DefaultBrushSize) ? Strings.KeyStringFmt("Paintbox/DecalSizeFmt", brushState.Rot0Size.X, brushState.Rot0Size.Y) : null);
		item.StateNormalTextRenderer.HAlignment = HAlignment.Left;
		item.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		item.StateNormalTextRenderer.FontSize = 12;
		item.StateNormalTextRenderer.Padding = new Borders(3f, 0f, 0f, 2f);
		item.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		item.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
		item.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		item.StateHighlightedTextRenderer.FontSize = 12;
		item.StateHighlightedTextRenderer.Padding = new Borders(3f, 0f, 0f, 2f);
		item.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		item.StatePressedTextRenderer.HAlignment = HAlignment.Left;
		item.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		item.StatePressedTextRenderer.FontSize = 12;
		item.StatePressedTextRenderer.Padding = new Borders(3f, 0f, 0f, 2f);
		item.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		item.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
		item.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		item.StateDisabledTextRenderer.FontSize = 12;
		item.StateDisabledTextRenderer.Padding = new Borders(3f, 0f, 0f, 2f);
		item.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		item.SelectedTextRenderer.HAlignment = HAlignment.Left;
		item.SelectedTextRenderer.VAlignment = VAlignment.Bottom;
		item.SelectedTextRenderer.FontSize = 12;
		item.SelectedTextRenderer.Padding = new Borders(3f, 0f, 0f, 2f);
		item.SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		item.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		item.SelectionController.DeselectWhenDeactivated = true;
		item.SelectionController.EnableDeselect = true;
		item.ClickController.ClickMode = ClickMode.OnPress;
		item.ClickController.HotkeyMode = ClickMode.OnPress;
		item.UserData = new DecalTypeInfo(id, rot0Size, invert);
		decalsBox.AddChild(item);
		gameGui.SelectionStates.Add(item, brushState);
		item.Selected += delegate
		{
			if (rot0Size.HasValue)
			{
				brushState.Rot0Size = rot0Size.Value;
			}
			if (invert.HasValue)
			{
				brushState.Invert = invert.Value;
			}
		};
		if (!rot0Size.HasValue)
		{
			brushState.Rot0SizeChanged += delegate
			{
				item.ImageSprite.DesiredSize = brushState.Rot0Size;
				if (brushState.Rot0Size != info.DefaultBrushSize)
				{
					item.TextProvider = ((rot0Size.HasValue || brushState.Rot0Size != info.DefaultBrushSize) ? Strings.KeyStringFmt("Paintbox/DecalSizeFmt", brushState.Rot0Size.X, brushState.Rot0Size.Y) : null);
				}
				else
				{
					item.TextProvider = null;
					item.Text = "";
				}
			};
		}
		if (!invert.HasValue)
		{
			brushState.InvertChanged += delegate
			{
				item.ImageSprite.VertexColor = new Color(1f, 1f, 1f, (!brushState.Invert) ? 1 : 0);
			};
		}
		Image favoriteIcon;
		if (allowFavorite)
		{
			favoriteIcon = new Image(Rules.FavoriteSprite);
			favoriteIcon.AnchorRect = AnchorPresets.BottomRight;
			favoriteIcon.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			favoriteIcon.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			favoriteIcon.AutoSize.Anchor = new Vector2(1f, 1f);
			int index = item.Components.IndexOf(item.ImageSprite) + 1;
			item.Components.Insert(index, new WidgetSingleChild<Image>(item.StateNormalNineSlice, favoriteIcon));
			item.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ContextMenu contextMenu = new ContextMenu();
				Settings.FavoriteDecal fav = _GetFav();
				for (int i = 0; i < Rules.FavoriteDecalsGroups.Length; i++)
				{
					int group = i;
					MenuToggleItem favorite = contextMenu.AddToggleItem(ToggleButton.Style.Check, Rules.FavoriteDecalsGroups[group].NameKey, Settings.GetFavoriteDecals(group).Contains(fav));
					favorite.Clicked += delegate
					{
						if (!favorite.IsSelected)
						{
							Settings.AddFavoriteDecal(group, fav);
						}
						else
						{
							Settings.RemoveFavoriteDecal(group, fav);
						}
						_RefreshFavoriteIcon();
					};
				}
				if (!rot0Size.HasValue || !invert.HasValue)
				{
					contextMenu.AddSeparator();
					contextMenu.AddItem(Strings.KeyString("PaintBox/ResetDecal"), null, delegate
					{
						brushState.Rot0Size = info.DefaultBrushSize;
						brushState.Invert = false;
					});
				}
				contextMenu.ShowNearCursor(gameGui);
			}, WidgetRules.Instance.RightClickCursor);
			item.ConfigureAltClick(Inputs.General.UIFocusClick, delegate
			{
				Settings.FavoriteDecal decal = _GetFav();
				if (favGroup.HasValue)
				{
					Settings.RemoveFavoriteDecal(favGroup.Value, decal);
				}
				else if (Settings.IsDecalFavorited(decal))
				{
					for (int i = 0; i < Rules.FavoriteDecalsGroups.Length; i++)
					{
						Settings.RemoveFavoriteDecal(i, decal);
					}
				}
				else
				{
					Settings.AddFavoriteDecal(0, decal);
				}
				_RefreshFavoriteIcon();
			});
			item.Activated += delegate
			{
				_RefreshFavoriteIcon();
			};
			brushState.Rot0SizeChanged += delegate
			{
				_RefreshFavoriteIcon();
			};
			brushState.InvertChanged += delegate
			{
				_RefreshFavoriteIcon();
			};
		}
		if (favGroup.HasValue)
		{
			WidgetDragAndDropSource dragSource = new WidgetDragAndDropSource(_GetFav());
			Image dragWidget = new Image();
			dragWidget.Sprite.CopySettingsFrom(item.ImageSprite);
			dragWidget.Size = new Vector2(48f, 48f);
			dragSource.DragWidget = dragWidget;
			item.Components.Add(dragSource);
			dragWidget.BeforeDrawWhileActive(delegate
			{
				Color vertexColor = dragWidget.Sprite.VertexColor;
				vertexColor.RGB = _colorPicker.Color.RGB;
				dragWidget.Sprite.VertexColor = vertexColor;
			});
		}
		return item;
		Settings.FavoriteDecal _GetFav()
		{
			return new Settings.FavoriteDecal(id, rot0Size ?? brushState.Rot0Size, invert ?? brushState.Invert);
		}
		void _RefreshFavoriteIcon()
		{
			Settings.FavoriteDecal fav = _GetFav();
			favoriteIcon.SelfActive = Settings.IsDecalFavorited(fav, favGroup);
		}
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (Sim.PlayerInput.GetSingleSelectedShip() != _ship)
		{
			OnCloseClicked(null, null);
			return;
		}
		_undoBtn.SelfInputActive = _ship.PaintHistory.HasUndo;
		if (_undoBtn.SelfInputActive && Inputs.Design.Undo.WasPressed)
		{
			OnUndoClicked(null, null);
		}
		_redoBtn.SelfInputActive = _ship.PaintHistory.HasRedo;
		if (_redoBtn.SelfInputActive && Inputs.Design.Redo.WasPressed)
		{
			OnRedoClicked(null, null);
		}
		_clearAllBtn.SelfInputActive = _ship.DecalLayers.Any((DecalsManager dm) => dm.Count > 0);
		_centerlineX.SelfActive = _ship.Metadata.PaintMirrorEnabled && _isDecalTabSelected && (_ship.Metadata.PaintMirrorAxis & MirrorAxis.Vertical) != 0;
		_centerlineY.SelfActive = _ship.Metadata.PaintMirrorEnabled && _isDecalTabSelected && (_ship.Metadata.PaintMirrorAxis & MirrorAxis.Horizontal) != 0;
		_centerlineNESW.SelfActive = _ship.Metadata.PaintMirrorEnabled && _isDecalTabSelected && (_ship.Metadata.PaintMirrorAxis & MirrorAxis.DiagonalNESW) != 0;
		_centerlineNWSE.SelfActive = _ship.Metadata.PaintMirrorEnabled && _isDecalTabSelected && (_ship.Metadata.PaintMirrorAxis & MirrorAxis.DiagonalNWSE) != 0;
		using TempList<Widget> stateBtns = TempList<Widget>.Alloc();
		if (Game.Gui.GetSelectionState() is BaseDecalState state)
		{
			state.GetContextButtons(stateBtns);
		}
		using (List<Widget>.Enumerator enumerator = stateBtns.GetEnumerator())
		{
			Widget nextStateBtn = (enumerator.MoveNext() ? enumerator.Current : null);
			for (int i = 0; i < _contextBox.Children.Count; i++)
			{
				Widget child = _contextBox.Children[i];
				if (child == nextStateBtn)
				{
					nextStateBtn = (enumerator.MoveNext() ? enumerator.Current : null);
					continue;
				}
				Game.Gui.IndicatorBlockers.Remove(child);
				_contextBox.Children.RemoveAt(i);
				i--;
			}
			while (nextStateBtn != null)
			{
				_contextBox.AddChild(nextStateBtn);
				Game.Gui.IndicatorBlockers.Add(nextStateBtn);
				nextStateBtn = (enumerator.MoveNext() ? enumerator.Current : null);
			}
		}
		if (_groupButtonsBoxes.TryGetValue(_ship.Rules, out ListBox groupButtonsBox))
		{
			for (int i2 = 0; i2 < Inputs.Parts.SelectPartGroup.Length; i2++)
			{
				if (Inputs.Parts.SelectPartGroup[i2].WasPressed)
				{
					SelectableButton btn = groupButtonsBox.Children.Where((SelectableButton selectableButton) => selectableButton.SelfActive).ElementAtOrDefault(i2);
					if (btn != null)
					{
						btn.IsSelected = true;
					}
				}
			}
		}
		_updatingUIState?.Invoke();
	}

	/// <summary>
	/// Called when the paint toolbox is activated.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		_ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (_ship == null)
		{
			SelfActive = false;
			return;
		}
		_prevCameraTargetRot = ((Sim.Camera.ViewController.FrameOfRotation != null) ? Direction.Zero : Sim.Camera.ViewController.FRTargetRotation);
		_prevCameraTargetZoom = Sim.Camera.ViewController.FRTargetZoomScale;
		Sim.Camera.ViewController.FRTargetZoomScale = Sim.Camera.ViewController.FRZoomScale;
		Root.AddOneTimePreDrawCallback(delegate
		{
			if (_ship != null)
			{
				float num = _ship.GetWorldBoundingRadius(1f) * 2f;
				if (Sim.Camera.ViewController.ZoomInToFit(new Vector2(num, num)) || !_ship.WorldBoundingCircle.Contains(Sim.Camera.WorldLocation))
				{
					Sim.Camera.ViewController.FocusOn(_ship, append: false, playSound: false, cancelOnArrival: true);
				}
				Sim.Camera.ViewController.SetFrameOfReference(new UnbreakableFrameOfReference(_ship));
				Sim.Camera.ViewController.SetFrameOfRotation(Settings.PaintAutoRotate ? new UnbreakableFrameOfRotation(_ship) : null, keepWorldRotation: true, Settings.PaintAutoRotate);
				if (Settings.PaintAutoRotate)
				{
					Sim.Camera.ViewController.FRTargetRotation = _ship.FlightDirection + Angle.Ninety;
				}
			}
		}, int.MaxValue);
		Game.Gui.ShipGui.OverrideShowShipInteriors = false;
		_wasInDirectControlMode = Game.Gui.ShipGui.ShipsCard.DirectControlEnabled;
		Game.Gui.StateSelectionManager.ClearSelected();
		Sim.Overlays.DimBackground = true;
		Sim.Overlays.ShowShipGrid = true;
	}

	/// <summary>
	/// Called when the paint toolbox is deactivated.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		Game.Gui.ShipGui.OverrideShowShipInteriors = null;
		Game.Gui.ShipGui.ShipsCard.DirectControlEnabled = _wasInDirectControlMode;
		Sim.Camera.ViewController.SetFrameOfReference((_ship != null && Sim.Camera.ViewController.IsFocusedOn(_ship, only: true)) ? _ship : null);
		Sim.Camera.ViewController.SetFrameOfRotation(null);
		if (Settings.PaintAutoRotate)
		{
			Sim.Camera.ViewController.FRTargetRotation = _prevCameraTargetRot;
		}
		if (Settings.RestoreZoomOnToolboxExit)
		{
			Sim.Camera.ViewController.FRTargetZoomScale = _prevCameraTargetZoom;
			Sim.Camera.ViewController.TempSuppressZoomAtCursor = true;
		}
		Sim.Overlays.DimBackground = false;
		Sim.Overlays.ShowShipGrid = false;
		_centerlineX.SelfActive = false;
		_centerlineY.SelfActive = false;
		_centerlineNESW.SelfActive = false;
		_centerlineNWSE.SelfActive = false;
		_ship = null;
	}

	/// <summary>
	/// Called when the window box's close button is clicked.
	/// </summary>
	private void OnCloseClicked(object? sender, EventArgs? e)
	{
		SelfActive = false;
	}

	/// <summary>
	/// Called when the player has clicked to perform an undo.
	/// </summary>
	private void OnUndoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.PaintHistory.HasUndo && _ship.PaintHistory.LatestUndo.CanApply())
		{
			_ship.PaintHistory.PerformUndo();
			App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
		}
	}

	/// <summary>
	/// Called when the player has clicked to perform a redo.
	/// </summary>
	private void OnRedoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.PaintHistory.HasRedo && _ship.PaintHistory.LatestRedo.CanApply())
		{
			_ship.PaintHistory.PerformRedo();
			App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
		}
	}

	/// <summary>
	/// Called when the save button is clicked.
	/// </summary>
	private void OnSaveClicked(object? sender, EventArgs e)
	{
		_ship?.ShowSaveDialog(renameShip: true);
	}

	/// <summary>
	/// Called when the load button is clicked.
	/// </summary>
	private async void OnLoadClicked(object? sender, EventArgs e)
	{
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Load);
		if (filename == null || _ship?.Sim != Sim)
		{
			return;
		}
		using Ship prototype = Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: true);
		if (prototype != null)
		{
			if (prototype.Rules != _ship?.Rules)
			{
				OneButtonDialog.Show(Strings.GetText("Misc/ShipClassIncompatible"));
			}
			else
			{
				LoadPaintFromShip(prototype, _ship);
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to save the paint scheme.
	/// </summary>
	private void OnSaveSchemeClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			PaintScheme ps = _ship.Metadata.GetPaintScheme();
			if (!Settings.PaintSchemes.Contains(ps))
			{
				Settings.PaintSchemes.Add(ps);
				OneButtonDialog.Show(Strings.GetText("PaintBox/PaintSchemeSaved"));
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to load a paint scheme.
	/// </summary>
	private async void OnLoadSchemeClicked(object? sender, EventArgs e)
	{
		if (_ship == null || _ship?.Sim != Sim)
		{
			return;
		}
		PaintScheme ps = await PaintSchemeDialog.Show(_ship.Rules);
		if (!(ps != null))
		{
			return;
		}
		using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(_ship);
		pui.LoadPaintScheme(ps);
		_ship.PaintHistory.RegisterUpdate(pui);
		Game.NetManager.EnqueueInput(new MPUpdatePaintInput(pui));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
	}

	/// <summary>
	/// Called when the player clicks to save their default paint scheme.
	/// </summary>
	private void OnSaveDefaultSchemeClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			Settings.DefaultPaintScheme = _ship.Metadata.GetPaintScheme();
		}
	}

	/// <summary>
	/// Called when the player clicks to load their default paint scheme.
	/// </summary>
	private void OnLoadDefaultSchemeClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		PaintScheme ps = Settings.DefaultPaintScheme;
		if ((object)ps == null)
		{
			return;
		}
		using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(_ship);
		pui.LoadPaintScheme(ps);
		_ship.PaintHistory.RegisterUpdate(pui);
		Game.NetManager.EnqueueInput(new MPUpdatePaintInput(pui));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
	}

	/// <summary>
	/// Called when the player clicks to clear all decals.
	/// </summary>
	private void OnClearAllClicked(object? sender, EventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		using PaintUpdateInfo pui = PaintUpdateInfo.Alloc(_ship);
		pui.ClearAllDecals();
		_ship.PaintHistory.RegisterUpdate(pui);
		Game.NetManager.EnqueueInput(new MPUpdatePaintInput(pui));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
	}

	/// <summary>
	/// Called when the player is dragging a role button and the position line should be rendered.
	/// </summary>
	private void OnRenderDragLine(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
	{
		int index = GetLayerDragIndex();
		Widget w = _layersBox.Children[index];
		Rect r = w.ScreenRect;
		float x1 = r.Left;
		float x2 = r.Right;
		float y = r.Top - _layersBox.Children.WidgetPadding.Y / 2f;
		Rules.LayerDragLine.Draw(new Vector2(x1, y), new Vector2(x2, y), Color.White);
	}

	/// <summary>
	/// Called when the player drags a decal layer.
	/// </summary>
	private void OnLayerMoved(object? sender, DragAndDropEventArgs e)
	{
		if (_ship == null)
		{
			return;
		}
		LayerItem item = (LayerItem)e.SourceWidget;
		int curIndex = _layersBox.Children.IndexOf(item);
		int newIndex = GetLayerDragIndex();
		if (newIndex > curIndex)
		{
			newIndex--;
		}
		if (newIndex == curIndex)
		{
			return;
		}
		int fromLayer = GameApp.Rules.DecalLayers - curIndex - 1;
		int toLayer = GameApp.Rules.DecalLayers - newIndex - 1;
		using (PaintUpdateInfo pui = PaintUpdateInfo.Alloc(_ship))
		{
			pui.MoveLayer(fromLayer, toLayer, moveColor: true);
			_ship.PaintHistory.RegisterUpdate(pui);
			MPUpdatePaintInput mpInput = new MPUpdatePaintInput(pui);
			mpInput.PaintUpdated += _OnPaintUpdated;
			Game.NetManager.EnqueueInput(mpInput);
			_ship.Metadata.HasUnsavedChanges = true;
			App.Audio.Play(Rules.PaintSound, AudioGroups.Effects);
		}
		void _OnPaintUpdated(object? obj, EventArgs e2)
		{
			_layersBox.Children.MoveChild(item, newIndex);
			for (int i = 0; i < GameApp.Rules.DecalLayers; i++)
			{
				int newItemLayer = GameApp.Rules.DecalLayers - i - 1;
				LayerItem layerItem = _layersBox.Children[i];
				layerItem.Layer = newItemLayer;
				layerItem.TextProvider = Strings.KeyStringFmt("PaintBox/DecalsLayerFmt", newItemLayer + 1);
			}
		}
	}

	/// <summary>
	/// Returns the index to where the player is dragging a layer.
	/// </summary>
	private int GetLayerDragIndex()
	{
		float closestDist = float.MaxValue;
		Widget closestWidget = null;
		int closestWidgetIndex = -1;
		for (int i = 0; i < _layersBox.Children.Count; i++)
		{
			Widget w = _layersBox.Children[i];
			float dist = w.ScreenRect.DistanceTo(Root.UIMouseLocation);
			if (dist < closestDist)
			{
				closestDist = dist;
				closestWidget = w;
				closestWidgetIndex = i;
			}
		}
		Rect r = closestWidget.ScreenRect;
		if (Root.UIMouseLocation.Y < r.Center.Y)
		{
			return closestWidgetIndex;
		}
		return Mathx.Min(closestWidgetIndex + 1, _layersBox.Children.Count - 1);
	}
}
