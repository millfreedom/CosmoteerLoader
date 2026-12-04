using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Cosmoteer.Codex;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap.Gui;
using Cosmoteer.Game.Gui.Developer;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Gui.ToolTips;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints.Graphics;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Audio;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Toggles;
using Halfling.Gui.Dialogs;
using Halfling.Input;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The GuiRoot that contains the entire in-game HUD user interface.
/// </summary>
internal class GameGui : GuiRoot<LayoutBox>, IDisposable
{
	private readonly SimpleBox<ObjectIndicator> _indicatorsBox;

	private readonly Dictionary<ObjectIndicatorSource, ObjectIndicator> _indicators = new Dictionary<ObjectIndicatorSource, ObjectIndicator>();

	private readonly Dictionary<ObjectIndicatorSource, Time> _alreadySeenIndicators = new Dictionary<ObjectIndicatorSource, Time>();

	private readonly GameObjectToolTipSource _gameObjectToolTipSource;

	private readonly ImageButton _menuButton;

	private SoundInstance? _errorSound;

	private readonly HashSet<CommonBasePart> _flashingParts = new HashSet<CommonBasePart>();

	private IGameObjectToolTip? _gameObjectForToolTip;

	private SceneViewport? _viewportForGameObjectToolTip;

	private Vector2 _offsetForGameObjectToolTip;

	/// <summary>
	/// Gets or sets the widget at the root of the GUI.
	/// </summary>
	public new LayoutBox RootWidget => base.RootWidget ?? throw new InvalidOperationException("No RootWidget set.");

	/// <summary>
	/// Gets the GameRoot that owns this GameGui.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for the in-game GUI.
	/// </summary>
	public GameGuiRules Rules => Game.Rules.GameGui;

	/// <summary>
	/// Gets the <see cref="T:Halfling.Gui.LayoutBox" /> positioned at the top left of the HUD.
	/// </summary>
	public LayoutBox TopLeftHudBox { get; }

	/// <summary>
	/// Gets the ToolTipLabel that displays to the right of the target widget. This is the default style.
	/// </summary>
	public MultiToolTipBox ToolTipRight { get; }

	/// <summary>
	/// Gets the ToolTipLabel that displays to the right of the target widget.
	/// </summary>
	public MultiToolTipBox ToolTipRightNoWrap { get; }

	/// <summary>
	/// Gets the ToolTipLabel that displays to the left of the target widget.
	/// </summary>
	public MultiToolTipBox ToolTipLeft { get; }

	/// <summary>
	/// Gets the ToolTipLabel that displays below the target widget.
	/// </summary>
	public MultiToolTipBox ToolTipBelow { get; }

	/// <summary>
	/// Gets the ToolTipLabel that displays above the target widget.
	/// </summary>
	public MultiToolTipBox ToolTipAbove { get; }

	/// <summary>
	/// Gets the ToolTipLabel that displays above the target widget and doesn't wrap its text.
	/// </summary>
	public MultiToolTipBox ToolTipAboveNoWrap { get; }

	/// <summary>
	/// Gets the LayoutBox containing the Menu button and other buttons alongside it.
	/// </summary>
	public LayoutBox MenuBar { get; }

	/// <summary>
	/// Gets the button that can be clicked to toggle the galaxy map on and off.
	/// </summary>
	public ToggledImageButton ToggleMapButton { get; }

	/// <summary>
	/// Gets the GUI that allows the player to pause the game and adjust the game speed.
	/// </summary>
	public GameSpeedBar GameSpeedBar { get; }

	/// <summary>
	/// Gets the label that is displayed when the game is paused.
	/// </summary>
	public Label PausedLabel { get; }

	/// <summary>
	/// Gets the minimap widget.
	/// </summary>
	public Minimap Minimap { get; }

	/// <summary>
	/// Gets the object that manages the GUI for the selected ships.
	/// </summary>
	public ShipGui ShipGui { get; }

	/// <summary>
	/// Gets the miniview widget.
	/// </summary>
	public Miniview Miniview { get; }

	/// <summary>
	/// Gets the GUI that displays FTL drive status.
	/// </summary>
	public FtlJumpGui FtlJumpGui { get; }

	/// <summary>
	/// Gets the object that manages the GUI for in-game codex pages.
	/// </summary>
	public CodexHudGui CodexHudGui { get; }

	/// <summary>
	/// Gets the box that contains the currency displays.
	/// </summary>
	public LayoutBox CurrenciesBox { get; }

	/// <summary>
	/// Gets the label that displays the player's money.
	/// </summary>
	public PlayerMoneyLabel PlayerMoneyLabel { get; }

	/// <summary>
	/// Gets the box that displays contextual resource quantities.
	/// </summary>
	public PlayerResourcesDisplay PlayerResourcesDisplay { get; }

	/// <summary>
	/// Gets the box to which floating windows should be added.
	/// </summary>
	public SimpleBox<WindowBox> FloatingWindows { get; }

	/// <summary>
	/// Gets the U.I. displayed when the galaxy map is open.
	/// </summary>
	public MapGui MapGui { get; }

	/// <summary>
	/// Gets the Label that is displayed while a new map sector is loading.
	/// </summary>
	public Label MapLoadingLbl { get; }

	/// <summary>
	/// Gets the CameraHelper, if one exists.
	/// </summary>
	public CameraHelper? CameraHelper { get; private set; }

	/// <summary>
	/// Gets the BenchmarkHelper, if one exists.
	/// </summary>
	public BenchmarkHelper? BenchmarkHelper { get; private set; }

	public DeveloperToolbar? DeveloperTools { get; private set; }

	/// <summary>
	/// Gets whether the user interface reacted to user input.
	/// </summary>
	/// <remarks>
	/// Hiding the base implementation because we want slightly different reacted logic.
	/// </remarks>
	public new bool Reacted { get; private set; }

	/// <summary>
	/// Gets whether the mouse cursor is currently over any object indicator.
	/// </summary>
	public bool IsMouseOverIndicator => _indicators.Any((KeyValuePair<ObjectIndicatorSource, ObjectIndicator> si) => si.Value.IsMouseOver);

	/// <summary>
	/// Gets the command context of the currently-hovered UI widget, or null if the widget has no command context.
	/// </summary>
	public CommandContext? UICommandContext
	{
		get
		{
			CommandContext commandContext = field;
			if (!(commandContext is CommandContext.ShipContext shipContext))
			{
				if (!(commandContext is CommandContext.PartContext partContext))
				{
					if (!(commandContext is CommandContext.NuggetContext nuggetContext))
					{
						if (!(commandContext is CommandContext.DoodadContext doodadContext))
						{
							if (commandContext is CommandContext.StasisLandmarkContext slContext && slContext.Landmark.Sim != Sim)
							{
								return null;
							}
						}
						else if (doodadContext.Doodad.Sim != Sim)
						{
							return null;
						}
					}
					else if (nuggetContext.Nugget.Sim != Sim)
					{
						return null;
					}
				}
				else if (!partContext.Part.ExistsInSim(Sim))
				{
					return null;
				}
			}
			else if (!shipContext.Ship.ExistsInSim(Sim))
			{
				return null;
			}
			return field;
		}
		set;
	}

	/// <summary>
	/// Gets the SelectionManager that manages the selection state widgets.
	/// </summary>
	public SelectionManager StateSelectionManager { get; } = new SelectionManager
	{
		MinSelected = 0,
		MaxSelected = 1
	};

	/// <summary>
	/// Gets the dictionary mapping selectable controls to selection states.
	/// </summary>
	public ReversibleDictionary<Widget, ISelectionState> SelectionStates { get; } = new ReversibleDictionary<Widget, ISelectionState>();

	/// <summary>
	/// Gets a modifiable list of Widgets that will push off-screen indicators away from the edge of the screen.
	/// </summary>
	public List<Widget> IndicatorBlockers { get; } = new List<Widget>();

	/// <summary>
	/// Gets and AudioGroup in which interface audio can be played that needs to stop playing when the game ends.
	/// </summary>
	public AudioGroup InterfaceAudioGroup { get; }

	/// <summary>
	/// Gets a dictionary of all in-progress player votes.
	/// </summary>
	public Dictionary<CommandID, VoteWindow> OngoingVotes { get; } = new Dictionary<CommandID, VoteWindow>();

	/// <summary>
	/// Invoked when an OS drag operation has entered the window while the GameRoot is the top state.
	/// </summary>
	public event EventHandler<DragEventArgs>? DragEnter;

	/// <summary>
	/// Creates the GameGui for the specified GameRoot.
	/// </summary>
	public GameGui(GameRoot game)
		: base((IRectProvider?)null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		AutoClear = false;
		InterfaceAudioGroup = App.Audio.CreateAudioGroup("GameInterface", AudioGroups.Interface);
		_gameObjectToolTipSource = new GameObjectToolTipSource(this);
		base.RootWidget = new LayoutBox();
		base.RootWidget.AnchorRect = AnchorPresets.Fill;
		base.RootWidget.NineSlice.Flags = NineSliceFlags.None;
		base.RootWidget.InputBlockMode = InputBlockMode.Auto;
		ToolTipRight = new MultiToolTipBox();
		AddDropTarget(ToolTipRight);
		ToolTipDisplay = ToolTipRight;
		ToolTipRightNoWrap = new MultiToolTipBox(ToolTipRight);
		ToolTipRightNoWrap.PrimaryToolTip.TooltipLabel.AutoSize.MaxWidth = 1000000f;
		ToolTipRightNoWrap.PrimaryToolTip.TooltipLabel.TextRenderer.OversizeMode = OversizeMode.None;
		ToolTipRightNoWrap.SecondaryToolTip.TooltipLabel.AutoSize.MaxWidth = 1000000f;
		ToolTipRightNoWrap.SecondaryToolTip.TooltipLabel.TextRenderer.OversizeMode = OversizeMode.None;
		AddDropTarget(ToolTipRightNoWrap);
		ToolTipLeft = new MultiToolTipBox(ToolTipRight);
		ToolTipLeft.ToolTipCorner = Corner.TopRight;
		ToolTipLeft.ToolTipDisplayController.SourceCorner = Corner.TopLeft;
		ToolTipLeft.ToolTipDisplayController.PositionOffset = new Vector2(-5f, 0f);
		ToolTipLeft.ToolTipDisplayController.PreferredHorizontalSpace = float.NegativeInfinity;
		AddDropTarget(ToolTipLeft);
		ToolTipBelow = new MultiToolTipBox(ToolTipRight);
		ToolTipBelow.ToolTipCorner = Corner.TopLeft;
		ToolTipBelow.ToolTipDisplayController.SourceCorner = Corner.BottomLeft;
		ToolTipBelow.ToolTipDisplayController.PositionOffset = new Vector2(0f, 5f);
		AddDropTarget(ToolTipBelow);
		ToolTipAbove = new MultiToolTipBox(ToolTipRight);
		ToolTipAbove.ToolTipCorner = Corner.BottomLeft;
		ToolTipAbove.ToolTipDisplayController.SourceCorner = Corner.TopLeft;
		ToolTipAbove.ToolTipDisplayController.PositionOffset = new Vector2(0f, -5f);
		AddDropTarget(ToolTipAbove);
		ToolTipAboveNoWrap = new MultiToolTipBox(ToolTipAbove);
		ToolTipAboveNoWrap.PrimaryToolTip.TooltipLabel.AutoSize.MaxWidth = 1000000f;
		ToolTipAboveNoWrap.PrimaryToolTip.TooltipLabel.TextRenderer.OversizeMode = OversizeMode.None;
		ToolTipAboveNoWrap.SecondaryToolTip.TooltipLabel.AutoSize.MaxWidth = 1000000f;
		ToolTipAboveNoWrap.SecondaryToolTip.TooltipLabel.TextRenderer.OversizeMode = OversizeMode.None;
		AddDropTarget(ToolTipAboveNoWrap);
		_indicatorsBox = new SimpleBox<ObjectIndicator>();
		_indicatorsBox.AnchorRect = AnchorPresets.Fill;
		_indicatorsBox.NineSlice.Flags = NineSliceFlags.None;
		_indicatorsBox.InputBlockMode = InputBlockMode.Auto;
		_indicatorsBox.Components.Add(WidgetFader.ShowWhenMapHidden(game));
		RootWidget.AddChild(_indicatorsBox);
		MenuBar = new LayoutBox();
		MenuBar.AnchorRect = AnchorPresets.TopLeft;
		MenuBar.Location = new Vector2(0f, 0f);
		MenuBar.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		MenuBar.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		MenuBar.InputBlockMode = InputBlockMode.Auto;
		MenuBar.NineSlice.Flags = NineSliceFlags.None;
		MenuBar.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		MenuBar.Children.BorderPadding = new Borders(5f);
		MenuBar.Children.WidgetPadding = new Vector2(5f, 0f);
		MenuBar.Children.ClipChildren = false;
		MenuBar.ToolTipDisplay = ToolTipBelow;
		MenuBar.RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		WidgetRules.AddBlur(MenuBar);
		RootWidget.AddChild(MenuBar);
		IndicatorBlockers.Add(MenuBar);
		_menuButton = new ImageButton(Rules.MenuIcon);
		_menuButton.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		_menuButton.Size = new Vector2(40f, 40f);
		_menuButton.ToolTips.TextProvider = Strings.KeyString("Hud/MenuTip");
		_menuButton.Clicked += OnMenuButtonClicked;
		MenuBar.AddChild(_menuButton);
		ToggleMapButton = new ToggledImageButton(Rules.GalaxyMapIcon);
		ToggleMapButton.CopySettingsFrom(WidgetRules.Instance.ToolButton);
		ToggleMapButton.Size = new Vector2(40f, 40f);
		ToggleMapButton.ToolTips.TextProvider = Strings.KeyString("Hud/MapTip");
		ToggleMapButton.Hotkey = Inputs.Game.ToggleMap;
		ToggleMapButton.SelectionController.EnableSelect = false;
		ToggleMapButton.SelectionController.EnableDeselect = false;
		ToggleMapButton.SelectionStateAudio.SelectedSound = Rules.ShowGalaxyMapSound;
		ToggleMapButton.SelectionStateAudio.DeselectedSound = Rules.HideGalaxyMapSound;
		ToggleMapButton.Selected += delegate
		{
			ToggleMapButton.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		ToggleMapButton.Deselected += delegate
		{
			ToggleMapButton.ImageSprite.Shader = null;
		};
		WidgetSingleSprite bg = new WidgetSingleSprite(ToggleMapButton.StateNormalSelectedNineSlice, GameApp.Rules.Game.GameGui.CloseHudButtonIcon);
		ToggleMapButton.Components.Add(bg);
		ToggleMapButton.ComponentToggles[bg] = new AndToggle(new SelectionStateToggle(ToggleMapButton.SelectionController, onWhenSelected: true), new SelfInputActiveStateToggle(ToggleMapButton, onWhenActive: true));
		ToggleMapButton.Clicked += OnToggleMapClicked;
		MenuBar.AddChild(ToggleMapButton);
		GameSpeedBar = new GameSpeedBar(Game, this);
		RootWidget.AddChild(GameSpeedBar);
		IndicatorBlockers.Add(GameSpeedBar);
		Miniview = new Miniview(Game, this);
		RootWidget.AddChild(Miniview);
		CurrenciesBox = new LayoutBox();
		CurrenciesBox.NineSlice.Flags = NineSliceFlags.None;
		CurrenciesBox.InputBlockMode = InputBlockMode.Auto;
		CurrenciesBox.AnchorRect = AnchorPresets.TopRight;
		CurrenciesBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		CurrenciesBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		CurrenciesBox.AutoSize.Anchor = new Vector2(1f, 0f);
		CurrenciesBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		CurrenciesBox.Children.WidgetPadding = new Vector2(10f, 10f);
		CurrenciesBox.Children.BorderPadding = new Borders(10f, 6f, 10f, 10f);
		CurrenciesBox.ToolTipDisplay = ToolTipBelow;
		RootWidget.AddChild(CurrenciesBox);
		IndicatorBlockers.Add(CurrenciesBox);
		PlayerMoneyLabel = new PlayerMoneyLabel(Game);
		PlayerMoneyLabel.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		PlayerMoneyLabel.TextRenderer.FontSize = 24;
		PlayerMoneyLabel.TextRenderer.OversizeMode = OversizeMode.None;
		PlayerMoneyLabel.TextRenderer.HAlignment = HAlignment.Right;
		PlayerMoneyLabel.TextRenderer.VAlignment = VAlignment.Top;
		PlayerMoneyLabel.TextRenderer.InternalLineAlignment = VAlignment.Center;
		PlayerMoneyLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		PlayerMoneyLabel.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		PlayerMoneyLabel.AnticipatedFontSize = 20;
		CurrenciesBox.AddChild(PlayerMoneyLabel);
		PlayerResourcesDisplay = new PlayerResourcesDisplay(Game, this);
		RootWidget.AddChild(PlayerResourcesDisplay);
		IndicatorBlockers.Add(PlayerResourcesDisplay);
		Minimap = new Minimap(Game, this);
		RootWidget.AddChild(Minimap);
		ShipGui = new ShipGui(Game, this);
		RootWidget.AddChild(ShipGui);
		FtlJumpGui = new FtlJumpGui(Game, this);
		RootWidget.AddChild(FtlJumpGui);
		TopLeftHudBox = new LayoutBox();
		TopLeftHudBox.Location = new Vector2(10f, 50f);
		TopLeftHudBox.NineSlice.Flags = NineSliceFlags.None;
		TopLeftHudBox.InputBlockMode = InputBlockMode.Auto;
		TopLeftHudBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterLeft;
		TopLeftHudBox.Children.WidgetPadding = new Vector2(0f, 10f);
		TopLeftHudBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		TopLeftHudBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		TopLeftHudBox.AutoSize.DesiredSizeProvider = TopLeftHudBox.Children;
		RootWidget.AddChild(TopLeftHudBox);
		CodexHudGui = new CodexHudGui(Game, this);
		TopLeftHudBox.AddChild(CodexHudGui);
		PausedLabel = new Label();
		PausedLabel.TextProvider = Strings.KeyString("Hud/Paused");
		PausedLabel.AnchorRect = AnchorPresets.TopCenter;
		PausedLabel.Y = 50f;
		PausedLabel.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		PausedLabel.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		PausedLabel.TextRenderer.FontSize = 32;
		PausedLabel.TextRenderer.HAlignment = HAlignment.Center;
		PausedLabel.TextRenderer.VAlignment = VAlignment.Top;
		PausedLabel.TextRenderer.OversizeMode = OversizeMode.None;
		PausedLabel.TextRenderer.Clip = false;
		PausedLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		PausedLabel.Components.Add(WidgetFader.ShowWhenMapHidden(game, controlActiveState: false, controlOpacity: true, new Vector2(0f, -50f)));
		RootWidget.AddChild(PausedLabel);
		MapGui = new MapGui(game, this);
		RootWidget.AddChild(MapGui);
		MapLoadingLbl = new Label();
		MapLoadingLbl.TextProvider = Strings.KeyString("GalaxyMap/Loading");
		MapLoadingLbl.AnchorRect = AnchorPresets.Center;
		MapLoadingLbl.Y = 50f;
		MapLoadingLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		MapLoadingLbl.TextRenderer.FontSize = 24;
		MapLoadingLbl.TextRenderer.HAlignment = HAlignment.Center;
		MapLoadingLbl.TextRenderer.VAlignment = VAlignment.Top;
		MapLoadingLbl.TextRenderer.OversizeMode = OversizeMode.None;
		MapLoadingLbl.TextRenderer.Clip = false;
		MapLoadingLbl.SelfActive = false;
		RootWidget.AddChild(MapLoadingLbl);
		FloatingWindows = new SimpleBox<WindowBox>();
		FloatingWindows.NineSlice.Flags = NineSliceFlags.None;
		FloatingWindows.AnchorRect = AnchorPresets.Fill;
		FloatingWindows.InputBlockMode = InputBlockMode.Auto;
		RootWidget.AddChild(FloatingWindows);
		if (GameApp.IsDeveloperMode)
		{
			CameraHelper = new CameraHelper(Game, this);
			CameraHelper.SelfActive = false;
			CameraHelper.Rect = new Rect(10f, 70f, 450f, 600f);
			FloatingWindows.AddChild(CameraHelper);
		}
		if (GameApp.IsDeveloperMode)
		{
			BenchmarkHelper = new BenchmarkHelper(Game, this);
			BenchmarkHelper.SelfActive = false;
			BenchmarkHelper.Rect = new Rect(10f, 70f, 450f, 400f);
			FloatingWindows.AddChild(BenchmarkHelper);
		}
		if (GameApp.IsDeveloperMode)
		{
			DeveloperTools = new DeveloperToolbar(Game, this);
			RootWidget.AddChild(DeveloperTools);
		}
		Game.ActivatingDelayed += OnGameActivatingDelayed;
		Game.DeactivatingDelayed += OnGameDeactivatingDelayed;
		StateSelectionManager.WidgetSelected += OnSelectionStateSelected;
		StateSelectionManager.WidgetDeselected += OnSelectionStateDeselected;
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this GameGui.
	/// </summary>
	public void Dispose()
	{
		InterfaceAudioGroup.Dispose();
		CodexHudGui.Dispose();
	}

	/// <summary>
	/// Returns the current selection state or null if there is no state.
	/// </summary>
	public ISelectionState? GetSelectionState(bool evenWhenTempDisabled = false)
	{
		if (StateSelectionManager.SelectedCount > 0)
		{
			ISelectionState state = GetSelectionState(StateSelectionManager[0]);
			if (state != null && (evenWhenTempDisabled || !state.IsTempDisabled))
			{
				return state;
			}
			return null;
		}
		return null;
	}

	/// <summary>
	/// Returns the selection state associated with the specified widget, or null if there is no selection state associated with that widget.
	/// </summary>
	public ISelectionState? GetSelectionState(Widget widget)
	{
		if (widget == null)
		{
			throw new ArgumentNullException("widget");
		}
		SelectionStates.TryGetValue(widget, out ISelectionState state);
		return state;
	}

	/// <summary>
	/// Activates the specified selection state, selecting its widget and deselecting the other states.
	/// </summary>
	public void ActivateSelectionState(ISelectionState state)
	{
		if (state == null)
		{
			throw new ArgumentNullException("state");
		}
		Widget w = SelectionStates.GetKeys(state).First();
		StateSelectionManager.SetSelectedWidget(w);
	}

	/// <summary>
	/// Adjusts the position of the specified ship indicator location so that it is not shown underneath any UI.
	/// </summary>
	public void AdjustShipIndicatorLocation(ref Vector2 indicatorLoc, Vector2 viewCenter)
	{
		foreach (Widget w in IndicatorBlockers)
		{
			if (w.IsActive)
			{
				Segment? intersection = w.ScreenRect.FindIntersection(new Segment(in viewCenter, in indicatorLoc));
				if (intersection.HasValue)
				{
					Segment value = intersection.Value;
					ref Vector2 point = ref value.Point1;
					Segment value2 = intersection.Value;
					indicatorLoc = viewCenter.FindClosest(in point, in value2.Point2);
				}
			}
		}
	}

	/// <summary>
	/// Returns the screen-relative viewing rect, subtracting any areas covered by the UI.
	/// </summary>
	public Rect GetScreenViewRect()
	{
		Rect viewRect = ScaledBoundsProvider.ScreenRect;
		ShipGui.AdjustViewingRect(ref viewRect);
		return TransformToPixels(viewRect);
	}

	/// <summary>
	/// Returns the world-relative viewing rect, subtracting any areas covered by the UI.
	/// </summary>
	public RotRect GetWorldViewRect(SceneViewport viewport)
	{
		return viewport.TransformScreenShapeToWorld((RotRect)GetScreenViewRect());
	}

	/// <summary>
	/// Returns the offset to apply to any focus targets, taking into account areas covered by the UI.
	/// </summary>
	public Vector2 GetFocusTargetWorldOffset(SceneViewport viewport)
	{
		Vector2 viewCenter = GetScreenViewRect().Center;
		return viewport.TransformScreenOffsetToWorld((Vector2)App.Window.Size / 2f - viewCenter);
	}

	/// <summary>
	/// Creates a temporary text label at specific position in world space that fades out and possibly moves over time.
	/// </summary>
	public async void CreateFloatingText(string text, Vector2 worldPos, Color color, float duration = 1f, Vector2? offsetTween = null, float scale = 1f, bool xmlFormatting = false, Action? onFinished = null)
	{
		Label lbl = new Label();
		lbl.Text = text;
		lbl.Location = TransformToUI(Sim.Viewport.TransformScreenPointFromWorld(worldPos));
		lbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		lbl.TextRenderer.HAlignment = HAlignment.Center;
		lbl.TextRenderer.VAlignment = VAlignment.Bottom;
		lbl.TextRenderer.OversizeMode = OversizeMode.None;
		lbl.TextRenderer.Clip = false;
		lbl.TextRenderer.Color = color;
		lbl.TextRenderer.FontStyle = FontStyle.Bold;
		lbl.TextRenderer.XmlFormatting = xmlFormatting;
		lbl.RenderSettings.ScaleFactor = new Vector2(scale, scale);
		RootWidget.AddChild(lbl);
		InlineArray2<Task> buffer = default;
		buffer[0] = lbl.Animator.TweenColorTo(Color.TransparentWhite, duration, Mathx.EaseIn);
		buffer[1] = lbl.Animator.TweenOffsetTo(offsetTween ?? new Vector2(0f, -50f), duration);
		await Task.WhenAll(buffer);
		RootWidget.Children.Remove(lbl);
		onFinished?.Invoke();
	}

	/// <summary>
	/// Briefly displays the name of the current area.
	/// </summary>
	public async void ShowAreaName(string areaName)
	{
		Label lbl = new Label();
		lbl.AnchorRect = AnchorPresets.TopCenter;
		lbl.Y = 100f;
		lbl.Text = areaName;
		lbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		lbl.TextRenderer.FontSize = 48;
		lbl.TextRenderer.HAlignment = HAlignment.Center;
		lbl.TextRenderer.VAlignment = VAlignment.Top;
		lbl.TextRenderer.OversizeMode = OversizeMode.None;
		lbl.TextRenderer.Clip = false;
		lbl.TextRenderer.Padding = new Borders(10f, 0f, 10f, 0f);
		lbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		lbl.AutoSize.Anchor = new Vector2(0.5f, 0f);
		RootWidget.AddChild(lbl);
		await lbl.FadeIn(1f);
		await App.Clock.UntilElapsed(2f);
		await lbl.FadeOut(1f);
		RootWidget.Children.Remove(lbl);
	}

	/// <summary>
	/// Checks to see whether the specified cost to repair would put the player into debt, and prompts them to accept that if so.
	/// </summary>
	/// <returns> Whether the operation of the given cost should proceed, even if it puts the player into debt.</returns>
	public async Task<bool> ValidateRepairDebt(ShipCost cost, Ship contextShip)
	{
		if (await ValidateDebt(cost, contextShip, "BuildBox/RepairDebtFmt", Game.Mode.AllowDebt))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Checks to see whether the specified cost to rehire killed crew would put the player into debt, and prompts them to accept that if so.
	/// </summary>
	/// <returns> Whether the operation of the given cost should proceed, even if it puts the player into debt.</returns>
	public async Task<bool> ValidateRehireDebt(int cost, Ship contextShip)
	{
		using ShipCost shipCost = ShipCost.Alloc(cost);
		if (await ValidateDebt(shipCost, contextShip, "CommWindow/RehireDebtFmt", Game.Mode.AllowDebt))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Checks to see whether the specified cost would put the player into debt, and prompts them to accept that if so.
	/// </summary>
	/// <returns> Whether the operation of the given cost should proceed, even if it puts the player into debt.</returns>
	public async Task<bool> ValidateDebt(ShipCost cost, Ship contextShip, string textFmtKey, bool allowDebt)
	{
		using TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc();
		if (cost.CanLocalPlayerAfford(contextShip, out var insufficientCredits, insufficientResources, MPValueType.Displayed))
		{
			return true;
		}
		if ((insufficientCredits && insufficientResources.Count == 0) & allowDebt)
		{
			if (Game.LocalPlayerSpendableMoney >= 0)
			{
				string msg = Strings.FormatText(textFmtKey, cost.Credits, Game.LocalPlayerSpendableMoney);
				return await TwoButtonDialog.Show(msg, Strings.GetText("Hud/DebtOkay")) == TwoButtonDialog.DialogResponse.Option1;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Draws the GUI to the screen.
	/// </summary>
	public override void Draw()
	{
		base.Draw();
		GetSelectionState()?.DrawGuiOverlay();
		_gameObjectToolTipSource.UpdateGameObject(_gameObjectForToolTip, _viewportForGameObjectToolTip, _offsetForGameObjectToolTip);
		_gameObjectForToolTip = null;
		_viewportForGameObjectToolTip = null;
		_offsetForGameObjectToolTip = default;
	}

	/// <summary>
	/// Plays the error sound if it is not already playing.
	/// </summary>
	public async void PlayErrorSound()
	{
		if (_errorSound == null)
		{
			_errorSound = App.Audio.Play(Rules.ErrorSound, AudioGroups.Interface);
			if (_errorSound != null)
			{
				await _errorSound.UntilStopped();
				_errorSound = null;
			}
		}
	}

	/// <summary>
	/// Flashes the specified part and (optionally) its prohibition zones, unless it is already flashing.
	/// </summary>
	public async void FlashProhibitingPart(CommonBasePart part, bool flashProhibitedZone, bool blueprintMode)
	{
		if (_flashingParts.Add(part))
		{
			await BlueprintRenderer.FlashInvalidPart(part, Game.Rules.GameGui.Build.ErrorFlashCount, Game.Rules.GameGui.Build.ErrorFlashInterval, flashProhibitedZone, blueprintMode);
			_flashingParts.Remove(part);
		}
	}

	/// <summary>
	/// Returns the ObjectIndicator for the specified ObjectIndicatorSource, or null if there is no indicator for that source.
	/// </summary>
	/// <param name="offScreen">If not null, only returns the indicator if its off-screen state matches the specified value.</param>
	public ObjectIndicator? GetIndicatorFor(ObjectIndicatorSource source, bool? offScreen = null)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (_indicators.TryGetValue(source, out ObjectIndicator oi) && (!offScreen.HasValue || oi.IsOffScreen == offScreen))
		{
			return oi;
		}
		return null;
	}

	/// <summary>
	/// Returns whether there is an ObjectIndicator for the specified ObjectIndicatorSource.
	/// </summary>
	/// <param name="offScreen">If not null, only returns the indicator if its off-screen state matches the specified value.</param>
	public bool HasIndicatorFor(ObjectIndicatorSource source, bool? offScreen = null)
	{
		return GetIndicatorFor(source, offScreen) != null;
	}

	/// <summary>
	/// Returns the ship, if any, whose indicator the player is hovering the cursor over.
	/// </summary>
	public Ship? GetMouseOverIndicatorShip()
	{
		return (_indicators.Select((KeyValuePair<ObjectIndicatorSource, ObjectIndicator> oi) => oi.Value).FirstOrDefault((ObjectIndicator oi) => oi.IsMouseOver)?.Source as ShipIndicatorSource)?.Ship;
	}

	/// <summary>
	/// Returns the POI doodad, if any, whose indicator the player is hovering the cursor over.
	/// </summary>
	public POIDoodad? GetMouseOverIndicatorPOIDoodad()
	{
		return ((from oi in _indicators
			select oi.Value into oi
			orderby -oi.Source.Sort
			select oi).FirstOrDefault((ObjectIndicator oi) => oi.IsMouseOver)?.Source as POIDoodad.POIIndicatorSource)?.Doodad;
	}

	/// <summary>
	/// Handles user input.
	/// </summary>
	public override void Input()
	{
		PausedLabel.SelfActive = Sim.IsPaused.Confirmed;
		ToggleMapButton.IsSelected = Game.ShowMap;
		base.Input();
		if (!Inputs.WorldMouseInputEnabled)
		{
			Reacted = true;
		}
		else if ((Inputs.General.UIClick.WasPressed || (!Inputs.General.UIClick && !Inputs.General.UIClick.WasReleased)) && (Inputs.General.UIAltClick.WasPressed || (!Inputs.General.UIAltClick && !Inputs.General.UIAltClick.WasReleased)) && (Inputs.General.UIFocusClick.WasPressed || (!Inputs.General.UIFocusClick && !Inputs.General.UIFocusClick.WasReleased)))
		{
			Reacted = base.Reacted;
		}
		HandleHotkeys();
		if (!Inputs.Game.Command && !Inputs.Game.Command.WasReleased)
		{
			UICommandContext = Minimap.GetCommandContext();
			if (UICommandContext == null)
			{
				for (int i = _indicatorsBox.Children.Count - 1; i >= 0; i--)
				{
					ObjectIndicator oi = _indicatorsBox.Children[i];
					if (oi.IsMouseOver && oi.Source.Sim == Sim)
					{
						UICommandContext = oi.Source.CommandContext;
						if (UICommandContext != null)
						{
							break;
						}
					}
				}
			}
		}
		Inputs.NonWorldCommandEnabled = UICommandContext != null;
	}

	/// <summary>
	/// Lets the selection state, if any, respond to user input.
	/// </summary>
	public void InputSelectionState()
	{
		bool oldEnabled = Inputs.WorldMouseInputEnabled;
		if (Reacted)
		{
			Inputs.WorldMouseInputEnabled = false;
		}
		if (Inputs.Game.CancelTool.WasPressed)
		{
			ISelectionState? selectionState = GetSelectionState();
			if (selectionState != null && selectionState.ClearOnRightClick)
			{
				ISelectionState? selectionState2 = GetSelectionState();
				if (selectionState2 != null && !selectionState2.TryReset())
				{
					StateSelectionManager.ClearSelected();
				}
			}
		}
		GetSelectionState()?.Input();
		Inputs.WorldMouseInputEnabled = oldEnabled;
	}

	/// <summary>
	/// Sets the game object under the mouse cursor for which a tooltip should be displayed.
	/// This will be cleared at the end of every input, and so it must be re-set every frame while a tool tip should be displayed.
	/// </summary>
	/// <param name="viewport">The viewport containing the game object, or null to use the main game viewport.</param>
	public void SetGameObjectForToolTip(IGameObjectToolTip obj, SceneViewport? viewport = null, Vector2 offset = default(Vector2))
	{
		if (obj == null)
		{
			throw new ArgumentNullException("obj");
		}
		_gameObjectForToolTip = obj;
		_viewportForGameObjectToolTip = viewport;
		_offsetForGameObjectToolTip = offset;
	}

	/// <summary>
	/// Updates the object indicators.
	/// </summary>
	public void UpdateIndicators()
	{
		using (TempHashSet<ObjectIndicatorSource> toRemove = TempHashSet<ObjectIndicatorSource>.Alloc(_indicators.Keys))
		{
			Rect guiBounds = _indicatorsBox.ScreenRect;
			RotRect worldBounds = Sim.WorldViewRect;
			ISelectionState? selectionState = GetSelectionState();
			bool allowIndicatorInteractions = selectionState == null || selectionState.AllowIndicatorInteractions != IndicatorInteractionsMode.None;
			foreach (ObjectIndicatorSource source in ObjectIndicatorSource.GetAllInScene(Sim))
			{
				bool? shouldShowA = source.ShouldShowA(out var allowOffScreen, out var isPingable);
				if (shouldShowA != false)
				{
					Vector2 uiCenter = TransformToUI(Sim.Viewport.TransformScreenPointFromWorld(source.WorldLocation));
					bool isCenterOnScreen = !Settings.ShowOffScreenBlips || guiBounds.Contains(in uiCenter);
					if (shouldShowA ?? source.ShouldShowB(isCenterOnScreen))
					{
						float uiSize = source.UISize;
						Rect onScreenUIRect = Rect.CenteredOn(in uiCenter, new Vector2(uiSize, uiSize));
						bool isOffScreen = !isCenterOnScreen & allowOffScreen;
						if (onScreenUIRect.IntersectsWith(in guiBounds) | isOffScreen)
						{
							if (!_indicators.TryGetValue(source, out ObjectIndicator oi))
							{
								oi = new ObjectIndicator(this, source);
								_indicators.Add(source, oi);
								_indicatorsBox.AddChild(oi);
							}
							else
							{
								toRemove.Remove(source);
							}
							oi.Update(uiCenter, uiSize, guiBounds, worldBounds, isOffScreen, allowIndicatorInteractions);
							if (isPingable && !source.WasPingable)
							{
								bool autoSlow = false;
								if (source.IsEnemy && Game.Mode.AllowAutoSlow())
								{
									autoSlow = true;
									if (_alreadySeenIndicators.ContainsKey(oi.Source))
									{
										autoSlow = false;
									}
									else
									{
										foreach (ObjectIndicator storedIndicator in _indicators.Values)
										{
											if (storedIndicator != oi && storedIndicator.Source.Sim == Sim && storedIndicator.Source.SuppressFutureAutoSlow)
											{
												autoSlow = false;
												break;
											}
										}
									}
								}
								oi.ShowPing(sound: true, autoSlow);
							}
						}
					}
				}
				source.WasPingable = isPingable;
			}
			_alreadySeenIndicators.RemoveAll((KeyValuePair<ObjectIndicatorSource, Time> pair) => pair.Value < Sim.LogicalTime - Rules.SeenShipPingDuration);
			foreach (ObjectIndicatorSource source2 in toRemove)
			{
				ObjectIndicator oi2 = _indicators[source2];
				_alreadySeenIndicators[source2] = Sim.LogicalTime;
				_indicators.Remove(source2);
				_indicatorsBox.Children.Remove(oi2);
			}
			if (_NeedsSort())
			{
				_indicatorsBox.Children.Sort();
			}
		}
		bool _NeedsSort()
		{
			for (int i = 0; i < _indicatorsBox.Children.Count - 1; i++)
			{
				ObjectIndicator oi3 = _indicatorsBox.Children[i];
				ObjectIndicator oi4 = _indicatorsBox.Children[i + 1];
				if (oi3.CompareTo(oi4) > 0)
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Responds to various command hotkeys.
	/// </summary>
	private void HandleHotkeys()
	{
		if (Inputs.General.Cancel.WasPressed && !Game.NetManager.OnEscapePressed())
		{
			ISelectionState? selectionState = GetSelectionState();
			if (selectionState == null || !selectionState.TryReset())
			{
				ISelectionState state = GetSelectionState(evenWhenTempDisabled: true);
				if (state is DirectControlState && Sim.PlayerInput.SelectedParts.Count > 0)
				{
					Sim.PlayerInput.ClearSelectedParts();
				}
				else if (state != null && state.ClearOnEscape)
				{
					App.Audio.Play(Rules.Build.CancelConstructionSound, AudioGroups.Interface);
					StateSelectionManager.ClearSelected();
				}
				else if (!CloseOpenWindows() && !ShipGui.CloseToolboxSubmenus() && !ShipGui.CloseOpenToolboxes())
				{
					if (Sim.PlayerInput.SelectedParts.Count > 0)
					{
						Sim.PlayerInput.ClearSelectedParts();
					}
					else if (Game.ShowMap && !Game.IsMapInteractionBlocked)
					{
						ToggleMapButton.ClickController.InvokeClicked();
					}
					else
					{
						OnMenuButtonClicked(null, null);
					}
				}
			}
			else
			{
				App.Audio.Play(Rules.Build.CancelConstructionSound, AudioGroups.Interface);
			}
		}
		if (Inputs.Game.Save.WasPressed && !Game.IsGameSavingBlocked && Game.Mode.AllowSaveGame)
		{
			Game.PromptToSave();
		}
		else if (Inputs.Game.QuickSave.WasPressed && !Game.IsGameSavingBlocked && Game.Mode.AllowSaveGame)
		{
			Game.QuickSave();
		}
		else if (Inputs.Game.Load.WasPressed && Game.AllowLoadGame)
		{
			Game.PromptToLoad();
		}
		else if (Inputs.Game.QuickLoad.WasPressed)
		{
			if (Game.AllowQuickLoad)
			{
				Game.QuickLoad();
			}
			else if (Game.Mode.IsIronmanModeEnabled)
			{
				OneButtonDialog.Show(Strings.GetText("LoadSaveGame/IronmanQuickLoadDisable"));
			}
		}
		if (Inputs.Game.ToggleUI.WasPressed)
		{
			RootWidget.SelfActive = !RootWidget.SelfActive;
		}
		if (!RootWidget.SelfActive && GameSpeedBar.Parent != null)
		{
			if (Inputs.Game.PauseToggle.WasPressed)
			{
				GameSpeedBar.TogglePaused();
			}
			if (Inputs.Game.IncreaseSpeed.WasPressed)
			{
				GameSpeedBar.IncreaseSpeed();
			}
			if (Inputs.Game.DecreaseSpeed.WasPressed)
			{
				GameSpeedBar.DecreaseSpeed();
			}
		}
		if (!GameApp.IsDeveloperMode)
		{
			return;
		}
		if (Inputs.Debug.EditPart.WasPressed)
		{
			Part part = Sim.Ships.FindUnderPoint(Sim.WorldMouseLoc)?.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
			if (part != null)
			{
				App.Dev.OpenEditorWindow(part);
			}
		}
		if (Inputs.Debug.DestroyPart.WasPressed)
		{
			Part part2 = Sim.Ships.FindUnderPoint(Sim.WorldMouseLoc)?.Parts.GetPartUnderWorldPoint(Sim.WorldMouseLoc);
			if (part2 != null)
			{
				part2.Health = 0;
			}
		}
		if (App.Keyboard.HotkeyPressed(ViKey.Shift, ViKey.TildeBacktick, ViKey.E))
		{
			Game.EventHub.OnDebugEvent();
		}
		if (App.Keyboard.HotkeyPressed(ViKey.Shift, ViKey.TildeBacktick, ViKey.P))
		{
			Game.DebugTools?.OpenPartDebugger();
		}
		if (App.Keyboard.HotkeyPressed(Key.ViControl, Key.ViShift, Key.ViTildeBacktick))
		{
			_ToggleDeveloperToolbar();
		}
		void _ToggleDeveloperToolbar()
		{
			if (DeveloperTools != null)
			{
				DeveloperTools.SelfActive = !DeveloperTools.SelfActive;
			}
		}
	}

	/// <summary>
	/// Closes any open tool windows.
	/// </summary>
	/// <returns>Whether there were any open windows to close.</returns>
	private bool CloseOpenWindows()
	{
		bool ret = false;
		using TempList<WindowBox> allOpenWindows = TempList<WindowBox>.Alloc(FloatingWindows.Children);
		foreach (WindowBox window in allOpenWindows)
		{
			if (window.IsActive && window.CloseButton.IsActive)
			{
				window.CloseButton.ClickController.InvokeClicked();
				ret = true;
			}
		}
		return ret;
	}

	/// <summary>
	/// Called when the player clicks the menu button.
	/// </summary>
	private async void OnMenuButtonClicked(object? sender, EventArgs? e)
	{
		if (App.Director.PeekState() == Game)
		{
			_menuButton.ToolTips.SelfActive = false;
			await App.Director.PushState(new GameMenu(Game));
			_menuButton.ToolTips.SelfActive = true;
		}
	}

	/// <summary>
	/// Called when the player clicks to toggle the galaxy map.
	/// </summary>
	private async void OnToggleMapClicked(object? sender, EventArgs e)
	{
		if (Game.IsDoingNodeJump)
		{
			return;
		}
		if (Game.ShowMap)
		{
			await Game.JumpToNode(Game.CurrentMapNode, doFtlAnimation: false);
			return;
		}
		IShipToolbox toolbox = ShipGui.CurOpenToolbox;
		bool flag = toolbox == null;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await toolbox.RequestClose();
		}
		if (flag2)
		{
			ShipGui.CloseOpenToolboxes(force: true);
			Game.Map.Camera.Node.Location = Game.CurrentMapNode.Location;
			Game.ShowMap = true;
		}
	}

	/// <summary>
	/// Called when a new selection state has been selected.
	/// </summary>
	private void OnSelectionStateSelected(object? sender, WidgetEventArgs e)
	{
		GetSelectionState(e.Widget)?.OnSelected();
	}

	/// <summary>
	/// Called when a selection state has been deselected.
	/// </summary>
	private void OnSelectionStateDeselected(object? sender, WidgetEventArgs e)
	{
		GetSelectionState(e.Widget)?.OnDeselected();
	}

	/// <summary>
	/// Called when the GameRoot app state is being activated.
	/// </summary>
	private void OnGameActivatingDelayed(object? sender, EventArgs e)
	{
		App.Window.DragEnter += OnDragEnter;
		ActivatedDelayed();
		RootWidget.Children.RaiseToFront(FloatingWindows);
	}

	/// <summary>
	/// Called when the GameRoot app state is being deactivated.
	/// </summary>
	private void OnGameDeactivatingDelayed(object? sender, EventArgs e)
	{
		App.Window.DragEnter -= OnDragEnter;
		DeactivatedDelayed();
	}

	/// <summary>
	/// Called when the user has dragged something into the window.
	/// </summary>
	private void OnDragEnter(object? sender, DragEventArgs e)
	{
		DragEnter?.Invoke(this, e);
	}
}
