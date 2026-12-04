using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.SelectionStates;
using Cosmoteer.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a resource doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Resource")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceDoodadRules : DoodadRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<int> Quantity = 1;

	/// <summary>
	/// Returns the ResourceRules for the type of resource being spawned by this doodad.
	/// </summary>
	public ResourceRules ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Reads a new ResourceDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public ResourceDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Returns whether a doodad of this type can be spawned directly into stasis using a stasis spawner.
	/// </summary>
	public override bool CanSpawnIntoStasis(DoodadParameters? parameters)
	{
		return false;
	}

	/// <summary>
	/// Spawns a doodad of this type into the specified simulation at the specified location.
	/// </summary>
	public override SimObject SpawnAt(SimRoot sim, Vector2 loc, Direction rot, Rand rand, DoodadParameters? parameters, SpawnedObjectCollection? spawnedObjects, byte[]? savedData, bool loadInstantly, ObjectID id = default(ObjectID), float scaleFactor = 1f, HashSet<ID<SimObjectSpawner>>? tags = null)
	{
		int quantity = rand.Int32(Quantity);
		Nugget nugget = new Nugget(ResourceType, quantity, loc, rot, NuggetFlags.None, default, default, id);
		sim.Nuggets.AddNugget(nugget);
		return nugget;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceResourceDoodadState(game, this);
	}
}
