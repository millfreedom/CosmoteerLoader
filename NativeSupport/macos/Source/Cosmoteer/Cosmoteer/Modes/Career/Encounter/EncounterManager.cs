using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.Encounter;

/// <summary>
/// Manages all of the encounter in a career mode game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class EncounterManager : CareerSimComponent
{
	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly List<EncounterTrigger> _spawnedEncounterTriggers = new List<EncounterTrigger>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly Dictionary<ID<EncounterRules>, int> _spawnedEncounters = new Dictionary<ID<EncounterRules>, int>();

	[Serialize(Optional = true)]
	private int _triggeredCount;

	[Serialize(Optional = true)]
	private Time _timeSinceLastTriggerRegeneration = 0f;

	private WeakCollection<Ship> _shipsInTriggers = new WeakCollection<Ship>();

	[Serialize(Optional = true)]
	public Time TimeSinceLastEncounter;

	public new EncounterManagerRules Rules => GameMode.CurrentSectorType.EncounterRules;

	public EncounterManager(SimRoot sim)
		: base(sim)
	{
	}

	/// <summary>
	/// Called after a new simulation has been created and initialized, or after a simulation has been loaded.
	/// </summary>
	/// <param name="loaded">True if the simulation was loaded from an existing saved simulation, otherwise false.</param>
	public void OnSimStarting(bool loaded)
	{
		if (!loaded)
		{
			RegenerateEncounterTriggers();
		}
	}

	public void RegenerateEncounterTriggers()
	{
		_timeSinceLastTriggerRegeneration = 0f;
		_spawnedEncounterTriggers.Clear();
		SimulationGenerator encounterTriggersGenerator = Rules.EncounterTriggersGenerator;
		SimRoot sim = Sim;
		FastRand rand = Sim.Rand;
		HashSet<ID<SimSpawner.SpawnFlag>> spawnFlags = SimMode.GetSpawnFlags();
		encounterTriggersGenerator.Generate(sim, rand, loadInstantly: true, default, 0f, addExistingSpawnTags: true, null, spawnFlags);
	}

	public void AddTrigger(EncounterTrigger trigger)
	{
		trigger.EncounterID = PickRandomEncounter(trigger)?.ID;
		_spawnedEncounterTriggers.Add(trigger);
	}

	public void EncounterTriggered(EncounterTrigger trigger, Ship playerTriggerer)
	{
		EncounterRules encounter = (trigger.EncounterID.HasValue ? Rules.PossibleEncounters.FirstOrDefault((EncounterRules e) =>
		{
			ID<EncounterRules> iD = e.ID;
			ID<EncounterRules>? encounterID = trigger.EncounterID;
			return iD == encounterID;
		}) : null);
		if (encounter == null)
		{
			encounter = PickRandomEncounter(trigger);
		}
		if (encounter != null)
		{
			float distanceFromPlayer = playerTriggerer.Sensors.RadarRadius * Sim.Rand.Single(encounter.RandomRadarRadiusRatio) + playerTriggerer.Sensors.SightRadius * Sim.Rand.Single(encounter.RandomSightRadiusRatio) + Sim.Rand.Single(encounter.RandomAddedDistanceFromPlayer);
			Vector2 playerPos = playerTriggerer.DetWorldCenter;
			Vector2 triggerCenter = trigger.TriggerCircle.Center;
			Vector2 spawnPos = playerPos + (triggerCenter - playerPos).Normalize() * distanceFromPlayer;
			SpawnEncounter(encounter, spawnPos);
		}
		RegenerateEncounterTriggers();
	}

	public void SpawnEncounter(EncounterRules encounter, Vector2 spawnPos)
	{
		encounter.EncounterGenerator.Generate(Sim, Sim.Rand, loadInstantly: true, spawnPos, 0f, addExistingSpawnTags: true, null, SimMode.GetSpawnFlags());
		_triggeredCount++;
		_spawnedEncounters[encounter.ID] = _triggeredCount;
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
		TimeSinceLastEncounter.GetIntegrityHash(iHash);
		_timeSinceLastTriggerRegeneration.GetIntegrityHash(iHash);
		_spawnedEncounterTriggers.Count.GetIntegrityHash(iHash);
		foreach (EncounterTrigger encounterTrigger in _spawnedEncounterTriggers)
		{
			encounterTrigger.TriggerCircle.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		TimeSinceLastEncounter += fixedUpdater.Interval;
		_timeSinceLastTriggerRegeneration += fixedUpdater.Interval;
		foreach (Ship humanPlayerShip in Sim.Ships.HumanPlayerShips)
		{
			EncounterTrigger inTrigger = null;
			foreach (EncounterTrigger encounterTrigger in _spawnedEncounterTriggers)
			{
				if (humanPlayerShip.DetWorldBoundingCircle.IntersectsWith(in encounterTrigger.TriggerCircle))
				{
					inTrigger = encounterTrigger;
					break;
				}
			}
			if (inTrigger == null)
			{
				_shipsInTriggers.Remove(humanPlayerShip);
			}
			else if (!_shipsInTriggers.Contains(humanPlayerShip))
			{
				_shipsInTriggers.Add(humanPlayerShip);
				if (TimeSinceLastEncounter > Rules.MinTimeBetweenEncounters)
				{
					EncounterTriggered(inTrigger, humanPlayerShip);
					TimeSinceLastEncounter = 0f;
				}
			}
		}
		if (_timeSinceLastTriggerRegeneration > Rules.TimeBeforeForcedRegenerate)
		{
			RegenerateEncounterTriggers();
		}
	}

	/// <summary>
	/// Picks a random encounter to spawn in.
	/// </summary>
	private EncounterRules? PickRandomEncounter(EncounterTrigger trigger)
	{
		using TempFloatRouletteWheel<EncounterRules> rw = TempFloatRouletteWheel<EncounterRules>.Alloc();
		Range<int>? tierRange = GameMode.GetMapNodeData(Game.CurrentMapNode).TierRange;
		EncounterRules[] possibleEncounters = Rules.PossibleEncounters;
		foreach (EncounterRules encounter in possibleEncounters)
		{
			if ((encounter.Conditions != null && !encounter.Conditions.CheckConditions(Sim, 0, trigger.TriggerCircle.Center, SimMode.GetSpawnFlags())) || (encounter.RequiredReputationFaction.HasValue && (float)GameMode.GetFactionReputation(encounter.RequiredReputationFaction.Value) < encounter.RequiredReputation))
			{
				continue;
			}
			if (_spawnedEncounters.ContainsKey(encounter.ID))
			{
				int triggersSinceLastTrigger = _triggeredCount - _spawnedEncounters[encounter.ID];
				if ((float)triggersSinceLastTrigger < encounter.MinOtherTriggersBeforeReTrigger)
				{
					continue;
				}
			}
			rw.Add(encounter, encounter.RandomWeight);
		}
		if (rw.Count > 0)
		{
			return rw.PickRandom(Sim.Rand).Object;
		}
		return null;
	}
}
