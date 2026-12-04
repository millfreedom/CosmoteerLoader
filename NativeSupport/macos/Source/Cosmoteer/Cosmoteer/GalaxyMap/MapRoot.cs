using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Backgrounds;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.GalaxyMap;

/// <summary>
/// The scene that displays the galaxy map and lets the player choose warp destinations.
/// </summary>
internal class MapRoot : SceneRoot, IBackgroundScene, IViewControllerScene, IGenericSerializable
{
	/// <summary>
	/// Gets the rules for the galaxy map.
	/// </summary>
	[Editable]
	public MapRules Rules => GameApp.Rules.GalaxyMap;

	/// <summary>
	/// Gets the GameRoot that owns this MapRoot.
	/// </summary>
	[Editable]
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the camera viewport.
	/// </summary>
	public SceneViewport Viewport { get; }

	/// <summary>
	/// Gets the BackgroundRenderer used to render the galaxy map background.
	/// </summary>
	public BackgroundRenderer Background { get; }

	/// <summary>
	/// Gets the camera that renders the galaxy map.
	/// </summary>
	public SceneCamera Camera { get; }

	/// <summary>
	/// Gets the ViewController that controls the location and zoom of the map camera.
	/// </summary>
	public ViewController ViewController { get; }

	/// <summary>
	/// Gets the nodes to which the player can travel.
	/// </summary>
	public MapNodeManager Nodes { get; }

	/// <summary>
	/// Gets the location in the game world of the mouse cursor.
	/// </summary>
	public Vector2 WorldMouseLoc { get; private set; }

	/// <summary>
	/// Gets the world-relative rectangle that the player can currently view.
	/// </summary>
	public RotRect WorldViewRect { get; private set; }

	/// <summary>
	/// Gets the factor to convert from pixel space to world space.
	/// </summary>
	public float PixelToWorldScale => Viewport.TransformScreenOffsetToWorld(new Vector2(1f, 0f)).Length;

	/// <summary>
	/// Gets or sets the opacity of the background dimming overlay.
	/// </summary>
	float IBackgroundScene.BackgroundDimOpacity => 0f;

	/// <summary>
	/// Gets the node to which the scene camera is attached.
	/// </summary>
	SceneNode IBackgroundScene.CameraNode => Camera.Node;

	/// <summary>
	/// Gets the minimum scale of the camera.
	/// </summary>
	float IBackgroundScene.MinCameraScale => Rules.Camera.MinScale;

	/// <summary>
	/// Gets whether the game is currently rendering the miniview as opposed to the main view.
	/// </summary>
	bool IBackgroundScene.IsRenderingMiniview => false;

	/// <summary>
	/// Gets the volume at which the zoom sound should be played.
	/// </summary>
	float IViewControllerScene.ZoomSoundVolume => Game.MapDisplayFactor;

	/// <summary>
	/// Creates a new MapRoot object.
	/// </summary>
	/// <param name="bgSeed">The seed used to procedurally generate the map background.</param>
	public MapRoot(GameRoot game, ulong? bgSeed)
		: base("MapRoot")
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		SceneNode camNode = new SceneNode("Camera")
		{
			Parent = this
		};
		Camera = new SceneCamera();
		camNode.Components.Add(Camera);
		camNode.Components.Add(ViewController = new ViewController(this, Rules.Camera));
		Viewport = new SceneViewport();
		Viewport.ClearColor = null;
		Viewport.ClearDepth = null;
		Viewport.ClearStencil = null;
		Viewport.AspectMode = AspectMode.AdjustY;
		Viewport.ForcePixelOrthographicLens = true;
		Viewport.PixelOrthographicFactor = Rules.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		Viewport.Camera = Camera;
		Viewport.AfterDraw += OnAfterDrawViewport;
		Background = new BackgroundRenderer(this, GameApp.Rules.Game.Backgrounds.GetStyleByID(Rules.BackgroundStyleID), bgSeed ?? App.Rand.UInt64(), 0);
		Components.Add(Background);
		Nodes = new MapNodeManager(this);
		Components.Add(new FactionBordersRenderer(Nodes));
	}

	/// <summary>
	/// Creates a new MapRoot from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	private MapRoot(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<GameRoot>(), reader.ReadOptionalFromPath<ulong?>("BackgroundSeed", null))
	{
		using SerialState state = SerialState.BeginOperation();
		state.SetCustomObject(this);
		Nodes.ReadFrom(reader.GetReaderForPath("Nodes"));
	}

	/// <summary>
	/// Generates the integrity hash for the galaxy map.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Nodes.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called by the GameRoot to handle player input.
	/// </summary>
	public void Input(bool allowWorldInput)
	{
		WorldMouseLoc = Viewport.TransformScreenPointToWorld(App.Mouse.Location);
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = false;
		}
		Viewport.Input();
		Game.Mode.InputMap();
		WorldMouseLoc = Viewport.TransformScreenPointToWorld(App.Mouse.Location);
		WorldViewRect = Viewport.GetWorldViewRect();
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = true;
		}
		if (!Game.IsDoingNodeJump && Inputs.View.FocusSelected.WasPressed)
		{
			ViewController.FocusOn(Game.CurrentMapNode, append: false, playSound: true, cancelOnArrival: true);
		}
	}

	/// <summary>
	/// Called by the GameRoot to update the simulation logic.
	/// </summary>
	public override void Update()
	{
		base.Update();
		WorldMouseLoc = Viewport.TransformScreenPointToWorld(App.Mouse.Location);
	}

	/// <summary>
	/// Called by the gameRoot to render the simulation to the screen.
	/// </summary>
	public void Draw(bool allowWorldInput, float zoomScale = 1f)
	{
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = false;
		}
		Viewport.PixelOrthographicFactor = Rules.Camera.PixelOrthographicFactor / GuiRoot.GlobalUIScale;
		float prevZoomScale = ViewController.FRZoomScale;
		ViewController.FRZoomScale *= zoomScale;
		Viewport.Draw();
		ViewController.UpdateZoomSound();
		ViewController.FRZoomScale = prevZoomScale;
		if (!allowWorldInput)
		{
			Inputs.WorldMouseInputEnabled = true;
		}
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("BackgroundSeed", Background.Key.Seed);
		Nodes.WriteTo(writer.GetWriterForPath("Nodes"));
	}

	/// <summary>
	/// Clamps the specified world-relative view location to within reasonable boundaries.
	/// </summary>
	Vector2 IViewControllerScene.ClampWorldViewLoc(Vector2 worldLoc)
	{
		return Nodes.Bounds.ClampPoint(in worldLoc);
	}

	/// <summary>
	/// Returns the total cost to jump the specified ships to the specified destination node.
	/// </summary>
	/// <param name="canAfford">True if all of the specified ships have enough fuel to make the jump.</param>
	/// <param name="fuelCostPerShip">If specified, will be filled with the cost to jump each individual ship.</param>
	public int GetTotalFtlJumpFuelCost(IEnumerable<Ship> ships, MapNode destNode, out bool canAfford, out float totalDistance, Dictionary<Ship, int>? fuelCostPerShip = null)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		if (destNode == null)
		{
			throw new ArgumentNullException("destNode");
		}
		using TempList<MapNode> path = TempList<MapNode>.Alloc();
		Game.Map.Nodes.FindPathTo(destNode, path, requireJumpable: true);
		totalDistance = 0f;
		for (int i = 0; i < path.Count - 1; i++)
		{
			totalDistance += path[i].Location.DistanceTo(path[i + 1].Location);
		}
		int total = 0;
		canAfford = true;
		foreach (Ship ship in ships)
		{
			if (ship.Ftl.HasFtlDrives)
			{
				int fuel = ship.Ftl.GetTotalFtlMapJumpFuelCost(path);
				total += fuel;
				fuelCostPerShip?.Add(ship, fuel);
				if (fuel > ship.Ftl.GetTotalFuel())
				{
					canAfford = false;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the total cost to jump the specified ships the specified distance across the galaxy map.
	/// </summary>
	/// <param name="canAfford">True if all of the specified ships have enough fuel to make the jump.</param>
	/// <param name="fuelCostPerShip">If specified, will be filled with the cost to jump each individual ship.</param>
	public int GetTotalFtlJumpFuelCost(IEnumerable<Ship> ships, float mapDistance, out bool canAfford, Dictionary<Ship, int>? fuelCostPerShip = null)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		int total = 0;
		canAfford = true;
		foreach (Ship ship in ships)
		{
			if (ship.Ftl.HasFtlDrives)
			{
				int fuel = ship.Ftl.GetFtlMapJumpFuelCost(mapDistance);
				total += fuel;
				fuelCostPerShip?.Add(ship, fuel);
				if (fuel > ship.Ftl.GetTotalFuel())
				{
					canAfford = false;
				}
			}
		}
		return total;
	}

	/// <summary>
	/// Called immediately after the galaxy map viewport is rendered.
	/// </summary>
	private void OnAfterDrawViewport(object? sender, DrawEventArgs e)
	{
		Game.Mode.DrawMap();
	}
}
