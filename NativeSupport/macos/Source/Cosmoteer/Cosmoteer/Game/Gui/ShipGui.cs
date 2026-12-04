using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Gui.Build;
using Cosmoteer.Game.Gui.Crew;
using Cosmoteer.Game.Gui.Paint;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Selection;
using Halfling.Gui.Components.Toggles;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// The selected-ship GUI in the lower-left corner.
/// </summary>
internal class ShipGui : LayoutBox
{
	public const float TWEEN_INTERVAL = 0.15f;

	public const float TWEEN_DISTANCE = 150f;

	public static readonly ImageButton SHIP_UI_BUTTON;

	public static readonly ToggledImageButton SHIP_UI_MODE_BUTTON;

	public static readonly ImageButton SHIP_COMMAND_BUTTON;

	public static readonly ImageButton SHIP_POPOUT_BUTTON;

	public static readonly ImageListItem SHIP_COMMAND_SELECTABLE;

	public static readonly ToggledImageButton SHIP_COMMAND_SWITCH;

	private readonly SelectionManager _toolboxSelectionManager;

	private readonly LayoutBox _toolButtonsBox;

	private readonly ImageButton _cancelBtn;

	private readonly WidgetSingleSprite _repairSprite;

	private readonly WidgetSingleSprite _constructionInProgressSprite;

	private readonly SimpleRectProvider _codexBoundsProvider = new SimpleRectProvider(Rect.Zero, null);

	private readonly List<IShipToolbox> _toolboxes = new List<IShipToolbox>();

	private bool _isFlashingCancelBtn;

	/// <summary>
	/// Gets the GameRoot that owns this ShipGui.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the rules for this ShipGui.
	/// </summary>
	public GameGuiRules Rules => Game.Rules.GameGui;

	/// <summary>
	/// Gets whether there are any toolboxes currently open.
	/// </summary>
	public bool HasOpenToolbox
	{
		get
		{
			for (int i = 0; i < _toolboxes.Count; i++)
			{
				if (_toolboxes[i].SelfActive)
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the currently-open toolbox, if any.
	/// </summary>
	public IShipToolbox? CurOpenToolbox
	{
		get
		{
			for (int i = 0; i < _toolboxes.Count; i++)
			{
				if (_toolboxes[i].SelfActive)
				{
					return _toolboxes[i];
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Gets whether there are any full-screen toolboxes currently open.
	/// </summary>
	public bool HasOpenFullScreenToolbox
	{
		get
		{
			if (!BuildToolbox.SelfActive && !PaintToolbox.SelfActive && !CrewToolbox.SelfActive)
			{
				return ResourcesToolbox.SelfActive;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets the button that toggles the build toolbox.
	/// </summary>
	public ToggledImageButton BuildButton { get; }

	/// <summary>
	/// Gets the button that toggles the paint toolbox.
	/// </summary>
	public ToggledImageButton PaintButton { get; }

	/// <summary>
	/// Gets the button that toggles the crew toolbox.
	/// </summary>
	public ToggledImageButton CrewButton { get; }

	/// <summary>
	/// Gets the button that toggles the resources toolbox.
	/// </summary>
	public ToggledImageButton ResourcesButton { get; }

	/// <summary>
	/// Gets the BuildToolbox.
	/// </summary>
	public BuildToolbox BuildToolbox { get; }

	/// <summary>
	/// Gets the PaintToolbox.
	/// </summary>
	public PaintToolbox PaintToolbox { get; }

	/// <summary>
	/// Gets the CrewToolbox.
	/// </summary>
	public CrewToolbox CrewToolbox { get; }

	/// <summary>
	/// Gets the ResourcesToolbox.
	/// </summary>
	public ResourcesToolbox ResourcesToolbox { get; }

	/// <summary>
	/// Gets the ShipsCard.
	/// </summary>
	public ShipsCard ShipsCard { get; }

	/// <summary>
	/// Gets the PartsCard.
	/// </summary>
	public PartsCard PartsCard { get; }

	/// <summary>
	/// Gets the rect provider that provides the bounds outside of which the codex HUD GUI shouldn't stray.
	/// </summary>
	public IRectProvider CodexBoundsProvider => _codexBoundsProvider;

	/// <summary>
	/// Gets whether ship interiors should be displayed.
	/// </summary>
	public bool IsShowingShipInteriors => OverrideShowShipInteriors ?? Settings.ShowInteriors;

	/// <summary>
	/// Gets or sets whether the show ship interiors setting should be temporarily overridden, or null to not override.
	/// </summary>
	public bool? OverrideShowShipInteriors { get; set; }

	/// <summary>
	/// Invoked when a toolbox has been opened.
	/// </summary>
	public event EventHandler<EventArgs>? ToolboxOpened;

	/// <summary>
	/// Invoked when a toolbox has been closed.
	/// </summary>
	public event EventHandler<EventArgs>? ToolboxClosed;

	/// <summary>
	/// Invoked when the toolbox buttons are being updated.
	/// </summary>
	public event ToolboxButtonsUpdater? UpdatingToolboxButtons;

	/// <summary>
	/// Static initializer.
	/// </summary>
	static ShipGui()
	{
		SHIP_UI_BUTTON = new ImageButton();
		SHIP_UI_BUTTON.Size = new Vector2(50f, 50f);
		SHIP_UI_BUTTON.SettingsCopied += _HandleDisabledShader;
		SHIP_UI_MODE_BUTTON = new ToggledImageButton();
		SHIP_UI_MODE_BUTTON.Size = new Vector2(50f, 50f);
		SHIP_UI_MODE_BUTTON.SettingsCopied += _HandleDisabledShader;
		SHIP_UI_MODE_BUTTON.SettingsCopied += (object? sender, SettingsCopiedEventArgs args) =>
		{
			ToggledImageButton btn = (ToggledImageButton)args.DestWidget;
			WidgetSingleSprite widgetSingleSprite = new WidgetSingleSprite(btn.StateNormalSelectedNineSlice, GameApp.Rules.Game.GameGui.CloseHudButtonIcon);
			btn.Components.Add(widgetSingleSprite);
			btn.ComponentToggles[widgetSingleSprite] = new SelectionStateToggle(btn.SelectionController, onWhenSelected: true);
			btn.Selected += delegate
			{
				btn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
			};
			btn.Deselected += delegate
			{
				btn.ImageSprite.Shader = null;
			};
		};
		SHIP_COMMAND_BUTTON = new ImageButton();
		SHIP_COMMAND_BUTTON.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		SHIP_COMMAND_BUTTON.Size = new Vector2(50f, 50f);
		SHIP_COMMAND_BUTTON.SettingsCopied += _HandleDisabledShader;
		SHIP_POPOUT_BUTTON = new ImageButton(WidgetRules.Instance.FlatPopoutButton);
		SHIP_POPOUT_BUTTON.Size = new Vector2(50f, 50f);
		SHIP_POPOUT_BUTTON.SettingsCopied += _HandleDisabledShader;
		SHIP_COMMAND_SELECTABLE = new ImageListItem(WidgetRules.Instance.ToolButton);
		SHIP_COMMAND_SELECTABLE.Size = new Vector2(50f, 50f);
		SHIP_COMMAND_SELECTABLE.SettingsCopied += _HandleDisabledShader;
		SHIP_COMMAND_SWITCH = new ToggledImageButton(WidgetRules.Instance.FlatSwitchButton);
		SHIP_COMMAND_SWITCH.Size = new Vector2(50f, 50f);
		SHIP_COMMAND_SWITCH.SettingsCopied += _HandleDisabledShader;
		static void _HandleDisabledShader(object? sender, SettingsCopiedEventArgs settingsCopiedEventArgs)
		{
			Widget w = settingsCopiedEventArgs.DestWidget;
			WidgetSingleSprite sprite = (w as ImageButton)?.ImageSprite ?? (w as ImageListItem)?.ImageSprite ?? ((ToggledImageButton)w).ImageSprite;
			settingsCopiedEventArgs.DestWidget.SelfInputDeactivated += delegate
			{
				sprite.Shader = WidgetRules.Instance.DisabledIconShader;
			};
			settingsCopiedEventArgs.DestWidget.SelfInputActivated += delegate
			{
				sprite.Shader = null;
			};
		}
	}

	/// <summary>
	/// Creates the ShipGui.
	/// </summary>
	public ShipGui(GameRoot game, GameGui gameGui)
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
		Name = "ShipGui";
		NineSlice.Flags = NineSliceFlags.None;
		AnchorRect = AnchorPresets.Fill;
		InputBlockMode = InputBlockMode.Auto;
		SelfActive = false;
		RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		Components.Add(WidgetFader.ShowWhenMapHidden(game, controlActiveState: false, controlOpacity: true, new Vector2(0f, 200f)));
		IRectProvider cardBounds = new OffsetRectProvider(gameGui.ScaledBoundsProvider, 0f, 0f, -200f);
		ShipsCard = new ShipsCard(Game, gameGui, cardBounds);
		ShipsCard.SelfActive = false;
		AddChild(ShipsCard);
		gameGui.IndicatorBlockers.Add(ShipsCard);
		PartsCard = new PartsCard(Game, gameGui, cardBounds);
		PartsCard.SelfActive = false;
		AddChild(PartsCard);
		gameGui.IndicatorBlockers.Add(PartsCard);
		_toolboxSelectionManager = new SelectionManager();
		_toolboxSelectionManager.MinSelected = 0;
		_toolboxSelectionManager.MaxSelected = 1;
		_toolboxSelectionManager.MaxSelectedMode = MaxSelectedMode.DeselectPrevious;
		_toolButtonsBox = new LayoutBox();
		_toolButtonsBox.Height = 70f;
		_toolButtonsBox.NineSlice.Flags = NineSliceFlags.None;
		_toolButtonsBox.InputBlockMode = InputBlockMode.Always;
		_toolButtonsBox.AnchorRect = AnchorPresets.BottomLeft;
		_toolButtonsBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_toolButtonsBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileBottomLeftHorizontal;
		_toolButtonsBox.Children.BorderPadding = new Borders(15f, 10f, 10f, 10f);
		_toolButtonsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_toolButtonsBox.ToolTipDisplay = gameGui.ToolTipAbove;
		WidgetRules.AddWidgetLocationTweens(_toolButtonsBox);
		AddChild(_toolButtonsBox);
		_cancelBtn = new ImageButton(Rules.CancelPartSelectionIcon, SHIP_UI_BUTTON);
		_cancelBtn.StateNormalNineSlice.Flags = NineSliceFlags.All;
		_cancelBtn.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
		_cancelBtn.StatePressedNineSlice.Flags = NineSliceFlags.All;
		_cancelBtn.StateDisabledNineSlice.Flags = NineSliceFlags.All;
		_cancelBtn.ImageRectController.InnerRectMode = InnerRectMode.Fill;
		_cancelBtn.ImageSprite.ScaleMode = SpriteScaleMode.FillMaintainAspect;
		_cancelBtn.ToolTips.TextProvider = Strings.KeyString("Hud/CancelPartSelectTip");
		_cancelBtn.Clicked += OnCancelClicked;
		_toolButtonsBox.AddChild(_cancelBtn);
		gameGui.IndicatorBlockers.Add(_cancelBtn);
		BuildButton = new ToggledImageButton(Rules.Build.EditShipToolIcon, SHIP_UI_MODE_BUTTON);
		BuildButton.ToolTips.TextProvider = Strings.KeyString("Hud/BuildTip");
		BuildButton.InputStateController.Hotkey = Inputs.Design.BuildOpen;
		BuildButton.Selected += delegate
		{
			BuildButton.InputStateController.Hotkey = Inputs.Design.BuildClose;
		};
		BuildButton.Deselected += delegate
		{
			BuildButton.InputStateController.Hotkey = Inputs.Design.BuildOpen;
		};
		BuildToolbox = new BuildToolbox(game, gameGui);
		AddToolbox(gameGui, BuildButton, BuildToolbox);
		_repairSprite = new WidgetSingleSprite(BuildButton.ImageSprite.RectProvider, Rules.Build.RepairToolSprite);
		_repairSprite.SelfActive = false;
		_repairSprite.Shader = WidgetRules.Instance.PulsingIconShader;
		BuildButton.Selected += delegate
		{
			_repairSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		BuildButton.SelfInputDeactivated += delegate
		{
			_repairSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		BuildButton.Deselected += delegate
		{
			_repairSprite.Shader = WidgetRules.Instance.PulsingIconShader;
		};
		BuildButton.SelfInputActivated += delegate
		{
			_repairSprite.Shader = WidgetRules.Instance.PulsingIconShader;
		};
		BuildButton.Components.Insert(BuildButton.Components.IndexOf(BuildButton.ImageSprite) + 1, _repairSprite);
		_constructionInProgressSprite = new WidgetSingleSprite(BuildButton.ImageSprite.RectProvider, Rules.Build.ConstructionInProgressSprite);
		_constructionInProgressSprite.SelfActive = false;
		BuildButton.Components.Insert(BuildButton.Components.IndexOf(BuildButton.ImageSprite) + 1, _constructionInProgressSprite);
		PaintButton = new ToggledImageButton(Rules.Paint.PaintShipToolIcon, SHIP_UI_MODE_BUTTON);
		PaintButton.ToolTips.TextProvider = Strings.KeyString("Hud/PaintTip");
		PaintButton.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectSingleShip");
		PaintButton.InputStateController.Hotkey = Inputs.Design.PaintOpenClose;
		PaintToolbox = new PaintToolbox(game, gameGui);
		AddToolbox(gameGui, PaintButton, PaintToolbox);
		CrewButton = new ToggledImageButton(Rules.Crew.ToolIcon, SHIP_UI_MODE_BUTTON);
		CrewButton.ToolTips.TextProvider = Strings.KeyString("Hud/CrewTip");
		CrewButton.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectSingleShip");
		CrewButton.InputStateController.Hotkey = Inputs.Crew.OpenClose;
		CrewToolbox = new CrewToolbox(game, gameGui);
		AddToolbox(gameGui, CrewButton, CrewToolbox);
		ResourcesButton = new ToggledImageButton(Rules.Resources.ToolIcon, SHIP_UI_MODE_BUTTON);
		ResourcesButton.ToolTips.TextProvider = Strings.KeyString("Hud/ResourcesTip");
		ResourcesButton.ToolTips.InputDisabledTextProvider = Strings.KeyString("Hud/SelectSingleShip");
		ResourcesButton.InputStateController.Hotkey = Inputs.Resources.OpenClose;
		ResourcesToolbox = new ResourcesToolbox(game, gameGui);
		AddToolbox(gameGui, ResourcesButton, ResourcesToolbox);
		BeforeFrameInput += OnUpdatingUIState;
	}

	/// <summary>
	/// Adds a ship toolbox to the HUD.
	/// </summary>
	public void AddToolbox<TToolbox>(GameGui gui, SelectableButton btn, TToolbox toolbox) where TToolbox : Widget, IShipToolbox
	{
		if (gui == null)
		{
			throw new ArgumentNullException("gui");
		}
		if (btn == null)
		{
			throw new ArgumentNullException("btn");
		}
		if (toolbox == null)
		{
			throw new ArgumentNullException("toolbox");
		}
		btn.SelectionController.EnableDeselect = true;
		btn.SelectionController.SelectionManager = _toolboxSelectionManager;
		btn.Selected += OnToolboxOpened;
		btn.Deselected += OnToolboxClosed;
		_toolButtonsBox.Children.Add(btn);
		gui.IndicatorBlockers.Add(btn);
		AddChild(toolbox);
		gui.IndicatorBlockers.Add(toolbox.PrimaryWidget);
		_toolboxes.Add(toolbox);
		toolbox.SelfActivated += delegate
		{
			btn.IsSelected = true;
		};
		toolbox.SelfDeactivated += delegate
		{
			btn.IsSelected = false;
		};
		btn.Selected += delegate
		{
			toolbox.SelfActive = true;
		};
		btn.Deselected += async delegate
		{
			if (await toolbox.RequestClose())
			{
				toolbox.SelfActive = false;
			}
			else
			{
				toolbox.SelfActive = false;
				if (Sim.PlayerInput.GetSingleSelectedShip()?.Sim == Sim)
				{
					btn.IsSelected = true;
				}
			}
		};
	}

	/// <summary>
	/// Closes any open toolbox submenus, if any.
	/// </summary>
	public bool CloseToolboxSubmenus()
	{
		foreach (IShipToolbox toolbox in _toolboxes)
		{
			if (toolbox.SelfActive && toolbox.CloseSubMenu())
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Closes any toolboxes that are currently open.
	/// </summary>
	/// <returns>Whether there were any open toolboxes to close.</returns>
	public bool CloseOpenToolboxes(bool force = false)
	{
		if (force)
		{
			bool ret = false;
			{
				foreach (IShipToolbox toolbox in _toolboxes)
				{
					if (toolbox.SelfActive)
					{
						ret = true;
						toolbox.SelfActive = false;
					}
				}
				return ret;
			}
		}
		if (_toolboxSelectionManager.SelectedCount > 0)
		{
			_toolboxSelectionManager.ClearSelected();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Adjusts the screen-relative viewing rect, subtracting any areas covered by the UI.
	/// </summary>
	public void AdjustViewingRect(ref Rect viewRect)
	{
		for (int i = 0; i < _toolboxes.Count; i++)
		{
			IShipToolbox toolbox = _toolboxes[i];
			if (toolbox.IsActive)
			{
				toolbox.AdjustViewingRect(ref viewRect);
			}
		}
	}

	/// <summary>
	/// Flashes the cancel button.
	/// </summary>
	public async void FlashCancelButton()
	{
		Game.Gui.PlayErrorSound();
		if (!_isFlashingCancelBtn)
		{
			_isFlashingCancelBtn = true;
			for (int i = 0; i < Rules.ErrorFlashCount; i++)
			{
				_cancelBtn.ImageSprite.CopySpriteFrom(Rules.ErrorFlashSprite);
				await App.Clock.UntilElapsed(Rules.ErrorFlashInterval);
				_cancelBtn.ImageSprite.CopySpriteFrom(Rules.CancelPartSelectionIcon);
				await App.Clock.UntilElapsed(Rules.ErrorFlashInterval);
			}
			_isFlashingCancelBtn = false;
		}
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		bool showCards = true;
		for (int i = 0; i < _toolboxes.Count; i++)
		{
			IShipToolbox toolbox = _toolboxes[i];
			if (!toolbox.ShowShipCardWhenVisible && toolbox.SelfActive && toolbox.RenderSettings.ColorScale.A >= 1f)
			{
				showCards = false;
				break;
			}
		}
		Game.Gui.Minimap.SelfActive = showCards && Game.Gui.Minimap.RenderSettings.ColorScale.A > 0f;
		bool hasShipsToDisplay = ShipsCard.HasShipsToDisplay();
		bool hasPartsToDisplay = PartsCard.HasPartsToDisplay();
		SelfActive = Game.MapDisplayFactor < 1f && (hasShipsToDisplay | hasPartsToDisplay);
		if (!SelfActive)
		{
			_codexBoundsProvider.ScreenRect = Game.Gui.ScaledBoundsProvider.ScreenRect;
			ShipsCard.DirectControlEnabled = false;
			CloseOpenToolboxes();
			return;
		}
		Ship singleShip = Sim.PlayerInput.GetSingleSelectedShip();
		bool showPartsCard = showCards & hasPartsToDisplay;
		bool showShipsCard = (showCards && !showPartsCard) & hasShipsToDisplay;
		bool wasShowingShipsCard = ShipsCard.SelfActive;
		bool wasShowingPartsCard = PartsCard.SelfActive;
		if (wasShowingShipsCard & showPartsCard)
		{
			TransitionActiveOffLeft();
		}
		else if (wasShowingPartsCard & showShipsCard)
		{
			TransitionActiveOffRight();
		}
		ShipsCard.SelfActive = showShipsCard;
		ShipsCard.AutoSize.MinWidth = Mathx.Max(230f, _toolButtonsBox.AutoSize.DesiredScreenWidth - 20f);
		PartsCard.SelfActive = showPartsCard;
		PartsCard.AutoSize.MinWidth = Mathx.Max(230f, _toolButtonsBox.AutoSize.DesiredScreenWidth - 20f);
		bool showShipButtons = hasShipsToDisplay && !hasPartsToDisplay && Sim.PlayerInput.SelectedCommandableShips.Any();
		BuildButton.SelfActive = showShipButtons;
		BuildButton.SelfInputActive = singleShip != null && (singleShip.IsConstructionLegal || (bool)Inputs.Design.ForceBlueprints || Settings.PreferBlueprintMode || BuildToolbox.SelfActive);
		if (BuildButton.SelfActive)
		{
			if (!BuildButton.SelfInputActive)
			{
				if (singleShip == null)
				{
					BuildButton.ToolTips.InputDisabledText = Strings.GetText("Hud/SelectSingleShip");
				}
				else if (!singleShip.IsConstructionLegal)
				{
					BuildButton.ToolTips.InputDisabledText = Sim.Mode.GetConstructionIllegalityText(singleShip).Text;
				}
			}
			bool needsRepairs = !Inputs.Design.ForceBlueprints && singleShip != null && singleShip.NeedsRepairs && singleShip.IsConstructionLegal;
			BuildButton.ImageSprite.SelfActive = !needsRepairs;
			_repairSprite.SelfActive = needsRepairs;
			_constructionInProgressSprite.SelfActive = !BuildButton.IsSelected && singleShip != null && singleShip.OptionalConstructionManager?.HasAnyQueued == true;
		}
		PaintButton.SelfActive = showShipButtons;
		PaintButton.SelfInputActive = singleShip != null;
		CrewButton.SelfActive = showShipButtons;
		CrewButton.SelfInputActive = singleShip != null && (singleShip.Commands.CanExecuteCrewCommandsFromLocalPlayer || singleShip.IsConstructionLegal);
		ResourcesButton.SelfActive = showShipButtons;
		ResourcesButton.SelfInputActive = singleShip != null && (singleShip.Commands.CanExecuteCrewCommandsFromLocalPlayer || singleShip.IsConstructionLegal);
		UpdatingToolboxButtons?.Invoke(showShipButtons);
		_cancelBtn.SelfActive = showPartsCard;
		float desiredBottom = Children.ClientScreenRect.Bottom;
		if (ShipsCard.IsActive)
		{
			desiredBottom = Mathx.Min(desiredBottom, ShipsCard.ScreenRect.Top);
		}
		if (PartsCard.IsActive)
		{
			desiredBottom = Mathx.Min(desiredBottom, PartsCard.ScreenRect.Top);
		}
		for (int j = 0; j < _toolboxes.Count; j++)
		{
			IShipToolbox toolbox2 = _toolboxes[j];
			if (toolbox2.IsActive)
			{
				desiredBottom = Mathx.Min(desiredBottom, toolbox2.PrimaryWidget.ScreenRect.Top);
			}
		}
		Rect r = _toolButtonsBox.ScreenRect;
		r.Y = desiredBottom - _toolButtonsBox.Height;
		_toolButtonsBox.ScreenRect = r;
		Rect codexBounds = Game.Gui.ScaledBoundsProvider.ScreenRect;
		codexBounds.Bottom = r.Top;
		_codexBoundsProvider.ScreenRect = codexBounds;
		if (wasShowingShipsCard & showPartsCard)
		{
			TransitionActiveOnRight();
		}
		else if (wasShowingPartsCard & showShipsCard)
		{
			TransitionActiveOnLeft();
		}
	}

	/// <summary>
	/// Transitions the currently-active widgets off to the right.
	/// </summary>
	private void TransitionActiveOffRight()
	{
		foreach (Widget w in GetActiveWidgetsToTransition())
		{
			w.Animator.TweenColorTo(Color.TransparentWhite, 0.15f, null, forceWidgetRendering: true);
			w.Animator.TweenOffsetTo(new Vector2(150f, 0f), 0.15f, null, forceWidgetRendering: true);
		}
	}

	/// <summary>
	/// Transitions the currently-active widgets off to the left.
	/// </summary>
	private void TransitionActiveOffLeft()
	{
		foreach (Widget w in GetActiveWidgetsToTransition())
		{
			w.Animator.TweenColorTo(Color.TransparentWhite, 0.15f, null, forceWidgetRendering: true);
			w.Animator.TweenOffsetTo(new Vector2(-150f, 0f), 0.15f, null, forceWidgetRendering: true);
		}
	}

	/// <summary>
	/// Transitions the currently-active widgets on to the right.
	/// </summary>
	private void TransitionActiveOnRight()
	{
		foreach (Widget w in GetActiveWidgetsToTransition())
		{
			w.Animator.TweenColorFrom(Color.TransparentWhite, 0.15f);
			w.Animator.TweenOffsetFrom(new Vector2(150f, 0f), 0.15f);
		}
	}

	/// <summary>
	/// Transitions the currently-active widgets on to the left.
	/// </summary>
	private void TransitionActiveOnLeft()
	{
		foreach (Widget w in GetActiveWidgetsToTransition())
		{
			w.Animator.TweenColorFrom(Color.TransparentWhite, 0.15f);
			w.Animator.TweenOffsetFrom(new Vector2(-150f, 0f), 0.15f);
		}
	}

	/// <summary>
	/// Gets the currently-active widgets that should be tweened.
	/// </summary>
	private IEnumerable<Widget> GetActiveWidgetsToTransition()
	{
		if (ShipsCard.SelfActive)
		{
			yield return ShipsCard;
		}
		if (PartsCard.SelfActive)
		{
			yield return PartsCard;
		}
		foreach (Widget w in _toolButtonsBox.Children)
		{
			if (w.SelfActive)
			{
				yield return w;
			}
		}
	}

	/// <summary>
	/// Called when the player clicks the cancel button.
	/// </summary>
	private void OnCancelClicked(object? sender, EventArgs e)
	{
		Sim.PlayerInput.ClearSelectedParts();
	}

	/// <summary>
	/// Called when a toolbox has been opened.
	/// </summary>
	private void OnToolboxOpened(object? sender, EventArgs e)
	{
		Game.Gui.StateSelectionManager.ClearSelected();
		ToolboxOpened?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Called when a toolbox has been closed.
	/// </summary>
	private void OnToolboxClosed(object? sender, EventArgs e)
	{
		ToolboxClosed?.Invoke(this, EventArgs.Empty);
	}
}
