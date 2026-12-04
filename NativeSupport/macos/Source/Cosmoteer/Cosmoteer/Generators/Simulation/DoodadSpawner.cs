using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Spawns doodads into the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Doodads")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class DoodadSpawner : SimObjectSpawner
{
	/// <summary>
	/// Stores information about a type of spawnable doodad.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class DoodadTypeInfo
	{
		[Serialize]
		[PortableHash]
		public ID<DoodadRules> Type;

		[Serialize(Optional = true)]
		[PortableHash]
		public float ChanceWeight = 1f;

		[Serialize(Optional = true)]
		[PortableHash]
		public ID<FactionRules>? Faction;

		/// <summary>
		/// Reads a DoodadTypeInfo from the specified ObjectText node.
		/// </summary>
		[ObjectTextConstructor]
		public DoodadTypeInfo(ObjectTextSerializer s, IOTNode node)
		{
			if (node is OTFieldNode f)
			{
				Type = s.Read<ID<DoodadRules>>(f);
			}
			else
			{
				s.ReflectiveRead(node, this);
			}
		}
	}

	[PortableHash]
	public readonly List<DoodadTypeInfo> DoodadTypes = new List<DoodadTypeInfo>();

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ScaleFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public DynamicValueMode ScaleMode;

	[PortableHash]
	public readonly DoodadParameters?[] Parameters;

	/// <summary>
	/// Reads a DoodadSpawner from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected DoodadSpawner(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReadContent(this, ReadFlags.None, pt);
		DoodadTypeInfo[] doodadTypes;
		if (reader.TryReadFromPath<DoodadTypeInfo>("DoodadType", out var doodadType))
		{
			DoodadTypes.Add(doodadType);
		}
		else if (reader.TryReadFromPath<DoodadTypeInfo[]>("DoodadTypes", out doodadTypes))
		{
			DoodadTypes.AddRange(doodadTypes);
		}
		if (DoodadTypes.Count == 0)
		{
			throw new DeserializeException("Must specify at least one DoodadType or DoodadTypes.");
		}
		Parameters = new DoodadParameters[DoodadTypes.Count];
		for (int i = 0; i < DoodadTypes.Count; i++)
		{
			Parameters[i] = GameApp.Rules.GetDoodadRules(DoodadTypes[i].Type).ReadParameters(reader);
		}
	}

	/// <summary>
	/// Returns any custom data needed to spawn an object.
	/// </summary>
	protected override object GetSpawnData(SimRoot sim, int i, int totalCount, Rand rand)
	{
		using TempFloatRouletteWheel<int> rw = TempFloatRouletteWheel<int>.Alloc();
		for (int j = 0; j < DoodadTypes.Count; j++)
		{
			DoodadTypeInfo info = DoodadTypes[j];
			float weight = info.ChanceWeight;
			ID<FactionRules>? faction = info.Faction;
			if (faction.HasValue)
			{
				ID<FactionRules> faction2 = faction.GetValueOrDefault();
				weight *= sim.MapNode.GetFactionStrength(faction2);
			}
			rw.Add(j, weight);
		}
		return rw.PickRandom(rand).Object;
	}

	protected override HashSet<ID<SimObjectSpawner>>? GetExtraTags(object? spawnData)
	{
		if (spawnData != null)
		{
			return GameApp.Rules.GetDoodadRules(DoodadTypes[(int)spawnData].Type).Tags;
		}
		return null;
	}

	/// <summary>
	/// Returns the radius of the spawned object, which is used to prevent other objects from spawning overtop.
	/// </summary>
	protected override float GetRadius(SimRoot sim, Rand rand, object? spawnData)
	{
		ID<DoodadRules> id = DoodadTypes[(int)spawnData].Type;
		DoodadRules dr = GameApp.Rules.GetDoodadRules(id);
		return dr.SpawnRadius;
	}

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and at the specified location.
	/// </summary>
	protected override void DoSpawn(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, object? spawnData, Vector2 loc, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects, float areaRadius, bool loadInstantly, List<(ObjectID? ObjectID, Ship? Ship, StasisSpawner? StasisSpawner, int? PlayerIndex)> spawned)
	{
		int i = (int)spawnData;
		ID<DoodadRules> id = DoodadTypes[i].Type;
		DoodadRules dr = GameApp.Rules.GetDoodadRules(id);
		float scale = rand.Single(ScaleFactor) * SimObjectSpawner.GetDynamicValue(ScaleMode, parentTree, areaRadius, 1f);
		DoodadParameters parameters = Parameters[i];
		if (dr.CanSpawnIntoStasis(parameters) && sim.Stasis.SelfActive)
		{
			StasisDoodadSpawner stasisSpawner = new StasisDoodadSpawner(sim, id, loc, rand.Direction(), rand.UInt64(), parameters, scale, Tags);
			sim.Stasis.AddStasisSpawner(stasisSpawner);
			spawned.Add((stasisSpawner.ReservedObjectID, null, stasisSpawner, null));
			return;
		}
		SimObject simObject = dr.SpawnAt(sim, loc, rand.Direction(), rand, parameters, spawnedObjects, null, loadInstantly, default, scale, Tags);
		if (simObject != null)
		{
			ObjectID objectID = simObject.UniqueID;
			Ship ship = sim[objectID] as Ship;
			spawned.Add((objectID, ship, null, ship?.Metadata.PlayerIndex));
		}
	}
}
