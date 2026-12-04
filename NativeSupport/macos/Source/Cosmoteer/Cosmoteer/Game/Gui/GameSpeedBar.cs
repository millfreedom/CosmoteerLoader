using System;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics.RenderTrees;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Contains controls that allow the player to adjust the game speed.
/// </summary>
internal class GameSpeedBar : LayoutBox
{
	private readonly ImageButton _pauseBtn;

	private readonly ImageButton _unpauseBtn;

	private readonly ImageButton _decreaseSpeedBtn;

	private readonly Label _speedLbl;

	private readonly ImageButton _increaseSpeedBtn;

	/// <summary>
	/// Gets the GameRoot that owns this GameSpeedBar.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the array of game speeds that can be chosen by the player.
	/// </summary>
	public GameSpeed[] Speeds => Sim.Rules.GameSpeeds;

	/// <summary>
	/// Creates the GameSpeedBar.
	/// </summary>
	public GameSpeedBar(GameRoot game, GameGui gameGui)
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
		ToolTipDisplay = gameGui.ToolTipBelow;
		AnchorRect = AnchorPresets.TopCenter;
		Y = 10f;
		Height = 28f;
		AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		AutoSize.Anchor = new Vector2(0.5f, 0f);
		NineSlice.Flags = NineSliceFlags.All;
		NineSlice.ProvidedRectPadding -= new Borders(34f, 1f, 1f, 1f);
		NineSlice.Bleed -= new Borders(33f, 0f, 0f, 0f);
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		Children.WidgetPadding = new Vector2(5f);
		Children.ClipChildren = false;
		RenderSettings.PerformanceMode = RenderPerformanceMode.Static;
		_pauseBtn = new ImageButton(gameGui.Rules.PauseSprite);
		_pauseBtn.Width = Height;
		_pauseBtn.ToolTips.TextProvider = Strings.KeyString("Hud/PauseTip");
		_pauseBtn.Hotkey = Inputs.Game.PauseToggle;
		_pauseBtn.Clicked += OnPauseClicked;
		AddChild(_pauseBtn);
		_unpauseBtn = new ImageButton(gameGui.Rules.UnpauseSprite);
		_unpauseBtn.SelfActive = false;
		_unpauseBtn.Width = Height;
		_unpauseBtn.ToolTips.TextProvider = Strings.KeyString("Hud/UnpauseTip");
		_unpauseBtn.Hotkey = Inputs.Game.PauseToggle;
		_unpauseBtn.Clicked += OnPauseClicked;
		AddChild(_unpauseBtn);
		_decreaseSpeedBtn = new ImageButton(gameGui.Rules.DecreaseSpeedSprite);
		_decreaseSpeedBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_decreaseSpeedBtn.Width = Height;
		_decreaseSpeedBtn.ToolTips.TextProvider = Strings.KeyString("Hud/DecreaseSpeedTip");
		_decreaseSpeedBtn.Hotkey = Inputs.Game.DecreaseSpeed;
		_decreaseSpeedBtn.Clicked += OnDecreaseSpeedClicked;
		AddChild(_decreaseSpeedBtn);
		_speedLbl = new Label();
		_speedLbl.Width = 42f;
		_speedLbl.Text = "1x";
		AddChild(_speedLbl);
		_increaseSpeedBtn = new ImageButton(gameGui.Rules.IncreaseSpeedSprite);
		_increaseSpeedBtn.CopySettingsFrom(WidgetRules.Instance.SquareButton);
		_increaseSpeedBtn.Width = Height;
		_increaseSpeedBtn.ToolTips.TextProvider = Strings.KeyString("Hud/IncreaseSpeedTip");
		_increaseSpeedBtn.Hotkey = Inputs.Game.IncreaseSpeed;
		_increaseSpeedBtn.Clicked += OnIncreaseSpeedClicked;
		AddChild(_increaseSpeedBtn);
		Components.Add(WidgetFader.ShowWhenMapHidden(game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		this.BeforeDrawWhileActive(OnUpdatingUIState);
	}

	/// <summary>
	/// Toggles whether the game is paused.
	/// </summary>
	public void TogglePaused()
	{
		Game.NetManager.EnqueueInput(new MPSetPausedInput(!Sim.IsPaused.Displayed));
	}

	/// <summary>
	/// Increases the game speed if it is not already at max speed.
	/// </summary>
	public void IncreaseSpeed()
	{
		int curIndex = Array.BinarySearch(Speeds, new GameSpeed(Sim.ClockScale.Displayed));
		if (curIndex < 0)
		{
			curIndex = ~curIndex - 1;
		}
		if (curIndex < Speeds.Length - 1)
		{
			Game.NetManager.EnqueueInput(new MPSetClockScaleInput(Speeds[curIndex + 1].Speed));
		}
	}

	/// <summary>
	/// Decreases the game speed if it is not already at min speed.
	/// </summary>
	public void DecreaseSpeed()
	{
		int curIndex = Array.BinarySearch(Speeds, new GameSpeed(Sim.ClockScale.Displayed));
		if (curIndex < 0)
		{
			curIndex = ~curIndex;
		}
		if (curIndex > 0)
		{
			Game.NetManager.EnqueueInput(new MPSetClockScaleInput(Speeds[curIndex - 1].Speed));
		}
	}

	/// <summary>
	/// Called when the pause button is clicked.
	/// </summary>
	private void OnPauseClicked(object? sender, EventArgs e)
	{
		TogglePaused();
	}

	/// <summary>
	/// Called when the decrease speed button is clicked.
	/// </summary>
	private void OnDecreaseSpeedClicked(object? sender, EventArgs e)
	{
		DecreaseSpeed();
	}

	/// <summary>
	/// Called when the increase speed button is clicked.
	/// </summary>
	private void OnIncreaseSpeedClicked(object? sender, EventArgs e)
	{
		IncreaseSpeed();
	}

	/// <summary>
	/// Called when the UI state should be updated.
	/// </summary>
	private void OnUpdatingUIState(object? sender, EventArgs e)
	{
		_pauseBtn.SelfActive = !Sim.IsPaused.Displayed;
		_unpauseBtn.SelfActive = Sim.IsPaused.Displayed;
		_decreaseSpeedBtn.SelfInputActive = Sim.ClockScale.Displayed > Speeds[0].Speed;
		_decreaseSpeedBtn.ImageSprite.Shader = (_decreaseSpeedBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		_increaseSpeedBtn.SelfInputActive = Sim.ClockScale.Displayed < Speeds[^1].Speed;
		_increaseSpeedBtn.ImageSprite.Shader = (_increaseSpeedBtn.SelfInputActive ? null : WidgetRules.Instance.DisabledIconShader);
		if (GameApp.IsDeveloperMode && !_decreaseSpeedBtn.SelfInputActive && _decreaseSpeedBtn.Hotkey.WasPressed)
		{
			Game.NetManager.EnqueueInput(new MPSetClockScaleInput(0.01f));
		}
		if (Speeds.TryFind((GameSpeed sc) => sc.Speed.Equals(Sim.ClockScale.Displayed), out var curChoice))
		{
			_speedLbl.TextProvider = curChoice.NameKey;
			return;
		}
		_speedLbl.TextProvider = null;
		_speedLbl.Text = Sim.ClockScale.Displayed.ToString(".00");
	}
}
