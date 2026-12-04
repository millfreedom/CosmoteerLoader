using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Creative.SelectionStates;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Stores rules for a crew doodad.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Crew")]
[ReflectivePortableHashing(Explicit = true)]
internal class CrewDoodadRules : DoodadRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public string? Name;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? BodyTypeIndex;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? SkinColorIndex;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? HairColorIndex;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? Allegiance;

	/// <summary>
	/// Reads a new CrewDoodadRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public CrewDoodadRules(GenericSerialReader reader, ProgressTracker? pt)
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
		uint bodyType = rand.UInt32();
		uint skinColor = rand.UInt32();
		uint hairColor = rand.UInt32();
		uint appearanceSeed = CrewSoul.CreateAppearanceSeed(bodyType, skinColor, hairColor);
		CrewSoul soul = new CrewSoul(Name, appearanceSeed, 0, Allegiance ?? (-1));
		SpaceCrew sc = (SpaceCrew)(soul.Form = new SpaceCrew(soul, loc, rot, id));
		sim.Crew.AddSpaceCrew(sc);
		return sc;
	}

	/// <summary>
	/// Creates a selection state that can be used to spawn doodads of this type.
	/// </summary>
	public override ISelectionState CreateSpawnerSelectionState(GameRoot game)
	{
		return new PlaceCrewDoodadState(game, this);
	}
}
