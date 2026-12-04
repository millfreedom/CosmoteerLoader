using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for an FTL Gate doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlGate")]
[ReflectivePortableHashing(Explicit = true)]
internal class FtlGateDoodadRules : LandmarkDoodadRules
{
	[Serialize(Optional = true)]
	public Vector2? JumpEffectsSource;

	/// <summary>
	/// Reads a FtlGateDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public FtlGateDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Creates and returns any special components that should be added to the StasisSpawner's SceneNode.
	/// </summary>
	public override IEnumerable<SceneComponent> CreateStasisSpawnerComponents(SimRoot sim, StasisDoodadSpawner spawner, DoodadParameters? parameters)
	{
		MapNode node = GetConnectionNode(sim, spawner.Location);
		if (node != null)
		{
			StasisFtlGate stasisFtlGate = new StasisFtlGate(spawner, IsFtlPoint, node);
			Parameters parameters2 = (Parameters)parameters;
			stasisFtlGate.IsDiscovered = parameters2 == null || !parameters2.HideUntilDiscovered;
			yield return stasisFtlGate;
			yield break;
		}
		foreach (SceneComponent item in base.CreateStasisSpawnerComponents(sim, spawner, parameters))
		{
			yield return item;
		}
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceFtlGateState(this, game, Ship, DescriptionKey)
		{
			Allegiance = Allegiance
		};
	}

	/// <summary>
	/// Creates the Landmark component for the spawned ship.
	/// </summary>
	protected override Landmark CreateLandmarkComponent(SimRoot sim, Ship ship, DoodadParameters? parameters)
	{
		MapNode node = GetConnectionNode(sim, ship.WorldCenter);
		if (node != null)
		{
			return new FtlGate(node, JumpEffectsSource, ID);
		}
		return base.CreateLandmarkComponent(sim, ship, parameters);
	}

	/// <summary>
	/// Spawns the ship into the simulation at the specified position.
	/// </summary>
	protected override void SpawnShip(SimRoot sim, Ship ship, Vector2 loc, Direction rot, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		FtlGate gate = ship.SpecialComponents.OfType<FtlGate>().FirstOrDefault();
		if (gate != null)
		{
			MapNode destNode = sim.Game.Map.Nodes[gate.DestinationID];
			rot = sim.MapNode.Location.DirectionTo(destNode.Location) - (Angle)ship.FlightDirection;
		}
		base.SpawnShip(sim, ship, loc, rot, tags);
	}

	/// <summary>
	/// Returns the node to which an FTL gate spawned at the specified location should connect.
	/// </summary>
	private static MapNode? GetConnectionNode(SimRoot sim, Vector2 loc)
	{
		MapNode bestNode = null;
		Angle bestAngle = Angle.ThreeSixty;
		MapNode curNode = sim.MapNode;
		foreach (MapNode connection in curNode.Connections)
		{
			Angle a = loc.Direction.AngularDistanceTo(curNode.Location.DirectionTo(connection.Location));
			if ((float)a < (float)bestAngle)
			{
				bestNode = connection;
				bestAngle = a;
			}
		}
		return bestNode;
	}
}
