using System;
using Cosmoteer.Gui;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;
using JetBrains.Profiler.Api;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A user interface that assists with FPS benchmarks.
/// </summary>
internal class BenchmarkHelper : QuickWindowBox
{
	/// <summary>
	/// Stores the savable configuration for the benchmark helper.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class ConfigState
	{
		[Serialize(Optional = true)]
		public Time Duration = 10f;

		[Serialize(Optional = true)]
		public bool GoWhenUnpaused;

		[Serialize(Optional = true)]
		public bool FullThrottle;
	}

	private readonly RealTimeClock _clock = new RealTimeClock();

	private readonly GameRoot _game;

	private bool _isRunning;

	private Time _time;

	private int _totalFrames;

	private int _totalTicks;

	/// <summary>
	/// Gets the current savable configuration state for the benchmark helper.
	/// </summary>
	public ConfigState Config
	{
		get
		{
			GameRoot game = _game;
			return game.BenchmarkHelperConfig ?? (game.BenchmarkHelperConfig = new ConfigState());
		}
	}

	/// <summary>
	/// Creates a new BenchmarkHelper.
	/// </summary>
	public BenchmarkHelper(GameRoot game, GameGui gui)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TitleText = "Benchmark Helper";
		BoundsProvider = gui.RootWidget;
		Children.BorderPadding = new Borders(5f);
		Children.WidgetPadding = new Vector2(5f, 5f);
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnEditorGui));
		BeforeFrameDraw += OnFrame;
		game.SwitchingSimulation += OnSwitchingSimulation;
		game.SwitchedSimulation += OnSwitchedSimulation;
		if (game.Sim != null)
		{
			OnSwitchedSimulation(null, null);
		}
		WidgetRules.AddDialogTweens(this);
		game.MapShown += OnCloseClicked;
	}

	/// <summary>
	/// Starts the benchmarking.
	/// </summary>
	private void Start()
	{
		_time = 0f;
		_totalFrames = 0;
		_totalTicks = 0;
		_isRunning = true;
		if (Config.FullThrottle && _game.DebugTools != null)
		{
			_game.DebugTools.FullThrottle = true;
		}
		MeasureProfiler.StartCollectingData();
	}

	/// <summary>
	/// Stops the benchmarking.
	/// </summary>
	private void Stop()
	{
		_isRunning = false;
		if (Config.FullThrottle && _game.DebugTools != null)
		{
			_game.DebugTools.FullThrottle = false;
		}
		MeasureProfiler.StopCollectingData();
		MeasureProfiler.SaveData("Benchmark Helper");
	}

	/// <summary>
	/// Called continuously to generate the camera helper GUI.
	/// </summary>
	private void OnEditorGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		gui.Label($"Time: {_time:.00}", QuickWidgetModifiers.TextAlignLeft);
		gui.Label($"Frames: {_totalFrames}", QuickWidgetModifiers.TextAlignLeft);
		gui.Label($"FPS: {_totalFrames / _time:.0}", QuickWidgetModifiers.TextAlignLeft);
		gui.Label($"Ticks: {_totalTicks}", QuickWidgetModifiers.TextAlignLeft);
		gui.Label($"TPS: {_totalTicks / _time:.0}", QuickWidgetModifiers.TextAlignLeft);
		using (gui.InlineLabelLayout("Duration"))
		{
			Config.Duration = gui.DoubleEditField(Config.Duration);
		}
		gui.ToggleButton(ToggleButton.Style.Check, "Go When Unpaused", ref Config.GoWhenUnpaused);
		if (_game.DebugTools != null)
		{
			gui.ToggleButton(ToggleButton.Style.Check, "Run Full Throttle", ref Config.FullThrottle);
		}
		if (!_isRunning)
		{
			bool canGo = Config.Duration > 0f;
			if (gui.Button("GO", QuickWidgetModifiers.Height(50f), canGo ? null : QuickWidgetModifiers.InputDisabled))
			{
				Start();
			}
		}
		else if (gui.Button("STOP", QuickWidgetModifiers.Height(50f)))
		{
			Stop();
		}
	}

	/// <summary>
	/// Called when the simulation is about to be switched.
	/// </summary>
	private void OnSwitchingSimulation(object? sender, EventArgs e)
	{
		if (_game.Sim != null)
		{
			_game.Sim.Unpaused -= OnUnpaused;
		}
	}

	/// <summary>
	/// Called when the simulation has been switched.
	/// </summary>
	private void OnSwitchedSimulation(object? sender, EventArgs? e)
	{
		_game.Sim.Unpaused += OnUnpaused;
		_game.Sim.AfterFixedUpdate += OnFixedUpdate;
	}

	/// <summary>
	/// Called when the simulation has been unpaused.
	/// </summary>
	private void OnUnpaused(object? sender, EventArgs e)
	{
		if (Config.GoWhenUnpaused)
		{
			Start();
		}
	}

	/// <summary>
	/// Called every frame to update the frame count.
	/// </summary>
	private void OnFrame(object? sender, EventArgs e)
	{
		_clock.AdvanceRealTime();
		if (_isRunning)
		{
			_totalFrames++;
			_time += _clock.DeltaTime;
			if (_time > Config.Duration)
			{
				Stop();
				SelfActive = true;
			}
		}
	}

	/// <summary>
	/// Called every fixed update to increment the tick count.
	/// </summary>
	private void OnFixedUpdate(object? sender, FixedUpdateEventArgs e)
	{
		if (_isRunning)
		{
			_totalTicks++;
		}
	}
}
