using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.Map;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// The base class for classes that spawn anything into the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class SimSpawner
{
	/// <summary>
	/// Stores information about an object that was spawned.
	/// </summary>
	public class SpawnedObject(Circle loc, ObjectID? id = null, StasisSpawner? stasisSpawner = null, uint? batchNum = null, uint? fleetNum = null, int? playerIndex = null)
	{
		public readonly Circle Location = loc;

		public readonly ObjectID? UniqueID = id;

		public readonly Ship? Ship;

		public readonly StasisSpawner? StasisSpawner = stasisSpawner;

		public readonly uint? BatchNum = batchNum;

		public readonly uint? FleetNum = fleetNum;

		public readonly int? PlayerIndex = playerIndex;

		/// <summary>
		/// Gets the faction that owns the spawned object, as determined by its PlayerIndex.
		/// </summary>
		public ID<FactionRules>? Faction
		{
			get
			{
				int? playerIndex = PlayerIndex;
				if (playerIndex.HasValue)
				{
					int i = playerIndex.GetValueOrDefault();
					FactionRules[] factions = GameApp.Rules.Factions;
					foreach (FactionRules fr in factions)
					{
						if (i == fr.CivilianPlayerIndex || i == fr.MilitaryPlayerIndex)
						{
							return fr.ID;
						}
					}
					return null;
				}
				return null;
			}
		}

		public SpawnedObject(Vector2 loc)
			: this(new Circle(in loc, 0f))
		{
		}

		public SpawnedObject(Ship ship, uint? batchNum, uint? fleetNum)
			: this(ship.DetWorldBoundingCircle, ship.UniqueID, null, batchNum, fleetNum, ship.Metadata.PlayerIndex)
		{
			Ship = ship;
		}
	}

	/// <summary>
	/// Stores the conditions that must be met for a spawner to spawn.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class SpawnConditions
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<SectorTypeRules>>? OnlySectorTypes;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<SectorTypeRules>>? ExcludeSectorTypes;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<SpawnFlag>>? RequireSpawnFlags;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<SpawnFlag>>? ProhibitSpawnFlags;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool? IsInitNode;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int>? ParentIndex;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? MinNodeTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? MaxNodeTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? MinParentFieldTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public int? MaxParentFieldTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public float RequiredFame;

		/// <summary>
		/// Returns whether the conditions have been met for spawning.
		/// </summary>
		public bool CheckConditions(SimRoot sim, int parentIndex, Vector2 parentLoc, HashSet<ID<SpawnFlag>>? spawnFlags)
		{
			if (OnlySectorTypes != null && sim.Mode is CareerSimModeManager mode && !OnlySectorTypes.Contains(mode.SectorType.ID))
			{
				return false;
			}
			if (ExcludeSectorTypes != null && sim.Mode is CareerSimModeManager mode2 && ExcludeSectorTypes.Contains(mode2.SectorType.ID))
			{
				return false;
			}
			if (RequireSpawnFlags != null)
			{
				foreach (ID<SpawnFlag> flag in RequireSpawnFlags)
				{
					if (spawnFlags == null || !spawnFlags.Contains(flag))
					{
						return false;
					}
				}
			}
			if (ProhibitSpawnFlags != null)
			{
				foreach (ID<SpawnFlag> flag2 in ProhibitSpawnFlags)
				{
					if (spawnFlags != null && spawnFlags.Contains(flag2))
					{
						return false;
					}
				}
			}
			bool? isInitNode = IsInitNode;
			if (isInitNode.HasValue)
			{
				bool isInitNode2 = isInitNode == true;
				if (sim.Game.Mode is CareerGameModeManager mode3)
				{
					CareerGameModeManager.MapNodeData data = mode3.GetMapNodeData(sim.MapNode);
					if (isInitNode2 != data.IsInitNode)
					{
						return false;
					}
				}
			}
			Range<int>? parentIndex2 = ParentIndex;
			if (parentIndex2.HasValue)
			{
				Range<int> parentIndexRange = parentIndex2.GetValueOrDefault();
				if (parentIndex < parentIndexRange.Min || parentIndex > parentIndexRange.Max)
				{
					return false;
				}
			}
			int? minNodeTier = MinNodeTier;
			if (minNodeTier.HasValue)
			{
				int minTier = minNodeTier.GetValueOrDefault();
				if (sim.Game.Mode is CareerGameModeManager mode4)
				{
					CareerGameModeManager.MapNodeData data2 = mode4.GetMapNodeData(sim.MapNode);
					parentIndex2 = data2.TierRange;
					if (parentIndex2.HasValue && parentIndex2.GetValueOrDefault().Max < minTier)
					{
						return false;
					}
				}
			}
			minNodeTier = MaxNodeTier;
			if (minNodeTier.HasValue)
			{
				int maxTier = minNodeTier.GetValueOrDefault();
				if (sim.Game.Mode is CareerGameModeManager mode5)
				{
					CareerGameModeManager.MapNodeData data3 = mode5.GetMapNodeData(sim.MapNode);
					parentIndex2 = data3.TierRange;
					if (parentIndex2.HasValue && parentIndex2.GetValueOrDefault().Min > maxTier)
					{
						return false;
					}
				}
			}
			minNodeTier = MinParentFieldTier;
			if (minNodeTier.HasValue)
			{
				int minParentFieldTier = minNodeTier.GetValueOrDefault();
				if (sim.Mode is CareerSimModeManager mode6)
				{
					int fieldTier = mode6.TierFields.GetTier(parentLoc);
					if (fieldTier < minParentFieldTier)
					{
						return false;
					}
				}
			}
			minNodeTier = MaxParentFieldTier;
			if (minNodeTier.HasValue)
			{
				int maxParentFieldTier = minNodeTier.GetValueOrDefault();
				if (sim.Mode is CareerSimModeManager mode7)
				{
					int fieldTier2 = mode7.TierFields.GetTier(parentLoc);
					if (fieldTier2 > maxParentFieldTier)
					{
						return false;
					}
				}
			}
			float requiredFame = RequiredFame;
			if (sim.Game.Mode is CareerGameModeManager mode8 && (float)mode8.PlayerFame < requiredFame)
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// A simple empty class that serves as a namespace for spawn flag IDs.
	/// </summary>
	public class SpawnFlag
	{
		/// <summary>
		/// Private constructor to prevent instantiation.
		/// (Cannot make this class static because then it can't be used as a generic parameter.)
		/// </summary>
		private SpawnFlag()
		{
		}
	}

	[Serialize(Optional = true)]
	[PortableHash]
	public SpawnConditions? Conditions;

	[Serialize(Optional = true)]
	[PortableHash]
	public float RandomWeight = 1f;

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and relative to the specified location.
	/// </summary>
	public void Spawn(SimRoot sim, Rand rand, List<SpawnedObject> parentTree, int parentIndex, ref uint nextBatchNum, ref uint nextFleetNum, bool loadInstantly, List<SpawnedObject> cousins, SpawnedObjectCollection spawnedObjects, HashSet<ID<SpawnFlag>>? spawnFlags, float areaRadius)
	{
		Vector2 vector;
		if (parentTree.Count <= 0)
		{
			vector = Vector2.Zero;
		}
		else
		{
			vector = parentTree[parentTree.Count - 1].Location.Center;
		}
		Vector2 parentLoc = vector;
		DoSpawn(sim, rand, parentTree, ref nextBatchNum, ref nextFleetNum, loadInstantly, cousins, spawnedObjects, spawnFlags, areaRadius);
	}

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and relative to the specified location.
	/// </summary>
	protected abstract void DoSpawn(SimRoot sim, Rand rand, List<SpawnedObject> parentTree, ref uint nextBatchNum, ref uint nextFleetNum, bool loadInstantly, List<SpawnedObject> cousins, SpawnedObjectCollection spawnedObjects, HashSet<ID<SpawnFlag>>? spawnFlags, float areaRadius);
}
