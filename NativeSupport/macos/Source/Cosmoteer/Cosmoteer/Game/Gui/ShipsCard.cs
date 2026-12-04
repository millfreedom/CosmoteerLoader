using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Nebulas;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Droppers;
using Halfling.Gui.Components.Focus;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Menus;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.ToolTips;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The card in the lower-left corner that shows the list of selected ships.
/// </summary>
internal class ShipsCard : BaseCommandCard
{
	private readonly LayoutBox _commandsBox;

	private readonly ToggledImageButton _interiorToggleBtn;

	private readonly ToggledImageButton _directControlBtn;

	private readonly ImageListItem _moveBtn;

	private readonly ImageListItem _rotateBtn;

	private readonly ImageListItem _strafeBtn;

	private readonly ImageListItem _attackBtn;

	private readonly ImageListItem _salvageCollectBtn;

	private readonly ImageListItem _ftlJumpBtn;

	private readonly ImageButton _formationBtn;

	private readonly ImageButton _haltBtn;

	private readonly ImageButton _summonCrewBtn;

	private readonly Button _extraCmdBtn;

	private readonly ScrollBox _shipsBox;

	private readonly Dictionary<Ship, ShipIconButton> _shipButtons = new Dictionary<Ship, ShipIconButton>();

	private readonly SimpleDesiredSizeProvider _shipsBoxDesiredSizeProvider = new SimpleDesiredSizeProvider(0f, 0f, null);

	private readonly SimpleBox _infoBox;

	private readonly Label _shipName;

	private readonly LayoutBox _infoIconsBox;

	private readonly SimpleBox _speedBox;

	private readonly Label _speedLbl;

	private readonly Image _speedNeedle;

	private readonly SimpleBox _crewEvaBox;

	private readonly Image _crewEvaIcon;

	private readonly Image _underConstructionIcon;

	private readonly Image _constructionBlockedIcon;

	private readonly Label _crewEvaLbl;

	private readonly SimpleBox _commandIconDistBox;

	private readonly Image _commandIconImage;

	private readonly Label _commandValueLbl;

	private readonly SimpleBox _noControlBox;

	private readonly Label _noControlLbl;

	private readonly Dictionary<NebulaTypeRules, (SimpleBox, Image, Label?)> _nebulaBoxes = new Dictionary<NebulaTypeRules, (SimpleBox, Image, Label)>();

	private readonly Dictionary<int, MenuToggleItem> _formationOrderItems = new Dictionary<int, MenuToggleItem>();

	private readonly Dictionary<ConstructionAssistMode, MenuToggleItem> _constructionAssistanceItems = new Dictionary<ConstructionAssistMode, MenuToggleItem>();

	private float _prevSpeed = float.MinValue;

	private int _prevCrewEva = int.MinValue;

	private (float, IconValueMode) _prevCommandValue;

	private ISprite? _prevCommandIcon;

	private static bool s_isPlayingSummonSound;

	private readonly ConditionalWeakTable<Ship, Wrapper<bool>> _shipsPrevHiddenStates = new ConditionalWeakTable<Ship, Wrapper<bool>>();

	/// <summary>
	/// Gets the button that toggles direct control mode.
	/// </summary>
	public ToggledImageButton DirectControlBtn => _directControlBtn;

	/// <summary>
	/// Gets the ships' dropdown menu.
	/// </summary>
	public MenuCategory Menu { get; }

	/// <summary>
	/// Gets the button that edits the ship's name and info.
	/// </summary>
	public MenuItem EditInfoButton { get; }

	/// <summary>
	/// Gets the button that saves the ship design.
	/// </summary>
	public MenuItem SaveButton { get; }

	/// <summary>
	/// Gets the menu category that changes the ship direction.
	/// </summary>
	public MenuCategory ShipDirectionMenu { get; }

	/// <summary>
	/// Gets the menu category that changes the formation order priority.
	/// </summary>
	public MenuCategory FormationOrderMenu { get; }

	/// <summary>
	/// Gets the menu category that changes the ship's construction assistance mode.
	/// </summary>
	public MenuCategory ConstructionAssistanceMenu { get; }

	/// <summary>
	/// Gets the menu category that allows a screenshot to be taken.
	/// </summary>
	public MenuCategory ScreenshotMenu { get; }

	/// <summary>
	/// Gets the button that causes the crew to abandon the ship.
	/// </summary>
	public MenuItem AbandonButton { get; }

	/// <summary>
	/// Gets the button that causes the ships to self-destruct.
	/// </summary>
	public MenuItem DestructButton { get; }

	/// <summary>
	/// Gets the button that lets the player transfer resources between ships.
	/// </summary>
	public MenuItem TransferCrewOrResourcesButton { get; }

	/// <summary>
	/// Gets the button that saves the attack defaults.
	/// </summary>
	public MenuItem SaveDefaultsButton { get; }

	/// <summary>
	/// Gets the button that resets the attack defaults.
	/// </summary>
	public MenuItem ResetDefaultsButton { get; }

	/// <summary>
	/// Gets or sets whether direct control mode is enabled.
	/// </summary>
	public bool DirectControlEnabled
	{
		get
		{
			return _directControlBtn.IsSelected;
		}
		set
		{
			_directControlBtn.IsSelected = value;
		}
	}

	/// <summary>
	/// Creates the ShipsCard.
	/// </summary>
	public ShipsCard(GameRoot game, GameGui gameGui, IRectProvider bounds)
		: base(game)
	{
		AnchorRect = AnchorPresets.BottomLeft;
		X = 10f;
		Y = -127f;
		Height = 117f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.Bounds = bounds;
		DockedChildren.BorderPadding = new Borders(5f, 0f, 0f, 0f);
		DockedChildren.RemainderPadding = new Borders(10f, 0f, 10f, 0f);
		_commandsBox = new LayoutBox();
		_commandsBox.NineSlice.Flags = NineSliceFlags.None;
		_commandsBox.DockMode = DockMode.Left;
		_commandsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftVerticalWrap;
		_commandsBox.Children.BorderPadding = new Borders(0f, 5f, 0f, 5f);
		_commandsBox.Children.WidgetPadding = new Vector2(5f, 5f);
		_commandsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_commandsBox.ToolTipDisplay = gameGui.ToolTipAbove;
		DockedChildren.Add(_commandsBox);
		_directControlBtn = new ToggledImageButton(Rules.DirectControlOffIcon, ShipGui.SHIP_COMMAND_SWITCH);
		_directControlBtn.ToolTips.TextProvider = Strings.KeyString("Hud/DirectControlTip");
		_directControlBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectSingleShip");
		_directControlBtn.Hotkey = Inputs.Game.DirectControlToggle;
		_directControlBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_directControlBtn.SelectionController.DeselectWhenDeactivated = false;
		_directControlBtn.SelectionController.EnableDeselect = true;
		_commandsBox.AddChild(_directControlBtn);
		gameGui.SelectionStates.Add(_directControlBtn, new DirectControlState(Game));
		_directControlBtn.SelectionChanged += delegate
		{
			if (_directControlBtn.IsSelected)
			{
				_directControlBtn.ImageSprite.CopySpriteFrom(Rules.DirectControlOnIcon);
			}
			else
			{
				_directControlBtn.ImageSprite.CopySpriteFrom(Rules.DirectControlOffIcon);
			}
			if (!_directControlBtn.SelfInputActive)
			{
				_directControlBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
			}
		};
		_moveBtn = new ImageListItem(Rules.MoveIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_moveBtn.ToolTips.TextProvider = Strings.KeyString("Hud/MoveTip");
		_moveBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_moveBtn.Hotkey = Inputs.Game.Move;
		_moveBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_moveBtn.SelectionController.DeselectWhenDeactivated = true;
		_moveBtn.SelectionController.EnableDeselect = true;
		_moveBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_moveBtn);
		gameGui.SelectionStates.Add(_moveBtn, new MoveCommandState(Game));
		_attackBtn = new ImageListItem(Rules.AttackIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_attackBtn.ToolTips.TextProvider = Strings.KeyString("Hud/AttackTip");
		_attackBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_attackBtn.Hotkey = Inputs.Game.Attack;
		_attackBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_attackBtn.SelectionController.DeselectWhenDeactivated = true;
		_attackBtn.SelectionController.EnableDeselect = true;
		_attackBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_attackBtn);
		gameGui.SelectionStates.Add(_attackBtn, new AttackCommandState(Game));
		_rotateBtn = new ImageListItem(Rules.RotateIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_rotateBtn.ToolTips.TextProvider = Strings.KeyString("Hud/RotateTip");
		_rotateBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_rotateBtn.Hotkey = Inputs.Game.Rotate;
		_rotateBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_rotateBtn.SelectionController.DeselectWhenDeactivated = true;
		_rotateBtn.SelectionController.EnableDeselect = true;
		_rotateBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_rotateBtn);
		gameGui.SelectionStates.Add(_rotateBtn, new RotateCommandState(Game));
		_salvageCollectBtn = new ImageListItem(Rules.SalvageIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_salvageCollectBtn.ToolTips.TextProvider = Strings.KeyString("Hud/SalvageTip");
		_salvageCollectBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_salvageCollectBtn.Hotkey = Inputs.Game.Salvage;
		_salvageCollectBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_salvageCollectBtn.SelectionController.DeselectWhenDeactivated = true;
		_salvageCollectBtn.SelectionController.EnableDeselect = true;
		_salvageCollectBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_salvageCollectBtn.SelectionStateAudio.SelectedSound = Rules.StartSalvageSelectSound;
		_salvageCollectBtn.Clicked += delegate
		{
			if (_salvageCollectBtn.IsSelected)
			{
				App.Audio.Play(Rules.StopSalvageSelectSound, AudioGroups.Interface);
			}
		};
		_salvageCollectBtn.ConfigureAltClick(Inputs.General.UIAltClick, OnSalvageAltClicked, WidgetRules.Instance.RightClickCursor);
		_commandsBox.AddChild(_salvageCollectBtn);
		gameGui.SelectionStates.Add(_salvageCollectBtn, new SalvageCollectState(Game));
		_strafeBtn = new ImageListItem(Rules.StrafeIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_strafeBtn.ToolTips.TextProvider = Strings.KeyString("Hud/StrafeTip");
		_strafeBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_strafeBtn.Hotkey = Inputs.Game.Strafe;
		_strafeBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_strafeBtn.SelectionController.DeselectWhenDeactivated = true;
		_strafeBtn.SelectionController.EnableDeselect = true;
		_strafeBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_strafeBtn);
		gameGui.SelectionStates.Add(_strafeBtn, new StrafeCommandState(Game));
		_haltBtn = new ImageButton(Rules.HaltIcon, ShipGui.SHIP_COMMAND_BUTTON);
		_haltBtn.ToolTips.TextProvider = Strings.KeyString("Hud/HaltTip");
		_haltBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/NoCommandsToCancel");
		_haltBtn.Hotkey = Inputs.Game.Halt;
		_haltBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_haltBtn.Clicked += OnHaltClicked;
		_commandsBox.AddChild(_haltBtn);
		_summonCrewBtn = new ImageButton(Rules.SummonCrewIcon, ShipGui.SHIP_COMMAND_BUTTON);
		_summonCrewBtn.ToolTips.TextProvider = Strings.KeyString("Hud/SummonCrewTip");
		_summonCrewBtn.Hotkey = Inputs.Game.Halt;
		_summonCrewBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_summonCrewBtn.Clicked += OnSummonCrewClicked;
		_commandsBox.AddChild(_summonCrewBtn);
		_ftlJumpBtn = new ImageListItem(Rules.FtlJumpIcon, ShipGui.SHIP_COMMAND_SELECTABLE);
		_ftlJumpBtn.ToolTips.TextProvider = Strings.KeyString("Hud/FtlJumpTip");
		_ftlJumpBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/FtlJumpDisabledTip");
		_ftlJumpBtn.Hotkey = Inputs.Game.LocalFtlJump;
		_ftlJumpBtn.SelectionController.SelectionManager = gameGui.StateSelectionManager;
		_ftlJumpBtn.SelectionController.DeselectWhenDeactivated = true;
		_ftlJumpBtn.SelectionController.EnableDeselect = true;
		_ftlJumpBtn.ClickController.HotkeyMode = ClickMode.OnPress;
		_commandsBox.AddChild(_ftlJumpBtn);
		gameGui.SelectionStates.Add(_ftlJumpBtn, new LocalFtlJumpState(Game));
		FormationsBox formationsBox = new FormationsBox(game, gameGui);
		gameGui.IndicatorBlockers.Add(formationsBox);
		_formationBtn = new ImageButton(Rules.FormationIcon, ShipGui.SHIP_POPOUT_BUTTON);
		_formationBtn.ToolTips.TextProvider = Strings.KeyString("Hud/FormationTip");
		_formationBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectMultipleShips");
		_formationBtn.ToolTipDisplay = gameGui.ToolTipDisplay;
		_commandsBox.AddChild(_formationBtn);
		WidgetRelativeRectController formationsBoxRectController = new WidgetRelativeRectController(_formationBtn)
		{
			RestrictAutoSizeBounds = true,
			SourceCorner = Corner.TopLeft,
			TargetCorner = Corner.BottomLeft,
			PositionOffset = new Vector2(0f, -10f)
		};
		formationsBox.Components.Add(formationsBoxRectController);
		WidgetMenuFocusController formationsFocusController = new WidgetMenuFocusController(new FocusedWidgetManager(), formationsBox.Children)
		{
			ToggleTrigger = _formationBtn,
			EnableClickInsideToFocus = false,
			EnableClickOutsideToDefocus = true,
			EnableClickInsideToDefocus = false,
			EnableChainedWidgetChecking = true
		};
		_formationBtn.Components.Add(formationsFocusController);
		WidgetDropTargetController formationDropTargetController = new WidgetDropTargetController(formationsFocusController)
		{
			DropTarget = formationsBox
		};
		_formationBtn.Components.Add(formationDropTargetController);
		CreatePartCommandButtons(gameGui, _commandsBox, requireShowWithShipCommands: true);
		_commandsBox.Children.Sort((Widget w1, Widget w2) => (w1.UserData as int?).GetValueOrDefault().CompareTo((w2.UserData as int?).GetValueOrDefault()));
		_extraCmdBtn = new ImageButton(ShipGui.SHIP_COMMAND_BUTTON);
		_extraCmdBtn.SelfInputActive = false;
		_extraCmdBtn.RenderSettings.ColorScale = new Color(1f, 1f, 1f, 0.25f);
		_commandsBox.AddChild(_extraCmdBtn);
		_shipsBox = new ScrollBox();
		_shipsBox.NineSlice.Flags = NineSliceFlags.None;
		_shipsBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_shipsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
		_shipsBox.Children.BorderPadding = new Borders(0f, 10f, 0f, 10f);
		_shipsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_shipsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_shipsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_shipsBox.ScrollWheelController.IncrementAmount = -115f;
		_shipsBox.VerticalScrollBar.IncrementAmount = 115f;
		_shipsBox.VerticalScrollBar.PageSize = 115f;
		_shipsBox.ChildMask.SelfActive = false;
		_shipsBox.AutoSize.AutoWidthMode = AutoSizeMode.CalculateOnly;
		_shipsBox.AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, _shipsBox.NineSlice, _shipsBox.DockedChildren, _shipsBoxDesiredSizeProvider);
		AddChild(_shipsBox);
		_infoBox = new SimpleBox();
		_infoBox.SelfActive = false;
		_infoBox.NineSlice.Flags = NineSliceFlags.None;
		_infoBox.DockMode = DockMode.Right;
		_infoBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		DockedChildren.Add(_infoBox);
		_shipName = new Label();
		_shipName.Location = new Vector2(0f, 7f);
		_shipName.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_shipName.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_shipName.ToolTips.TextProvider = Strings.KeyString("Hud/ClickToEdit");
		_shipName.TextRenderer.HAlignment = HAlignment.Left;
		_shipName.TextRenderer.VAlignment = VAlignment.Top;
		_shipName.TextRenderer.OversizeMode = OversizeMode.None;
		_shipName.TextRenderer.FontSize = 20;
		_shipName.ConfigureAltClick(Inputs.General.UIClick, OnEditInfoClicked);
		_infoBox.AddChild(_shipName);
		_infoBox.AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Max, _infoBox.AutoSize.DesiredSizeProvider, new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, _shipName.AutoSize, new SimpleDesiredSizeProvider(10f, 0f, null)));
		_infoIconsBox = new LayoutBox();
		_infoIconsBox.NineSlice.Flags = NineSliceFlags.None;
		_infoIconsBox.AnchorRect = AnchorPresets.LeftStretch;
		_infoIconsBox.Top = 31f;
		_infoIconsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_infoIconsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		_infoIconsBox.Children.BorderPadding = new Borders(0f, 0f, 10f, 10f);
		_infoIconsBox.Children.WidgetPadding = new Vector2(10f);
		_infoBox.AddChild(_infoIconsBox);
		_speedBox = new SimpleBox();
		_speedBox.NineSlice.Flags = NineSliceFlags.None;
		_speedBox.Width = 48f;
		_speedBox.ToolTips.TextProvider = Strings.KeyString("Hud/ShipSpeedTip");
		_infoIconsBox.AddChild(_speedBox);
		Image speedometerBacking = new Image(Rules.SpeedometerBacking)
		{
			Rect = new Rect(0f, 0f, 48f, 48f)
		};
		_speedBox.AddChild(speedometerBacking);
		_speedNeedle = new Image(Rules.SpeedometerNeedle);
		_speedNeedle.Rect = new Rect(0f, 0f, 48f, 48f);
		_speedBox.AddChild(_speedNeedle);
		_speedLbl = new Label();
		_speedLbl.AnchorRect = AnchorPresets.Fill;
		_speedLbl.Top = 38f;
		_speedLbl.TextRenderer.XmlFormatting = true;
		_speedLbl.TextRenderer.HAlignment = HAlignment.Center;
		_speedLbl.TextRenderer.VAlignment = VAlignment.Top;
		_speedBox.AddChild(_speedLbl);
		_commandIconDistBox = new SimpleBox();
		_commandIconDistBox.NineSlice.Flags = NineSliceFlags.None;
		_commandIconDistBox.Width = 48f;
		_infoIconsBox.AddChild(_commandIconDistBox);
		_commandIconImage = new Image();
		_commandIconImage.Rect = new Rect(0f, 0f, 48f, 48f);
		_commandIconImage.ToolTips.TextProvider = Strings.KeyString("Hud/ShipCommandDistTip");
		_commandIconDistBox.AddChild(_commandIconImage);
		_commandValueLbl = new Label();
		_commandValueLbl.AnchorRect = AnchorPresets.Fill;
		_commandValueLbl.Top = 38f;
		_commandValueLbl.TextRenderer.XmlFormatting = true;
		_commandValueLbl.TextRenderer.HAlignment = HAlignment.Center;
		_commandValueLbl.TextRenderer.VAlignment = VAlignment.Top;
		_commandIconDistBox.AddChild(_commandValueLbl);
		_noControlBox = new SimpleBox();
		_noControlBox.NineSlice.Flags = NineSliceFlags.None;
		_noControlBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_infoIconsBox.AddChild(_noControlBox);
		Image noControlImage = new Image(Rules.NoControlIcon)
		{
			Rect = new Rect(-24f, 0f, 48f, 48f),
			AnchorRect = AnchorPresets.TopCenter
		};
		_noControlBox.AddChild(noControlImage);
		_noControlLbl = new Label();
		_noControlLbl.AnchorRect = AnchorPresets.Fill;
		_noControlLbl.Top = 38f;
		_noControlLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_noControlLbl.AutoSize.MinWidth = 48f;
		_noControlLbl.TextRenderer.XmlFormatting = true;
		_noControlLbl.TextRenderer.HAlignment = HAlignment.Center;
		_noControlLbl.TextRenderer.VAlignment = VAlignment.Top;
		_noControlBox.AddChild(_noControlLbl);
		NebulaTypeRules[] nebulaTypes = GameApp.Rules.Nebulas.NebulaTypes;
		foreach (NebulaTypeRules nebulaType in nebulaTypes)
		{
			if (nebulaType.HudIcon != null)
			{
				SimpleBox box = new SimpleBox();
				box.NineSlice.Flags = NineSliceFlags.None;
				box.Width = 48f;
				box.ToolTips.TextProvider = nebulaType.ToolTipKey;
				_infoIconsBox.AddChild(box);
				Image img = new Image(nebulaType.HudIcon)
				{
					Rect = new Rect(0f, 0f, 48f, 48f),
					UserData = nebulaType.HudIcon
				};
				box.AddChild(img);
				Label lbl = null;
				if (nebulaType.HudTextKey != null)
				{
					lbl = new Label();
					lbl.AnchorRect = AnchorPresets.Fill;
					lbl.Top = 38f;
					lbl.TextRenderer.XmlFormatting = true;
					lbl.TextRenderer.HAlignment = HAlignment.Center;
					lbl.TextRenderer.VAlignment = VAlignment.Top;
					box.AddChild(lbl);
				}
				_nebulaBoxes.Add(nebulaType, (box, img, lbl));
			}
		}
		_crewEvaBox = new SimpleBox();
		_crewEvaBox.NineSlice.Flags = NineSliceFlags.None;
		_crewEvaBox.Width = 48f;
		_infoIconsBox.AddChild(_crewEvaBox);
		_crewEvaIcon = new Image(Rules.CrewEvaIcon);
		_crewEvaIcon.Rect = new Rect(0f, 0f, 48f, 48f);
		_crewEvaBox.AddChild(_crewEvaIcon);
		_underConstructionIcon = new Image(Rules.UnderConstructionIcon);
		_underConstructionIcon.Rect = new Rect(0f, 0f, 48f, 48f);
		_crewEvaBox.AddChild(_underConstructionIcon);
		_constructionBlockedIcon = new Image(Rules.ConstructionBlockedIcon);
		_constructionBlockedIcon.Rect = new Rect(0f, 0f, 48f, 48f);
		_crewEvaBox.AddChild(_constructionBlockedIcon);
		_crewEvaLbl = new Label();
		_crewEvaLbl.AnchorRect = AnchorPresets.Fill;
		_crewEvaLbl.Top = 38f;
		_crewEvaLbl.TextRenderer.XmlFormatting = true;
		_crewEvaLbl.TextRenderer.HAlignment = HAlignment.Center;
		_crewEvaLbl.TextRenderer.VAlignment = VAlignment.Top;
		_crewEvaBox.AddChild(_crewEvaLbl);
		LayoutBox tinyButtonsbox = new LayoutBox();
		tinyButtonsbox.DockMode = DockMode.Right;
		tinyButtonsbox.NineSlice.Flags = NineSliceFlags.None;
		tinyButtonsbox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		tinyButtonsbox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopRightVertical;
		tinyButtonsbox.Children.BorderPadding = new Borders(5f);
		tinyButtonsbox.Children.WidgetPadding = new Vector2(5f);
		DockedChildren.Insert(0, tinyButtonsbox);
		Menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonUp);
		Menu.Size = new Vector2(24f, 24f);
		Menu.MenuBoxRectController.SourceCorner = Corner.TopLeft;
		Menu.MenuBoxRectController.TargetCorner = Corner.BottomLeft;
		tinyButtonsbox.AddChild(Menu);
		EditInfoButton = Menu.AddItem(Strings.KeyString("Hud/EditShipInfo"), null, OnEditInfoClicked);
		EditInfoButton.ToolTips.TextProvider = Strings.KeyString("Hud/EditShipInfoTip");
		SaveButton = Menu.AddItem(Strings.KeyString("Hud/SaveShip"), null, OnSaveClicked);
		SaveButton.ToolTips.TextProvider = Strings.KeyString("Hud/SaveShipTip");
		ScreenshotMenu = Menu.AddSubCategory(Strings.KeyString("Hud/Screenshot"));
		MenuItem exteriorScreenshotBtn = ScreenshotMenu.AddItem(Strings.KeyString("Hud/ScreenshotExterior"), null, OnExteriorScreenshotClicked);
		exteriorScreenshotBtn.ToolTips.TextProvider = Strings.KeyString("Hud/ScreenshotExteriorTip");
		MenuItem interiorScreenshotBtn = ScreenshotMenu.AddItem(Strings.KeyString("Hud/ScreenshotInterior"), null, OnInteriorScreenshotClicked);
		interiorScreenshotBtn.ToolTips.TextProvider = Strings.KeyString("Hud/ScreenshotInteriorTip");
		MenuItem blueprintsScreenshotBtn = ScreenshotMenu.AddItem(Strings.KeyString("Hud/ScreenshotBlueprints"), null, OnBlueprintScreenshotClicked);
		blueprintsScreenshotBtn.ToolTips.TextProvider = Strings.KeyString("Hud/ScreenshotBlueprintsTip");
		Menu.AddSeparator();
		AbandonButton = Menu.AddItem(Strings.KeyString("Hud/AbandonShip"), null, OnAbandonClicked);
		AbandonButton.ToolTips.TextProvider = Strings.KeyString("Hud/AbandonShipTip");
		DestructButton = Menu.AddItem(Strings.KeyString("Hud/SelfDestruct"), null, OnDestructClicked);
		DestructButton.ToolTips.TextProvider = Strings.KeyString("Hud/SelfDestructTip");
		Menu.AddSeparator();
		TransferCrewOrResourcesButton = Menu.AddItem(Strings.KeyString("ResourcesBox/TransferCrewOrResources"), null, OnTransferCrewOrResourcesClicked);
		TransferCrewOrResourcesButton.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/TransferCrewOrResourcesTip");
		Menu.AddSeparator();
		SaveDefaultsButton = Menu.AddItem(Strings.KeyString("Hud/SaveDefaults"), null, OnSaveDefaultsClicked);
		SaveDefaultsButton.ToolTips.TextProvider = Strings.KeyString("Hud/SaveDefaultsTip");
		SaveDefaultsButton.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/CantSaveDefaultsTip");
		ResetDefaultsButton = Menu.AddItem(Strings.KeyString("Hud/ResetDefaults"), null, OnResetDefaultsClicked);
		ResetDefaultsButton.ToolTips.TextProvider = Strings.KeyString("Hud/ResetDefaultsTip");
		ShipDirectionMenu = Menu.AddSubCategory(Strings.KeyString("Hud/FlightDirection"));
		ShipDirectionChooser shipDirection = new ShipDirectionChooser(game);
		ShipDirectionMenu.MenuBox.AddChild(shipDirection);
		FormationOrderMenu = Menu.AddSubCategory(Strings.KeyString("Hud/FormationOrder"));
		for (int i = 1; i <= 5; i++)
		{
			int order = i;
			MenuToggleItem item = FormationOrderMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyStringFmt("Hud/FormationOrderFmt", order));
			item.Clicked += delegate
			{
				OnFormationOrderSelected(order);
			};
			_formationOrderItems.Add(order, item);
		}
		ConstructionAssistanceMenu = Menu.AddSubCategory(Strings.KeyString("Hud/ConstructionAssistance"));
		ConstructionAssistMode[] values = Enum.GetValues<ConstructionAssistMode>();
		foreach (ConstructionAssistMode mode in values)
		{
			MenuToggleItem item2 = ConstructionAssistanceMenu.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString($"Hud/ConstructionAssistance{mode}"));
			item2.ToolTips.TextProvider = Strings.KeyString($"Hud/ConstructionAssistance{mode}Tip");
			item2.SelectionController.EnableSelect = false;
			item2.SelectionController.EnableDeselect = false;
			item2.Clicked += delegate
			{
				OnConstructionAssistModeSelected(mode);
			};
			_constructionAssistanceItems.Add(mode, item2);
		}
		MenuSeparator displaySeparator = Menu.AddSeparator();
		MenuSubCategory displayCategory = Menu.AddSubCategory(Strings.KeyString("Hud/DisplayShips"));
		SelectionManager displaySelectionManager = new SelectionManager();
		MenuToggleItem displaySelectedShips = displayCategory.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("Hud/DisplaySelectedShips"));
		displaySelectedShips.SelectionController.SelectionManager = displaySelectionManager;
		displaySelectedShips.IsSelected = !Settings.DisplayAllShips;
		displaySelectedShips.Selected += delegate
		{
			Settings.DisplayAllShips = false;
		};
		MenuToggleItem displayAllShips = displayCategory.AddToggleItem(ToggleButton.Style.Radio, Strings.KeyString("Hud/DisplayAllShips"));
		displayAllShips.SelectionController.SelectionManager = displaySelectionManager;
		displayAllShips.IsSelected = Settings.DisplayAllShips;
		displayAllShips.Selected += delegate
		{
			Settings.DisplayAllShips = true;
		};
		Menu.MenuBox.Children.ChildAdded += delegate
		{
			Menu.MenuBox.Children.RaiseToFront(displaySeparator);
			Menu.MenuBox.Children.RaiseToFront(displayCategory);
		};
		_interiorToggleBtn = new ToggledImageButton(Settings.ShowInteriors ? Rules.RoofToggleOffIcon : Rules.RoofToggleOnIcon);
		_interiorToggleBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		_interiorToggleBtn.StateNormalSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StateNormalNineSlice);
		_interiorToggleBtn.StateHighlightedSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StateHighlightedNineSlice);
		_interiorToggleBtn.StatePressedSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StatePressedNineSlice);
		_interiorToggleBtn.StateDisabledSelectedNineSlice.CopySettingsFrom(_interiorToggleBtn.StateDisabledNineSlice);
		_interiorToggleBtn.Size = new Vector2(24f, 24f);
		_interiorToggleBtn.IsSelected = Settings.ShowInteriors;
		_interiorToggleBtn.SelectionController.EnableDeselect = true;
		_interiorToggleBtn.ToolTips.TextProvider = Strings.KeyString("Hud/InteriorTip");
		_interiorToggleBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectShip");
		_interiorToggleBtn.InputStateController.Hotkey = Inputs.View.ToggleInteriors;
		tinyButtonsbox.AddChild(_interiorToggleBtn);
		_interiorToggleBtn.Selected += delegate
		{
			_interiorToggleBtn.ImageSprite.CopySpriteFrom(Rules.RoofToggleOffIcon);
			Settings.ShowInteriors = true;
			App.Audio.Play(Rules.ShowShipInteriorSound, AudioGroups.Interface);
		};
		_interiorToggleBtn.Deselected += delegate
		{
			_interiorToggleBtn.ImageSprite.CopySpriteFrom(Rules.RoofToggleOnIcon);
			Settings.ShowInteriors = false;
			App.Audio.Play(Rules.HideShipInteriorSound, AudioGroups.Interface);
		};
		WidgetRules.AddBlur(this);
		this.BeforeInputWhileActive(OnUpdatingUIState);
		Deactivated += OnDeactivated;
	}

	/// <summary>
	/// Returns whether there are any ships that should be displayed by this ShipsCard.
	/// </summary>
	public bool HasShipsToDisplay()
	{
		if (Sim.PlayerInput.SelectedShips.Count > 0)
		{
			return true;
		}
		if (Settings.DisplayAllShips)
		{
			for (int i = 0; i < Sim.Ships.Count; i++)
			{
				Ship ship = Sim.Ships[i];
				if (ship.IsLocalPlayerShip && ship.IsSignificant)
				{
					return true;
				}
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Summons all crew back to the specified ship by issuing MPInputs.
	/// </summary>
	public static async void SummonCrew(Ship ship, bool playSound)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		foreach (ResourceTransferJob job in ship.Resources.GetTransferJobs(autoJobs: false))
		{
			if (job.Source?.Ship != ship || job.Sink.Ship != ship)
			{
				ship.Game.NetManager.EnqueueInput(new MPCancelMoveResourcesInput(job));
			}
		}
		foreach (SalvageJob job2 in ship.Resources.GetSalvageJobs(MPValueType.Displayed, onlyUnfinished: false))
		{
			ship.Game.NetManager.EnqueueInput(new MPCancelSalvagePartInput(ship, job2.SalvagePart));
		}
		if (ship.OptionalConstructionManager?.HasAnyQueued ?? false)
		{
			ship.Game.NetManager.EnqueueInput(new MPClearConstructionsInput(ship, revertBlueprints: false));
		}
		if (playSound && !s_isPlayingSummonSound)
		{
			s_isPlayingSummonSound = true;
			await (App.Audio.Play(GameApp.Rules.Game.GameGui.SummonCrewSound, AudioGroups.Interface)?.UntilStopped() ?? Task.CompletedTask);
			s_isPlayingSummonSound = false;
		}
	}

	/// <summary>
	/// Returns whether crew can be summoned for the specified ship.
	/// </summary>
	public static bool CanSummonCrew(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (!ship.Commands.CanExecuteCrewCommandsFromLocalPlayer)
		{
			return false;
		}
		if (ship.Resources.HasManualExternalTransferJobs(MPValueType.Displayed, pendingPickupOnly: true))
		{
			return true;
		}
		if (ship.Resources.HasSalvageJobs(MPValueType.Displayed))
		{
			return true;
		}
		ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
		if (optionalConstructionManager != null && optionalConstructionManager.HasAnyQueued)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Forces the UI state to update even if the ShipsCard isn't visible.
	/// </summary>
	public void ForceUpdateUIState()
	{
		OnUpdatingUIState(null, EventArgs.Empty);
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		using TempList<Ship> shipsToDisplay = TempList<Ship>.Alloc();
		GetShipsToDisplay(shipsToDisplay);
		Ship singleShip = Sim.PlayerInput.GetSingleSelectedShip();
		bool showSingleShip = shipsToDisplay.Count == 1 && singleShip != null;
		UpdateShipIcons(shipsToDisplay, !showSingleShip);
		if (showSingleShip)
		{
			UpdateForSingleShip(singleShip);
		}
		else
		{
			UpdateForMultipleShips();
		}
		int shipCount = 0;
		int commandableShipCount = 0;
		int commandExecutableShipCount = 0;
		int crewCommandableShipCount = 0;
		int viewableShipCount = 0;
		int ftlShipCount = 0;
		int ftlAllowedShipCount = 0;
		int shipsWithAttackDefaultsCount = 0;
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			shipCount++;
			viewableShipCount++;
			if (ship.Commands.IsCommandableByLocalPlayer)
			{
				commandableShipCount++;
				if (AttackCommand.GetLastAttackCommand(ship) != null)
				{
					shipsWithAttackDefaultsCount++;
				}
			}
			if (ship.Commands.CanExecuteCommandsFromLocalPlayer)
			{
				commandExecutableShipCount++;
				if (ship.Ftl.HasFtlDrives)
				{
					ftlShipCount++;
					if (!ship.Nebulas.ProhibitFtlJumpOut && !ship.Ftl.IsReadyToJump)
					{
						ftlAllowedShipCount++;
					}
				}
			}
			if (ship.Commands.CanExecuteCrewCommandsFromLocalPlayer && ship.Crew.Assigned.Count > 0)
			{
				crewCommandableShipCount++;
			}
			bool isHidden = ship.IsHiddenToSight.HasValue;
			if (_shipsPrevHiddenStates.TryGetValue(ship, out Wrapper<bool> prevHidden))
			{
				if (isHidden != prevHidden.Value)
				{
					prevHidden.Value = isHidden;
					if (isHidden)
					{
						App.Audio.Play(Rules.ShipHiddenSound, AudioGroups.Interface);
					}
					else
					{
						App.Audio.Play(Rules.ShipRevealedSound, AudioGroups.Interface);
					}
				}
			}
			else
			{
				_shipsPrevHiddenStates.AddOrUpdate(ship, new Wrapper<bool>(isHidden));
			}
		}
		foreach (var (ship3, _) in (IEnumerable<KeyValuePair<Ship, Wrapper<bool>>>)_shipsPrevHiddenStates)
		{
			if (!ship3.IsSelected)
			{
				_shipsPrevHiddenStates.Remove(ship3);
			}
		}
		UpdateShipMenu(shipCount, commandableShipCount, commandExecutableShipCount, crewCommandableShipCount, shipsWithAttackDefaultsCount);
		UpdateCommandButtons(shipCount, commandableShipCount, commandExecutableShipCount, crewCommandableShipCount, viewableShipCount, ftlShipCount, ftlAllowedShipCount);
	}

	/// <summary>
	/// Called to update the displayed ship icons for the specified ships.
	/// </summary>
	private void UpdateShipIcons(List<Ship> ships, bool showNames)
	{
		using TempList<Ship> toRemove = TempList<Ship>.Alloc();
		foreach (Ship ship in _shipButtons.Keys)
		{
			if (!ships.Contains(ship))
			{
				toRemove.Add(ship);
			}
		}
		foreach (Ship ship2 in toRemove)
		{
			_shipsBox.Children.Remove(_shipButtons[ship2]);
			_shipButtons.Remove(ship2);
		}
		float buttonSize = Mathx.MultipleFloor(((IRectProvider)NineSlice).ScreenRect.Height - 20f, 2f);
		foreach (Ship ship4 in ships)
		{
			Ship ship3 = ship4;
			if (!_shipButtons.TryGetValue(ship3, out ShipIconButton btn))
			{
				btn = new ShipIconButton(Game, ship3, () => ship3.GetAllegianceColor());
				btn.Height = buttonSize;
				btn.Width = btn.Height;
				btn.InflateLogo = new Borders(-5f);
				btn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				btn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				btn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				btn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
				btn.StateNormalNineSlice.Flags = NineSliceFlags.None;
				btn.StateHighlightedNineSlice.Flags = NineSliceFlags.None;
				btn.StatePressedNineSlice.Flags = NineSliceFlags.None;
				btn.StateDisabledNineSlice.Flags = NineSliceFlags.None;
				btn.ShowRedprints = true;
				btn.Clicked += delegate
				{
					if ((bool)Inputs.Game.AppendSelection)
					{
						if (Sim.PlayerInput.IsShipSelected(ship3) && (Settings.AllowShipDeselection || Sim.PlayerInput.SelectedShips.Count > 1))
						{
							Sim.PlayerInput.DeselectShip(ship3);
						}
						else
						{
							Sim.PlayerInput.SelectShip(ship3);
						}
					}
					else if (_ClickShouldFocus() || (bool)Inputs.View.FocusCursorMode)
					{
						Sim.Camera.ViewController.FocusOn(ship3, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, Inputs.View.FocusCursorMode, zeroFRRotation: true, clearFrameOfReference: false, clearFrameOfRotation: true);
					}
					else
					{
						Sim.PlayerInput.SelectSingleShip(ship3, playSound: true);
					}
				};
				btn.ConfigureAltClick(Inputs.General.UIFocusClick, delegate
				{
					Sim.Camera.ViewController.FocusOn(ship3, Inputs.Game.AppendSelection, playSound: true, cancelOnArrival: false, setFrameOfReference: true, Inputs.View.FocusCursorMode, zeroFRRotation: true, clearFrameOfReference: false, clearFrameOfRotation: true);
				});
				_shipsBox.AddChild(btn);
				_shipButtons.Add(ship3, btn);
			}
			btn.RenderSettings.ColorScale = (ship3.IsSelected ? Color.White : Rules.ShipLogoUnselectedColorFactor);
			btn.Text = (showNames ? ship3.Metadata.PlainShipName : "");
			btn.ToolTips.TextProvider = (_ClickShouldFocus() ? Strings.KeyString("Hud/ClickToFocus") : Strings.KeyString("Hud/ClickToSelect"));
			bool _ClickShouldFocus()
			{
				return Sim.PlayerInput.GetSingleSelectedShip() == ship3;
			}
		}
		_shipsBoxDesiredSizeProvider.DesiredScreenWidth = buttonSize * (float)_shipButtons.Count + _shipsBox.Children.WidgetPadding.X * (float)(_shipButtons.Count - 1) + _shipsBox.Children.BorderPadding.Left + _shipsBox.Children.BorderPadding.Right;
	}

	/// <summary>
	/// Fills the specified HashSet with all of the ships that should be displayed in the U.I.
	/// </summary>
	private void GetShipsToDisplay(List<Ship> ships)
	{
		if (Settings.DisplayAllShips)
		{
			for (int i = 0; i < Sim.Ships.Count; i++)
			{
				Ship ship = Sim.Ships[i];
				if (ship.IsLocalPlayerShip && ship.IsSignificant && !ships.Contains(ship))
				{
					ships.Add(ship);
				}
			}
		}
		foreach (Ship ship2 in Sim.PlayerInput.SelectedShips)
		{
			if (!ships.Contains(ship2))
			{
				ships.Add(ship2);
			}
		}
	}

	/// <summary>
	/// Called when a single ship is selected to update the UI for that ship.
	/// </summary>
	private void UpdateForSingleShip(Ship ship)
	{
		_infoBox.SelfActive = true;
		_shipsBox.AutoSize.WidthPadding = 0f;
		_shipName.Text = ship.Metadata.PlainShipName;
		_infoIconsBox.SelfActive = ship.IsViewableByLocalPlayer;
		float newSpeed = Mathx.Round(ship.Physics.Body.LinearVelocity.Length(), 1);
		if (!newSpeed.Equals(_prevSpeed))
		{
			_speedLbl.Text = Strings.FormatText("Hud/ShipSpeedFmt", newSpeed);
			float t = Mathx.UnclampedInverseLerp(Rules.SpeedometerNeedleSpeedRange, newSpeed);
			_speedNeedle.RenderSettings.Rotation = Mathx.UnclampedLerp(Rules.SpeedometerNeedleAngleRange.Min, Rules.SpeedometerNeedleAngleRange.Max, t);
			_prevSpeed = newSpeed;
		}
		int evaCount = ship.Crew.OffShipAssigned.Count;
		bool underConstruction = ship.OptionalConstructionManager?.HasAnyQueued ?? false;
		if ((evaCount > 0) | underConstruction)
		{
			_crewEvaBox.SelfActive = true;
			bool blocked = ship.OptionalConstructionManager?.HasAnyBlocked ?? false;
			WidgetToolTips toolTips = _crewEvaBox.ToolTips;
			KeyString textProvider;
			if (underConstruction)
			{
				textProvider = (blocked ? Strings.KeyString("hud/ConstructionBlockedTip") : Strings.KeyString("Hud/UnderConstructionTip"));
			}
			else
			{
				textProvider = Strings.KeyString("Hud/CrewEvaTip");
			}
			toolTips.TextProvider = textProvider;
			_underConstructionIcon.SelfActive = underConstruction && !blocked;
			_constructionBlockedIcon.SelfActive = underConstruction & blocked;
			_crewEvaIcon.SelfActive = !underConstruction;
			if (evaCount != _prevCrewEva)
			{
				_crewEvaLbl.Text = Strings.FormatText("Hud/CrewEvaFmt", evaCount);
				_prevCrewEva = evaCount;
			}
		}
		else
		{
			_crewEvaBox.SelfActive = false;
		}
		_noControlBox.SelfActive = !ship.Commands.CanExecuteCommands;
		if (_noControlBox.SelfActive)
		{
			if (ship.IsJunk)
			{
				_noControlLbl.Text = Strings.FormatText("Hud/ShipNoControlJunkFmt");
				_noControlBox.ToolTips.TextProvider = Strings.KeyString("Hud/ShipNoControlJunkTip");
			}
			else
			{
				_noControlLbl.Text = Strings.FormatText("Hud/ShipNoControlFmt", ship.Commands.CommandPointsUsed, ship.Commands.CommandPointsProvided);
				_noControlBox.ToolTips.TextProvider = Strings.KeyString("Hud/ShipNoControlTip");
			}
		}
		foreach (KeyValuePair<NebulaTypeRules, (SimpleBox, Image, Label)> nebulaBox2 in _nebulaBoxes)
		{
			nebulaBox2.Deconstruct(out var key, out var value);
			(SimpleBox, Image, Label) tuple = value;
			NebulaTypeRules nebulaType = key;
			SimpleBox nebulaBox = tuple.Item1;
			Image img = tuple.Item2;
			Label nebulaLbl = tuple.Item3;
			float strength = ship.Nebulas.GetNebulaStrength(nebulaType.ID);
			nebulaBox.SelfActive = strength > 0f;
			ISprite icon = ((nebulaType.HudHiddenIcon != null && ship.IsHiddenToSight.HasValue) ? nebulaType.HudHiddenIcon : nebulaType.HudIcon);
			if (icon != img.UserData)
			{
				img.Sprite.CopySpriteFrom(icon);
				img.UserData = icon;
			}
			if (nebulaLbl != null && nebulaBox.SelfActive)
			{
				nebulaLbl.Text = Strings.FormatText(nebulaType.HudTextKey, strength * 100f);
			}
		}
		ISprite commandIcon = null;
		float commandValue = 0f;
		IconValueMode mode = IconValueMode.None;
		bool hasCommandIcon = ship.Commands.CanExecuteCommands && (ship.Commands.CurDisplayedCommand?.TryGetIconInfo(out commandIcon, out commandValue, out mode) ?? false);
		_commandIconDistBox.SelfActive = hasCommandIcon;
		if (!hasCommandIcon)
		{
			return;
		}
		if (_prevCommandIcon != commandIcon)
		{
			_commandIconImage.Sprite.CopySpriteFrom(commandIcon);
			_prevCommandIcon = commandIcon;
		}
		_commandValueLbl.SelfActive = mode != IconValueMode.None;
		switch (mode)
		{
		case IconValueMode.Distance:
		{
			float newDist = Mathx.Round(commandValue / 1000f, 2);
			(float, IconValueMode) newValue2 = (newDist, mode);
			(float, IconValueMode) prevCommandValue = _prevCommandValue;
			(float, IconValueMode) tuple3 = newValue2;
			if (prevCommandValue.Item1 != tuple3.Item1 || prevCommandValue.Item2 != tuple3.Item2)
			{
				_commandValueLbl.Text = Strings.FormatText("Hud/ShipCommandDistFmt", newDist);
				_commandValueLbl.ToolTips.TextProvider = Strings.KeyString("Hud/ShipCommandDistTip");
				_prevCommandValue = newValue2;
			}
			break;
		}
		case IconValueMode.Percentage:
		{
			float newPercent = Mathx.Floor(commandValue * 100f);
			(float, IconValueMode) newValue = (newPercent, mode);
			(float, IconValueMode) prevCommandValue = _prevCommandValue;
			(float, IconValueMode) tuple2 = newValue;
			if (prevCommandValue.Item1 != tuple2.Item1 || prevCommandValue.Item2 != tuple2.Item2)
			{
				_commandValueLbl.Text = Strings.FormatText("Hud/ShipCommandPercFmt", newPercent);
				_commandValueLbl.ToolTips.TextProvider = Strings.KeyString("Hud/ShipCommandPercTip");
				_prevCommandValue = newValue;
			}
			break;
		}
		}
	}

	/// <summary>
	/// Called when zero or multiple ships are selected to update the UI state.
	/// </summary>
	private void UpdateForMultipleShips()
	{
		_infoBox.SelfActive = false;
		_shipsBox.AutoSize.WidthPadding = 10f;
	}

	/// <summary>
	/// Updates the state of the ship menu.
	/// </summary>
	private void UpdateShipMenu(int shipCount, int commandableShipCount, int commandExecutableShipCount, int crewCommandableShipCount, int shipsWithAttackDefaultsCount)
	{
		EditInfoButton.SelfActive = shipCount == 1 && commandableShipCount > 0;
		SaveButton.SelfActive = shipCount == 1 && commandableShipCount > 0;
		ShipDirectionMenu.SelfActive = commandableShipCount > 0;
		FormationOrderMenu.SelfActive = commandableShipCount > 0;
		ScreenshotMenu.SelfActive = shipCount == 1 && commandableShipCount > 0;
		TransferCrewOrResourcesButton.SelfActive = shipCount >= 1 && commandableShipCount > 0;
		TransferCrewOrResourcesButton.SelfInputActive = TransferCrewOrResourcesButton.SelfActive && Menu.MenuBox.SelfActive && CrewAndResourceTransferWindow.HasValidShips(Sim);
		DestructButton.SelfActive = commandableShipCount > 0;
		DestructButton.SelfInputActive = (Sim.Mode.AllowUnlimitedSelfDestruct() ? (commandableShipCount > 0) : (commandExecutableShipCount > 0));
		AbandonButton.SelfActive = commandableShipCount > 0;
		AbandonButton.SelfInputActive = commandableShipCount > 0;
		SaveDefaultsButton.SelfActive = commandableShipCount > 0;
		SaveDefaultsButton.SelfInputActive = shipsWithAttackDefaultsCount > 0;
		ResetDefaultsButton.SelfActive = commandExecutableShipCount > 0;
		ConstructionAssistanceMenu.SelfActive = crewCommandableShipCount > 0 && Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship ship) => ship.Sim.Mode.GetConstructionMode(ship) == ConstructionMode.CrewResources);
		Menu.SelfActive = Menu.MenuBox.Children.Any((Widget w) => w.SelfActive);
		MenuToggleItem value;
		foreach (KeyValuePair<int, MenuToggleItem> formationOrderItem in _formationOrderItems)
		{
			formationOrderItem.Deconstruct(out var key, out value);
			int order = key;
			MenuToggleItem item = value;
			item.IsSelected = Sim.PlayerInput.SelectedCommandableShips.Any((Ship ship) => ship.Metadata.FormationOrder == order);
		}
		foreach (KeyValuePair<ConstructionAssistMode, MenuToggleItem> constructionAssistanceItem in _constructionAssistanceItems)
		{
			constructionAssistanceItem.Deconstruct(out var key2, out value);
			ConstructionAssistMode mode = key2;
			MenuToggleItem item2 = value;
			item2.IsSelected = Sim.PlayerInput.SelectedCommandableShips.Any((Ship ship) => ship.Metadata.ConstructionAssistance.Displayed == mode);
		}
	}

	/// <summary>
	/// Updates the states of the command buttons.
	/// </summary>
	private void UpdateCommandButtons(int shipCount, int commandableShipCount, int commandExecutableShipCount, int crewCommandableShipCount, int viewableShipCount, int ftlShipCount, int ftlAllowedShipCount)
	{
		_interiorToggleBtn.SelfActive = viewableShipCount > 0;
		_interiorToggleBtn.IsSelected = Settings.ShowInteriors;
		_directControlBtn.SelfActive = commandableShipCount > 0;
		_moveBtn.SelfActive = commandableShipCount > 0;
		_attackBtn.SelfActive = commandableShipCount > 0;
		_salvageCollectBtn.SelfActive = commandableShipCount > 0;
		_ftlJumpBtn.SelfActive = ftlShipCount > 0;
		_rotateBtn.SelfActive = commandableShipCount > 0;
		_strafeBtn.SelfActive = commandableShipCount > 0;
		_summonCrewBtn.SelfActive = crewCommandableShipCount > 0 && !Inputs.Game.ShowCommandWidgets && Sim.PlayerInput.SelectedShips.Any(CanSummonCrew);
		_haltBtn.SelfActive = !_summonCrewBtn.SelfActive && commandableShipCount > 0;
		_formationBtn.SelfActive = commandExecutableShipCount > 1;
		_directControlBtn.SelfInputActive = shipCount == 1 && commandExecutableShipCount == 1;
		if (!_directControlBtn.SelfInputActive)
		{
			_directControlBtn.IsSelected = false;
		}
		_moveBtn.SelfInputActive = commandExecutableShipCount > 0;
		_attackBtn.SelfInputActive = commandExecutableShipCount > 0;
		_salvageCollectBtn.SelfInputActive = crewCommandableShipCount > 0;
		_ftlJumpBtn.SelfInputActive = ftlAllowedShipCount > 0;
		_rotateBtn.SelfInputActive = commandExecutableShipCount > 0;
		_strafeBtn.SelfInputActive = commandExecutableShipCount > 0;
		_haltBtn.SelfInputActive = !_summonCrewBtn.SelfActive && Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CanExecuteCommandsFromLocalPlayer && (ShouldCancelShipCommand(s) || s.Weapons.HasExplicitTargetsDisplayed));
		_formationBtn.SelfInputActive = commandExecutableShipCount >= 2;
		SetAdvancedCommandButtonVisibility(_directControlBtn);
		SetAdvancedCommandButtonVisibility(_moveBtn);
		SetAdvancedCommandButtonVisibility(_attackBtn);
		SetAdvancedCommandButtonVisibility(_rotateBtn);
		SetAdvancedCommandButtonVisibility(_strafeBtn);
		SetAdvancedCommandButtonVisibility(_haltBtn);
		SetAdvancedCommandButtonVisibility(_formationBtn);
		int commandBtnCount = Enumerable.Count(_commandsBox.Children, (Widget w) => w != _extraCmdBtn && w.SelfActive && !w.IgnoreInLayout);
		_commandsBox.IgnoreInLayout = commandBtnCount == 0;
		_extraCmdBtn.SelfActive = (commandBtnCount & 1) == 1;
	}

	/// <summary>
	/// Sets the visibility of the advanced command button.
	/// This will parent the button into the appropriate container.
	/// </summary>
	private static void SetAdvancedCommandButtonVisibility(Widget w)
	{
		if (Settings.ShowAdvancedCommands)
		{
			w.Size = ShipGui.SHIP_COMMAND_BUTTON.Size;
			w.IgnoreInLayout = false;
			w.AutoSize.IgnoreForParentAutoSize = false;
			w.RenderSettings.ColorScale = Color.White;
		}
		else
		{
			w.Size = Vector2.Zero;
			w.IgnoreInLayout = true;
			w.AutoSize.IgnoreForParentAutoSize = true;
			w.RenderSettings.ColorScale = Color.TransparentWhite;
		}
	}

	/// <summary>
	/// Called when this widget is deactivated.
	/// </summary>
	private void OnDeactivated(object? sender, EventArgs e)
	{
		_shipsBox.Children.Clear();
		_shipButtons.Clear();
		_shipsPrevHiddenStates.Clear();
	}

	/// <summary>
	/// Called when the edit info button is clicked.
	/// </summary>
	private void OnEditInfoClicked(object? sender, EventArgs e)
	{
		if (EditInfoButton.Parent != null && EditInfoButton.SelfActive)
		{
			Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
			if (ship != null)
			{
				App.Director.PushState(new ShipInfoDialog(ship));
			}
		}
	}

	/// <summary>
	/// Called when the save button is clicked.
	/// </summary>
	private void OnSaveClicked(object? sender, EventArgs e)
	{
		Sim.PlayerInput.GetSingleSelectedShip()?.ShowSaveDialog(renameShip: true);
	}

	/// <summary>
	/// Called when the player clicks to set a formation order.
	/// </summary>
	private void OnFormationOrderSelected(int order)
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandExecutableShips)
		{
			ship.Metadata.FormationOrder = order;
		}
	}

	/// <summary>
	/// Called when the player clicks to select a construction assist mode.
	/// </summary>
	private void OnConstructionAssistModeSelected(ConstructionAssistMode mode)
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
		{
			Game.NetManager.EnqueueInput(new MPSetConstructionAssistanceInput(ship, mode));
		}
	}

	/// <summary>
	/// Called when the player clicks to save the current attack defaults.
	/// </summary>
	private void OnSaveDefaultsClicked(object? sender, EventArgs e)
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandableShips)
		{
			AttackCommandDefaultInfo lastAttackCommand = AttackCommand.GetLastAttackCommand(ship);
			if (lastAttackCommand != null)
			{
				Game.NetManager.EnqueueInput(new MPSetAttackDefaultsInput(ship, lastAttackCommand));
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to reset the attack defaults.
	/// </summary>
	private void OnResetDefaultsClicked(object? sender, EventArgs e)
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandExecutableShips)
		{
			if (ship.Metadata.DefaultAttackRadius.Displayed.HasValue || ship.Metadata.DefaultAttackRotation.Displayed.HasValue || ship.Metadata.DefaultAttackFollowAngle.Displayed.HasValue)
			{
				Game.NetManager.EnqueueInput(new MPSetAttackDefaultsInput(ship, new AttackCommandDefaultInfo(null, null, null)));
			}
		}
	}

	/// <summary>
	/// Called when the abandon ship button is clicked.
	/// </summary>
	private async void OnAbandonClicked(object? sender, EventArgs e)
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("Hud/ConfirmAbandonShip")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			MPAbandonShipsInput mpInput = new MPAbandonShipsInput(Sim.PlayerInput.SelectedCommandableShips);
			Game.NetManager.EnqueueInput(mpInput);
		}
	}

	/// <summary>
	/// Called when the self-destruct button is clicked.
	/// </summary>
	private async void OnDestructClicked(object? sender, EventArgs e)
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("Hud/ConfirmSelfDestruct"), Strings.GetText("Hud/SelfDestructOkay")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			IEnumerable<Ship> ships;
			if (!Sim.Mode.AllowUnlimitedSelfDestruct())
			{
				ships = Sim.PlayerInput.SelectedCommandExecutableShips;
			}
			else
			{
				IEnumerable<Ship> selectedShips = Sim.PlayerInput.SelectedShips;
				ships = selectedShips;
			}
			MPSelfDestructShipsInput mpInput = new MPSelfDestructShipsInput(ships);
			Game.NetManager.EnqueueInput(mpInput);
		}
	}

	/// <summary>
	/// Called when the player clicks to transfer resources from one ship to another.
	/// </summary>
	private void OnTransferCrewOrResourcesClicked(object? sender, EventArgs e)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc(Sim.PlayerInput.SelectedCommandableShips);
		if (ships.Count >= 1)
		{
			CrewAndResourceTransferWindow.OpenWindow(Game, ships[0], (ships.Count >= 2) ? ships[1] : null);
		}
	}

	/// <summary>
	/// Called when the player clicks the button to take a screenshot of the selected ship's exterior.
	/// </summary>
	private void OnExteriorScreenshotClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			Texture tex = ship.Renderer.CaptureFullSizeScreenShot(showRoof: true);
			SaveMediaDialog.SaveImage(tex);
		}
	}

	/// <summary>
	/// Called when the player clicks the button to take a screenshot of the selected ship's interior.
	/// </summary>
	private void OnInteriorScreenshotClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			Texture tex = ship.Renderer.CaptureFullSizeScreenShot(showRoof: false);
			SaveMediaDialog.SaveImage(tex);
		}
	}

	/// <summary>
	/// Called when the player clicks the button to take a screenshot of the selected ship's blueprints.
	/// </summary>
	private void OnBlueprintScreenshotClicked(object? sender, EventArgs e)
	{
		Ship ship = Sim.PlayerInput.GetSingleSelectedShip();
		if (ship != null)
		{
			Texture tex = ship.BlueprintRenderer.CaptureFullSizeScreenShot();
			SaveMediaDialog.SaveImage(tex);
		}
	}

	/// <summary>
	/// Called when the player clicks to halt their ships.
	/// </summary>
	private void OnHaltClicked(object? sender, EventArgs e)
	{
		MPMultiInput mpClearCommands = new MPMultiInput();
		MPClearTargetsInput mpClearTargets = new MPClearTargetsInput();
		foreach (Ship ship in Sim.PlayerInput.SelectedCommandExecutableShips)
		{
			if (ShouldCancelShipCommand(ship))
			{
				mpClearCommands.SubInputs.Add(MPRemoveCommandInput.ClearCommands(ship, autoCancelSalvageJobs: true));
			}
			if (!ship.Weapons.HasExplicitTargetsDisplayed)
			{
				continue;
			}
			foreach (Weapon w in ship.Weapons.GetShipWideTargetableWeapons(confirmed: false))
			{
				if (w.ExplicitTargets.CurDisplayedTarget != null)
				{
					mpClearTargets.Weapons.Add(w);
				}
			}
		}
		Game.NetManager.EnqueueInput(mpClearCommands);
		Game.NetManager.EnqueueInput(mpClearTargets);
	}

	/// <summary>
	/// Called when the player clicks to summon crew back to their ships.
	/// </summary>
	private void OnSummonCrewClicked(object? sender, EventArgs e)
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
		{
			SummonCrew(ship, playSound: true);
		}
	}

	/// <summary>
	/// Called when the player right-clicks on the salvage button.
	/// </summary>
	private void OnSalvageAltClicked(object? sender, EventArgs e)
	{
		ContextMenu menu = new ContextMenu();
		Dictionary<ResourceRules, MenuToggleItem> toggles = new Dictionary<ResourceRules, MenuToggleItem>();
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (!rr.IsStackable)
			{
				continue;
			}
			string text = rr.TextIconXml + StringTools.EscapeForXml(rr.PluralNameKey?.Text ?? rr.NameKey.Text);
			bool allowed = Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => !s.Metadata.IsResourceTypeBanned(rr.ID));
			MenuToggleItem item = null;
			item = menu.AddToggleItem(ToggleButton.Style.Check, text, allowed);
			item.StateNormalTextRenderer.XmlFormatting = true;
			item.StateNormalTextRenderer.Padding = new Borders(0f, 0f, 8f, 0f);
			item.StateHighlightedTextRenderer.XmlFormatting = true;
			item.StateHighlightedTextRenderer.Padding = new Borders(0f, 0f, 8f, 0f);
			item.StatePressedTextRenderer.XmlFormatting = true;
			item.StatePressedTextRenderer.Padding = new Borders(0f, 0f, 8f, 0f);
			item.StateDisabledTextRenderer.XmlFormatting = true;
			item.StateDisabledTextRenderer.Padding = new Borders(0f, 0f, 8f, 0f);
			item.SelectionController.EnableSelect = false;
			item.SelectionController.EnableDeselect = false;
			item.CloseWhenClicked = false;
			item.Clicked += _OnClicked;
			toggles.Add(rr, item);
			item.BeforeInputWhileActive(delegate
			{
				item.IsSelected = Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => !s.Metadata.IsResourceTypeBanned(rr.ID));
			});
			void _OnClicked(object? obj, EventArgs e2)
			{
				foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
				{
					Game.NetManager.EnqueueInput(new MPSetResourceBannedInput(ship, rr.ID, item.IsSelected));
				}
			}
		}
		menu.AddSeparator();
		MenuItem enableAll = menu.AddItem(Strings.KeyString("Hud/EnableAll"), null, delegate
		{
			_SetAll(enabled: true);
		});
		enableAll.CloseWhenClicked = false;
		MenuItem disableAll = menu.AddItem(Strings.KeyString("Hud/DisableAll"), null, delegate
		{
			_SetAll(enabled: false);
		});
		disableAll.CloseWhenClicked = false;
		menu.AddSeparator();
		MenuToggleItem stripSalvage = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("ResourcesBox/StripSalvage"));
		stripSalvage.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/StripSalvageTip");
		stripSalvage.IsSelected = Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Metadata.StripSalvage);
		stripSalvage.CloseWhenClicked = false;
		stripSalvage.Clicked += delegate
		{
			foreach (Ship current in Sim.PlayerInput.SelectedCrewCommandableShips)
			{
				Game.NetManager.EnqueueInput(new MPSetStripSalvageInput(current, !stripSalvage.IsSelected));
			}
		};
		stripSalvage.BeforeInputWhileActive(delegate
		{
			stripSalvage.IsSelected = Sim.PlayerInput.SelectedCrewCommandableShips.Any((Ship s) => s.Metadata.StripSalvage);
		});
		MenuItem resourceLimits = menu.AddItem(Strings.KeyString("ResourcesBox/SetResourceLimits"), null, delegate
		{
			Game.Gui.ShipGui.ResourcesToolbox.ShowResourceLimitsWindow();
		});
		resourceLimits.SelfInputActive = Sim.PlayerInput.GetSingleSelectedShip() != null;
		menu.ShowNear(Root, _salvageCollectBtn.ScreenRect, Corner.TopLeft, Corner.BottomLeft);
		void _SetAll(bool enabled)
		{
			ResourceRules[] resources2 = GameApp.Rules.Resources;
			foreach (ResourceRules rr2 in resources2)
			{
				if (rr2.IsStackable)
				{
					foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
					{
						Game.NetManager.EnqueueInput(new MPSetResourceBannedInput(ship, rr2.ID, !enabled));
					}
					toggles[rr2].IsSelected = enabled;
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ship should be halted by the halt command.
	/// </summary>
	private bool ShouldCancelShipCommand(Ship ship)
	{
		Command curCommand = ship.Commands.CurDisplayedCommand;
		Command command = curCommand;
		if (command != null)
		{
			if (command is FollowCommand fc)
			{
				if (fc.IsFormation && Sim.PlayerInput.IsShipSelected(fc.Target))
				{
					goto IL_0062;
				}
			}
			else if (command is DirectControlCommand || command is FtlLocalJumpCommand { IsDoingJump: not false })
			{
				goto IL_0062;
			}
			return true;
		}
		goto IL_0062;
		IL_0062:
		return false;
	}
}
