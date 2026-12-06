using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui.Brushes;
using Cosmoteer.Game.Gui.Build.Stats;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Gui.Paint;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Gui.ToolTips;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Graphics;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Cameras;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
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
using Halfling.Gui.Components.Hierarchy;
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
using Halfling.Logging;
using Halfling.Pooling;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// The toolbox that contains all of the parts, doors, and other ship design options.
/// </summary>
internal class BuildToolbox : LayoutBox, IBuildModeProvider, IShipToolbox
{
	/// <summary>
	/// <see cref="P:Halfling.Gui.Widget.UserData" /> for containers of parented 'sub-parts'.
	/// </summary>
	private record struct SubContainerUserData(SelectableButton GroupButton)
	{
		public static explicit operator SelectableButton(SubContainerUserData data)
		{
			return data.GroupButton;
		}
	}

	private record struct EditorGroupBoxInfo(LayoutBox<Widget, Widget> Box, SelectionManager? SubGroupManager);

	private record struct SubPart(PartRules Part, int SortOrder);

	private record struct PartWidgetDragData(PartRules Rules, bool IsStacked);

	/// <summary>
	/// enum for the sound build types
	/// </summary>
	private enum BuildSoundType
	{
		None,
		Structure,
		Corridor,
		SmallModule,
		MediumModule,
		LargeModule,
		Door
	}

	public const int MAX_PART_ROWS = 3;

	private static readonly Vector2 PART_BUTTON_SMALL;

	private static readonly Vector2 PART_BUTTON_LARGE;

	private static readonly ImageListItem PART_BUTTON;

	private readonly Dictionary<ShipRules, List<LayoutBox<Widget, Widget>>> _groupBoxes = new Dictionary<ShipRules, List<LayoutBox<Widget, Widget>>>();

	private readonly Dictionary<ShipRules, Halfling.Gui.ListBox> _groupButtonsBoxes = new Dictionary<ShipRules, Halfling.Gui.ListBox>();

	private readonly Dictionary<PartRules, (ImageListItem groupButton, ScrollBox groupBox, ImageListItem mainPartButton)> _stackedPartGroups = new Dictionary<PartRules, (ImageListItem, ScrollBox, ImageListItem)>();

	private readonly Dictionary<Widget, int> _buttonSortIndexes = new Dictionary<Widget, int>();

	private readonly Dictionary<DoorRules, SelectableButton> _doorButtons = new Dictionary<DoorRules, SelectableButton>();

	private ScrollBox? _selectedPartsBox;

	private readonly CenterlineAdjuster _centerlineX;

	private readonly CenterlineAdjuster _centerlineY;

	private readonly CenterlineAdjuster _centerlineNESW;

	private readonly CenterlineAdjuster _centerlineNWSE;

	private readonly Image _blueprintUnderlay;

	private readonly LayoutBox _contextBox;

	private ImageButton _undoBtn;

	private ImageButton _redoBtn;

	private MenuCategory _menu;

	private Halfling.Gui.MenuItem _saveSelectedBtn;

	private Halfling.Gui.MenuItem _discardBtn;

	private Halfling.Gui.MenuItem _clearBtn;

	private Halfling.Gui.MenuItem _clearInvalidBtn;

	private Halfling.Gui.MenuItem _recenterBtn;

	private Halfling.Gui.MenuItem _forgetDestroyedBtn;

	private ImageListItem _repairToolBtn;

	private ToggledImageButton _blueprintsToggle;

	private ImageButton _brushBtn;

	private readonly Halfling.Gui.Button _constructBtn;

	private readonly Halfling.Gui.Button _repairAllBtn;

	private readonly Halfling.Gui.Button _cancelAllBtn;

	private ToggleButton _hireCrewToggle;

	private Halfling.Gui.ScrollBar _numCrewScrollBar;

	private readonly Halfling.Gui.Label _vitalWarningLbl;

	private readonly BuildToolboxStatsGui _statsGui;

	private ImageListItem _selectPartsBtn;

	private SelectPartsState _selectPartsState;

	private bool _wasPaused;

	private bool _wasShowingInteriors;

	private bool _wasInDirectControlMode;

	private Direction _prevCameraTargetRot;

	private float _prevCameraTargetZoom;

	private Action? _updatingUIState;

	private Ship? _ship;

	private readonly Texture _ftlOverlayTex;

	private readonly IntRect _largestShipBounds;

	private List<PendingFtlDrive>? _cachedPendingFtlDrives;

	private bool _needRecalculateFtlEfficiency;

	private readonly Dictionary<ID<ResourceRules>, int> _availableResources = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, CostedQuantities> _buyableResources = new Dictionary<ID<ResourceRules>, CostedQuantities>();

	private readonly Dictionary<ID<ResourceRules>, CostedQuantities> _refundableResources = new Dictionary<ID<ResourceRules>, CostedQuantities>();

	private BatchedCappedLineRenderer<IResourceSink, IResourceSource>? _resourceTransferLineCrewColorOverlays;

	private BatchedCappedLineRenderer<IResourceSink, IResourceSource>? _resourceTransferLineSourceColorOverlays;

	private StackedPartButton? _lastStackedButtonClicked;

	private Halfling.Gui.Button? _curSubPartsCloseButton;

	/// <summary>
	/// Gets the GameRoot that owns this BuildToolbox.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this BuildToolbox.
	/// </summary>
	public BuildGuiRules Rules => Game.Rules.GameGui.Build;

	/// <summary>
	/// Gets the primary widget that should be used for determining placement of the tool buttons.
	/// </summary>
	public Widget PrimaryWidget { get; }

	/// <summary>
	/// Gets the button to replace the ship design with a loaded one.
	/// </summary>
	public Halfling.Gui.MenuItem? LoadReplaceButton { get; private set; }

	/// <summary>
	/// Gets the button to load a ship design into the current one.
	/// </summary>
	public Halfling.Gui.MenuItem? LoadIntoButton { get; private set; }

	/// <summary>
	/// Gets whether the player is editing the blueprints as opposed to the ship itself.
	/// </summary>
	public bool IsEditingBlueprints => _blueprintsToggle.IsSelected;

	/// <summary>
	/// Gets whether the mouse cursor is over any of the context buttons.
	/// </summary>
	public bool IsMouseOverContextButtons => _contextBox.Children.Any((Widget w) => w.IsMouseOver);

	/// <summary>
	/// Gets the current brush to use when adding parts to the ship.
	/// </summary>
	public TileBrush Brush { get; private set; }

	/// <summary>
	/// Static constructor to initialize default widgets.
	/// </summary>
	static BuildToolbox()
	{
		PART_BUTTON_SMALL = new Vector2(54f);
		PART_BUTTON_LARGE = new Vector2(92f);
		PART_BUTTON = new ImageListItem(WidgetRules.Instance.ToolButton);
		PART_BUTTON.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		PART_BUTTON.ImageSprite.ScaleMode = SpriteScaleMode.None;
		PART_BUTTON.ImageSprite.Clipped = true;
		PART_BUTTON.StateNormalTextRenderer.HAlignment = HAlignment.Left;
		PART_BUTTON.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		PART_BUTTON.StateNormalTextRenderer.OversizeMode = OversizeMode.Wrap;
		PART_BUTTON.StateNormalTextRenderer.FontSize = 12;
		PART_BUTTON.StateNormalTextRenderer.Padding = new Borders(1f, 0f, 0f, 0f);
		PART_BUTTON.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		PART_BUTTON.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
		PART_BUTTON.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		PART_BUTTON.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Wrap;
		PART_BUTTON.StateHighlightedTextRenderer.FontSize = 12;
		PART_BUTTON.StateHighlightedTextRenderer.Padding = new Borders(1f, 0f, 0f, 0f);
		PART_BUTTON.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		PART_BUTTON.StatePressedTextRenderer.HAlignment = HAlignment.Left;
		PART_BUTTON.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		PART_BUTTON.StatePressedTextRenderer.OversizeMode = OversizeMode.Wrap;
		PART_BUTTON.StatePressedTextRenderer.FontSize = 12;
		PART_BUTTON.StatePressedTextRenderer.Padding = new Borders(1f, 0f, 0f, 0f);
		PART_BUTTON.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		PART_BUTTON.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
		PART_BUTTON.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		PART_BUTTON.StateDisabledTextRenderer.OversizeMode = OversizeMode.Wrap;
		PART_BUTTON.StateDisabledTextRenderer.FontSize = 12;
		PART_BUTTON.StateDisabledTextRenderer.Padding = new Borders(1f, 0f, 0f, 0f);
		PART_BUTTON.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		PART_BUTTON.SelectedTextRenderer.HAlignment = HAlignment.Left;
		PART_BUTTON.SelectedTextRenderer.VAlignment = VAlignment.Bottom;
		PART_BUTTON.SelectedTextRenderer.OversizeMode = OversizeMode.Wrap;
		PART_BUTTON.SelectedTextRenderer.FontSize = 12;
		PART_BUTTON.SelectedTextRenderer.Padding = new Borders(1f, 0f, 0f, 0f);
		PART_BUTTON.SelectedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
	}

	/// <summary>
	/// Creates the build toolbox.
	/// </summary>
	public BuildToolbox(GameRoot game, GameGui gameGui)
	{
		BuildToolbox buildToolbox = this;
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (gameGui == null)
		{
			throw new ArgumentNullException("gameGui");
		}
		Game = game;
		_largestShipBounds = IntRect.Zero;
		ShipRules[] ships = GameApp.Rules.Ships;
		foreach (ShipRules sr in ships)
		{
			_largestShipBounds = IntRect.BoundRects(in _largestShipBounds, in sr.MaxBorders);
		}
		_ftlOverlayTex = App.Graphics.Textures.Create(_largestShipBounds.Size, 1, TextureSampleMode.Point, TextureUVMode.Clamp, TextureUVMode.Clamp, PerformanceMode.Dynamic);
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
			App.Audio.Play(buildToolbox.Game.Gui.Rules.OpenBuildRepairMenuSound, AudioGroups.Interface);
		}));
		Triggers.Add(new WidgetDeactivatedTrigger((Widget w) =>
		{
			App.Audio.Play(buildToolbox.Game.Gui.Rules.CloseNonCommsMenuSound, AudioGroups.Interface);
		}));
		ToolTipDisplay = gameGui.ToolTipAbove;
		_centerlineX = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildX, () => buildToolbox._ship);
		_centerlineX.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineX.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineX);
		_centerlineY = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildY, () => buildToolbox._ship);
		_centerlineY.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineY.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineY);
		_centerlineNESW = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildNESW, () => buildToolbox._ship);
		_centerlineNESW.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNESW.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNESW);
		_centerlineNWSE = new CenterlineAdjuster(gameGui, Rules.MirrorLine, CenterlineAdjuster.Centerline.BuildNWSE, () => buildToolbox._ship);
		_centerlineNWSE.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_centerlineNWSE.SelfActive = false;
		gameGui.RootWidget.AddChild(_centerlineNWSE);
		WindowBox windowBox = new WindowBox(WidgetRules.Instance.FixedWindowBox);
		windowBox.DockMode = DockMode.Bottom;
		windowBox.TitleTextProvider = Strings.KeyString("BuildBox/Title");
		windowBox.TitleLabel.TextRenderer.HAlignment = HAlignment.Left;
		windowBox.TitleLabel.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		windowBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		windowBox.AutoSize.Anchor = new Vector2(0f, 1f);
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
		windowBox.CloseButton.Hotkey = Inputs.Design.BuildClose;
		WidgetRules.AddBlur(windowBox);
		DockedChildren.Add(windowBox);
		gameGui.IndicatorBlockers.Add(windowBox);
		PrimaryWidget = windowBox;
		_blueprintUnderlay = new Image();
		_blueprintUnderlay.Sprite.VertexColor = Rules.BlueprintUnderlayColor;
		_blueprintUnderlay.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_blueprintUnderlay.SelfActive = false;
		windowBox.Components.Insert(windowBox.Components.IndexOf(windowBox.DockedChildren), new WidgetSingleChild<Image>(windowBox, _blueprintUnderlay));
		_contextBox = new LayoutBox();
		_contextBox.AnchorRect = AnchorPresets.BottomStretch;
		_contextBox.Top = -60f;
		_contextBox.NineSlice.Flags = NineSliceFlags.None;
		_contextBox.InputBlockMode = InputBlockMode.Auto;
		_contextBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterBottom;
		_contextBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 10f);
		_contextBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_contextBox.Children.ClipChildren = false;
		_contextBox.DockedChildren.ClipChildren = false;
		_contextBox.DockedChildren.CullChildren = false;
		AddChild(_contextBox);
		_vitalWarningLbl = new Halfling.Gui.Label();
		_vitalWarningLbl.AnchorRect = AnchorPresets.BottomLeft;
		_vitalWarningLbl.Location = new Vector2(10f, -70f);
		_vitalWarningLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		_vitalWarningLbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		_vitalWarningLbl.AutoSize.Anchor = new Vector2(0f, 1f);
		_vitalWarningLbl.AutoSize.MaxWidth = 300f;
		_vitalWarningLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		_vitalWarningLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
		_vitalWarningLbl.TextRenderer.Shader = WidgetRules.Instance.PulsingTextShader;
		_vitalWarningLbl.TextRenderer.XmlFormatting = true;
		_vitalWarningLbl.TextRenderer.Padding = new Borders(5f);
		_vitalWarningLbl.TextRenderer.HAlignment = HAlignment.Left;
		_vitalWarningLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
		_vitalWarningLbl.SelfActive = false;
		AddChild(_vitalWarningLbl);
		_numCrewScrollBar = null;
		_hireCrewToggle = null;
		_statsGui = new BuildToolboxStatsGui(this, gameGui, (LayoutBox box) =>
		{
			buildToolbox.AddConfigOptions(box, gameGui);
		});
		_statsGui.AnchorRect = AnchorPresets.BottomRight;
		_statsGui.AutoSize.Anchor = new Vector2(1f, 1f);
		_statsGui.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		_statsGui.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		_statsGui.ToolTipDisplay = gameGui.ToolTipRight;
		AddChild(_statsGui);
		LayoutBox toolsBox = new LayoutBox();
		toolsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		toolsBox.DockMode = DockMode.Left;
		toolsBox.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		toolsBox.NineSlice.Flags = NineSliceFlags.Right;
		toolsBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftVertical, wrap: false, 2);
		toolsBox.Children.BorderPadding = new Borders(10f);
		toolsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		windowBox.DockedChildren.Add(toolsBox);
		AddGrabPartButton(toolsBox, gameGui);
		AddMirrorModeButton(toolsBox);
		AddSelectPartsButton(toolsBox, gameGui);
		AddBlueprintsToggle(toolsBox);
		AddRemovePartButton(toolsBox, gameGui);
		AddBrushButton(toolsBox, gameGui);
		AddRepairToolButton(toolsBox, gameGui);
		LayoutBox rightBox = new LayoutBox();
		rightBox.DockMode = DockMode.Right;
		rightBox.Width = 200f;
		rightBox.NineSlice.Flags = NineSliceFlags.None;
		rightBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		rightBox.Children.BorderPadding = new Borders(10f);
		windowBox.DockedChildren.Add(rightBox);
		_constructBtn = new Halfling.Gui.Button(WidgetRules.Instance.GoodButton);
		_constructBtn.SelfActive = false;
		_constructBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_constructBtn.TextProvider = Strings.KeyString("BuildBox/Construct");
		_constructBtn.Hotkey = Inputs.Design.Construct;
		_constructBtn.ToolTips.Text = " ";
		_constructBtn.ToolTips.InputDisabledText = " ";
		_constructBtn.ToolTipDisplay = gameGui.ToolTipAboveNoWrap;
		_constructBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_constructBtn.StateNormalTextRenderer.FontStyle = FontStyle.Bold;
		_constructBtn.StateNormalTextRenderer.XmlFormatting = true;
		_constructBtn.StateNormalTextRenderer.Padding = new Borders(10f);
		_constructBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_constructBtn.StateHighlightedTextRenderer.FontStyle = FontStyle.Bold;
		_constructBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_constructBtn.StateHighlightedTextRenderer.Padding = new Borders(10f);
		_constructBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_constructBtn.StatePressedTextRenderer.FontStyle = FontStyle.Bold;
		_constructBtn.StatePressedTextRenderer.XmlFormatting = true;
		_constructBtn.StatePressedTextRenderer.Padding = new Borders(10f);
		_constructBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_constructBtn.StateDisabledTextRenderer.FontStyle = FontStyle.Bold;
		_constructBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_constructBtn.StateDisabledTextRenderer.Padding = new Borders(10f);
		_constructBtn.Clicked += OnConstructClicked;
		_constructBtn.ToolTips.AboutToBeDisplayed += OnConstructTooltipsDisplaying;
		rightBox.AddChild(_constructBtn);
		_repairAllBtn = new Halfling.Gui.Button(_constructBtn);
		_repairAllBtn.TextProvider = Strings.KeyString("BuildBox/RepairAll");
		_repairAllBtn.Clicked += OnRepairAllClicked;
		_repairAllBtn.ToolTips.AboutToBeDisplayed += OnRepairAllTooltipsDisplaying;
		rightBox.AddChild(_repairAllBtn);
		_cancelAllBtn = new Halfling.Gui.Button(WidgetRules.Instance.BadButton);
		_cancelAllBtn.SelfActive = false;
		_cancelAllBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_cancelAllBtn.TextProvider = Strings.KeyString("BuildBox/CancelAll");
		_cancelAllBtn.Hotkey = Inputs.Design.Construct;
		_cancelAllBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/CancelAllTip");
		_cancelAllBtn.ToolTipDisplay = gameGui.ToolTipAbove;
		_cancelAllBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_cancelAllBtn.StateNormalTextRenderer.FontStyle = FontStyle.Bold;
		_cancelAllBtn.StateNormalTextRenderer.XmlFormatting = true;
		_cancelAllBtn.StateNormalTextRenderer.Padding = new Borders(10f);
		_cancelAllBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_cancelAllBtn.StateHighlightedTextRenderer.FontStyle = FontStyle.Bold;
		_cancelAllBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_cancelAllBtn.StateHighlightedTextRenderer.Padding = new Borders(10f);
		_cancelAllBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_cancelAllBtn.StatePressedTextRenderer.FontStyle = FontStyle.Bold;
		_cancelAllBtn.StatePressedTextRenderer.XmlFormatting = true;
		_cancelAllBtn.StatePressedTextRenderer.Padding = new Borders(10f);
		_cancelAllBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_cancelAllBtn.StateDisabledTextRenderer.FontStyle = FontStyle.Bold;
		_cancelAllBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_cancelAllBtn.StateDisabledTextRenderer.Padding = new Borders(10f);
		_cancelAllBtn.Clicked += OnCancelAllClicked;
		rightBox.AddChild(_cancelAllBtn);
		rightBox.ComponentToggles[rightBox] = new OrToggle(new SelfActiveStateToggle(_constructBtn, onWhenActive: true), new SelfActiveStateToggle(_repairAllBtn, onWhenActive: true), new SelfActiveStateToggle(_cancelAllBtn, onWhenActive: true));
		AddMenus(windowBox.TitleBox);
		ShipRules[] ships2 = GameApp.Rules.Ships;
		foreach (ShipRules shipRules in ships2)
		{
			List<LayoutBox<Widget, Widget>> groupBoxes = new List<LayoutBox<Widget, Widget>>();
			_groupBoxes.Add(shipRules, groupBoxes);
			LayoutBox shipRulesBox = new LayoutBox();
			shipRulesBox.AnchorRect = AnchorPresets.Fill;
			shipRulesBox.NineSlice.Flags = NineSliceFlags.None;
			shipRulesBox.SelfActive = false;
			shipRulesBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.CalculateOnly;
			shipRulesBox.DockedChildren.BorderPadding = new Borders(0f, 34f, 0f, 0f);
			shipRulesBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			shipRulesBox.Children.ClipPadding = new Borders(0f, -34f, 0f, 0f);
			shipRulesBox.InputBlockMode = InputBlockMode.Auto;
			windowBox.AddChild(shipRulesBox);
			_repairToolBtn.SelfActivated += delegate
			{
				shipRulesBox.Animator.TweenOffsetFrom(new Vector2(-60f, 0f), 0.1f);
			};
			_repairToolBtn.SelfDeactivated += delegate
			{
				shipRulesBox.Animator.TweenOffsetFrom(new Vector2(60f, 0f), 0.1f);
			};
			LayoutBox ungroupedPartsBox = new LayoutBox();
			ungroupedPartsBox.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
			ungroupedPartsBox.DockMode = DockMode.Left;
			ungroupedPartsBox.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			ungroupedPartsBox.NineSlice.Flags = NineSliceFlags.Right;
			ungroupedPartsBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftVertical, wrap: true, 2);
			ungroupedPartsBox.Children.BorderPadding = new Borders(10f);
			ungroupedPartsBox.Children.WidgetPadding = new Vector2(10f, 10f);
			shipRulesBox.DockedChildren.Add(ungroupedPartsBox);
			groupBoxes.Add(ungroupedPartsBox);
			Halfling.Gui.ListBox groupButtonsBox = new Halfling.Gui.ListBox(WidgetRules.Instance.TabBox.TabsListBox);
			groupButtonsBox.Children.BorderPadding = new Borders(10f, 10f, 10f, 0f);
			shipRulesBox.AddChild(groupButtonsBox);
			_groupButtonsBoxes.Add(shipRules, groupButtonsBox);
			LayoutBox groupContainer = shipRulesBox;
			Widget groupButtonsPadding = new Widget();
			groupButtonsPadding.DockMode = DockMode.Left;
			groupButtonsBox.DockedChildren.Add(groupButtonsPadding);
			_menu.ScreenRectChanged += _OnMenuScreenRectChanged;
			_OnMenuScreenRectChanged(null, null);
			TempDictionary<PartRules, List<SubPart>> subPartsByParent = TempDictionary<PartRules, List<SubPart>>.Alloc();
			PartRules[] parts = shipRules.Parts;
			foreach (PartRules part in parts)
			{
				if (!part.IsBuildable)
				{
					continue;
				}
				EditorParentPart[] editorParentParts = part.EditorParentParts;
				if (editorParentParts == null || editorParentParts.Length <= 0)
				{
					continue;
				}
				EditorParentPart[] editorParentParts2 = part.EditorParentParts;
				for (int num3 = 0; num3 < editorParentParts2.Length; num3++)
				{
					EditorParentPart editorParent = editorParentParts2[num3];
					if (shipRules.PartsByID.TryGetValue(editorParent.Parent, out PartRules parentRules))
					{
						if (subPartsByParent.TryGetValue(parentRules, out List<SubPart> subParts))
						{
							subParts.Add(new SubPart(part, editorParent.SortOrder));
							continue;
						}
						TempDictionary<PartRules, List<SubPart>> tempDictionary = subPartsByParent;
						PartRules key = parentRules;
						int num4 = 1;
						List<SubPart> list = new List<SubPart>(num4);
						CollectionsMarshal.SetCount(list, num4);
						CollectionsMarshal.AsSpan(list)[0] = new SubPart(part, editorParent.SortOrder);
						tempDictionary.Add(key, list);
					}
				}
			}
			foreach (List<SubPart> subParts2 in subPartsByParent.Values)
			{
				subParts2.Sort((SubPart a, SubPart b) => a.SortOrder.CompareTo(b.SortOrder));
			}
			Dictionary<ID<EditorGroupRules>, EditorGroupBoxInfo> groupBoxesByID = new Dictionary<ID<EditorGroupRules>, EditorGroupBoxInfo>();
			TempList<(int SortOrder, ImageListItem Item)> unsortedEditorGroupButtons = TempList<(int, ImageListItem)>.Alloc();
			try
			{
				for (int i2 = 0; i2 < shipRules.Parts.Length; i2++)
				{
					PartRules part2 = shipRules.Parts[i2];
					if (!part2.IsBuildable)
					{
						continue;
					}
					if (part2.EditorGroups != null)
					{
						ID<EditorGroupRules>[] editorGroups = part2.EditorGroups;
						foreach (ID<EditorGroupRules> editorGroup in editorGroups)
						{
							EditorGroupBoxInfo group = GetPartGroup(groupBoxesByID, groupBoxes, ungroupedPartsBox, editorGroup, groupContainer, unsortedEditorGroupButtons);
							bool dontStack = part2.DontStackInEditorGroups?.Contains(editorGroup) ?? false;
							GameGui gameGui2 = gameGui;
							int sortIndex = i2;
							TempDictionary<PartRules, List<SubPart>> partsByParent = subPartsByParent;
							LayoutBox groupContainer2 = groupContainer;
							TempList<(int SortOrder, ImageListItem Item)> editorGroupButtons = unsortedEditorGroupButtons;
							bool ignoreSubParts = dontStack;
							AddPartButton(part2, group, gameGui2, sortIndex, partsByParent, groupContainer2, editorGroupButtons, allowFavorite: true, null, ignoreSubParts);
						}
					}
					else if (part2.EditorParentParts == null)
					{
						EditorGroupBoxInfo group2 = GetPartGroup(groupBoxesByID, groupBoxes, ungroupedPartsBox, null, groupContainer, unsortedEditorGroupButtons);
						AddPartButton(part2, group2, gameGui, i2, subPartsByParent, groupContainer, unsortedEditorGroupButtons, allowFavorite: false);
					}
				}
				for (int i3 = 0; i3 < shipRules.Doors.Length; i3++)
				{
					DoorRules door = shipRules.Doors[i3];
					if (!door.IsBuildable)
					{
						continue;
					}
					if (door.EditorGroups != null)
					{
						ID<EditorGroupRules>[] editorGroups2 = door.EditorGroups;
						foreach (ID<EditorGroupRules> editorGroup2 in editorGroups2)
						{
							AddDoorButton(door, GetPartGroup(groupBoxesByID, groupBoxes, ungroupedPartsBox, editorGroup2, groupContainer, unsortedEditorGroupButtons), gameGui, i3, allowFavorite: true);
						}
					}
					else
					{
						AddDoorButton(door, GetPartGroup(groupBoxesByID, groupBoxes, ungroupedPartsBox, null, groupContainer, unsortedEditorGroupButtons), gameGui, i3, allowFavorite: false);
					}
				}
				Dictionary<int, EditorGroupBoxInfo> favoritePartGroups = new Dictionary<int, EditorGroupBoxInfo>();
				Dictionary<int, ImageListItem> favoritePartGroupButtons = new Dictionary<int, ImageListItem>();
				Dictionary<Settings.FavoritePartArgs, Halfling.Gui.Button> favoritePartButtons = new Dictionary<Settings.FavoritePartArgs, Halfling.Gui.Button>();
				for (int group3 = 0; group3 < Rules.FavoriteGroups; group3++)
				{
					ID<EditorGroupRules> groupID = EditorGroupRules.GetFavoritesID(group3);
					EditorGroupBoxInfo favoritePartsGroup = AddPartGroup(groupID, shipRulesBox, unsortedEditorGroupButtons, group3, out ImageListItem favoritePartsGroupBtn);
					favoritePartGroups.Add(group3, favoritePartsGroup);
					favoritePartGroupButtons.Add(group3, favoritePartsGroupBtn);
					favoritePartsGroupBtn.SelfActive = false;
					groupBoxes.Insert(group3, favoritePartsGroup.Box);
					foreach (Settings.FavoritePart favoriteData in Settings.GetFavoriteParts(group3))
					{
						_OnFavoritePartAdded(null, new Settings.FavoritePartArgs(group3, favoriteData.ID, favoriteData.IsStackedPart));
					}
				}
				WeakEventHandler.SubscribeStatic<Settings.FavoritePartArgs>(typeof(Settings), "FavoritePartAdded", _OnFavoritePartAdded);
				WeakEventHandler.SubscribeStatic<Settings.FavoritePartArgs>(typeof(Settings), "FavoritePartRemoved", _OnFavoritePartRemoved);
				foreach (var item2 in unsortedEditorGroupButtons.OrderBy(((int SortOrder, ImageListItem Item) t) => t.SortOrder))
				{
					ImageListItem item = item2.Item;
					groupButtonsBox.AddChild(item);
				}
				if (ungroupedPartsBox.Children.Count == 0)
				{
					ungroupedPartsBox.SelfActive = false;
				}
				SelectableButton firstGroupBtn = groupButtonsBox.Children.FirstOrDefault((SelectableButton w) => w.SelfActive);
				if (firstGroupBtn != null)
				{
					firstGroupBtn.IsSelected = true;
				}
				_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
				{
					shipRulesBox.SelfActive = shipRules == buildToolbox._ship?.Rules;
				}));
				void _OnFavoritePartAdded(object? sender, Settings.FavoritePartArgs fp)
				{
					if (shipRules.PartsByID.TryGetValue(new ID<PartRules>(fp.Part), out PartRules part3))
					{
						Halfling.Gui.Button btn = buildToolbox.AddPartButton(part3, favoritePartGroups[fp.Group], gameGui, 0, subPartsByParent, groupContainer, unsortedEditorGroupButtons, allowFavorite: true, fp.Group, !fp.IsStackedPart);
						WidgetRules.AddWidgetLocationTweens(btn);
						favoritePartButtons.Add(fp, btn);
						favoritePartGroupButtons[fp.Group].SelfActive = true;
					}
					if (shipRules.DoorsByID.TryGetValue(new ID<DoorRules>(fp.Part), out DoorRules door2))
					{
						ImageListItem btn2 = buildToolbox.AddDoorButton(door2, favoritePartGroups[fp.Group], gameGui, 0, allowFavorite: true, fp.Group);
						WidgetRules.AddWidgetLocationTweens(btn2);
						favoritePartButtons.Add(fp, btn2);
						favoritePartGroupButtons[fp.Group].SelfActive = true;
					}
				}
				void _OnFavoritePartRemoved(object? sender, Settings.FavoritePartArgs fp)
				{
					if (favoritePartButtons.Remove(fp, out Halfling.Gui.Button btn))
					{
						favoritePartGroups[fp.Group].Box.Children.Remove(btn);
						favoritePartGroupButtons[fp.Group].SelfActive = favoritePartButtons.Keys.Any((Settings.FavoritePartArgs k) => k.Group == fp.Group);
					}
				}
			}
			finally
			{
				if (unsortedEditorGroupButtons != null)
				{
					((IDisposable)unsortedEditorGroupButtons).Dispose();
				}
			}
			void _OnMenuScreenRectChanged(object? sender, EventArgs? e)
			{
				Rect sr2 = groupButtonsPadding.ScreenRect;
				sr2.Right = Mathx.Max(buildToolbox._menu.ScreenRect.Right + 5f, sr2.Left);
				groupButtonsPadding.ScreenRect = sr2;
			}
		}
		SelfActivated += OnSelfActivated;
		SelfDeactivated += OnSelfDeactivated;
		this.BeforeInputWhileActive(OnUpdatingUIState);
		gameGui.DragEnter += OnDragEnter;
	}

	public static void ConfigurePartForFavoriting<T>(GameGui gameGui, PartRules part, T partButton, int? favGroup = null, bool isStackedPart = false) where T : DynamicWidget, IImageWidget
	{
		BuildGuiRules rules = GameApp.Rules.Game.GameGui.Build;
		Image favoriteIcon = new Image(rules.FavoriteSprite);
		favoriteIcon.AnchorRect = AnchorPresets.BottomRight;
		favoriteIcon.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		favoriteIcon.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
		favoriteIcon.AutoSize.Anchor = new Vector2(1f, 1f);
		int index = partButton.Components.IndexOf(partButton.ImageSprite) + 1;
		partButton.Components.Insert(index, new WidgetSingleChild<Image>(partButton.StateNormalNineSlice, favoriteIcon));
		partButton.Activated += delegate
		{
			_RefreshFavoriteIcon();
		};
		partButton.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			Halfling.Gui.ContextMenu contextMenu = new Halfling.Gui.ContextMenu();
			for (int i = 0; i < rules.FavoriteGroups; i++)
			{
				int group = i;
				MenuToggleItem favorite = contextMenu.AddToggleItem(ToggleButton.Style.Check, rules.EditorGroups[EditorGroupRules.GetFavoritesID(group)].NameKey, Settings.GetFavoriteParts(group).Contains(new Settings.FavoritePart(part.ID.ToString(), isStackedPart)));
				favorite.Clicked += delegate
				{
					if (!favorite.IsSelected)
					{
						Settings.AddFavoritePart(group, part.ID.ToString(), isStackedPart);
					}
					else
					{
						Settings.RemoveFavoritePart(group, part.ID.ToString(), isStackedPart);
					}
					_RefreshFavoriteIcon();
				};
			}
			contextMenu.ShowNearCursor(gameGui);
		}, WidgetRules.Instance.RightClickCursor);
		partButton.ConfigureAltClick(Inputs.General.UIFocusClick, delegate
		{
			if (favGroup.HasValue)
			{
				Settings.RemoveFavoritePart(favGroup.Value, part.ID.ToString(), isStackedPart);
			}
			else if (Settings.IsPartFavorited(part.ID.ToString(), isStackedPart))
			{
				for (int i = 0; i < rules.FavoriteGroups; i++)
				{
					Settings.RemoveFavoritePart(i, part.ID.ToString(), isStackedPart);
				}
			}
			else
			{
				Settings.AddFavoritePart(0, part.ID.ToString(), isStackedPart);
			}
			_RefreshFavoriteIcon();
		});
		void _RefreshFavoriteIcon()
		{
			favoriteIcon.SelfActive = Settings.IsPartFavorited(part.ID.ToString(), isStackedPart, favGroup);
		}
	}

	/// <summary>
	/// Adjusts the GUI-relative viewing rect to take this toolbox into consideration.
	/// </summary>
	public void AdjustViewingRect(ref Rect viewRect)
	{
		viewRect.Bottom = PrimaryWidget.ScreenRect.Top;
	}

	/// <summary>
	/// Returns whether blueprints mode *must* be used instead of live-edit mode because live-edit is unavailable.
	/// </summary>
	public bool RequiresBlueprintsMode(Ship ship, bool exemptIfRepairSelected)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (!ship.IsConstructionLegal)
		{
			return true;
		}
		if (exemptIfRepairSelected && _repairToolBtn.SelfActive && _repairToolBtn.IsSelected)
		{
			return false;
		}
		if (!ship.AreBlueprintsValid)
		{
			return true;
		}
		if (!ship.ConstructionEqualsRebuild() && !MPUpdateShipInput.HasPendingLocalOptimisticUpdates(ship))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Selects the button for specified type of part.
	/// </summary>
	/// <returns>Whether the part was successfully selected.</returns>
	public bool SelectPartType(PartRules part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_ship == null)
		{
			return false;
		}
		List<LayoutBox<Widget, Widget>> groupBoxes = _groupBoxes[_ship.Rules];
		LayoutBox<Widget, Widget> box = groupBoxes.LastOrDefault((LayoutBox<Widget, Widget> gb) => gb.IsActive);
		if (box != null && _TrySelectButtonIn(box))
		{
			return true;
		}
		foreach (LayoutBox<Widget, Widget> groupBox in groupBoxes)
		{
			if (_TrySelectButtonIn(groupBox))
			{
				return true;
			}
		}
		foreach (var value in _stackedPartGroups.Values)
		{
			ScrollBox groupBox2 = value.groupBox;
			if (_TrySelectButtonIn(groupBox2))
			{
				return true;
			}
		}
		return false;
		static void _SelectButton(SelectableButton btn)
		{
			if (btn.Parent.Widget.UserData is SelectableButton sb)
			{
				sb.IsSelected = true;
			}
			else if (btn.Parent.Widget.UserData is SubContainerUserData data)
			{
				data.GroupButton.SelfActive = true;
				data.GroupButton.IsSelected = true;
			}
			btn.IsSelected = true;
		}
		bool _TrySelectButtonIn(LayoutBox<Widget, Widget> parent)
		{
			foreach (Widget w in parent.Children)
			{
				if (w is SelectableButton sb && sb.UserData == part)
				{
					_SelectButton(sb);
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Selects the button for the specified type of door.
	/// </summary>
	/// <returns>Whether the door was successfully selected.</returns>
	public bool SelectDoorType(DoorRules door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		if (_doorButtons.TryGetValue(door, out SelectableButton btn))
		{
			if (btn.Parent.Widget.UserData is SelectableButton sb)
			{
				sb.IsSelected = true;
			}
			btn.IsSelected = true;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Loads the specified ship file directly into paste mode.
	/// </summary>
	public void LoadFileIntoPasteMode(string filename)
	{
		using Ship prototype = Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: true);
		if (prototype != null)
		{
			LoadShipIntoPasteMode(prototype);
		}
	}

	/// <summary>
	/// Loads the specified ship directly into paste mode.
	/// </summary>
	public async void LoadShipIntoPasteMode(Ship prototype)
	{
		if (prototype == null)
		{
			throw new ArgumentNullException("prototype");
		}
		if (prototype.Rules != _ship?.Rules)
		{
			OneButtonDialog.Show(Strings.GetText("Misc/ShipClassIncompatible"));
		}
		else
		{
			if (prototype.BlueprintParts.Count == 0)
			{
				return;
			}
			ITextProvider msg = Strings.KeyStringFmt("BuildBox/LoadBlueprintsOptionsPasteFmt", prototype.Metadata.XmlShipName);
			LoadBlueprintsOptionsDialog options = new LoadBlueprintsOptionsDialog(msg, allowLoadPaint: false, allowLoadRoles: false, allowLoadCrew: true, allowLoadResources: true, allowLoadText: false, allowLoadFlightInfo: false);
			await App.Director.PushState(options);
			if (options.WasCanceled || _ship?.Sim != Sim)
			{
				return;
			}
			using TempHashSet<BlueprintPart> parts = TempHashSet<BlueprintPart>.Alloc(prototype.BlueprintParts);
			_selectPartsState.CopyParts(parts, _ship.Rules, options.LoadCrew, options.LoadResources);
			if (_selectPartsState.SwitchToPasteMode())
			{
				_selectPartsBtn.IsSelected = true;
			}
		}
	}

	/// <summary>
	/// Flashes the command point stat bar.
	/// </summary>
	public void FlashCommandPoints()
	{
		_statsGui.FlashCommandPointsBar();
	}

	/// <summary>
	/// Returns true if the player should be prevented from building because the ship does not have enough available command points.
	/// </summary>
	public bool HasInsufficientCommandPoints(int netCP, bool blueprintConstruct = false)
	{
		if (netCP < 0 && (blueprintConstruct || !IsEditingBlueprints) && !Settings.BuildAllowInsufficientCommand && -netCP > _ship?.Parts.CommandPointsRemaining)
		{
			Ship? ship = _ship;
			if (ship == null)
			{
				return false;
			}
			return ship.Parts.CommandPointsProvided > 0;
		}
		return false;
	}

	/// <summary>
	/// Returns the cost text to display on a part or door.
	/// </summary>
	public string GetItemCostText(int credits, (ID<ResourceRules> Type, int Quantity)[] resources, out bool canAfford)
	{
		TempStringBuilder _ = TempStringBuilder.Alloc(out StringBuilder sb);
		using ShipCost finalCost = GetFinalItemCost(credits, resources);
		canAfford = true;
		if (finalCost.Credits != 0)
		{
			bool canAffordCredits = IsEditingBlueprints || finalCost.Credits <= Game.LocalPlayerSpendableMoney;
			sb.AppendLine(finalCost.Credits.ToXmlShortCostString(canAffordCredits));
			canAfford &= canAffordCredits;
		}
		for (int i = 0; i < resources.Length; i++)
		{
			ID<ResourceRules> resourceType = resources[i].Type;
			ResourceRules rr = resourceType.GetResourceRules();
			int amount = finalCost.Resources.GetCount(resourceType);
			int bought = finalCost.BoughtResources.GetCount(resourceType);
			if (amount == 0 && bought == 0)
			{
				continue;
			}
			if (IsEditingBlueprints)
			{
				sb.AppendLine(rr.GetXmlResourceCostString(amount));
				continue;
			}
			sb.Append(rr.TextIconXml);
			int available = Mathx.Max(_availableResources.GetCount(resourceType), 0);
			int used = Mathx.Min(amount, available);
			if (used > 0)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(0, 1, stringBuilder);
				handler.AppendFormatted(used, "n0");
				stringBuilder2.Append(ref handler);
			}
			if (bought > 0)
			{
				sb.Append(WidgetRules.Instance.MoneyTextColor.FormatWithXml($"+{bought:n0}"));
			}
			int needed = Mathx.Max(amount - available, 0);
			if (needed > 0)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder3 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
				handler.AppendLiteral("<bad>+");
				handler.AppendFormatted(needed, "n0");
				handler.AppendLiteral("</bad>");
				stringBuilder3.Append(ref handler);
			}
			sb.AppendLine();
			canAfford &= amount <= available;
		}
		return sb.ToString();
	}

	/// <summary>
	/// Closes any open sub-menus, if any.
	/// </summary>
	/// <returns>True if a sub-menu was closed.</returns>
	public bool CloseSubMenu()
	{
		Halfling.Gui.Button curSubPartsCloseButton = _curSubPartsCloseButton;
		if (curSubPartsCloseButton != null && curSubPartsCloseButton.IsActive)
		{
			_curSubPartsCloseButton.ClickController.InvokeClicked();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Plays the correct audio depending on the part(s) being added
	/// </summary>
	public void PlayBuildPartSound(ShipUpdateInfo sui)
	{
		switch (GetBuildSoundType(sui.PartsToAdd, sui.DoorsToAdd.Count > 0))
		{
		case BuildSoundType.Structure:
			App.Audio.Play(Rules.StructurePutdownSound, AudioGroups.Effects);
			break;
		case BuildSoundType.Corridor:
			App.Audio.Play(Rules.FloorModulePutdownSound, AudioGroups.Effects);
			break;
		case BuildSoundType.SmallModule:
			App.Audio.Play(Rules.SmallModulePutdownSound, AudioGroups.Effects);
			break;
		case BuildSoundType.MediumModule:
			App.Audio.Play(Rules.MediumModulePutdownSound, AudioGroups.Effects);
			break;
		case BuildSoundType.LargeModule:
			App.Audio.Play(Rules.LargeModulePutdownSound, AudioGroups.Effects);
			break;
		case BuildSoundType.Door:
			App.Audio.Play(Rules.DoorModulePutdownSound, AudioGroups.Effects);
			break;
		default:
			App.Audio.Play(Rules.BuildSound, AudioGroups.Effects);
			break;
		}
	}

	/// <summary>
	/// Plays the correct audio depending on the part(s) being added for blueprints
	/// </summary>
	public void PlayBuildBlueprintPartSound(ShipUpdateInfo sui)
	{
		switch (GetBuildSoundType(sui.BlueprintPartsToAdd, sui.BlueprintDoorsToAdd.Count > 0))
		{
		case BuildSoundType.Structure:
			App.Audio.Play(Rules.StructureBlueprintPutdownSound, AudioGroups.Interface);
			break;
		case BuildSoundType.Corridor:
			App.Audio.Play(Rules.FloorModuleBlueprintPutdownSound, AudioGroups.Interface);
			break;
		case BuildSoundType.SmallModule:
			App.Audio.Play(Rules.SmallModuleBlueprintPutdownSound, AudioGroups.Interface);
			break;
		case BuildSoundType.MediumModule:
			App.Audio.Play(Rules.MediumModuleBlueprintPutdownSound, AudioGroups.Interface);
			break;
		case BuildSoundType.LargeModule:
			App.Audio.Play(Rules.LargeModuleBlueprintPutdownSound, AudioGroups.Interface);
			break;
		case BuildSoundType.Door:
			App.Audio.Play(Rules.DoorModuleBlueprintPutdownSound, AudioGroups.Interface);
			break;
		default:
			App.Audio.Play(Rules.BlueprintAddSound, AudioGroups.Interface);
			break;
		}
	}

	private BuildSoundType GetBuildSoundType(IEnumerable<PartInfo> partsToAdd, bool hasDoors)
	{
		BuildSoundType audioType = BuildSoundType.None;
		foreach (PartInfo item in partsToAdd)
		{
			PartRules pr = item.Rules;
			if (pr.TypeCategories.CountWhere((ID<PartCategory> id) => id.ToString().Equals("structure")) > 0)
			{
				if (audioType != BuildSoundType.LargeModule && audioType != BuildSoundType.MediumModule && audioType != BuildSoundType.SmallModule && audioType != BuildSoundType.Corridor)
				{
					audioType = BuildSoundType.Structure;
				}
				continue;
			}
			if (pr.TypeCategories.CountWhere((ID<PartCategory> id) => id.ToString().Equals("corridor")) > 0)
			{
				if (audioType != BuildSoundType.LargeModule && audioType != BuildSoundType.MediumModule && audioType != BuildSoundType.SmallModule)
				{
					audioType = BuildSoundType.Corridor;
				}
				continue;
			}
			int area = pr.Size.X * pr.Size.Y;
			if (area <= Rules.SmallModuleMaxArea)
			{
				if (audioType != BuildSoundType.LargeModule && audioType != BuildSoundType.MediumModule)
				{
					audioType = BuildSoundType.SmallModule;
				}
			}
			else if (area <= Rules.MediumModuleMaxArea)
			{
				if (audioType != BuildSoundType.LargeModule)
				{
					audioType = BuildSoundType.MediumModule;
				}
			}
			else
			{
				audioType = BuildSoundType.LargeModule;
			}
		}
		if (hasDoors && audioType == BuildSoundType.None)
		{
			audioType = BuildSoundType.Door;
		}
		return audioType;
	}

	/// <summary>
	/// Adds the various menus and top-level options to the specified box.
	/// </summary>
	[MemberNotNull("_undoBtn")]
	[MemberNotNull("_redoBtn")]
	[MemberNotNull("_menu")]
	[MemberNotNull("_saveSelectedBtn")]
	[MemberNotNull("_discardBtn")]
	[MemberNotNull("_clearBtn")]
	[MemberNotNull("_clearInvalidBtn")]
	[MemberNotNull("_recenterBtn")]
	[MemberNotNull("_forgetDestroyedBtn")]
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
		_menu = new MenuCategory(WidgetRules.Instance.HamburgerMenuUp);
		_menu.DockMode = DockMode.Left;
		box.DockedChildren.Add(_menu);
		Halfling.Gui.MenuItem saveBtn = _menu.AddItem(Strings.KeyString("Hud/SaveShip"));
		saveBtn.ToolTips.TextProvider = Strings.KeyString("Hud/SaveShipTip");
		saveBtn.Clicked += OnSaveClicked;
		_saveSelectedBtn = _menu.AddItem(Strings.KeyString("BuildBox/SaveSelected"));
		_saveSelectedBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/SaveSelectedTip");
		_saveSelectedBtn.Clicked += OnSaveSelectedClicked;
		LoadReplaceButton = _menu.AddItem(Strings.KeyString("BuildBox/LoadShipReplace"));
		LoadReplaceButton.ToolTips.TextProvider = Strings.KeyString("BuildBox/LoadShipReplaceTip");
		LoadReplaceButton.Clicked += OnLoadShipReplaceClicked;
		LoadIntoButton = _menu.AddItem(Strings.KeyString("BuildBox/LoadShipInto"));
		LoadIntoButton.ToolTips.TextProvider = Strings.KeyString("BuildBox/LoadShipIntoTip");
		LoadIntoButton.Clicked += OnLoadShipIntoClicked;
		if (!Game.NetManager.AlwaysUpdate)
		{
			Halfling.Gui.MenuItem importPngBtn = _menu.AddItem(Strings.KeyString("BuildBox/ImportPng"));
			importPngBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/ImportPngTip");
			importPngBtn.Clicked += OnImportPngClicked;
		}
		MenuSeparator sep = _menu.AddSeparator();
		_discardBtn = _menu.AddItem(Strings.KeyString("BuildBox/Discard"));
		_discardBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/DiscardTip");
		_discardBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantDiscardTip");
		_discardBtn.Clicked += OnDiscardBlueprintChangesClicked;
		_clearBtn = _menu.AddItem(Strings.KeyString("BuildBox/Clear"));
		_clearBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/ClearTip");
		_clearBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantClearTip");
		_clearBtn.Clicked += OnClearBlueprintsClicked;
		_clearInvalidBtn = _menu.AddItem(Strings.KeyString("BuildBox/ClearInvalid"));
		_clearInvalidBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/ClearInvalidTip");
		_clearInvalidBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantClearInvalidTip");
		_clearInvalidBtn.Clicked += OnClearInvalidBlueprintsClicked;
		_recenterBtn = _menu.AddItem(Strings.KeyString("BuildBox/Recenter"));
		_recenterBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/RecenterTip");
		_recenterBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/CantRecenterTip");
		_recenterBtn.Clicked += OnRecenterBlueprintsClicked;
		_forgetDestroyedBtn = _menu.AddItem(Strings.KeyString("BuildBox/ForgetDestroyed"));
		_forgetDestroyedBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/ForgetDestroyedTip");
		_forgetDestroyedBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/NothingToForget");
		_forgetDestroyedBtn.Clicked += OnForgetDestroyedClicked;
		_menu.AddSeparator();
		MenuToggleItem showTransfers = _menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("BuildBox/ShowResourceDeliveries"), Settings.ShowResourceTransfers);
		showTransfers.ToolTips.TextProvider = Strings.KeyString("BuildBox/ShowResourceDeliveriesTip");
		showTransfers.Activated += delegate
		{
			showTransfers.IsSelected = Settings.ShowConstructionResourceDeliveries;
		};
		showTransfers.SelectionChanged += delegate
		{
			Settings.ShowConstructionResourceDeliveries = showTransfers.IsSelected;
		};
		MenuToggleItem missingPartWarning = _menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("Settings/Designer/ShowMissingPartsWarning"), Settings.ShowMissingPartsWarning);
		missingPartWarning.ToolTips.TextProvider = Strings.KeyString("Settings/Designer/ShowMissingPartsWarningTip");
		missingPartWarning.Activated += delegate
		{
			missingPartWarning.IsSelected = Settings.ShowMissingPartsWarning;
		};
		missingPartWarning.SelectionChanged += delegate
		{
			Settings.ShowMissingPartsWarning = missingPartWarning.IsSelected;
		};
		SelectionStateToggle editBlueprintsToggle = new SelectionStateToggle(_blueprintsToggle.SelectionController, onWhenSelected: true);
		_blueprintsToggle.ComponentToggles[sep] = new OrToggle(editBlueprintsToggle, new SelfActiveStateToggle(_forgetDestroyedBtn, onWhenActive: true));
		_blueprintsToggle.ComponentToggles[_discardBtn] = editBlueprintsToggle;
		_blueprintsToggle.ComponentToggles[_clearBtn] = editBlueprintsToggle;
		_blueprintsToggle.ComponentToggles[_clearInvalidBtn] = editBlueprintsToggle;
		_blueprintsToggle.ComponentToggles[_recenterBtn] = editBlueprintsToggle;
	}

	/// <summary>
	/// Adds the blueprints toggle button to the specified box.
	/// </summary>
	[MemberNotNull("_blueprintsToggle")]
	private void AddBlueprintsToggle(LayoutBox box)
	{
		_blueprintsToggle = new ToggledImageButton(Rules.BlueprintsOffSprite, WidgetRules.Instance.FlatSwitchButton);
		_blueprintsToggle.Size = new Vector2(50f, 50f);
		_blueprintsToggle.ToolTips.TextProvider = Strings.KeyString("BuildBox/EditBlueprintsTip");
		_blueprintsToggle.Selected += OnBlueprintEditingActivated;
		_blueprintsToggle.Deselected += OnBlueprintEditingDeactivated;
		_blueprintsToggle.SelectionController.EnableSelect = false;
		_blueprintsToggle.SelectionController.EnableDeselect = false;
		_blueprintsToggle.Hotkey = Inputs.Design.ToggleBlueprints;
		_blueprintsToggle.Clicked += OnBlueprintsToggled;
		box.AddChild(_blueprintsToggle);
		_blueprintsToggle.Selected += delegate
		{
			_blueprintsToggle.ImageSprite.CopySpriteFrom(Rules.BlueprintsOnSprite);
			_repairToolBtn.IsSelected = false;
		};
		_blueprintsToggle.Deselected += delegate
		{
			_blueprintsToggle.ImageSprite.CopySpriteFrom(Rules.BlueprintsOffSprite);
		};
	}

	/// <summary>
	/// Adds the mirror mode toggle button to the specified box.
	/// </summary>
	private void AddMirrorModeButton(LayoutBox box)
	{
		ToggledImageButton mirrorBtn = new ToggledImageButton(Rules.MirrorOffSprite, WidgetRules.Instance.FlatSwitchButton);
		mirrorBtn.Size = new Vector2(50f, 50f);
		mirrorBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/MirrorToggleTip");
		mirrorBtn.Hotkey = Inputs.Design.ToggleMirrorMode;
		mirrorBtn.SelectionController.EnableSelect = true;
		mirrorBtn.SelectionController.EnableDeselect = true;
		box.AddChild(mirrorBtn);
		mirrorBtn.Activated += delegate
		{
			mirrorBtn.IsSelected = _ship?.Metadata.BuildMirrorEnabled ?? false;
		};
		mirrorBtn.Selected += delegate
		{
			Ship? ship = _ship;
			if (ship != null)
			{
				ship.Metadata.BuildMirrorEnabled = true;
			}
			mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOnSprite);
		};
		mirrorBtn.Deselected += delegate
		{
			Ship? ship = _ship;
			if (ship != null)
			{
				ship.Metadata.BuildMirrorEnabled = false;
			}
			mirrorBtn.ImageSprite.CopySpriteFrom(Rules.MirrorOffSprite);
		};
		mirrorBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			Halfling.Gui.ContextMenu contextMenu = new Halfling.Gui.ContextMenu();
			SelectionManager selectionManager = new SelectionManager();
			foreach (MirrorAxis axis in Enum.GetValues(typeof(MirrorAxis)))
			{
				MenuToggleItem menuToggleItem = contextMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("MirrorAxis/" + axis));
				menuToggleItem.SelectionController.SelectionManager = selectionManager;
				Ship? ship = _ship;
				menuToggleItem.IsSelected = ship != null && ship.Metadata.BuildMirrorAxis == axis;
				menuToggleItem.Selected += delegate
				{
					Ship? ship2 = _ship;
					if (ship2 != null)
					{
						ship2.Metadata.BuildMirrorAxis = axis;
					}
				};
			}
			contextMenu.AddSeparator();
			Halfling.Gui.MenuItem menuItem = contextMenu.AddItem(Strings.KeyString("BuildBox/ResetMirrorLines"));
			menuItem.ToolTips.TextProvider = Strings.KeyString("BuildBox/ResetMirrorLinesTip");
			menuItem.SelfInputActive = _ship != null && (_ship.Metadata.BuildCenterlineX.HasValue || _ship.Metadata.BuildCenterlineY.HasValue || _ship.Metadata.BuildCenterlineNESW.HasValue || _ship.Metadata.BuildCenterlineNWSE.HasValue);
			menuItem.Clicked += delegate
			{
				if (_ship != null)
				{
					_ship.Metadata.BuildCenterlineX = null;
					_ship.Metadata.BuildCenterlineY = null;
					_ship.Metadata.BuildCenterlineNESW = null;
					_ship.Metadata.BuildCenterlineNWSE = null;
				}
			};
			contextMenu.SelfActivated += delegate
			{
				mirrorBtn.ToolTips.SelfActive = false;
			};
			contextMenu.SelfDeactivated += delegate
			{
				mirrorBtn.ToolTips.SelfActive = true;
			};
			contextMenu.ShowNear(Root, mirrorBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		}, WidgetRules.Instance.RightClickCursor);
	}

	/// <summary>
	/// Adds the brush selector to the specified box.
	/// </summary>
	[MemberNotNull("_brushBtn")]
	[MemberNotNull("Brush")]
	private void AddBrushButton(LayoutBox box, GameGui gameGui)
	{
		_brushBtn = new ImageButton(WidgetRules.Instance.FlatPopoutButton);
		_brushBtn.Size = new Vector2(50f, 50f);
		_brushBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/BrushTip");
		_brushBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("BuildBox/BrushDisabledTip");
		_brushBtn.StateNormalTextRenderer.FontSize = 12;
		_brushBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_brushBtn.StateNormalTextRenderer.HAlignment = HAlignment.Right;
		_brushBtn.StateNormalTextRenderer.VAlignment = VAlignment.Bottom;
		_brushBtn.StateNormalTextRenderer.Padding = new Borders(3f);
		_brushBtn.StateHighlightedTextRenderer.FontSize = 12;
		_brushBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_brushBtn.StateHighlightedTextRenderer.HAlignment = HAlignment.Right;
		_brushBtn.StateHighlightedTextRenderer.VAlignment = VAlignment.Bottom;
		_brushBtn.StateHighlightedTextRenderer.Padding = new Borders(3f);
		_brushBtn.StatePressedTextRenderer.FontSize = 12;
		_brushBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_brushBtn.StatePressedTextRenderer.HAlignment = HAlignment.Right;
		_brushBtn.StatePressedTextRenderer.VAlignment = VAlignment.Bottom;
		_brushBtn.StatePressedTextRenderer.Padding = new Borders(3f);
		_brushBtn.StateDisabledTextRenderer.FontSize = 12;
		_brushBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_brushBtn.StateDisabledTextRenderer.HAlignment = HAlignment.Right;
		_brushBtn.StateDisabledTextRenderer.VAlignment = VAlignment.Bottom;
		_brushBtn.StateDisabledTextRenderer.Padding = new Borders(3f);
		box.AddChild(_brushBtn);
		_brushBtn.SelfInputActivated += delegate
		{
			_brushBtn.ImageSprite.Shader = null;
		};
		_brushBtn.SelfInputDeactivated += delegate
		{
			_brushBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		LayoutBox brushBox = new LayoutBox();
		brushBox.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		brushBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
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
		Image connectorImg = new Image(WidgetRules.Instance.PopoutConnector);
		brushBox.Components.Add(new WidgetSingleChild<Image>(brushBox, connectorImg));
		WidgetRelativeRectController brushBoxRectController = new WidgetRelativeRectController(_brushBtn);
		brushBoxRectController.RestrictAutoSizeBounds = true;
		brushBoxRectController.SourceCorner = Corner.TopLeft;
		brushBoxRectController.TargetCorner = Corner.BottomLeft;
		brushBoxRectController.PositionOffset = new Vector2(0f, -10f);
		brushBox.Components.Add(brushBoxRectController);
		WidgetMenuFocusController brushBoxFocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), brushBox.Children);
		brushBoxFocusController.ToggleTrigger = _brushBtn;
		brushBoxFocusController.EnableClickInsideToFocus = false;
		brushBoxFocusController.EnableClickOutsideToDefocus = true;
		brushBoxFocusController.EnableClickInsideToDefocus = false;
		brushBoxFocusController.EnableChainedWidgetChecking = true;
		_brushBtn.Components.Add(brushBoxFocusController);
		WidgetDropTargetController brushBoxDropTargetController = new WidgetDropTargetController(brushBoxFocusController);
		brushBoxDropTargetController.DropTarget = brushBox;
		_brushBtn.Components.Add(brushBoxDropTargetController);
		SelectionManager brushSelectionManager = new SelectionManager();
		for (int brushGroup = 0; brushGroup < gameGui.Rules.Brushes.Length; brushGroup++)
		{
			if (brushGroup > 0)
			{
				brushBox.AddChild(new MenuSeparator());
			}
			LayoutBox groupBox = new LayoutBox();
			groupBox.NineSlice.Flags = NineSliceFlags.None;
			groupBox.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			groupBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			groupBox.Children.LayoutAlgorithm = new LayoutTileAlgorithm(LayoutTileAlgorithm.LayoutDirection.TopLeftHorizontal, wrap: false, 5);
			groupBox.Children.BorderPadding = new Borders(10f);
			groupBox.Children.WidgetPadding = new Vector2(10f, 10f);
			brushBox.AddChild(groupBox);
			BrushRules[] array = gameGui.Rules.Brushes[brushGroup];
			foreach (BrushRules brush in array)
			{
				ImageListItem item = new ImageListItem(brush.Icon, WidgetRules.Instance.ToolButton);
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
						_brushBtn.TextProvider = brush.IconNameKey;
					}
					_brushBtn.ImageSprite.CopySpriteFrom(brush.Icon);
					_brushBtn.ImageSprite.Shader = (_brushBtn.IsInputActive ? null : WidgetRules.Instance.DisabledIconShader);
					brushBoxFocusController.RelinquishFocus();
				};
				item.Clicked += delegate
				{
					if (item.IsSelected)
					{
						brushBoxFocusController.RelinquishFocus();
					}
				};
				_brushBtn.BeforeInputWhileActive(delegate
				{
					if (Inputs.GetBrushHotkey(brush).WasPressed)
					{
						item.IsSelected = true;
					}
				});
				item.IsSelected = brushGroup == 0 && groupBox.Children.Count == 1;
			}
		}
	}

	/// <summary>
	/// Adds the repair tool button to the specified box.
	/// </summary>
	[MemberNotNull("_repairToolBtn")]
	private void AddRepairToolButton(LayoutBox box, GameGui gameGui)
	{
		_repairToolBtn = new ImageListItem(Rules.RepairToolSprite, WidgetRules.Instance.ToolButton);
		_repairToolBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		_repairToolBtn.Size = new Vector2(50f, 50f);
		_repairToolBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/RepairTip");
		_repairToolBtn.Hotkey = Inputs.Design.RepairTool;
		_repairToolBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_repairToolBtn.SelectionController.DeselectWhenDeactivated = true;
		_repairToolBtn.SelectionController.EnableDeselect = true;
		box.AddChild(_repairToolBtn);
		gameGui.SelectionStates.Add(_repairToolBtn, new RepairPartState(Game, this));
		_repairToolBtn.Selected += delegate
		{
			_blueprintsToggle.IsSelected = false;
		};
		_repairToolBtn.SelfInputActivated += delegate
		{
			_repairToolBtn.ImageSprite.Shader = null;
		};
		_repairToolBtn.SelfInputDeactivated += delegate
		{
			_repairToolBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
	}

	/// <summary>
	/// Adds the part grabber button to the specified box.
	/// </summary>
	private void AddGrabPartButton(LayoutBox box, GameGui gameGui)
	{
		ImageListItem grabBtn = new ImageListItem(Rules.GrabPartSprite, WidgetRules.Instance.ToolButton);
		grabBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		grabBtn.Size = new Vector2(50f, 50f);
		grabBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/GrabTip");
		grabBtn.Hotkey = Inputs.Design.GrabTool;
		grabBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		grabBtn.SelectionController.DeselectWhenDeactivated = true;
		grabBtn.SelectionController.EnableDeselect = true;
		box.AddChild(grabBtn);
		gameGui.SelectionStates.Add(grabBtn, new GrabPartState(Game, this, () => Settings.DefaultBuildTool != DefaultBuildTool.Grab));
		_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
		{
			if (Settings.DefaultBuildTool == DefaultBuildTool.Grab && Game.Gui.StateSelectionManager.SelectedCount == 0)
			{
				grabBtn.IsSelected = true;
			}
		}));
	}

	/// <summary>
	/// Adds the part eraser button to the specified box.
	/// </summary>
	private void AddRemovePartButton(LayoutBox box, GameGui gameGui)
	{
		ImageListItem eraseBtn = new ImageListItem(Rules.RemovePartSprite, WidgetRules.Instance.ToolButton);
		eraseBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		eraseBtn.Size = new IntVector2(50, 50);
		eraseBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/RemoveTip");
		eraseBtn.Hotkey = Inputs.Design.EraseTool;
		eraseBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		eraseBtn.SelectionController.DeselectWhenDeactivated = true;
		eraseBtn.SelectionController.EnableDeselect = true;
		box.AddChild(eraseBtn);
		gameGui.SelectionStates.Add(eraseBtn, new RemovePartState(Game, this));
	}

	/// <summary>
	/// Adds the part selection button to the specified box.
	/// </summary>
	[MemberNotNull("_selectPartsBtn")]
	[MemberNotNull("_selectPartsState")]
	private void AddSelectPartsButton(LayoutBox box, GameGui gameGui)
	{
		_selectPartsBtn = new ImageListItem(Rules.SelectPartsSprite, WidgetRules.Instance.ToolButton);
		_selectPartsBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		_selectPartsBtn.Size = new Vector2(50f, 50f);
		_selectPartsBtn.ToolTips.TextProvider = Strings.KeyString("BuildBox/SelectTip");
		_selectPartsBtn.Hotkey = Inputs.Design.SelectionTool;
		_selectPartsBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_selectPartsBtn.SelectionController.DeselectWhenDeactivated = true;
		_selectPartsBtn.SelectionController.EnableDeselect = true;
		box.AddChild(_selectPartsBtn);
		_selectPartsState = new SelectPartsState(Game, gameGui, this, () => Settings.DefaultBuildTool != DefaultBuildTool.Select);
		gameGui.SelectionStates.Add(_selectPartsBtn, _selectPartsState);
		_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
		{
			if (Settings.DefaultBuildTool == DefaultBuildTool.Select && Game.Gui.StateSelectionManager.SelectedCount == 0)
			{
				_selectPartsBtn.IsSelected = true;
			}
			if ((bool)Inputs.Design.SelectAll)
			{
				_selectPartsBtn.IsSelected = true;
				_selectPartsState.SelectAll();
			}
			if (Inputs.Design.Paste.WasPressed && _selectPartsState.SwitchToPasteMode())
			{
				_selectPartsBtn.IsSelected = true;
			}
		}));
	}

	/// <summary>
	/// Adds the construction configuration options to the specified box.
	/// </summary>
	[MemberNotNull("_numCrewScrollBar")]
	[MemberNotNull("_hireCrewToggle")]
	private void AddConfigOptions(LayoutBox configBox, GameGui gameGui)
	{
		_numCrewScrollBar = new Halfling.Gui.ScrollBar(WidgetRules.Instance.HorizontalSlider);
		_numCrewScrollBar.Height = 32f;
		_numCrewScrollBar.MinValue = 0f;
		_numCrewScrollBar.MaxValue = 0f;
		_numCrewScrollBar.Value = 0f;
		_numCrewScrollBar.Interval = 1f;
		_numCrewScrollBar.Paddle.ShowValueText = true;
		_numCrewScrollBar.ToolTips.TextProvider = Strings.KeyString("BuildBox/NumCrewTip");
		configBox.AddChild(_numCrewScrollBar);
		gameGui.IndicatorBlockers.Add(_numCrewScrollBar);
		_hireCrewToggle = new ToggleButton(ToggleButton.Style.Check);
		_hireCrewToggle.Height = 32f;
		_hireCrewToggle.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		_hireCrewToggle.ToolTips.TextProvider = Strings.KeyString("BuildBox/HireCrewTip");
		_hireCrewToggle.ToolTips.InputDisabledText = _hireCrewToggle.ToolTips.Text;
		_hireCrewToggle.IsSelected = true;
		_hireCrewToggle.StateNormalNineSlice.Flags = NineSliceFlags.Center;
		_hireCrewToggle.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
		_hireCrewToggle.StatePressedNineSlice.Flags = NineSliceFlags.Center;
		_hireCrewToggle.SelectedDisabledNineSlice.Flags = NineSliceFlags.Center;
		_hireCrewToggle.StateNormalTextRenderer.HAlignment = HAlignment.Left;
		_hireCrewToggle.StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
		_hireCrewToggle.StatePressedTextRenderer.HAlignment = HAlignment.Left;
		_hireCrewToggle.StateDisabledTextRenderer.HAlignment = HAlignment.Left;
		_hireCrewToggle.StateNormalTextRenderer.XmlFormatting = true;
		_hireCrewToggle.StateHighlightedTextRenderer.XmlFormatting = true;
		_hireCrewToggle.StatePressedTextRenderer.XmlFormatting = true;
		_hireCrewToggle.StateDisabledTextRenderer.XmlFormatting = true;
		configBox.AddChild(_hireCrewToggle);
		gameGui.IndicatorBlockers.Add(_hireCrewToggle);
	}

	/// <summary>
	/// Returns the part group box for the specified group name, creating it if it doesn't exist.
	/// </summary>
	private EditorGroupBoxInfo GetPartGroup(Dictionary<ID<EditorGroupRules>, EditorGroupBoxInfo> groupBoxesByID, List<LayoutBox<Widget, Widget>> groupBoxes, LayoutBox defaultBox, ID<EditorGroupRules>? groupID, LayoutBox parent, List<(int SortOrder, ImageListItem Item)> editorGroupButtons)
	{
		if (!groupID.HasValue)
		{
			return new EditorGroupBoxInfo(defaultBox, null);
		}
		if (!groupBoxesByID.TryGetValue(groupID.Value, out var ret))
		{
			groupBoxesByID.Add(groupID.Value, ret = AddPartGroup(groupID.Value, parent, editorGroupButtons, null, out ImageListItem _));
			groupBoxes.Add(ret.Box);
		}
		return ret;
	}

	/// <summary>
	/// Adds a new parts group of the specified name.
	/// </summary>
	private EditorGroupBoxInfo AddPartGroup(ID<EditorGroupRules> groupID, LayoutBox parent, List<(int SortOrder, ImageListItem Item)> unsortedImageItems, int? favGroup, out ImageListItem groupButton)
	{
		EditorGroupRules groupRules = Rules.EditorGroups[groupID];
		groupButton = new ImageListItem(groupRules.Icon, null);
		groupButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
		groupButton.Size = new Vector2(50f, 50f);
		groupButton.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Disable;
		groupButton.ToolTips.TextProvider = new ReloadableFuncString(() => StringTools.EscapeForXml(groupRules.NameKey.ToString()));
		groupButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		groupButton.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		WidgetRules.AddWidgetLocationTweens(groupButton);
		unsortedImageItems.Add((groupRules.SortOrder, groupButton));
		if (groupRules.IconTextKey != null)
		{
			groupButton.TextProvider = groupRules.IconTextKey;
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
		ScrollBox partsBox = new ScrollBox();
		partsBox.AnchorRect = AnchorPresets.TopStretch;
		partsBox.Height = PART_BUTTON_LARGE.Y + 20f;
		partsBox.NineSlice.Flags = NineSliceFlags.None;
		partsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		partsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		partsBox.Children.BorderPadding = new Borders(10f);
		partsBox.Children.ChildrenForceParentRendering = true;
		partsBox.VerticalScrollBar.IncrementAmount = PART_BUTTON_LARGE.Y + 10f;
		partsBox.ScrollWheelController.IncrementAmount = 0f - (PART_BUTTON_LARGE.Y + 10f);
		partsBox.SelfActive = false;
		partsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		partsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		partsBox.VerticalScrollBar.SelfActive = false;
		partsBox.HorizontalScrollBar.SelfActive = false;
		partsBox.UserData = groupButton;
		partsBox.Activated += delegate
		{
			_selectedPartsBox = partsBox;
		};
		parent.AddChild(partsBox);
		if (favGroup.HasValue)
		{
			WidgetDragAndDropTarget dragTarget = new WidgetDragAndDropTarget();
			dragTarget.DropCondition = (Widget _, object? data) => ((data is PartWidgetDragData || data is DoorRules) ? true : false) && (!Settings.ShiftClickToDragPartsAndDecals || (bool)Inputs.Game.AppendSelection);
			dragTarget.ReceivedDrop += _OnFavPartMoved;
			partsBox.Components.Add(dragTarget);
			WidgetDelegatedRenderer dragLineRenderer = new WidgetDelegatedRenderer(_OnRenderDragLine, partsBox);
			partsBox.ComponentToggles[dragLineRenderer] = new DragAndDropStateToggle(dragTarget, DragAndDropState.Hovering);
			partsBox.Components.Add(dragLineRenderer);
		}
		groupButton.ComponentToggles[partsBox] = new SelectionStateToggle(groupButton.SelectionController, onWhenSelected: true);
		parent.BeforeInputWhileActive(delegate
		{
			Settings.RowsOfParts = Mathx.Clamp(Settings.RowsOfParts, 1, 3);
			partsBox.Height = PART_BUTTON_LARGE.Y * (float)Settings.RowsOfParts + (float)(10 * (Settings.RowsOfParts - 1)) + 20f;
		});
		partsBox.Activated += delegate
		{
			_SortButtons();
			if (Settings.UIAnimations)
			{
				for (int i = 0; i < partsBox.Children.Count; i++)
				{
					int index = i;
					Widget w = partsBox.Children[i];
					_DoTween();
					async void _DoTween()
					{
						if (index > 0)
						{
							w.RenderSettings.ColorScale = Color.TransparentWhite;
							await App.Clock.UntilElapsed(0.04f * Mathx.Pow(index, 0.5f));
							w.RenderSettings.ColorScale = Color.White;
						}
						w.Animator.TweenColorFrom(Color.TransparentWhite, 0.1f, null, forceWidgetRendering: true);
						w.Animator.TweenOffsetFrom(new Vector2(100f, 0f), 0.1f, null, forceWidgetRendering: true);
					}
				}
			}
			Game.Mode.LockedPartsChanged += _OnLockedPartsChanged;
		};
		partsBox.Deactivated += delegate
		{
			Game.Mode.LockedPartsChanged -= _OnLockedPartsChanged;
		};
		partsBox.SelfDeactivated += delegate
		{
			if (Settings.UIAnimations)
			{
				StackedPartButton? lastStackedButtonClicked = _lastStackedButtonClicked;
				if (lastStackedButtonClicked == null || !lastStackedButtonClicked.WasClicked)
				{
					for (int i = 0; i < partsBox.Children.Count; i++)
					{
						Widget widget = partsBox.Children[i];
						widget.Animator.TweenColorTo(Color.TransparentWhite, 0.1f, null, forceWidgetRendering: true);
						widget.Animator.TweenOffsetTo(new Vector2(100f, 0f), 0.1f, null, forceWidgetRendering: true);
					}
				}
			}
		};
		SelectionManager selectionManager = new SelectionManager
		{
			MaxSelected = 1,
			MinSelected = 0
		};
		return new EditorGroupBoxInfo(partsBox, selectionManager);
		int GetRoleDragIndex()
		{
			float closestDist = float.MaxValue;
			Widget closestWidget = null;
			int closestWidgetIndex = -1;
			for (int i = 0; i < partsBox.Children.Count; i++)
			{
				Widget w = partsBox.Children[i];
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
			return Mathx.Min(closestWidgetIndex + 1, partsBox.Children.Count);
		}
		static bool _NotInDemo(Widget w)
		{
			return false;
		}
		void _OnFavPartMoved(object? sender, DragAndDropEventArgs e)
		{
			int newIndex = GetRoleDragIndex();
			int curIndex = partsBox.Children.IndexOf(e.SourceWidget);
			if (newIndex > curIndex)
			{
				newIndex--;
			}
			object data = e.Data;
			(string, bool) tuple;
			if (!(data is PartWidgetDragData partData))
			{
				if (!(data is DoorRules door))
				{
					throw new ArgumentException("Invalid drag data type");
				}
				tuple = (door.ID.ToString(), false);
			}
			else
			{
				tuple = (partData.Rules.ID.ToString(), partData.IsStacked);
			}
			(string, bool) data2 = tuple;
			if (Settings.TryMoveFavoritePart(favGroup.Value, data2.Item1, data2.Item2, newIndex))
			{
				partsBox.Children.MoveChild(e.SourceWidget, newIndex);
			}
		}
		void _OnLockedPartsChanged(object? sender, EventArgs e)
		{
			Root.AddOneTimePreDrawCallback((IGuiRoot root) =>
			{
				_SortButtons();
			}, int.MaxValue);
		}
		void _OnRenderDragLine(GraphicsManager gfx, IntRect pixelRect, Rect uiScreenRect, Color colorScale)
		{
			int index = GetRoleDragIndex();
			float x;
			float y1;
			float y2;
			if (index < partsBox.Children.Count)
			{
				Widget w = partsBox.Children[index];
				Rect r = w.ScreenRect;
				x = r.Left - partsBox.Children.WidgetPadding.X / 2f;
				y1 = r.Top;
				y2 = r.Bottom;
			}
			else
			{
				Widget w2 = partsBox.Children[index - 1];
				Rect r2 = w2.ScreenRect;
				x = r2.Right + partsBox.Children.WidgetPadding.X / 2f;
				y1 = r2.Top;
				y2 = r2.Bottom;
			}
			GameApp.Rules.Game.GameGui.Crew.RoleDragLine.Draw(new Vector2(x, y1), new Vector2(x, y2), Color.White);
		}
		void _SortButtons()
		{
			partsBox.Children.Sort((Widget w1, Widget w2) =>
			{
				bool flag = w1.SelfInputActive && !_NotInDemo(w1);
				bool flag2 = w2.SelfInputActive && !_NotInDemo(w2);
				if (flag && !flag2)
				{
					return -1;
				}
				return (!flag & flag2) ? 1 : _buttonSortIndexes[w1].CompareTo(_buttonSortIndexes[w2]);
			});
		}
	}

	/// <summary>
	/// Adds a button for the specified part to the specified box.
	/// </summary>
	/// <returns>The created button.</returns>
	private Halfling.Gui.Button AddPartButton(PartRules part, EditorGroupBoxInfo editorGroup, GameGui gameGui, int sortIndex, Dictionary<PartRules, List<SubPart>> partsByParent, LayoutBox groupContainer, List<(int SortOrder, ImageListItem Item)> editorGroupButtons, bool allowFavorite, int? favGroup = null, bool ignoreSubParts = false)
	{
		if (!ignoreSubParts && partsByParent.TryGetValue(part, out List<SubPart> subParts) && subParts.Count > 0)
		{
			StackedPartButton stackedPartButton = CreateStackedPartGroup(part, PART_BUTTON_LARGE, gameGui, subParts, groupContainer, editorGroupButtons, allowFavorite, favGroup);
			editorGroup.Box.AddChild(stackedPartButton);
			_buttonSortIndexes.Add(stackedPartButton, sortIndex);
			return stackedPartButton;
		}
		ImageListItem partButton = CreatePartButton(part, gameGui, (part.EditorGroups != null) ? PART_BUTTON_LARGE : PART_BUTTON_SMALL, allowFavorite, favGroup);
		editorGroup.Box.AddChild(partButton);
		_buttonSortIndexes.Add(partButton, sortIndex);
		return partButton;
	}

	private StackedPartButton CreateStackedPartGroup(PartRules part, Vector2 size, GameGui gameGui, List<SubPart> subParts, LayoutBox groupContainer, List<(int SortOrder, ImageListItem Item)> editorGroupButtons, bool allowFavorite, int? favGroup = null)
	{
		int stackSlices = Mathx.Min(subParts.Count, 2);
		StackedPartButton stackedButton = new StackedPartButton(PART_BUTTON, gameGui, this, part, size, stackSlices, 4, allowFavorite, favGroup);
		if (favGroup.HasValue)
		{
			WidgetDragAndDropSource dragSource = new WidgetDragAndDropSource(new PartWidgetDragData(part, IsStacked: true));
			Image dragWidget = new Image(part.EditorIcon);
			dragWidget.Size = dragWidget.Sprite.DesiredSize;
			dragSource.DragWidget = dragWidget;
			stackedButton.Components.Add(dragSource);
		}
		if (_stackedPartGroups.TryGetValue(part, out (ImageListItem, ScrollBox, ImageListItem) existingStackedGroup))
		{
			ConfigureStackedButton(stackedButton, existingStackedGroup.Item1, existingStackedGroup.Item3);
			return stackedButton;
		}
		ImageListItem groupButton = new ImageListItem();
		groupButton.BeforeFrameDraw += _UpdateGroupSprite;
		groupButton.CopySettingsFrom(WidgetRules.Instance.TabButton);
		groupButton.Size = new Vector2(50f);
		groupButton.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Disable;
		groupButton.ToolTips.TextProvider = new ReloadableFuncString(() => StringTools.EscapeForXml(part.NameKey.ToString()));
		groupButton.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		groupButton.ImageRectController.BorderPadding = new Borders(2f);
		groupButton.ImageSprite.ScaleMode = SpriteScaleMode.ShrinkFitMaintainAspect;
		groupButton.SelfActive = false;
		editorGroupButtons.Add((int.MaxValue, groupButton));
		ScrollBox subPartsBox = new ScrollBox();
		subPartsBox.AnchorRect = AnchorPresets.TopStretch;
		subPartsBox.Height = PART_BUTTON_LARGE.Y + 20f;
		subPartsBox.NineSlice.Flags = NineSliceFlags.None;
		subPartsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		subPartsBox.Children.WidgetPadding = new Vector2(10f);
		subPartsBox.Children.BorderPadding = new Borders(10f);
		subPartsBox.Children.ChildrenForceParentRendering = true;
		subPartsBox.Children.ReverseRenderOrder = true;
		subPartsBox.VerticalScrollBar.IncrementAmount = PART_BUTTON_LARGE.Y + 10f;
		subPartsBox.ScrollWheelController.IncrementAmount = 0f - (PART_BUTTON_LARGE.Y + 10f);
		subPartsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		subPartsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		subPartsBox.UserData = new SubContainerUserData(groupButton);
		groupContainer.AddChild(subPartsBox);
		SimpleBox closeBox = new SimpleBox();
		closeBox.NineSlice.Flags = NineSliceFlags.None;
		closeBox.DockMode = DockMode.Left;
		closeBox.Width = 40f;
		closeBox.Children.BorderPadding = new Borders(10f, 10f, 0f, 10f);
		closeBox.Children.ClipChildren = false;
		subPartsBox.DockedChildren.Add(closeBox);
		ImageButton close = new ImageButton(Game.Rules.GameGui.CloseHudButtonIcon, WidgetRules.Instance.ImageButton);
		close.CopySettingsFrom(WidgetRules.Instance.BadButton);
		close.AnchorRect = AnchorPresets.Fill;
		close.Activated += delegate
		{
			_curSubPartsCloseButton = close;
		};
		closeBox.AddChild(close);
		subPartsBox.ComponentToggles[subPartsBox] = new SelectionStateToggle(groupButton.SelectionController, onWhenSelected: true);
		ImageListItem partButton = CreatePartButton(part, gameGui, size, allowFavorite: true);
		ScrollBox lastPartsBox = null;
		subPartsBox.Activated += delegate
		{
			if (_selectedPartsBox != subPartsBox)
			{
				lastPartsBox = _selectedPartsBox;
			}
			_selectedPartsBox = subPartsBox;
			_SortButtons();
			if (Settings.UIAnimations)
			{
				StackedPartButton? lastStackedButtonClicked = _lastStackedButtonClicked;
				if (lastStackedButtonClicked != null && lastStackedButtonClicked.WasClicked)
				{
					Root.AddOneTimePreDrawCallback((IGuiRoot _) =>
					{
						_DoExpansionTweens();
					}, int.MaxValue);
				}
				else
				{
					_DoStandardTweens();
				}
			}
			Game.Mode.LockedPartsChanged += _OnLockedPartsChanged;
		};
		subPartsBox.Deactivated += delegate
		{
			Game.Mode.LockedPartsChanged -= _OnLockedPartsChanged;
		};
		subPartsBox.SelfDeactivated += delegate
		{
			if (Settings.UIAnimations)
			{
				for (int i = 0; i < subPartsBox.Children.Count; i++)
				{
					Widget widget = subPartsBox.Children[i];
					widget.Animator.TweenColorTo(Color.TransparentWhite, 0.1f, null, forceWidgetRendering: true);
					widget.Animator.TweenOffsetTo(new Vector2(100f, 0f), 0.1f, null, forceWidgetRendering: true);
				}
			}
		};
		groupButton.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			close.ClickController.InvokeClicked();
		});
		close.Clicked += delegate
		{
			if (groupButton.IsSelected)
			{
				object userData = lastPartsBox.UserData;
				if (!(userData is SubContainerUserData subContainerUserData))
				{
					if (userData is SelectableButton selectableButton)
					{
						selectableButton.IsSelected = true;
					}
				}
				else if (subContainerUserData.GroupButton.IsActive)
				{
					subContainerUserData.GroupButton.IsSelected = true;
				}
				else
				{
					SelectableButton selectableButton2 = _groupButtonsBoxes[part.ShipRules].Children.FirstOrDefault((SelectableButton b) => b.IsActive);
					if (selectableButton2 != null)
					{
						selectableButton2.IsSelected = true;
					}
				}
			}
			groupButton.SelfActive = false;
		};
		ConfigureStackedButton(stackedButton, groupButton, partButton);
		groupContainer.BeforeInputWhileActive(delegate
		{
			Settings.RowsOfParts = Mathx.Clamp(Settings.RowsOfParts, 1, 3);
			subPartsBox.Height = PART_BUTTON_LARGE.Y * (float)Settings.RowsOfParts + (float)(10 * (Settings.RowsOfParts - 1)) + 20f;
		});
		subPartsBox.AddChild(partButton);
		foreach (SubPart subPart2 in subParts)
		{
			ImageListItem subButton = CreatePartButton(subPart2.Part, gameGui, PART_BUTTON_LARGE, allowFavorite: true);
			subPartsBox.AddChild(subButton);
		}
		_stackedPartGroups.Add(part, (groupButton, subPartsBox, partButton));
		return stackedButton;
		void _DoExpansionTweens()
		{
			if (subPartsBox.Children.Count != 0)
			{
				Time startTime = App.Clock.Time;
				float tweenLeftFrom = _lastStackedButtonClicked.ScreenRect.Location.X - subPartsBox.Children[0].ScreenRect.Location.X;
				for (int i = 0; i < subPartsBox.Children.Count; i++)
				{
					Widget w = subPartsBox.Children[i];
					w.Animator.AddActiveInfluencer(new StackedPartButton.StackTweenInfluencer(startTime, tweenLeftFrom, 0.1f, w.Location.X, 0.1f + 0.04f * Mathx.Pow(i, 0.5f)));
				}
			}
		}
		void _DoStandardTweens()
		{
			for (int i = 0; i < subPartsBox.Children.Count; i++)
			{
				int index = i;
				Widget w = subPartsBox.Children[i];
				_DoTween();
				async void _DoTween()
				{
					if (index > 0)
					{
						w.RenderSettings.ColorScale = Color.TransparentWhite;
						await App.Clock.UntilElapsed(0.04f * Mathx.Pow(index, 0.5f));
						w.RenderSettings.ColorScale = Color.White;
					}
					w.Animator.TweenColorFrom(Color.TransparentWhite, 0.1f, null, forceWidgetRendering: true);
					w.Animator.TweenOffsetFrom(new Vector2(100f, 0f), 0.1f, null, forceWidgetRendering: true);
				}
			}
		}
		void _OnLockedPartsChanged(object? sender, EventArgs e)
		{
			Root.AddOneTimePreDrawCallback((IGuiRoot root) =>
			{
				_SortButtons();
			}, int.MaxValue);
		}
		void _SortButtons()
		{
			subPartsBox.Children.Sort((Widget w1, Widget w2) =>
			{
				if (w1.SelfInputActive && !w2.SelfInputActive)
				{
					return -1;
				}
				return (!w1.SelfInputActive && w2.SelfInputActive) ? 1 : 0;
			});
		}
		void _UpdateGroupSprite(object? sender, EventArgs e)
		{
			groupButton.ImageSprite.CopySpriteFrom(CreateEditorGroupIcon(part.EditorIcon));
			groupButton.BeforeFrameDraw -= _UpdateGroupSprite;
		}
	}

	private RenderTarget CreateEditorGroupIcon(ISprite partIcon)
	{
		IntVector2 resolution = (IntVector2)ILSpyHelper_AsRefReadOnly((Vector2)partIcon.Texture.ActualSize / Rules.StackedPartGroupIconScale * 2f);
		RenderTarget groupIconTexture = App.Graphics.CreateRenderTarget(resolution);
		groupIconTexture.SampleMode = TextureSampleMode.Linear;
		using (App.Graphics.PushClipper(null))
		{
			using (App.Graphics.PushRenderTarget(groupIconTexture))
			{
				using (App.Graphics.PushViewport(null))
				{
					StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
					App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
					ChannelMask oldChannelMask = App.Graphics.ChannelWriteMask;
					App.Graphics.ChannelWriteMask = ChannelMask.All;
					using (App.Graphics.PushTransform(Matrix.ProjectionOrthographic(1f, 1f)))
					{
						_DrawGlowBase();
						_DrawGlow();
						_DrawPartIcon();
					}
					App.Graphics.StencilBufferMode = oldStencil;
					App.Graphics.ChannelWriteMask = oldChannelMask;
					groupIconTexture.GenerateMipLevels();
					return groupIconTexture;
				}
			}
		}
		void _DrawGlow()
		{
			using RenderTarget rt = RenderTargetCache.Alloc(resolution);
			App.Graphics.SetToMaterial(rt);
			App.Graphics.Shader = Rules.StackedPartGroupGlowShader;
			App.Graphics.TargetBlendMode = TargetBlendMode.ReplaceNoBlend;
			Quad quad = new Quad(new Rect(0f, 0f, 1f, 1f));
			int iterations = (int)Mathx.Ceiling(Rules.StackedPartGroupGlowIterations * (float)Mathx.Max(resolution.X, resolution.Y));
			for (int i = 0; i < iterations; i++)
			{
				groupIconTexture.CopyTo(rt);
				App.Graphics.SetVector2("_direction", new Vector2(Rules.StackedPartGroupGlowDisplacement / (float)resolution.X, 0f));
				App.Graphics.Draw(in quad);
				groupIconTexture.CopyTo(rt);
				App.Graphics.SetVector2("_direction", new Vector2(0f, Rules.StackedPartGroupGlowDisplacement / (float)resolution.Y));
				App.Graphics.Draw(in quad);
			}
		}
		void _DrawGlowBase()
		{
			App.Graphics.Clear(Color.TransparentWhite, 1f, 0);
			App.Graphics.SetToMaterial(partIcon);
			App.Graphics.Shader = Rules.ColorReplaceShader;
			App.Graphics.Color = Rules.StackedPartGroupGlowColor;
			App.Graphics.Draw<Quad>(new Quad(Rect.CenteredOn(in Vector2.Half, new Vector2(Rules.StackedPartGroupIconScale)), partIcon));
		}
		void _DrawPartIcon()
		{
			App.Graphics.SetToMaterial(partIcon);
			App.Graphics.Draw<Quad>(new Quad(Rect.CenteredOn(in Vector2.Half, new Vector2(Rules.StackedPartGroupIconScale)), partIcon));
		}
		static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
		{
			//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
			return ref temp;
		}
	}

	private void ConfigureStackedButton(StackedPartButton stackedButton, ImageListItem groupButton, ImageListItem partButton)
	{
		if (!stackedButton.Part.NotInDemo)
		{
			stackedButton.ClickController.ClickMode = ClickMode.OnRelease;
			stackedButton.Clicked += delegate
			{
				_lastStackedButtonClicked = stackedButton;
				groupButton.SelfActive = true;
				groupButton.IsSelected = true;
				partButton.IsSelected = true;
			};
		}
	}

	private ImageListItem CreatePartButton(PartRules part, GameGui gameGui, Vector2 size, bool allowFavorite, int? favGroup = null, bool isStackedPart = false)
	{
		ImageListItem item = new ImageListItem(part.EditorIcon, PART_BUTTON);
		item.TextProvider = part.IconNameKey ?? part.NameKey;
		item.Size = size;
		item.ToolTips.TextProvider = part.ToolTipText;
		WidgetMultiToolTipSource multiToolTipSource = new WidgetMultiToolTipSource(item.ToolTips)
		{
			SecondaryTextProvider = part.GetSecondaryTooltipText()
		};
		item.ToolTips.ToolTipSourceOverride = multiToolTipSource;
		item.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		item.SelectionController.DeselectWhenDeactivated = true;
		item.SelectionController.EnableDeselect = true;
		item.ClickController.ClickMode = ClickMode.OnPress;
		item.ClickController.HotkeyMode = ClickMode.OnPress;
		item.UserData = part;
		gameGui.SelectionStates.Add(item, new PartBrushState(Game, gameGui, this, part));
		if (allowFavorite)
		{
			ConfigurePartForFavoriting(gameGui, part, item, favGroup, isStackedPart);
		}
		WidgetTextRenderer costText = new WidgetTextRenderer(item.StateNormalNineSlice);
		costText.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
		costText.XmlFormatting = true;
		costText.HAlignment = HAlignment.Left;
		costText.VAlignment = VAlignment.Top;
		costText.FontSize = 12;
		costText.Font = WidgetRules.Instance.ShadowFont;
		costText.Padding = new Borders(1f, 0f, 0f, 0f);
		item.Components.Add(costText);
		int netCP = part.CommandPointsProvided - part.CommandPointsUsed;
		WidgetTextRenderer cpText = null;
		if (netCP != 0)
		{
			cpText = new WidgetTextRenderer(item.StateNormalNineSlice);
			cpText.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
			cpText.TextProvider = ((netCP > 0) ? Strings.KeyStringFmt("BuildBox/CommandPointsProvidedFmt", netCP.ToShortValueString()) : Strings.KeyStringFmt("BuildBox/CommandPointsUsedFmt", (-netCP).ToShortValueString()));
			if (netCP > 0)
			{
				cpText.Color = WidgetRules.Instance.GoodTextColor;
			}
			cpText.XmlFormatting = true;
			cpText.HAlignment = HAlignment.Right;
			cpText.VAlignment = VAlignment.Top;
			cpText.FontSize = 12;
			cpText.Font = WidgetRules.Instance.ShadowFont;
			cpText.Padding = new Borders(0f, 0f, 1f, 0f);
			item.Components.Add(cpText);
		}
		if (favGroup.HasValue)
		{
			WidgetDragAndDropSource dragSource = new WidgetDragAndDropSource(new PartWidgetDragData(part, IsStacked: false));
			Image dragWidget = new Image(part.EditorIcon);
			dragWidget.Size = dragWidget.Sprite.DesiredSize;
			dragSource.DragWidget = dragWidget;
			item.Components.Add(dragSource);
		}
		if (!part.NotInDemo)
		{
			CustomInput ci = Inputs.GetPartHotkey(part);
			_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
			{
				if (ci.WasPressed && item.SelfInputActive && part.ShipRules == _ship?.Rules)
				{
					if (item.Parent.Widget.UserData is SelectableButton selectableButton)
					{
						selectableButton.IsSelected = true;
					}
					item.IsSelected = true;
				}
			}));
		}
		else
		{
			item.TextProvider = Strings.KeyString("Wishlist/NotInDemo");
			item.StateNormalTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			item.StateNormalTextRenderer.HAlignment = HAlignment.Center;
			item.StateHighlightedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			item.StateHighlightedTextRenderer.HAlignment = HAlignment.Center;
			item.StatePressedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			item.StatePressedTextRenderer.HAlignment = HAlignment.Center;
			item.StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			item.StateDisabledTextRenderer.HAlignment = HAlignment.Center;
			item.SelectedTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			item.SelectedTextRenderer.HAlignment = HAlignment.Center;
			item.StateNormalNineSlice.CopySettingsFrom(item.StateDisabledNineSlice);
			item.SelectionController.EnableSelect = false;
			item.SelectionController.EnableDeselect = false;
			item.ClickController.ClickMode = ClickMode.OnRelease;
			item.ClickController.HotkeyMode = ClickMode.OnRelease;
			item.Clicked += delegate
			{
				WishlistDialog.ShowFeatureMissing();
			};
			costText.SelfActive = false;
			WidgetTextRenderer widgetTextRenderer = cpText;
			if (widgetTextRenderer != null)
			{
				widgetTextRenderer.SelfActive = false;
			}
		}
		item.Activated += delegate
		{
			_RefreshAppearance();
		};
		item.BeforeDrawWhileActive(delegate
		{
			_RefreshAppearance();
		});
		return item;
		void _RefreshAppearance()
		{
			costText.Text = GetItemCostText(part.Cost, part.Resources, out var _);
			bool hasCP = !HasInsufficientCommandPoints(netCP);
			item.SelfInputActive = !Game.Mode.IsPartLocked(part, hasExisting: false, isRepair: false, out ITextProvider lockedTooltip) || part.NotInDemo;
			item.ToolTips.InputDisabledTextProvider = lockedTooltip;
			multiToolTipSource.SecondaryTextOverride = (item.SelfInputActive ? null : string.Empty);
			item.ImageSprite.Shader = ((item.SelfInputActive && !part.NotInDemo) ? null : WidgetRules.Instance.GrayscaleIconShader);
			costText.SelfActive = !part.NotInDemo && item.SelfInputActive;
			WidgetTextRenderer widgetTextRenderer2 = cpText;
			if (widgetTextRenderer2 != null)
			{
				widgetTextRenderer2.SelfActive = !part.NotInDemo && item.SelfInputActive;
			}
			if (netCP < 0)
			{
				cpText.Color = (hasCP ? WidgetRules.Instance.Label.TextRenderer.Color : WidgetRules.Instance.BadTextColor);
			}
		}
	}

	/// <summary>
	/// Adds the door button to the specified box.
	/// </summary>
	private ImageListItem AddDoorButton(DoorRules door, EditorGroupBoxInfo editorGroup, GameGui gameGui, int sortIndex, bool allowFavorite, int? favGroup = null)
	{
		ImageListItem item = new ImageListItem(door.EditorIcon, PART_BUTTON);
		item.TextProvider = door.IconNameKey ?? door.NameKey;
		item.ToolTips.InputDisabledTextProvider = item.ToolTips.TextProvider;
		item.Size = ((door.EditorGroups != null) ? PART_BUTTON_LARGE : PART_BUTTON_SMALL);
		item.ToolTips.TextProvider = door.GetTooltipText();
		item.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		item.SelectionController.DeselectWhenDeactivated = true;
		item.SelectionController.EnableDeselect = true;
		item.ClickController.ClickMode = ClickMode.OnPress;
		item.ClickController.HotkeyMode = ClickMode.OnPress;
		editorGroup.Box.AddChild(item);
		gameGui.SelectionStates.Add(item, new DoorBrushState(Game, this, door));
		if (allowFavorite)
		{
			item.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				Halfling.Gui.ContextMenu contextMenu = new Halfling.Gui.ContextMenu();
				for (int i = 0; i < Rules.FavoriteGroups; i++)
				{
					int group = i;
					MenuToggleItem favorite = contextMenu.AddToggleItem(ToggleButton.Style.Check, Rules.EditorGroups[EditorGroupRules.GetFavoritesID(group)].NameKey, Settings.GetFavoriteParts(group).Contains(new Settings.FavoritePart(door.ID.ToString(), isStackedPart: false)));
					favorite.Clicked += delegate
					{
						if (!favorite.IsSelected)
						{
							Settings.AddFavoritePart(group, door.ID.ToString(), isStackedPart: false);
						}
						else
						{
							Settings.RemoveFavoritePart(group, door.ID.ToString(), isStackedPart: false);
						}
					};
				}
				contextMenu.ShowNearCursor(gameGui);
			}, WidgetRules.Instance.RightClickCursor);
		}
		_doorButtons.TryAdd(door, item);
		_buttonSortIndexes.Add(item, sortIndex);
		WidgetTextRenderer costText = new WidgetTextRenderer(item.StateNormalNineSlice);
		costText.CopySettingsFrom(WidgetRules.Instance.Label.TextRenderer);
		costText.XmlFormatting = true;
		costText.HAlignment = HAlignment.Left;
		costText.VAlignment = VAlignment.Top;
		costText.FontSize = 12;
		costText.Font = WidgetRules.Instance.ShadowFont;
		costText.Padding = new Borders(1f, 0f, 0f, 0f);
		item.Components.Add(costText);
		if (favGroup.HasValue)
		{
			WidgetDragAndDropSource dragSource = new WidgetDragAndDropSource(door);
			Image dragWidget = new Image(door.EditorIcon);
			dragWidget.Size = dragWidget.Sprite.DesiredSize;
			dragSource.DragWidget = dragWidget;
			item.Components.Add(dragSource);
		}
		CustomInput ci = Inputs.GetDoorHotkey(door);
		_updatingUIState = (Action)Delegate.Combine(_updatingUIState, (Action)(() =>
		{
			if (ci.WasPressed && item.SelfInputActive && door.ShipRules == _ship?.Rules)
			{
				if (item.Parent.Widget.UserData is SelectableButton selectableButton)
				{
					selectableButton.IsSelected = true;
				}
				item.IsSelected = true;
			}
		}));
		item.BeforeDrawWhileActive(delegate
		{
			costText.Text = GetItemCostText(door.Cost, door.Resources, out var canAfford);
			item.SelfInputActive = !Game.Mode.IsDoorLocked(door, hasExisting: false, isRepair: false, out ITextProvider tooltip);
			item.ToolTips.InputDisabledTextProvider = tooltip;
			item.ImageSprite.Shader = (canAfford ? null : WidgetRules.Instance.GrayscaleIconShader);
		});
		return item;
	}

	/// <summary>
	/// Returns the base cost to buy an item with the specified base credit and resource costs, taking into account game mode.
	/// </summary>
	private ShipCost GetItemBaseCost(int credits, (ID<ResourceRules> Type, int Quantity)[] resources)
	{
		ShipCost ret = ShipCost.Alloc();
		if (_ship != null)
		{
			switch (Sim.Mode.GetConstructionMode(_ship))
			{
			case ConstructionMode.InstantCredits:
				ret.Credits += credits;
				break;
			case ConstructionMode.InstantResources:
			case ConstructionMode.CrewResources:
			{
				for (int i = 0; i < resources.Length; i++)
				{
					var (resourceType, amount) = resources[i];
					ret.Resources.AddCount(resourceType, amount);
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			case ConstructionMode.InstantFree:
				break;
			}
		}
		return ret;
	}

	/// <summary>
	/// Returns the final cost to display for a part or door with the specified credits and resources costs.
	/// </summary>
	private ShipCost GetFinalItemCost(int credits, (ID<ResourceRules> Type, int Quantity)[] resources)
	{
		if (IsEditingBlueprints)
		{
			return GetItemBaseCost(credits, resources);
		}
		using ShipCost baseCost = GetItemBaseCost(credits, resources);
		return ShipCost.GetItemFinalCost(Sim, baseCost, _availableResources, _buyableResources, _refundableResources, null, isBuild: true, addNeededResourceCosts: true);
	}

	/// <summary>
	/// Called when the user clicks to toggle blueprints mode on or off.
	/// </summary>
	private async void OnBlueprintsToggled(object? sender, EventArgs e)
	{
		if (_blueprintsToggle.IsSelected)
		{
			if (_ship != null)
			{
				if (!_ship.IsConstructionLegal)
				{
					return;
				}
				if (!_ship.ConstructionEqualsRebuild())
				{
					App.Audio.Play(Rules.BlueprintDiscedModificationsPopupSound, AudioGroups.Interface);
					ThreeButtonDialog.DialogResponse result = await ThreeButtonDialog.Show(Strings.GetText("BuildBox/UncomittedModifications"), Strings.GetText("BuildBox/DiscardModifications"), Strings.GetText("BuildBox/SaveDiscardModifications"));
					if (result == ThreeButtonDialog.DialogResponse.Option3 || _ship == null || (result == ThreeButtonDialog.DialogResponse.Option2 && (!(await _ship.ShowSaveDialog(renameShip: false)) || _ship == null)))
					{
						return;
					}
					OnDiscardBlueprintChangesClicked(null, null);
				}
			}
			_blueprintsToggle.IsSelected = false;
			Settings.PreferBlueprintMode = false;
		}
		else
		{
			_blueprintsToggle.IsSelected = true;
			Settings.PreferBlueprintMode = true;
		}
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		if (Sim.PlayerInput.GetSingleSelectedShip() != _ship)
		{
			_numCrewScrollBar.MaxValue = 0f;
			_numCrewScrollBar.Value = 0f;
			OnCloseClicked(null, null);
			return;
		}
		ImageListItem repairToolBtn = _repairToolBtn;
		int selfActive;
		if (!_ship.NeedsPhysicalRepairs)
		{
			ConstructionManager? optionalConstructionManager = _ship.OptionalConstructionManager;
			selfActive = ((optionalConstructionManager != null && optionalConstructionManager.QueuedPartRepairs.Count > 0) ? 1 : 0);
		}
		else
		{
			selfActive = 1;
		}
		repairToolBtn.SelfActive = (byte)selfActive != 0;
		if (_repairToolBtn.SelfActive)
		{
			_repairToolBtn.SelfInputActive = _ship.IsConstructionLegal;
			if (!_repairToolBtn.SelfInputActive)
			{
				_repairToolBtn.ToolTips.InputDisabledTextProvider = Sim.Mode.GetConstructionIllegalityText(_ship);
			}
		}
		Sim.Overlays.ShowProhibitedZones = !_repairToolBtn.IsSelected;
		_blueprintsToggle.SelfInputActive = _ship.IsConstructionLegal;
		if (!_blueprintsToggle.SelfInputActive)
		{
			_blueprintsToggle.ToolTips.InputDisabledText = Sim.Mode.GetConstructionIllegalityText(_ship).Text;
		}
		_brushBtn.SelfInputActive = (Game.Gui.GetSelectionState() as BaseBuildState)?.IsBrushCompatible ?? false;
		_centerlineX.SelfActive = _ship.Metadata.BuildMirrorEnabled && !_repairToolBtn.IsSelected && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.Vertical) != 0;
		_centerlineY.SelfActive = _ship.Metadata.BuildMirrorEnabled && !_repairToolBtn.IsSelected && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.Horizontal) != 0;
		_centerlineNESW.SelfActive = _ship.Metadata.BuildMirrorEnabled && !_repairToolBtn.IsSelected && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNESW) != 0;
		_centerlineNWSE.SelfActive = _ship.Metadata.BuildMirrorEnabled && !_repairToolBtn.IsSelected && (_ship.Metadata.BuildMirrorAxis & MirrorAxis.DiagonalNWSE) != 0;
		if (!IsEditingBlueprints)
		{
			if (_repairToolBtn.SelfActive && _repairToolBtn.IsSelected)
			{
				_blueprintsToggle.IsSelected = false;
				Sim.Overlays.ShowBlueprints = !RequiresBlueprintsMode(_ship, exemptIfRepairSelected: false);
				Sim.Overlays.BlueprintGraphicsMode = (Sim.Overlays.ShowBlueprints ? BlueprintGraphicsMode.Delta : BlueprintGraphicsMode.Full);
			}
			else
			{
				if (RequiresBlueprintsMode(_ship, exemptIfRepairSelected: false))
				{
					_blueprintsToggle.IsSelected = true;
					Sim.Overlays.ShowBlueprints = true;
					Sim.Overlays.BlueprintGraphicsMode = BlueprintGraphicsMode.Full;
					return;
				}
				Sim.Overlays.ShowBlueprints = true;
				Sim.Overlays.BlueprintGraphicsMode = BlueprintGraphicsMode.Delta;
			}
		}
		else
		{
			Sim.Overlays.ShowBlueprints = true;
			Sim.Overlays.BlueprintGraphicsMode = BlueprintGraphicsMode.Full;
		}
		int crewToHireOrFire = 0;
		if (IsEditingBlueprints)
		{
			OnBlueprintModeUpdatingUIState(updateTooltips: false, out crewToHireOrFire);
		}
		else
		{
			OnLiveModeUpdatingUIState(updateTooltips: false, out crewToHireOrFire);
		}
		_statsGui.Update(_ship.BlueprintParts, new ShipStatGuiData(crewToHireOrFire), autoHide: true);
		if (_ship.BuildHistory.HasUndo)
		{
			if (_ship.BuildHistory.LatestUndo.HasPhysicalModifications)
			{
				if (_ship.IsConstructionLegal)
				{
					_undoBtn.SelfInputActive = true;
					using ShipCost cost = _ship.BuildHistory.LatestUndo.GetTotalPhysicalCost(MPValueType.Displayed);
					_undoBtn.ToolTips.Text = cost.GetXmlCostText(_ship) + "\n\n" + Strings.GetText("BuildBox/UndoTip");
				}
				else
				{
					_undoBtn.SelfInputActive = false;
					_undoBtn.ToolTips.Text = Sim.Mode.GetConstructionIllegalityText(_ship).Text;
				}
			}
			else
			{
				_undoBtn.SelfInputActive = true;
				_undoBtn.ToolTips.Text = Strings.GetText("BuildBox/UndoTip");
			}
		}
		else
		{
			_undoBtn.SelfInputActive = false;
			_undoBtn.ToolTips.InputDisabledText = Strings.GetText("BuildBox/NothingToUndo");
		}
		if (_undoBtn.SelfInputActive && Inputs.Design.Undo.WasPressed)
		{
			OnUndoClicked(null, null);
		}
		if (_ship.BuildHistory.HasRedo)
		{
			if (_ship.BuildHistory.LatestRedo.HasPhysicalModifications)
			{
				if (_ship.IsConstructionLegal)
				{
					_redoBtn.SelfInputActive = true;
					using ShipCost cost2 = _ship.BuildHistory.LatestRedo.GetTotalPhysicalCost(MPValueType.Displayed);
					_redoBtn.ToolTips.Text = cost2.GetXmlCostText(_ship) + "\n\n" + Strings.GetText("BuildBox/RedoTip");
				}
				else
				{
					_redoBtn.SelfInputActive = false;
					_redoBtn.ToolTips.Text = Sim.Mode.GetConstructionIllegalityText(_ship).Text;
				}
			}
			else
			{
				_redoBtn.SelfInputActive = true;
				_redoBtn.ToolTips.Text = Strings.GetText("BuildBox/RedoTip");
			}
		}
		else
		{
			_redoBtn.SelfInputActive = false;
			_redoBtn.ToolTips.InputDisabledText = Strings.GetText("BuildBox/NothingToRedo");
		}
		if (_redoBtn.SelfInputActive && Inputs.Design.Redo.WasPressed)
		{
			OnRedoClicked(null, null);
		}
		_saveSelectedBtn.SelfActive = _selectPartsBtn.IsSelected && _selectPartsState.HasSelectedParts;
		using TempList<Widget> stateBtns = TempList<Widget>.Alloc();
		if (Game.Gui.GetSelectionState() is BaseBuildState state)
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
		Halfling.Gui.ListBox groupButtonsBox = _groupButtonsBoxes[_ship.Rules];
		for (int j = 0; j < Inputs.Parts.SelectPartGroup.Length; j++)
		{
			if (Inputs.Parts.SelectPartGroup[j].WasPressed)
			{
				SelectableButton btn = groupButtonsBox.Children.Where((SelectableButton selectableButton) => selectableButton.SelfActive).ElementAtOrDefault(j);
				if (btn != null)
				{
					btn.IsSelected = true;
				}
			}
		}
		if (_selectedPartsBox != null)
		{
			for (int i2 = 0; i2 < Mathx.Min(Inputs.Parts.SelectPart.Length, _selectedPartsBox.Children.Count); i2++)
			{
				if (!Inputs.Parts.SelectPart[i2].WasPressed)
				{
					continue;
				}
				Widget widget = _selectedPartsBox.Children[i2];
				if (!(widget is SelectableButton sb))
				{
					if (widget is StackedPartButton spb)
					{
						spb.ClickController.InvokeClicked();
					}
				}
				else
				{
					sb.IsSelected = true;
				}
			}
		}
		if (Inputs.View.ToggleInteriors.WasPressed)
		{
			Settings.ShowInteriors = !Settings.ShowInteriors;
		}
		Game.Gui.PlayerResourcesDisplay.OverrideResourceDisplayMode(ResourceDisplayMode.None);
		ConstructionMode conMode = Sim.Mode.GetConstructionMode(_ship);
		if ((uint)(conMode - 2) <= 1u)
		{
			_availableResources.Clear();
			foreach (CostedQuantities list in _buyableResources.Values)
			{
				list.Dispose();
			}
			_buyableResources.Clear();
			foreach (CostedQuantities list2 in _refundableResources.Values)
			{
				list2.Dispose();
			}
			_refundableResources.Clear();
			_ship.Resources.GetUsableConstructionResources(_availableResources, conMode == ConstructionMode.CrewResources, MPValueType.Displayed);
			_ship.Resources.GetBuyableConstructionResources(_buyableResources, MPValueType.Displayed);
			_ship.Resources.GetRefundableConstructionResources(_refundableResources, MPValueType.Displayed);
			Game.Gui.PlayerResourcesDisplay.ShowUsableConstructionResourcesFor(_ship, _availableResources);
		}
		if (_ship.Rules.VitalCategories != null && Settings.ShowMissingPartsWarning)
		{
			TempList<KeyString> missing = null;
			if (conMode == ConstructionMode.CrewResources && !Airlock.HasOnShip(_ship) && _ship.Crew.OnShip.Count > 0)
			{
				if (missing == null)
				{
					missing = TempList<KeyString>.Alloc();
				}
				missing.Add(Strings.KeyString("VitalCategories/ExistingAirlock"));
			}
			VitalCategoryInfo[] vitalCategories = _ship.Rules.VitalCategories;
			foreach (VitalCategoryInfo vci in vitalCategories)
			{
				if (!_ship.BlueprintParts.HasPartsInCategory(vci.Category))
				{
					if (missing == null)
					{
						missing = TempList<KeyString>.Alloc();
					}
					missing.Add(vci.WarningKey);
				}
			}
			if (missing != null)
			{
				StringBuilder sb2;
				using (TempStringBuilder.Alloc(out sb2))
				{
					sb2.Append(Strings.GetText("VitalCategories/Header"));
					foreach (KeyString str in missing)
					{
						sb2.AppendLine();
						sb2.Append(str);
					}
					_vitalWarningLbl.Text = sb2.ToString();
					_vitalWarningLbl.SelfActive = true;
					missing.Dispose();
				}
			}
			else
			{
				_vitalWarningLbl.SelfActive = false;
			}
		}
		else
		{
			_vitalWarningLbl.SelfActive = false;
		}
		_updatingUIState?.Invoke();
	}

	/// <summary>
	/// Called to update the state of the UI while in live edit mode.
	/// </summary>
	private void OnLiveModeUpdatingUIState(bool updateTooltips, out int crewToHireOrFire)
	{
		_constructBtn.SelfActive = false;
		Halfling.Gui.Button cancelAllBtn = _cancelAllBtn;
		ConstructionManager? optionalConstructionManager = _ship.OptionalConstructionManager;
		cancelAllBtn.SelfActive = optionalConstructionManager != null && optionalConstructionManager.HasAnyQueued && (!_repairToolBtn.IsSelected || !_ship.NeedsPhysicalRepairs);
		if (_cancelAllBtn.SelfActive)
		{
			using ShipCost cost = ShipCost.Alloc();
			_ship.OptionalConstructionManager?.GetTotalAnticipatedCost(cost);
			using ShipCost finalCost = ShipCost.GetItemFinalCost(Sim, cost, _availableResources, _buyableResources, _refundableResources);
			Color c = WidgetRules.Instance.Button.StateNormalTextRenderer.Color;
			_cancelAllBtn.Text = Strings.GetText("BuildBox/CancelAll") + c.FormatWithXml(finalCost.GetXmlCostText(resourcesOnOwnLine: false, -1));
		}
		bool needsRepairs = _ship.NeedsRepairs;
		SimOverlayRenderer overlays = Sim.Overlays;
		int showRedprints;
		if (!needsRepairs)
		{
			ConstructionManager? optionalConstructionManager2 = _ship.OptionalConstructionManager;
			showRedprints = ((optionalConstructionManager2 != null && optionalConstructionManager2.QueuedPartRepairs.Count > 0) ? 1 : 0);
		}
		else
		{
			showRedprints = 1;
		}
		overlays.ShowRedprints = (byte)showRedprints != 0;
		_repairAllBtn.SelfActive = needsRepairs && !_cancelAllBtn.SelfActive;
		_forgetDestroyedBtn.SelfActive = _ship.NeedsRebuild;
		if (_repairAllBtn.SelfActive)
		{
			BillOfSale billOfSale = (updateTooltips ? BillOfSale.Alloc() : null);
			bool hasRepairs;
			ShipCost cost2;
			using (ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship))
			{
				GetRepairConfiguration(out var flags, out var maxCrewToHire);
				sui.TryConstruct(flags, maxCrewToHire, checkBlocked: false);
				hasRepairs = sui.HasPhysicalModifications || sui.HasCrewModifications;
				cost2 = sui.GetTotalPhysicalCost(MPValueType.Displayed, billOfSale, null, returnFinalCost: true, isBuild: false);
				crewToHireOrFire = sui.CrewToHireOrFire;
			}
			bool allowPartialConstruction = Sim.Mode.AllowInsufficientResources(_ship);
			Color c2 = WidgetRules.Instance.Button.StateNormalTextRenderer.Color;
			bool canAfford = cost2.CanLocalPlayerAfford(_ship, MPValueType.Displayed, 1, Game.Mode.AllowDebt);
			if (hasRepairs && _ship.IsConstructionLegal)
			{
				_repairAllBtn.SelfInputActive = allowPartialConstruction | canAfford;
			}
			else
			{
				_repairAllBtn.SelfInputActive = false;
			}
			_repairAllBtn.Text = (canAfford ? (Strings.GetText("BuildBox/RepairAll") + c2.FormatWithXml(cost2.GetXmlCostText(_ship))) : (Strings.GetText("BuildBox/PartiallyRepairAll") + c2.FormatWithXml(cost2.GetXmlCostText(_ship))));
			if (updateTooltips)
			{
				_repairAllBtn.ToolTips.Text = billOfSale.ToString();
				_repairAllBtn.ToolTips.InputDisabledText = _repairAllBtn.ToolTips.Text;
			}
			billOfSale?.Release();
			cost2.Dispose();
			UpdateHireCrewGui(crewToHireOrFire, _ship.Crew.KilledCrew);
		}
		else
		{
			crewToHireOrFire = 0;
			_hireCrewToggle.SelfActive = false;
			_numCrewScrollBar.SelfActive = false;
		}
	}

	/// <summary>
	/// Called to update the state of the UI while in blueprint mode.
	/// </summary>
	private void OnBlueprintModeUpdatingUIState(bool updateTooltips, out int crewToHireOrFire)
	{
		_discardBtn.SelfInputActive = !_ship.ConstructionEqualsRebuild();
		_clearBtn.SelfInputActive = _ship.BlueprintParts.Count > 0 || _ship.BlueprintDoors.Count > 0;
		_clearInvalidBtn.SelfInputActive = !_ship.AreBlueprintsValid;
		_recenterBtn.SelfInputActive = _ship.BlueprintParts.Count > 0 && _ship.BlueprintParts.BoundingRect.Value.IntCenter != _ship.Rules.MaxBorders.IntCenter;
		GetConstructionConfiguration(out var flags, out var maxCrewToHire);
		_repairAllBtn.SelfActive = false;
		_forgetDestroyedBtn.SelfActive = false;
		_cancelAllBtn.SelfActive = false;
		BillOfSale billOfSale = (updateTooltips ? BillOfSale.Alloc() : null);
		ShipCost cost;
		int netCP;
		bool hasConstructionToDo;
		using (ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship))
		{
			sui.TryConstruct(flags, maxCrewToHire, checkBlocked: false);
			cost = sui.GetTotalPhysicalCost(MPValueType.Displayed, billOfSale);
			netCP = sui.GetNetPhysicalCommandPointDelta();
			crewToHireOrFire = sui.CrewToHireOrFire;
			hasConstructionToDo = sui.HasPhysicalModifications || sui.HasCrewModifications || _ship.Metadata.HasUnappliedBlueprintStates;
		}
		Game.Gui.PlayerMoneyLabel.AddOneFrameAnticipated(-cost.Credits);
		Game.Gui.PlayerResourcesDisplay.AddAdditionalAnticipatedCosts(cost);
		_constructBtn.SelfActive = true;
		bool areBlueprintsValid = _ship.AreBlueprintsValid && _ship.BlueprintParts.Count > 0;
		bool isConstructionLegal = _ship.IsConstructionLegal;
		using (TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc())
		{
			bool allowPartialConstruction = (bool)Inputs.Design.ConfirmPartialBuild && Sim.Mode.AllowInsufficientResources(_ship);
			bool canAfford = cost.CanLocalPlayerAfford(_ship, out var insufficientCredits, insufficientResources, MPValueType.Displayed) | allowPartialConstruction;
			bool hasLocked = HasLockedBlueprintParts(out ITextProvider lockedTooltip);
			bool hasCP = !HasInsufficientCommandPoints(netCP, blueprintConstruct: true);
			bool hasBeds = Sim.Mode.AllowRemoveCrew(_ship, automatic: true, out var _) || crewToHireOrFire >= 0;
			_constructBtn.SelfInputActive = ((hasConstructionToDo & areBlueprintsValid & isConstructionLegal & canAfford) && !hasLocked) & hasCP & hasBeds;
			if (!hasConstructionToDo)
			{
				_constructBtn.Text = Strings.GetText("BuildBox/NoWorkNeeded");
				_constructBtn.StateDisabledTextRenderer.Color = Halfling.Gui.Button.Default.StateDisabledTextRenderer.Color;
			}
			else if (!areBlueprintsValid && _ship.BlueprintParts.InvalidReasons != InvalidReasons.PartLocked)
			{
				_constructBtn.Text = Strings.GetText("BuildBox/BlueprintsInvalid");
				_constructBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			}
			else if (!isConstructionLegal)
			{
				_constructBtn.Text = Sim.Mode.GetConstructionIllegalityText(_ship).Text;
				_constructBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			}
			else if (hasLocked && lockedTooltip != null)
			{
				_constructBtn.Text = lockedTooltip.Text;
				_constructBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			}
			else if (!hasCP)
			{
				_constructBtn.Text = Strings.GetText("BuildBox/InsufficientCommandPoints");
				_constructBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			}
			else if (!hasBeds)
			{
				_constructBtn.Text = Strings.GetText("BuildBox/InsufficientBeds");
				_constructBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.BadTextColor;
			}
			else
			{
				Color c = WidgetRules.Instance.Button.StateNormalTextRenderer.Color;
				_constructBtn.Text = Strings.GetText("BuildBox/Construct") + c.FormatWithXml(cost.GetXmlCostText(_ship));
				_constructBtn.StateDisabledTextRenderer.Color = WidgetRules.Instance.GoodButton.StateDisabledTextRenderer.Color;
			}
			if (updateTooltips)
			{
				if (hasConstructionToDo)
				{
					_constructBtn.ToolTips.Text = $"<s14>{billOfSale}</s14>";
					if (!canAfford)
					{
						string insufficientText = ShipCost.GetInsufficientText(insufficientCredits, insufficientResources);
						_constructBtn.ToolTips.Text = _constructBtn.ToolTips.Text + "\n\n" + WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml(insufficientText);
					}
				}
				else
				{
					_constructBtn.ToolTips.Text = Strings.GetText("BuildBox/NoWorkNeeded");
				}
				_constructBtn.ToolTips.InputDisabledText = _constructBtn.ToolTips.Text;
			}
		}
		int extraCrewCapacity = Mathx.Max(_ship.BlueprintParts.TotalCrewCapacity - _ship.Crew.Assigned.Count, 0);
		UpdateHireCrewGui(crewToHireOrFire, extraCrewCapacity);
		billOfSale?.Release();
		cost.Dispose();
		Sim.Overlays.ShowRedprints = false;
	}

	/// <summary>
	/// Returns whether the ship has any blueprint parts that are currently locked and outputs the tooltip to display if so.
	/// </summary>
	private bool HasLockedBlueprintParts(out ITextProvider? tooltip)
	{
		using (TempHashSet<(PartRules, bool, bool)> partRules = TempHashSet<(PartRules, bool, bool)>.Alloc())
		{
			foreach (BlueprintPart bp in _ship.BlueprintParts.UnmatchedParts)
			{
				bool hasExisting = _ship.Parts.GetExactPart(bp.Rules, bp.Location, bp.Rotation, bp.FlipX) != null;
				bool repairable = _ship.DestroyedParts.GetExactPart(bp.Rules, bp.Location, bp.Rotation, bp.FlipX) != null;
				partRules.Add((bp.Rules, hasExisting, repairable));
			}
			foreach (var (pr, hasExisting2, repairable2) in partRules)
			{
				if (Game.Mode.IsPartLocked(pr, hasExisting2, repairable2, out tooltip))
				{
					return true;
				}
			}
		}
		using (TempHashSet<(DoorRules, bool, bool)> doorRules = TempHashSet<(DoorRules, bool, bool)>.Alloc())
		{
			foreach (BlueprintDoor bd in _ship.BlueprintDoors.UnmatchedDoors)
			{
				bool hasExisting3 = _ship.Doors.GetExactDoor(bd.Rules, bd.Location) != null;
				bool repairable3 = _ship.DestroyedDoors.GetExactDoor(bd.Rules, bd.Location) != null;
				doorRules.Add((bd.Rules, hasExisting3, repairable3));
			}
			foreach (var (dr, hasExisting4, repairable4) in doorRules)
			{
				if (Game.Mode.IsDoorLocked(dr, hasExisting4, repairable4, out tooltip))
				{
					return true;
				}
			}
		}
		tooltip = null;
		return false;
	}

	/// <summary>
	/// Updates the state of the UI for hiring crew on construct or repair all.
	/// </summary>
	private void UpdateHireCrewGui(int crewToHireOrFire, int extraCrewCapacity)
	{
		if (Sim.Mode.AllowAddCrew(_ship, automatic: true))
		{
			_hireCrewToggle.SelfActive = extraCrewCapacity > 0;
			if (crewToHireOrFire < 0)
			{
				_hireCrewToggle.Text = Strings.FormatText("BuildBox/FireCrewFmt", -crewToHireOrFire);
			}
			else
			{
				int costPerCrew = ((Sim.Mode.GetConstructionMode(_ship) != ConstructionMode.InstantFree) ? GameApp.Rules.Crew.CostPerCrew : 0);
				int expense = crewToHireOrFire * costPerCrew;
				_hireCrewToggle.Text = Strings.FormatText("BuildBox/HireCrewFmt", crewToHireOrFire, expense.ToXmlCostString());
			}
			_numCrewScrollBar.SelfActive = _hireCrewToggle.SelfActive;
			if (_hireCrewToggle.SelfActive && _hireCrewToggle.IsSelected)
			{
				_numCrewScrollBar.SelfInputActive = extraCrewCapacity > 0;
				if (_numCrewScrollBar.Value.Equals(_numCrewScrollBar.MaxValue))
				{
					_numCrewScrollBar.Value = extraCrewCapacity;
				}
				_numCrewScrollBar.MaxValue = extraCrewCapacity;
				_numCrewScrollBar.ClampValue();
			}
			else
			{
				_numCrewScrollBar.SelfInputActive = false;
			}
		}
		else
		{
			_numCrewScrollBar.SelfActive = false;
			_hireCrewToggle.SelfActive = false;
		}
	}

	/// <summary>
	/// Called when the tooltip for the construct button is about to be displayed.
	/// </summary>
	private void OnConstructTooltipsDisplaying(object? sender, EventArgs e)
	{
		if (_ship != null && Sim.PlayerInput.IsShipSelected(_ship))
		{
			OnBlueprintModeUpdatingUIState(updateTooltips: true, out var _);
		}
	}

	/// <summary>
	/// Called when the tooltip for the repair all button is about to be displayed.
	/// </summary>
	private void OnRepairAllTooltipsDisplaying(object? sender, EventArgs e)
	{
		if (_ship != null && Sim.PlayerInput.IsShipSelected(_ship))
		{
			OnLiveModeUpdatingUIState(updateTooltips: true, out var _);
		}
	}

	/// <summary>
	/// Called when the player pressed the "start construction" button.
	/// </summary>
	private void OnConstructClicked(object? sender, EventArgs e)
	{
		if (_ship == null || _ship.Sim != Sim || !_ship.IsConstructionLegal)
		{
			return;
		}
		GetConstructionConfiguration(out var flags, out var maxCrewToHire);
		using (ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship))
		{
			if (!sui.TryConstruct(flags, maxCrewToHire))
			{
				OneButtonDialog.Show(Strings.GetText("BuildBox/ConstructionBlocked"));
				return;
			}
			bool allowPartialConstruction = (bool)Inputs.Design.ConfirmPartialBuild && Sim.Mode.AllowInsufficientResources(_ship);
			using ShipCost cost = (allowPartialConstruction ? null : sui.GetTotalPhysicalCost(MPValueType.Displayed));
			if (cost != null && !cost.CanLocalPlayerAfford(_ship, MPValueType.Displayed))
			{
				return;
			}
			if (_ship.NeedsRebuild)
			{
				using ShipUpdateInfo rebuildSui = ShipUpdateInfo.Alloc(_ship);
				if (!rebuildSui.TryConstruct(ConstructionFlags.RebuildDestroyed, 0, checkBlocked: false))
				{
					throw new Exception("Needed to rebuild before constructing but failed for some reason.");
				}
				using ShipUpdateInfo historySui = sui.Clone();
				historySui.Exclude(rebuildSui);
				_ship.BuildHistory.RegisterUpdate(historySui);
			}
			else
			{
				_ship.BuildHistory.RegisterUpdate(sui);
			}
			UpdateShipFlags uFlags = UpdateShipFlags.Build | UpdateShipFlags.DestroyBlocking | UpdateShipFlags.ClearDestroyed | UpdateShipFlags.ApplyBlueprintMetadata;
			if (allowPartialConstruction)
			{
				uFlags |= UpdateShipFlags.AllowPartialConstruction;
			}
			MPUpdateShipInput mpInput = new MPUpdateShipInput(sui, uFlags);
			mpInput.ShipUpdated += _OnExecuted;
			Game.NetManager.EnqueueInput(mpInput);
			_ship.Metadata.HasUnsavedChanges = true;
			if (Sim.Mode.GetConstructionMode(_ship) == ConstructionMode.CrewResources)
			{
				App.Audio.Play(Rules.BlueprintMakeItSoSound, AudioGroups.Interface);
			}
			else
			{
				App.Audio.Play(Rules.MakeItSoSound, AudioGroups.Effects);
			}
		}
		void _OnExecuted(object? obj, EventArgs e2)
		{
			if (Settings.ConstructExitsBuild)
			{
				SelfActive = false;
			}
			else
			{
				_blueprintsToggle.IsSelected = false;
				Settings.PreferBlueprintMode = false;
			}
		}
	}

	/// <summary>
	/// Outputs the current construction options as configured by the player.
	/// </summary>
	private void GetConstructionConfiguration(out ConstructionFlags flags, out int maxCrewToHire)
	{
		flags = ConstructionFlags.RepairExisting | ConstructionFlags.MatchBlueprints | ConstructionFlags.FireCrew;
		if (_ship != null && Sim.Mode.AllowAddCrew(_ship, automatic: true) && _hireCrewToggle.IsSelected && _hireCrewToggle.SelfInputActive)
		{
			flags |= ConstructionFlags.HireCrew;
			maxCrewToHire = (int)_numCrewScrollBar.Value;
		}
		else
		{
			maxCrewToHire = 0;
		}
	}

	/// <summary>
	/// Called when the user clicks to repair all damage.
	/// </summary>
	private async void OnRepairAllClicked(object? sender, EventArgs e)
	{
		if (_ship == null || _ship.Sim != Sim || !_ship.NeedsRepairs || !_ship.IsConstructionLegal)
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		GetRepairConfiguration(out var flags, out var maxCrewToHire);
		if (!sui.TryConstruct(flags, maxCrewToHire))
		{
			OneButtonDialog.Show(Strings.GetText("BuildBox/ConstructionBlocked"));
			return;
		}
		bool allowPartialConstruction = Sim.Mode.AllowInsufficientResources(_ship);
		using ShipCost cost = (allowPartialConstruction ? null : sui.GetTotalPhysicalCost(MPValueType.Displayed, null, null, returnFinalCost: true, isBuild: false));
		bool flag = cost == null;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await Game.Gui.ValidateRepairDebt(cost, _ship);
		}
		if (flag2 && _ship?.Sim == Sim)
		{
			UpdateShipFlags uFlags = UpdateShipFlags.Repair | UpdateShipFlags.DestroyBlocking;
			if (allowPartialConstruction)
			{
				uFlags |= UpdateShipFlags.AllowPartialConstruction;
			}
			Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, uFlags));
			if (Sim.Mode.GetConstructionMode(_ship) == ConstructionMode.CrewResources)
			{
				App.Audio.Play(Rules.BlueprintMakeItSoSound, AudioGroups.Interface);
			}
			else
			{
				App.Audio.Play(Rules.RepairAllSound, AudioGroups.Effects);
			}
			_repairToolBtn.IsSelected = false;
		}
	}

	/// <summary>
	/// Outputs the current construction options as configured by the player.
	/// </summary>
	private void GetRepairConfiguration(out ConstructionFlags flags, out int maxCrewToHire)
	{
		flags = ConstructionFlags.RepairExisting | ConstructionFlags.RebuildDestroyed;
		if (Sim.Mode.RepairHiresCrew(_ship) && Sim.Mode.AllowAddCrew(_ship, automatic: true) && _hireCrewToggle.IsSelected && _hireCrewToggle.SelfInputActive)
		{
			flags |= ConstructionFlags.HireCrew;
			maxCrewToHire = Mathx.Min(_ship.Crew.KilledCrew, (int)_numCrewScrollBar.Value);
		}
		else
		{
			maxCrewToHire = 0;
		}
	}

	/// <summary>
	/// Called when the build toolbox is activated.
	/// </summary>
	private void OnSelfActivated(object? sender, EventArgs e)
	{
		_ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (_ship == null)
		{
			SelfActive = false;
			return;
		}
		_ship.BlueprintParts.PartsChanged += OnShipDesignChanged;
		_wasInDirectControlMode = Game.Gui.ShipGui.ShipsCard.DirectControlEnabled;
		Game.Gui.StateSelectionManager.ClearSelected();
		if (_ship.NeedsPhysicalRepairs && !Inputs.Design.ForceBlueprints)
		{
			_blueprintsToggle.IsSelected = false;
			_repairToolBtn.SelfActive = true;
			_repairToolBtn.IsSelected = true;
			Sim.Overlays.ShowBlueprints = !RequiresBlueprintsMode(_ship, exemptIfRepairSelected: false);
		}
		else
		{
			ImageListItem repairToolBtn = _repairToolBtn;
			ConstructionManager? optionalConstructionManager = _ship.OptionalConstructionManager;
			repairToolBtn.SelfActive = optionalConstructionManager != null && optionalConstructionManager.QueuedPartRepairs.Count > 0;
			_blueprintsToggle.IsSelected = RequiresBlueprintsMode(_ship, exemptIfRepairSelected: true) || (bool)Inputs.Design.ForceBlueprints || Settings.PreferBlueprintMode;
			Sim.Overlays.ShowBlueprints = true;
		}
		if (Settings.BuildAutoInteriors)
		{
			_wasShowingInteriors = Settings.ShowInteriors;
			Settings.ShowInteriors = true;
		}
		_prevCameraTargetRot = ((Sim.Camera.ViewController.FrameOfRotation != null) ? Direction.Zero : Sim.Camera.ViewController.FRTargetRotation);
		_prevCameraTargetZoom = Sim.Camera.ViewController.FRTargetZoomScale;
		Sim.Camera.ViewController.FRTargetZoomScale = Sim.Camera.ViewController.FRZoomScale;
		Root.AddOneTimePreDrawCallback(delegate
		{
			if (_ship != null)
			{
				float num = _ship.BlueprintParts.GetWorldBoundingRadius(1f) * 2f;
				if (Sim.Camera.ViewController.ZoomInToFit(new Vector2(num, num)) || !_ship.WorldBoundingCircle.Contains(Sim.Camera.WorldLocation))
				{
					Sim.Camera.ViewController.FocusOn(_ship, append: false, playSound: false, cancelOnArrival: true);
				}
				Sim.Camera.ViewController.SetFrameOfReference(new UnbreakableFrameOfReference(_ship));
				Sim.Camera.ViewController.SetFrameOfRotation(Settings.BuildAutoRotate ? new UnbreakableFrameOfRotation(_ship) : null, keepWorldRotation: true, Settings.BuildAutoRotate);
				if (Settings.BuildAutoRotate)
				{
					Sim.Camera.ViewController.FRTargetRotation = _ship.FlightDirection + Angle.Ninety;
				}
			}
		}, int.MaxValue);
		Sim.Overlays.DimBackground = true;
		Sim.Overlays.ShowShipGrid = true;
		Sim.Overlays.DrawingCustomOverlays += OnDrawOverlays;
		PartIndicatorSprites.OnBuildModeToggled(_ship);
		_needRecalculateFtlEfficiency = true;
	}

	/// <summary>
	/// Called when the build toolbox is deactivated.
	/// </summary>
	private void OnSelfDeactivated(object? sender, EventArgs e)
	{
		if (Settings.BuildAutoInteriors && Settings.ShowInteriors)
		{
			Settings.ShowInteriors = _wasShowingInteriors;
		}
		Game.Gui.ShipGui.ShipsCard.DirectControlEnabled = _wasInDirectControlMode;
		Sim.Camera.ViewController.SetFrameOfReference((_ship != null && Sim.Camera.ViewController.IsFocusedOn(_ship, only: true)) ? _ship : null);
		Sim.Camera.ViewController.SetFrameOfRotation(null);
		if (Settings.BuildAutoRotate)
		{
			Sim.Camera.ViewController.FRTargetRotation = _prevCameraTargetRot;
		}
		if (Settings.RestoreZoomOnToolboxExit)
		{
			Sim.Camera.ViewController.FRTargetZoomScale = _prevCameraTargetZoom;
			Sim.Camera.ViewController.TempSuppressZoomAtCursor = true;
		}
		_blueprintsToggle.IsSelected = false;
		_centerlineX.SelfActive = false;
		_centerlineY.SelfActive = false;
		_centerlineNESW.SelfActive = false;
		_centerlineNWSE.SelfActive = false;
		Sim.Overlays.ShowProhibitedZones = false;
		Sim.Overlays.ShowRedprints = false;
		Sim.Overlays.DimBackground = false;
		Sim.Overlays.ShowShipGrid = false;
		Sim.Overlays.ShowBlueprints = false;
		Sim.Overlays.DrawingCustomOverlays -= OnDrawOverlays;
		_resourceTransferLineCrewColorOverlays?.Dispose();
		_resourceTransferLineCrewColorOverlays = null;
		_resourceTransferLineSourceColorOverlays?.Dispose();
		_resourceTransferLineSourceColorOverlays = null;
		if (_ship != null)
		{
			if (!_ship.IsDisposed)
			{
				PartIndicatorSprites.OnBuildModeToggled(_ship);
			}
			_ship.BlueprintParts.PartsChanged -= OnShipDesignChanged;
			_ship = null;
		}
	}

	/// <summary>
	/// Called when the player gone into blueprint edit mode.
	/// </summary>
	private void OnBlueprintEditingActivated(object? sender, EventArgs eventArgs)
	{
		if (Settings.BlueprintAutoPause && Game.NetManager.AllowAutoPause)
		{
			_wasPaused = Sim.IsPaused.Displayed;
			Game.NetManager.EnqueueInput(new MPSetPausedInput(paused: true));
		}
		Sim.Overlays.BlueprintGraphicsMode = BlueprintGraphicsMode.Full;
		_blueprintUnderlay.SelfActive = true;
		OnBlueprintModeUpdatingUIState(updateTooltips: false, out var _);
		App.Audio.Play(Rules.BlueprintModeOnSound, AudioGroups.Interface);
	}

	/// <summary>
	/// Called when the player has left blueprint edit mode.
	/// </summary>
	private void OnBlueprintEditingDeactivated(object? sender, EventArgs eventArgs)
	{
		if (Settings.BlueprintAutoPause && Sim.IsPaused.Displayed && Game.NetManager.AllowAutoPause)
		{
			Game.NetManager.EnqueueInput(new MPSetPausedInput(_wasPaused));
		}
		if (_repairToolBtn.SelfActive && _repairToolBtn.IsSelected && RequiresBlueprintsMode(_ship, exemptIfRepairSelected: false))
		{
			Sim.Overlays.BlueprintGraphicsMode = BlueprintGraphicsMode.Full;
		}
		else
		{
			Sim.Overlays.BlueprintGraphicsMode = BlueprintGraphicsMode.Delta;
		}
		_blueprintUnderlay.SelfActive = false;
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
		if (_ship != null && _ship.BuildHistory.HasUndo && _ship.BuildHistory.LatestUndo.CanApply(Sim.Mode.GetConstructionMode(_ship)))
		{
			DoHistoryStep(_ship.BuildHistory.LatestUndo, _ship.BuildHistory.PerformUndo);
		}
	}

	/// <summary>
	/// Called when the player has clicked to perform a redo.
	/// </summary>
	private void OnRedoClicked(object? sender, EventArgs? e)
	{
		if (_ship != null && _ship.BuildHistory.HasRedo && _ship.BuildHistory.LatestRedo.CanApply(Sim.Mode.GetConstructionMode(_ship)))
		{
			DoHistoryStep(_ship.BuildHistory.LatestRedo, _ship.BuildHistory.PerformRedo);
		}
	}

	/// <summary>
	/// Performs a single history undo or redo step.
	/// </summary>
	private void DoHistoryStep(ShipUpdateInfo sui, Action performStep)
	{
		if (sui.Ship != _ship)
		{
			return;
		}
		using (sui.Retain())
		{
			bool physical = sui.HasPhysicalModifications;
			if (physical && !_ship.IsConstructionLegal)
			{
				return;
			}
			using ShipCost cost = sui.GetTotalPhysicalCost(MPValueType.Displayed);
			using TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc();
			if (!cost.CanLocalPlayerAfford(_ship, out var insufficientCredits, insufficientResources, MPValueType.Displayed))
			{
				Game.Gui.PlayErrorSound();
				string text = ShipCost.GetInsufficientText(insufficientCredits, insufficientResources);
				Game.Gui.CreateFloatingText(text, Sim.WorldMouseLoc, WidgetRules.Instance.BadTextColor);
				if (insufficientCredits)
				{
					Game.Gui.PlayerMoneyLabel.Flash(Rules.ErrorFlashCount, Rules.ErrorFlashInterval);
				}
				else
				{
					Game.Gui.PlayerResourcesDisplay.FlashResources(insufficientResources, Rules.ErrorFlashCount, Rules.ErrorFlashInterval);
				}
				return;
			}
			performStep();
			if (physical && Sim.Mode.GetConstructionMode(sui.Ship) != ConstructionMode.CrewResources)
			{
				PlayBuildPartSound(sui);
			}
			else if (sui.HasBlueprintAdditions)
			{
				PlayBuildBlueprintPartSound(sui);
			}
			else
			{
				App.Audio.Play(Rules.BlueprintDeleteSound, AudioGroups.Interface);
			}
			_blueprintsToggle.IsSelected = !physical || RequiresBlueprintsMode(_ship, exemptIfRepairSelected: true);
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
	/// Called when the save selected parts button is clicked.
	/// </summary>
	private void OnSaveSelectedClicked(object? sender, EventArgs e)
	{
		if (_selectPartsBtn.IsSelected && _selectPartsState.HasSelectedParts)
		{
			_selectPartsState.SaveSelectedParts();
		}
	}

	/// <summary>
	/// Called when the load+replace button is clicked.
	/// </summary>
	private async void OnLoadShipReplaceClicked(object? sender, EventArgs e)
	{
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Load);
		if (filename == null || _ship?.Sim != Sim)
		{
			return;
		}
		using Ship prototype = Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: true);
		if (prototype == null)
		{
			return;
		}
		if (prototype.Rules != _ship.Rules)
		{
			OneButtonDialog.Show(Strings.GetText("Misc/ShipClassIncompatible"));
			return;
		}
		ITextProvider msg = Strings.KeyStringFmt("BuildBox/LoadBlueprintsOptionsReplaceFmt", prototype.Metadata.XmlShipName);
		LoadBlueprintsOptionsDialog options = new LoadBlueprintsOptionsDialog(msg);
		await App.Director.PushState(options);
		if (options.WasCanceled || _ship?.Sim != Sim)
		{
			return;
		}
		if (options.LoadRoles)
		{
			CrewToolbox.LoadRolesFromShip(prototype, _ship, options.ReplaceExistingRoles);
		}
		Dictionary<PartSaveData, PartMetadata> metadata = new Dictionary<PartSaveData, PartMetadata>();
		foreach (BlueprintPart part in prototype.BlueprintParts)
		{
			PartMetadata pm = new PartMetadata(prototype, part, (BlueprintPart p) => true, isBlueprintMode: true, options.LoadCrew, options.LoadResources);
			metadata.Add(new PartSaveData(part), pm);
		}
		if (options.LoadResources)
		{
			using ResourcesUpdateInfo rui = ResourcesUpdateInfo.Alloc(_ship);
			rui.SetAllTileTypes(null);
			rui.ClearAllSupplierTargets();
			_ship.ResourcesHistory.RegisterUpdate(rui);
			Game.NetManager.EnqueueInput(new MPUpdateResourcesInput(rui));
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		sui.CopyBlueprintsFromShip(prototype);
		_ship.BuildHistory.RegisterUpdate(sui);
		Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.BlueprintsOnly, metadata));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.BlueprintAddSound, AudioGroups.Interface);
		_blueprintsToggle.IsSelected = true;
		if (options.LoadPaint)
		{
			PaintToolbox.LoadPaintFromShip(prototype, _ship);
		}
		if (options.LoadResources)
		{
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules rr in resources)
			{
				if (rr.IsStackable)
				{
					int limit = prototype.Metadata.GetResourceLimit(rr.ID, MPValueType.Displayed);
					Game.NetManager.EnqueueInput(new ResourceLimitsWindow.MPSetResourceLimitInput(_ship, rr.ID, limit));
					int desire = prototype.Metadata.GetResourceDesire(rr.ID, MPValueType.Confirmed);
					Game.NetManager.EnqueueInput(new ResourceLimitsWindow.MPSetResourceDesireInput(_ship, rr.ID, desire));
				}
			}
		}
		if (options.LoadFlightInfo)
		{
			Game.NetManager.EnqueueInput(new MPSetFlightDirectionInput(_ship, prototype.Metadata.FlightDirection.Displayed));
			Game.NetManager.EnqueueInput(new MPSetAttackDefaultsInput(_ship, new AttackCommandDefaultInfo(prototype.Metadata.DefaultAttackRadius.Displayed, prototype.Metadata.DefaultAttackRotation.Displayed, prototype.Metadata.DefaultAttackFollowAngle.Displayed)));
		}
		if (options.LoadTextInfo)
		{
			Game.NetManager.EnqueueInput(new MPSetShipInfoInput(_ship, prototype.Metadata.PlainShipName, prototype.Metadata.Author, prototype.Metadata.Description));
		}
	}

	/// <summary>
	/// Called when the load+paste button is clicked.
	/// </summary>
	private async void OnLoadShipIntoClicked(object? sender, EventArgs e)
	{
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Load);
		if (filename != null && _ship?.Sim == Sim)
		{
			LoadFileIntoPasteMode(filename);
		}
	}

	/// <summary>
	/// Prompts the user to import a custom PNG file, replacing the current blueprints with the contents of that file.
	/// </summary>
	private async void OnImportPngClicked(object? sender, EventArgs eventArgs)
	{
		ThreeButtonDialog.DialogResponse response = await ThreeButtonDialog.Show(Strings.GetText("BuildBox/ImportPngInstructions"), Strings.GetText("BuildBox/ImportPngBrightness"), Strings.GetText("BuildBox/ImportPngOpacity"));
		if (response == ThreeButtonDialog.DialogResponse.Option3 || _ship?.Sim != Sim)
		{
			return;
		}
		Predicate<IntColor> pixelCheck = ((response == ThreeButtonDialog.DialogResponse.Option1) ? new Predicate<IntColor>(_CheckBrightness) : new Predicate<IntColor>(_CheckOpacity));
		string? selectedPath = DesktopFileDialog.Open(Strings.GetText("BuildBox/ImportPngFileType") + "|*.png", Directory.GetCurrentDirectory(), restoreDirectory: true);
		if (selectedPath == null || _ship?.Sim != Sim)
		{
			return;
		}
		using (ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship))
		{
			try
			{
				await using FileStream stream = File.OpenRead(selectedPath);
				using (TextureData td = TextureData.LoadFrom(stream))
				{
					if (td.PixelSize.X <= _ship.Rules.MaxBorders.Width && td.PixelSize.Y <= _ship.Rules.MaxBorders.Height)
					{
						goto IL_02c1;
					}
					string text = Strings.FormatText("BuildBox/ImportPngSizeWarningFmt", _ship.Rules.MaxBorders.Width, _ship.Rules.MaxBorders.Height);
					if (await TwoButtonDialog.Show(text) != TwoButtonDialog.DialogResponse.Option2 && _ship?.Sim == Sim)
					{
						goto IL_02c1;
					}
					goto end_IL_019e;
					IL_02c1:
					sui.CopyShapeFromTextureData(td, _ship.Rules.Parts[0], pixelCheck);
					goto end_IL_0185;
					end_IL_019e:;
				}
				return;
				end_IL_0185:;
			}
			catch (Exception ex)
			{
				Logger.Log(ex.ToString());
				OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
				return;
			}
			_ship.BuildHistory.RegisterUpdate(sui);
			Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.BlueprintsOnly));
			_ship.Metadata.HasUnsavedChanges = true;
			App.Audio.Play(Rules.BlueprintAddSound, AudioGroups.Interface);
			_blueprintsToggle.IsSelected = true;
		}
		static bool _CheckBrightness(IntColor c)
		{
			if (c.A > 127)
			{
				if (c.R <= 127 && c.G <= 127)
				{
					return c.B > 127;
				}
				return true;
			}
			return false;
		}
		static bool _CheckOpacity(IntColor c)
		{
			return c.A > 127;
		}
	}

	/// <summary>
	/// Called when the player has dragged something into the window.
	/// </summary>
	private async void OnDragEnter(object? sender, Halfling.Windows.DragEventArgs e)
	{
		if (e.Text == null || !IsActive)
		{
			return;
		}
		try
		{
			Ship ship = await Task.Run(async () =>
			{
				Ship result;
				await using (MemoryStream ms = new MemoryStream())
				{
					await Util.DownloadFileAsync(Ship.FixShipDownloadURL(e.Text), ms);
					ms.Position = 0L;
					using TextureData data = TextureData.LoadFrom(ms);
					string shipName = Ship.GetNameFromFilename(e.Text);
					result = Ship.Load(data, shipName, Game.LocalPlayerIndex, blueprintsOnly: true);
				}
				return result;
			});
			if (IsActive)
			{
				Game.Gui.ShipGui.BuildToolbox.LoadShipIntoPasteMode(ship);
			}
		}
		catch (Exception ex)
		{
			while (App.Director.PeekState() != Game)
			{
				await Game.UntilInput();
			}
			OneButtonDialog.Show(Strings.FormatText("Misc/LoadShipError", StringTools.EscapeForXml(ex.Message)));
		}
	}

	/// <summary>
	/// Erases all of the ship's blueprints.
	/// </summary>
	private void OnClearBlueprintsClicked(object? sender, EventArgs eventArgs)
	{
		if (_ship == null)
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		sui.ClearBlueprints();
		_ship.BuildHistory.RegisterUpdate(sui);
		Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.BlueprintsOnly));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.BlueprintDeleteSound, AudioGroups.Interface);
		_ship.UpdateBlueprintValidity();
	}

	/// <summary>
	/// Removes all of the invalid parts from the ship's blueprints.
	/// </summary>
	private void OnClearInvalidBlueprintsClicked(object? sender, EventArgs eventArgs)
	{
		if (_ship == null)
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		sui.RemoveInvalidBlueprints();
		_ship.BuildHistory.RegisterUpdate(sui);
		Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.BlueprintsOnly));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.BlueprintDeleteSound, AudioGroups.Interface);
		_ship.UpdateBlueprintValidity();
	}

	/// <summary>
	/// Resets the ship's blueprints to match its current physical state + destroyed parts.
	/// </summary>
	private void OnDiscardBlueprintChangesClicked(object? sender, EventArgs? eventArgs)
	{
		if (_ship == null || _ship.ConstructionEqualsRebuild())
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		sui.MatchBlueprintsToPhysical(matchDestroyed: true);
		_ship.BuildHistory.RegisterUpdate(sui);
		Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.BlueprintsOnly));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.BlueprintDiscedModificationsConfirmedSound, AudioGroups.Interface);
		_ship.UpdateBlueprintValidity();
	}

	/// <summary>
	/// Moves the ship's blueprints to the center of the build grid.
	/// </summary>
	private void OnRecenterBlueprintsClicked(object? sender, EventArgs eventArgs)
	{
		if (_ship == null)
		{
			return;
		}
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(_ship);
		Dictionary<PartSaveData, PartMetadata> partMetadata = new Dictionary<PartSaveData, PartMetadata>();
		sui.RecenterBlueprints(partMetadata);
		_ship.BuildHistory.RegisterUpdate(sui);
		Game.NetManager.EnqueueInput(new MPUpdateShipInput(sui, UpdateShipFlags.Build | UpdateShipFlags.BlueprintsOnly, partMetadata));
		_ship.Metadata.HasUnsavedChanges = true;
		App.Audio.Play(Rules.BlueprintAddSound, AudioGroups.Interface);
		_ship.UpdateBlueprintValidity();
	}

	/// <summary>
	/// Called when the player clicks to forget all destroyed parts.
	/// </summary>
	private async void OnForgetDestroyedClicked(object? sender, EventArgs e)
	{
		if (_ship?.Sim == Sim && await TwoButtonDialog.Show(Strings.GetText("BuildBox/ConfirmForgetDestroyed")) == TwoButtonDialog.DialogResponse.Option1 && _ship?.Sim == Sim)
		{
			Game.NetManager.EnqueueInput(new MPClearDestroyedInput(Sim.PlayerInput.SelectedCommandableShips));
		}
	}

	/// <summary>
	/// Called when the player clicks to cancel all queued constructions, deconstructions, and repairs.
	/// </summary>
	private void OnCancelAllClicked(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			Game.NetManager.EnqueueInput(new MPClearConstructionsInput(_ship, Settings.DiscardBlueprintsWhenCanceling));
			App.Audio.Play(Rules.CancelAllSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Called before the UI is drawn to render any overlays.
	/// </summary>
	private void OnDrawOverlays(object? sender, EventArgs e)
	{
		if (_ship != null)
		{
			DrawFtlEfficiencyOverlay();
			DrawConstructionResourceTransfers();
			DrawBlockedConstruction();
			if (!IsEditingBlueprints && _statsGui.ShowCenterOfMass && _ship.Parts.Count > 0 && _ship.Physics.Body != null)
			{
				DrawCenterOfMassIcon();
			}
		}
	}

	/// <summary>
	/// Draws the FTL efficiency overlay/
	/// </summary>
	private unsafe void DrawFtlEfficiencyOverlay()
	{
		List<PendingFtlDrive> pendingFtl = (Game.Gui.GetSelectionState() as BaseBuildState)?.PendingFtlDrives;
		if (!_needRecalculateFtlEfficiency)
		{
			List<PendingFtlDrive>? cachedPendingFtlDrives = _cachedPendingFtlDrives;
			bool flag;
			if (cachedPendingFtlDrives == null)
			{
				flag = pendingFtl == null;
			}
			else
			{
				IEnumerable<PendingFtlDrive> enumerable = pendingFtl;
				flag = cachedPendingFtlDrives.SequenceEqual(enumerable ?? Enumerable.Empty<PendingFtlDrive>());
			}
			if (flag)
			{
				goto IL_012d;
			}
		}
		_cachedPendingFtlDrives = ((pendingFtl != null) ? new List<PendingFtlDrive>(pendingFtl) : null);
		nint ftlTexPtr = _ftlOverlayTex.GetUnsafeTempPointer(0, out var ftlTexStride, readOnly: false);
		for (int y = 0; y < _ftlOverlayTex.SourceSize.Y; y++)
		{
			for (int x = 0; x < _ftlOverlayTex.SourceSize.X; x++)
			{
				*(IntColor*)(ftlTexPtr + y * ftlTexStride + (nint)x * (nint)sizeof(IntColor)) = IntColor.TransparentWhite;
			}
		}
		float efficiency = _ship.BlueprintParts.CalculateJumpEfficiency(pendingFtl, (IntVector2 cell, float f) =>
		{
			if (_largestShipBounds.Contains(in cell))
			{
				float hue = Mathx.Lerp(Rules.FtlOverlayHueRange, f);
				Color color = Color.FromHSVA(hue, 1f, 1f, Rules.FtlOverlayAlpha);
				cell -= _largestShipBounds.Location;
				*(IntColor*)(ftlTexPtr + cell.Y * ftlTexStride + (nint)cell.X * (nint)sizeof(IntColor)) = color.ToIntColor();
			}
		});
		_ftlOverlayTex.UploadHint();
		_statsGui.UpdateFtlBar(efficiency, pendingFtl != null);
		_needRecalculateFtlEfficiency = false;
		goto IL_012d;
		IL_012d:
		if (_statsGui.IsFtlHovered || pendingFtl != null)
		{
			using (App.Graphics.PushTransform(Sim.Viewport.WorldToViewportTransform * _ship.WorldTransform))
			{
				App.Graphics.SetToMaterial(_ftlOverlayTex);
				App.Graphics.Draw<Quad>(new Quad(_largestShipBounds, _ftlOverlayTex));
			}
		}
	}

	/// <summary>
	/// Draws any scheduled construction resource transfers.
	/// </summary>
	private void DrawConstructionResourceTransfers()
	{
		if (!Settings.ShowConstructionResourceDeliveries)
		{
			return;
		}
		using (App.Graphics.PushTransform(Sim.Viewport.WorldToViewportTransform * _ship.WorldTransform))
		{
			foreach (ResourceTransferJob job in ResourceTransferJob.GetTransferJobsFor(_ship, MPValueType.Displayed))
			{
				if (job.Sim == null || job.Ship == null || job.Sink.Ship == null || !job.Sink.IsConstructionSink || (job.Sink.Ship != _ship && job.Source?.Ship != _ship))
				{
					continue;
				}
				bool isManual = job.IsManual && job.ResourcesRequested.Displayed > job.ResourcesInHand;
				if (((job.AnticipatedPickUp > 0) | isManual) && job.Source?.Sim == Sim)
				{
					if (job.Source is Nugget)
					{
						if (_resourceTransferLineCrewColorOverlays == null)
						{
							_resourceTransferLineCrewColorOverlays = new BatchedCappedLineRenderer<IResourceSink, IResourceSource>(GameApp.Rules.Game.GameGui.Resources.ResourceTransferLine);
						}
						_resourceTransferLineCrewColorOverlays.QueueLine(job.Sink, job.Source, job.Sink.GetVisualLocationOnShip(_ship, job.Source), job.Source.GetVisualLocationOnShip(_ship));
					}
					else
					{
						if (_resourceTransferLineSourceColorOverlays == null)
						{
							_resourceTransferLineSourceColorOverlays = new BatchedCappedLineRenderer<IResourceSink, IResourceSource>(GameApp.Rules.Game.GameGui.Resources.ResourceTransferLine);
						}
						_resourceTransferLineSourceColorOverlays.QueueLine(job.Sink, job.Source, job.Sink.GetVisualLocationOnShip(_ship, job.Source), job.Source.GetVisualLocationOnShip(_ship));
					}
				}
				if (job.ResourcesInHand <= 0)
				{
					continue;
				}
				foreach (CrewSoul c in job.AssignedCrew)
				{
					if (c.CarriedResource.QuantityOfType(job.ResourceType) > 0)
					{
						if (_resourceTransferLineCrewColorOverlays == null)
						{
							_resourceTransferLineCrewColorOverlays = new BatchedCappedLineRenderer<IResourceSink, IResourceSource>(GameApp.Rules.Game.GameGui.Resources.ResourceTransferLine);
						}
						_resourceTransferLineCrewColorOverlays.QueueLine(job.Sink, c, job.Sink.GetVisualLocationOnShip(_ship, c), c.Form.GetVisualLocationOnShip(_ship));
					}
				}
			}
			_resourceTransferLineCrewColorOverlays?.Draw(Sim, GameApp.Rules.Game.GameGui.Resources.ResourceTransferLineUnselectedCrewColor * RenderSettings.ColorScale);
			_resourceTransferLineSourceColorOverlays?.Draw(Sim, GameApp.Rules.Game.GameGui.Resources.ResourceTransferLineUnselectedSourceColor * RenderSettings.ColorScale);
		}
	}

	/// <summary>
	/// Draws icons for all blocked part constructions.
	/// </summary>
	private void DrawBlockedConstruction()
	{
		ConstructionManager cm = _ship.OptionalConstructionManager;
		if (cm == null || !cm.HasAnyBlocked)
		{
			return;
		}
		App.Graphics.SetToMaterial(Rules.ConstructionBlockedSprite);
		foreach (QueuedPartConstruction qpc in cm.BlockedPartConstructions)
		{
			Rect r = Rect.CenteredOn(_ship.TransformPointToWorld(qpc.Part.LocalCenter), Rules.ConstructionBlockedSprite.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale));
			Quad quad = new Quad(r, Sim.Camera.WorldRotation, Rules.ConstructionBlockedSprite);
			App.Graphics.Draw(in quad);
		}
	}

	/// <summary>
	/// Draws the center of mass icon over the ship.
	/// </summary>
	private void DrawCenterOfMassIcon()
	{
		RotRect r = RotRect.CenteredOn(_ship.TransformPointToWorld(_ship.Physics.Body.LocalCenter), Rules.CenterOfMassSprite.Size * Mathx.Sqrt(Sim.Camera.WorldUniformScale), Sim.Camera.WorldRotation);
		Quad quad = new Quad(r, Rules.CenterOfMassSprite);
		App.Graphics.SetToMaterial(Rules.CenterOfMassSprite);
		App.Graphics.Draw(in quad);
	}

	/// <summary>
	/// Called when the design of the ship has changed.
	/// </summary>
	private void OnShipDesignChanged(object? sender, EventArgs e)
	{
		if (!_ship.BlueprintParts.IsDoingTempValidityCheckUpdate)
		{
			_needRecalculateFtlEfficiency = true;
		}
	}
}
