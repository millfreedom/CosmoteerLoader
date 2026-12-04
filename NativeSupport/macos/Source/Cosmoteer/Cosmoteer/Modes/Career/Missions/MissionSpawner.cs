using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Ships.AI.StasisModules;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Spawns missions into the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Mission")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class MissionSpawner : SimSpawner
{
	/// <summary>
	/// Specifies the list into which missions will be spawned.
	/// </summary>
	public enum SpawnAtType
	{
		/// <summary>
		/// The mission will be spawned directly into the player's mission list.
		/// </summary>
		Player,
		/// <summary>
		/// The mission will be spawned into the sim-global mission list, available at any station in the sim instance.
		/// </summary>
		SimGlobal,
		/// <summary>
		/// The mission will be spawned into the game-global mission list, available at any station in the galaxy.
		/// </summary>
		GameGlobal,
		/// <summary>
		/// The mission will be spawned into AIs matching a specific tag.
		/// </summary>
		Tag
	}

	/// <summary>
	/// Specifies how a mission's faction will be determined.
	/// </summary>
	public enum FactionSource
	{
		/// <summary>
		/// The mission will not have a faction.
		/// </summary>
		None,
		/// <summary>
		/// The mission's faction will be specifically specified.
		/// </summary>
		Specific,
		/// <summary>
		/// The mission's faction will be the owner of a tagged object.
		/// </summary>
		OwnerOfTag,
		/// <summary>
		/// The mission's faction will be the one that controls the star system.
		/// </summary>
		SystemController,
		/// <summary>
		/// The mission's faction will be chosen at random, weighted by the local strength of each faction.
		/// </summary>
		RandomByFactionStrength
	}

	[Serialize]
	[PortableHash]
	public ID<MissionMetatype> Metatype;

	[Serialize]
	[PortableHash]
	public ObjectiveSpawner[] Objectives;

	[Serialize(Optional = true)]
	[PortableHash]
	public RewardSpawner[]? Rewards;

	[Serialize(Optional = true)]
	[PortableHash]
	public FactionSource Faction;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<FactionRules>? SpecificFaction;

	[Serialize(Optional = true)]
	[PortableHash]
	public SpawnedObjectSearch? FactionTag;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool OkayIfFactionTagNotFound;

	[Serialize]
	[PortableHash]
	public SpawnAtType SpawnAt;

	[Serialize(Optional = true)]
	[PortableHash]
	public SpawnedObjectSearch? SpawnAtTag;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool OkayIfSpawnAtTagNotFound;

	[Serialize(Optional = true)]
	[PortableHash]
	public int FamePrereq;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequirePreviousMission;

	[Serialize(Optional = true)]
	[PortableHash]
	[KeyValuePairNames(Key = "Tier", Value = "Fame")]
	public Dictionary<int, int>? FamePrereqPerLowTier;

	[Serialize(Optional = true)]
	[PortableHash]
	[KeyValuePairNames(Key = "Tier", Value = "Fame")]
	public Dictionary<int, int>? FamePrereqPerHighTier;

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and relative to the specified location.
	/// </summary>
	protected override void DoSpawn(SimRoot sim, Rand rand, List<SpawnedObject> parentTree, ref uint nextBatchNum, ref uint nextFleetNum, bool loadInstantly, List<SpawnedObject> cousins, SpawnedObjectCollection spawnedObjects, HashSet<ID<SpawnFlag>>? spawnFlags, float areaRadius)
	{
		Vector2 loc = parentTree[parentTree.Count - 1].Location.Center;
		GameRoot? game = sim.Game;
		ID<MissionMetatype> metatype = Metatype;
		ObjectID id = ObjectID.NewRandom(rand);
		Mission m = new Mission(game, metatype, null, id);
		ObjectiveSpawner[] objectives = Objectives;
		foreach (ObjectiveSpawner os in objectives)
		{
			Objective obj = os.CreateObjective(sim, m, rand, spawnedObjects, loc, out var invalid);
			if (invalid)
			{
				return;
			}
			if (obj != null)
			{
				m.AddObjective(obj);
			}
		}
		Mission prevMission;
		using (TempList<ID<FactionRules>> enemyFactions = TempList<ID<FactionRules>>.Alloc())
		{
			m.GetEnemyFactions(sim, enemyFactions);
			ulong tagSearchSeed = rand.UInt64();
			switch (Faction)
			{
			case FactionSource.None:
				m.Faction = null;
				break;
			case FactionSource.Specific:
				m.Faction = SpecificFaction ?? throw new InvalidOperationException("Faction was set to Specific but no SpecificFaction was specified.");
				break;
			case FactionSource.OwnerOfTag:
			{
				if (FactionTag == null)
				{
					throw new InvalidOperationException("Faction was set to OwnerOfTag but no FactionTag was specified.");
				}
				if (spawnedObjects.TryFindObject(FactionTag, loc, new FastRand(tagSearchSeed), out SpawnedObject so, enemyFactions))
				{
					m.Faction = so.Faction;
				}
				else if (!OkayIfFactionTagNotFound)
				{
					throw new InvalidOperationException($"No objects exist yet matching FactionTag {FactionTag}.");
				}
				break;
			}
			case FactionSource.SystemController:
				m.Faction = sim.MapNode.ControllingFaction;
				break;
			case FactionSource.RandomByFactionStrength:
			{
				FloatRouletteWheel<ID<FactionRules>> wheel = new FloatRouletteWheel<ID<FactionRules>>();
				FactionRules[] factions = GameApp.Rules.Factions;
				foreach (FactionRules fr in factions)
				{
					float str = sim.MapNode.GetFactionStrength(fr.ID);
					if (str > 0f)
					{
						wheel.Add(fr.ID, str);
					}
				}
				m.Faction = wheel.PickRandom(rand).Object;
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
			Range<int>? tierRange = m.GetTierRange(sim);
			if (Rewards != null)
			{
				RewardSpawner[] rewards = Rewards;
				foreach (RewardSpawner r in rewards)
				{
					Reward reward = r.CreateReward(m, rand, spawnedObjects, loc, tierRange, m.Faction);
					if (reward != null)
					{
						m.AddReward(reward);
					}
				}
			}
			m.FamePrereq = FamePrereq;
			if (tierRange.HasValue)
			{
				Range<int> t = tierRange.GetValueOrDefault();
				if (FamePrereqPerLowTier != null)
				{
					m.FamePrereq += FamePrereqPerLowTier[t.Min];
				}
				if (FamePrereqPerHighTier != null)
				{
					m.FamePrereq += FamePrereqPerHighTier[t.Max];
				}
			}
			if (GameApp.IsDemo)
			{
				m.FamePrereq = Mathx.Min(m.FamePrereq, 140);
			}
			prevMission = spawnedObjects.PrevMission;
			spawnedObjects.PrevMission = m;
			switch (SpawnAt)
			{
			case SpawnAtType.Player:
				sim.EnqueueDeterministic(default, () =>
				{
					MissionManager missions = ((CareerGameModeManager)sim.Game.Mode).Missions;
					missions.AddMission(m);
					_SetPrevMissionPrereq();
				});
				break;
			case SpawnAtType.SimGlobal:
				sim.EnqueueDeterministic(default, () =>
				{
					((CareerSimModeManager)sim.Mode).SimGlobalAvailableMissions.AddMission(m);
					_SetPrevMissionPrereq();
				});
				break;
			case SpawnAtType.GameGlobal:
				sim.EnqueueDeterministic(default, () =>
				{
					((CareerGameModeManager)sim.Game.Mode).GameGlobalAvailableMissions.AddMission(m);
					_SetPrevMissionPrereq();
				});
				break;
			case SpawnAtType.Tag:
			{
				if (SpawnAtTag == null)
				{
					throw new InvalidOperationException("SpawnAt was set to Tag but no SpawnAtTag was specified.");
				}
				if (spawnedObjects.TryFindObject(SpawnAtTag, loc, new FastRand(tagSearchSeed), out SpawnedObject so2, enemyFactions))
				{
					m.SpawnedAt = (sim.MapNode.UniqueID, so2.UniqueID.Value);
					if (so2.Ship != null)
					{
						MissionList missionsList = so2.Ship.AI?.GetProvidedMissions(null);
						if (missionsList != null)
						{
							missionsList.AddMission(m);
							_SetPrevMissionPrereq();
							break;
						}
					}
					else if (so2.StasisSpawner is StasisShipSpawner sss)
					{
						AIStasisMissionProviderModule module = sss.GetStasisModule<AIStasisMissionProviderModule>();
						if (module != null)
						{
							module.Missions.AddMission(m);
							_SetPrevMissionPrereq();
							break;
						}
					}
					throw new InvalidOperationException("Attempted to spawn a mission into an object that doesn't support missions.");
				}
				if (!OkayIfSpawnAtTagNotFound)
				{
					throw new InvalidOperationException($"No objects exist yet matching SpawnAtTag {SpawnAtTag}.");
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			}
		}
		void _SetPrevMissionPrereq()
		{
			if (RequirePreviousMission)
			{
				if (prevMission == null)
				{
					throw new InvalidOperationException("RequirePreviousMission was specified but no missions have been spawned yet.");
				}
				m.MissionPrereq = prevMission.MissionID;
			}
		}
	}
}
