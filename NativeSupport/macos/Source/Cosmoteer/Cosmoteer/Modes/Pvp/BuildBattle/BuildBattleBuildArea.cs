using System;
using Cosmoteer.Game;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling.Geometry;
using Halfling.Scene2D;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// An area in which a player's ships are spawned.
/// </summary>
internal class BuildBattleBuildArea : SceneComponent
{
	/// <summary>
	/// Gets the rules for this SpawnPoint.
	/// </summary>
	public BuildAreaRules Rules { get; }

	/// <summary>
	/// Gets the rules for BuildBattle mode.
	/// </summary>
	public BuildBattleModeRules ModeRules => GameApp.Rules.BuildBattleMode;

	/// <summary>
	/// Gets the GameRoot that contains this SpawnPoint.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the SimRoot that contains this SpawnPoint.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Gets the game mode manager.
	/// </summary>
	public BuildBattleGameModeManager GameMode => (BuildBattleGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the sim mode manager.
	/// </summary>
	public BuildBattleSimModeManager SimMode => (BuildBattleSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the world-relative location of this SpawnPoint.
	/// </summary>
	public Vector2 Location { get; }

	/// <summary>
	/// Gets the orientation at which ships should spawn from this SpawnPoint.
	/// </summary>
	public Direction SpawnOrientation { get; }

	/// <summary>
	/// Gets the team that spawns from this SpawnPoint.
	/// </summary>
	public int Team { get; }

	/// <summary>
	/// Gets the world-relative circle that defines the location of this SpawnPoint.
	/// </summary>
	public Circle Circle => new Circle(Location, Rules.Radius);

	/// <summary>
	/// Gets the world-relative circle of sight provided by this SpawnPoint.
	/// </summary>
	public Circle SightCircle => new Circle(Location, Rules.SightRadius);

	/// <summary>
	/// Creates a new SpawnPoint.
	/// </summary>
	public BuildBattleBuildArea(BuildAreaRules rules, Vector2 location, Direction spawnOrientation, int team)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		Location = location;
		SpawnOrientation = spawnOrientation;
		Team = team;
		RenderBucket = -1030;
		RenderLayer = 4;
	}

	/// <summary>
	/// Renders this spawn point onto the minimap.
	/// </summary>
	public void DrawForMinimap(float pixelScale)
	{
		DrawPoint(Rules.MinimapThicknessScale * pixelScale);
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		DrawPoint(camera.Node.WorldUniformScale);
	}

	/// <summary>
	/// Draws this spawn point.
	/// </summary>
	private void DrawPoint(float thicknessScale)
	{
		Rules.Circle.Draw(Circle, thicknessScale, GameMode.GetTeamUIColor(Team));
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this component.
	/// Returns null if this component should not be rendered.
	/// </summary>
	protected override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		return Circle.BoundingRect;
	}
}
