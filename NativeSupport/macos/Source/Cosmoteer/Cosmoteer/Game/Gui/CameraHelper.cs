using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Quick;
using Halfling.Gui.Quick.Components;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// A user interface that assists with simple camera movements.
/// </summary>
internal class CameraHelper : QuickWindowBox
{
	/// <summary>
	/// Stores the savable configuration for the camera helper.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class ConfigState
	{
		[Serialize(Optional = true)]
		public CameraMode Mode;

		[Serialize(Optional = true)]
		public CameraTransform? Start;

		[Serialize(Optional = true)]
		public CameraTransform? End;

		[Serialize(Optional = true)]
		public Time Delay = 0f;

		[Serialize(Optional = true)]
		public Time Duration = 1f;

		[Serialize(Optional = true)]
		public Time ToggleInteriorDelay = 0f;

		[Serialize(Optional = true)]
		public TweenMode TweenMode;

		[Serialize(Optional = true, ReadContentOnly = true)]
		public List<ObjectID> FramedShipIDs = new List<ObjectID>();

		[Serialize(Optional = true)]
		public float Buffer = 10f;

		[Serialize(Optional = true)]
		public float PanSpeed = 3f;

		[Serialize(Optional = true)]
		public float ZoomSpeed = 3f;

		[Serialize(Optional = true)]
		public bool GoWhenUnpaused;
	}

	/// <summary>
	/// Specifies which camera helper mode to use.
	/// </summary>
	public enum CameraMode
	{
		PanAndZoom,
		FrameShips
	}

	/// <summary>
	/// Stores the location, rotation, and zoom for a camera keyframe.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public struct CameraTransform
	{
		[Serialize]
		public Vector2 Location;

		[Serialize]
		public Direction Rotation;

		[Serialize]
		public float UniformScale;
	}

	/// <summary>
	/// Specifies how the camera transform should be tweened.
	/// </summary>
	public enum TweenMode
	{
		Linear,
		EaseIn,
		EaseOut,
		EaseInOut
	}

	private readonly GameRoot _game;

	private Time? _startTime;

	/// <summary>
	/// Gets the current savable configuration state for the camera helper.
	/// </summary>
	public ConfigState Config
	{
		get
		{
			GameRoot game = _game;
			return game.CameraHelperConfig ?? (game.CameraHelperConfig = new ConfigState());
		}
	}

	/// <summary>
	/// Creates a new CameraHelper.
	/// </summary>
	public CameraHelper(GameRoot game, GameGui gui)
		: base(null)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		_game = game;
		TitleText = "Camera Helper";
		BoundsProvider = gui.RootWidget;
		Children.BorderPadding = new Borders(5f);
		Children.WidgetPadding = new Vector2(5f, 5f);
		QuickWidgetManager quickWidgetManager = QuickWidgetManager;
		quickWidgetManager.Callback = (QuickGuiCallback)Delegate.Combine(quickWidgetManager.Callback, new QuickGuiCallback(OnEditorGui));
		BeforeFrameDraw += OnUpdateCamera;
		game.SwitchingSimulation += OnSwitchingSimulation;
		game.SwitchedSimulation += OnSwitchedSimulation;
		if (game.Sim != null)
		{
			OnSwitchedSimulation(null, null);
		}
		WidgetRules.AddDialogTweens(this);
		game.MapShown += OnCloseClicked;
		game.EventHub.ShipSplit += OnShipSplit;
	}

	/// <summary>
	/// Called continuously to generate the camera helper GUI.
	/// </summary>
	private void OnEditorGui(QuickGui gui)
	{
		gui.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		using (gui.InlineLabelLayout("Mode"))
		{
			gui.EnumDropList(ref Config.Mode, _GetModeName);
		}
		gui.MenuSeparator();
		switch (Config.Mode)
		{
		case CameraMode.PanAndZoom:
			OnEditorGuiPanAndZoom(gui);
			break;
		case CameraMode.FrameShips:
			OnEditorGuiFrameShips(gui);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		gui.MenuSeparator();
		gui.ToggleButton(ToggleButton.Style.Check, "Go When Unpaused", ref Config.GoWhenUnpaused);
		if (!_startTime.HasValue)
		{
			if (gui.Button("GO", QuickWidgetModifiers.Height(50f), CanGo() ? null : QuickWidgetModifiers.InputDisabled))
			{
				_startTime = App.Clock.Time;
			}
		}
		else if (gui.Button("STOP", QuickWidgetModifiers.Height(50f)))
		{
			_startTime = null;
		}
		static string _GetModeName(CameraMode mode)
		{
			return mode switch
			{
				CameraMode.PanAndZoom => "Pan & Zoom", 
				CameraMode.FrameShips => "Frame Ships", 
				_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
			};
		}
	}

	/// <summary>
	/// Called when Pan and Zoom mode is selected to continuously update the editor GUI.
	/// </summary>
	private void OnEditorGuiPanAndZoom(QuickGui gui)
	{
		_DoCameraTransform("Start: ", ref Config.Start);
		_DoCameraTransform("End: ", ref Config.End);
		using (gui.InlineLabelLayout("Delay:"))
		{
			Config.Delay = gui.DoubleEditField(Config.Delay);
		}
		using (gui.InlineLabelLayout("Duration:"))
		{
			Config.Duration = gui.DoubleEditField(Config.Duration);
		}
		using (gui.InlineLabelLayout("Toggle Interiors At:"))
		{
			Config.ToggleInteriorDelay = gui.DoubleEditField(Config.ToggleInteriorDelay);
		}
		using (gui.InlineLabelLayout("Tween:"))
		{
			gui.EnumDropList(ref Config.TweenMode, _GetTweenModeName);
		}
		void _DoCameraTransform(string prefix, ref CameraTransform? ct)
		{
			using (gui.LayoutRegion(null, QuickWidgetModifiers.MinAutoHeight(28f)))
			{
				string text = ((!ct.HasValue) ? (prefix + "Not Set") : (prefix + $"X={ct.Value.Location.X:.0}, Y={ct.Value.Location.Y:.0}, R={ct.Value.Rotation:0}°, Z={ct.Value.UniformScale:.0}"));
				if (gui.Button("View", QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.Width(75f), (!ct.HasValue) ? QuickWidgetModifiers.InputDisabled : null))
				{
					_game.Sim.Camera.Location = ct.Value.Location;
					_game.Sim.Camera.Rotation = ct.Value.Rotation;
					_game.Sim.Camera.UniformScale = ct.Value.UniformScale;
					_game.Sim.Camera.ViewController.FRTargetRotation = _game.Sim.Camera.Rotation;
					_game.Sim.Camera.ViewController.FRTargetZoomScale = _game.Sim.Camera.UniformScale;
				}
				if (gui.Button("Set", QuickWidgetModifiers.Dock(DockMode.Right), QuickWidgetModifiers.Width(75f)))
				{
					ct = new CameraTransform
					{
						Location = _game.Sim.Camera.Location,
						Rotation = _game.Sim.Camera.Rotation,
						UniformScale = _game.Sim.Camera.UniformScale
					};
				}
				gui.Label(text, QuickWidgetModifiers.TextAlignLeft, QuickWidgetModifiers.WrapText, QuickWidgetModifiers.Dock(DockMode.Top), QuickWidgetModifiers.AutoHeight);
			}
		}
		static string _GetTweenModeName(TweenMode mode)
		{
			return mode switch
			{
				TweenMode.Linear => "Linear", 
				TweenMode.EaseIn => "Ease In", 
				TweenMode.EaseOut => "Ease Out", 
				TweenMode.EaseInOut => "Ease In/Out", 
				_ => throw new ArgumentOutOfRangeException("mode", mode, null), 
			};
		}
	}

	/// <summary>
	/// Called when Frame Ships mode is selected to continuously update the editor GUI.
	/// </summary>
	private void OnEditorGuiFrameShips(QuickGui gui)
	{
		using (gui.InlineLabelLayout($"Framed Ships: {Config.FramedShipIDs.Count}"))
		{
			if (gui.Button(Strings.GetText("Frame Selected Ships")))
			{
				Config.FramedShipIDs.Clear();
				Config.FramedShipIDs.AddRange(_game.Sim.PlayerInput.SelectedShips.Select((Ship s) => s.UniqueID));
			}
		}
		using (gui.InlineLabelLayout("Buffer (Meters)"))
		{
			Config.Buffer = gui.SingleEditField(Config.Buffer);
		}
		using (gui.InlineLabelLayout("Pan Speed"))
		{
			Config.PanSpeed = gui.SingleEditField(Config.PanSpeed);
		}
		using (gui.InlineLabelLayout("Zoom Speed"))
		{
			Config.ZoomSpeed = gui.SingleEditField(Config.ZoomSpeed);
		}
	}

	/// <summary>
	/// Called every frame to update the game camera.
	/// </summary>
	private void OnUpdateCamera(object? sender, EventArgs e)
	{
		switch (Config.Mode)
		{
		case CameraMode.PanAndZoom:
			OnPanAndZoom();
			break;
		case CameraMode.FrameShips:
			OnFrameShips();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Called every frame while in Pan and Zoom mode to update the camera.
	/// </summary>
	private void OnPanAndZoom()
	{
		if (!_startTime.HasValue)
		{
			return;
		}
		if (Config.ToggleInteriorDelay > 0f)
		{
			Time toggleTime = _startTime.Value + Config.ToggleInteriorDelay;
			if (App.Clock.Time >= toggleTime && App.Clock.Time - App.Clock.DeltaTime < toggleTime)
			{
				Settings.ShowInteriors = !Settings.ShowInteriors;
			}
		}
		if (Config.Start.HasValue && Config.End.HasValue)
		{
			float t = Mathx.InverseLerp(_startTime.Value, _startTime.Value + Config.Duration, App.Clock.Time - Config.Delay);
			CameraNode cam = _game.Sim.Camera;
			cam.ViewController.ClearFocus(clearFramesOfReferenceAndRotation: true);
			switch (Config.TweenMode)
			{
			case TweenMode.Linear:
			{
				CameraTransform value = Config.Start.Value;
				ref Vector2 location4 = ref value.Location;
				CameraTransform value2 = Config.End.Value;
				cam.Location = Vector2.Lerp(in location4, in value2.Location, t);
				cam.Rotation = Direction.Lerp(Config.Start.Value.Rotation, Config.End.Value.Rotation, t);
				cam.UniformScale = Mathx.Lerp(Config.Start.Value.UniformScale, Config.End.Value.UniformScale, t);
				break;
			}
			case TweenMode.EaseIn:
			{
				CameraTransform value = Config.Start.Value;
				ref Vector2 location3 = ref value.Location;
				CameraTransform value2 = Config.End.Value;
				cam.Location = Vector2.EaseIn(in location3, in value2.Location, t);
				cam.Rotation = Direction.EaseIn(Config.Start.Value.Rotation, Config.End.Value.Rotation, t);
				cam.UniformScale = Mathx.EaseIn(Config.Start.Value.UniformScale, Config.End.Value.UniformScale, t);
				break;
			}
			case TweenMode.EaseOut:
			{
				CameraTransform value = Config.Start.Value;
				ref Vector2 location2 = ref value.Location;
				CameraTransform value2 = Config.End.Value;
				cam.Location = Vector2.EaseOut(in location2, in value2.Location, t);
				cam.Rotation = Direction.EaseOut(Config.Start.Value.Rotation, Config.End.Value.Rotation, t);
				cam.UniformScale = Mathx.EaseOut(Config.Start.Value.UniformScale, Config.End.Value.UniformScale, t);
				break;
			}
			case TweenMode.EaseInOut:
			{
				CameraTransform value = Config.Start.Value;
				ref Vector2 location = ref value.Location;
				CameraTransform value2 = Config.End.Value;
				cam.Location = Vector2.EaseInOut(in location, in value2.Location, t);
				cam.Rotation = Direction.EaseInOut(Config.Start.Value.Rotation, Config.End.Value.Rotation, t);
				cam.UniformScale = Mathx.EaseInOut(Config.Start.Value.UniformScale, Config.End.Value.UniformScale, t);
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
			cam.ViewController.FRTargetRotation = cam.Rotation;
			cam.ViewController.FRTargetZoomScale = cam.UniformScale;
			if (t >= 1f)
			{
				_startTime = null;
			}
		}
	}

	/// <summary>
	/// Called every frame while in Frame Ships mode to update the camera.
	/// </summary>
	private void OnFrameShips()
	{
		bool hasSignificant = Config.FramedShipIDs.Any((ObjectID id2) => _game.Sim[id2] is Ship ship2 && ship2.IsSignificant);
		Config.FramedShipIDs.RemoveAll((ObjectID id2) => !(_game.Sim[id2] is Ship ship2) || (hasSignificant && !ship2.IsSignificant));
		if (!_startTime.HasValue || Config.FramedShipIDs.Count == 0)
		{
			return;
		}
		Rect boundingRect = default;
		foreach (ObjectID id in Config.FramedShipIDs)
		{
			Ship ship = (Ship)_game.Sim[id];
			Range<float> horizontalExtents = ship.Parts.GetWorldConvexHullExtents(new Vector2(1f, 0f));
			Range<float> verticalExtents = ship.Parts.GetWorldConvexHullExtents(new Vector2(0f, 1f));
			Rect shipBounds = Rect.FromEdges(horizontalExtents.Min, verticalExtents.Min, horizontalExtents.Max, verticalExtents.Max);
			boundingRect = ((!(boundingRect == default(Rect))) ? Rect.BoundRects(in boundingRect, in shipBounds) : shipBounds);
		}
		boundingRect = boundingRect.Inflate(Config.Buffer);
		_game.Sim.Camera.ViewController.ClearFocus(clearFramesOfReferenceAndRotation: true);
		_game.Sim.Camera.ViewController.FRLocation = Vector2.Lerp(_game.Sim.Camera.ViewController.FRLocation, boundingRect.Center, Config.PanSpeed * (float)App.Clock.DeltaTime);
		_game.Sim.Camera.ViewController.FRZoomScale = Mathx.Lerp(_game.Sim.Camera.ViewController.FRZoomScale, _game.Sim.Camera.ViewController.GetZoomToFitFRScale(boundingRect.Size), Config.ZoomSpeed * (float)App.Clock.DeltaTime);
		_game.Sim.Camera.ViewController.FRTargetZoomScale = _game.Sim.Camera.ViewController.FRZoomScale;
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
	}

	/// <summary>
	/// Called when the simulation has been unpaused.
	/// </summary>
	private void OnUnpaused(object? sender, EventArgs e)
	{
		if (Config.GoWhenUnpaused && CanGo())
		{
			_startTime = App.Clock.Time;
		}
	}

	/// <summary>
	/// Returns whether it is currently possible to start the camera helper.
	/// </summary>
	private bool CanGo()
	{
		return Config.Mode switch
		{
			CameraMode.PanAndZoom => Config.Start.HasValue && Config.End.HasValue && Config.Duration > 0f, 
			CameraMode.FrameShips => Config.FramedShipIDs.Count > 0, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Called when a ship splits into multiple ships.
	/// </summary>
	private void OnShipSplit(object? sender, ShipSplitEventArgs e)
	{
		if (!Config.FramedShipIDs.Contains(e.OldShip.UniqueID))
		{
			return;
		}
		foreach (Ship newShip in e.NewShips)
		{
			if (!e.OldShip.IsSignificant || newShip.IsSignificant)
			{
				Config.FramedShipIDs.Add(newShip.UniqueID);
			}
		}
	}
}
