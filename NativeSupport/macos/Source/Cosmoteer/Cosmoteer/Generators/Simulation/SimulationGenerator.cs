using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Procedurally generates game simulation instances.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class SimulationGenerator
{
	[Serialize]
	[PortableHash]
	[Editable]
	public SimSpawner[] Spawners;

	/// <summary>
	/// Generates a game simulation using the specified random number generator.
	/// </summary>
	public void Generate(SimRoot sim, Rand rand, bool loadInstantly, Vector2 rootLoc = default(Vector2), float areaRadius = 0f, bool addExistingSpawnTags = false, Dictionary<ID<SimObjectSpawner>, List<Circle>>? extraTagLocs = null, HashSet<ID<SimSpawner.SpawnFlag>>? spawnFlags = null)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		List<SimSpawner.SpawnedObject> parentTree = new List<SimSpawner.SpawnedObject>();
		parentTree.Add(new SimSpawner.SpawnedObject(rootLoc));
		List<SimSpawner.SpawnedObject> cousins = new List<SimSpawner.SpawnedObject>();
		SpawnedObjectCollection byTag = new SpawnedObjectCollection();
		if (addExistingSpawnTags)
		{
			foreach (Ship ship in sim.Ships)
			{
				if (ship.IsHumanPlayerShip)
				{
					_AddTagShip(byTag, new ID<SimObjectSpawner>("player_ship"), ship);
				}
				if (ship.Tags == null)
				{
					continue;
				}
				foreach (ID<SimObjectSpawner> tags in ship.Tags)
				{
					_AddTagShip(byTag, tags, ship);
				}
			}
			foreach (StasisSpawner stasisSpawner in sim.Stasis)
			{
				if (stasisSpawner is StasisDoodadSpawner { Location: var center } stasisDoodadSpawner)
				{
					Circle c = new Circle(in center, stasisDoodadSpawner.DoodadRules.SpawnRadius);
					if (stasisDoodadSpawner.Tags == null)
					{
						continue;
					}
					foreach (ID<SimObjectSpawner> tags2 in stasisDoodadSpawner.Tags)
					{
						_AddTagStasisSpawner(byTag, tags2, stasisSpawner, c);
					}
				}
				else
				{
					if (!(stasisSpawner is StasisShipSpawner { Location: var center2 } stasisShipSpawner))
					{
						continue;
					}
					Circle c2 = new Circle(in center2, 0f);
					if (stasisShipSpawner.Tags == null)
					{
						continue;
					}
					foreach (ID<SimObjectSpawner> tags3 in stasisShipSpawner.Tags)
					{
						_AddTagStasisSpawner(byTag, tags3, stasisSpawner, c2);
					}
				}
			}
			foreach (Doodad doodad in sim.Doodads)
			{
				Circle c3 = new Circle(doodad.Location, doodad.Rules.SpawnRadius);
				if (doodad.Tags == null)
				{
					continue;
				}
				foreach (ID<SimObjectSpawner> tags4 in doodad.Tags)
				{
					_AddTagCircle(byTag, tags4, c3);
				}
			}
		}
		if (extraTagLocs != null)
		{
			foreach (var (tag, extraList) in extraTagLocs)
			{
				if (!byTag.TryGetValue(tag, out List<SimSpawner.SpawnedObject> byTagList))
				{
					byTag.Add(tag, byTagList = new List<SimSpawner.SpawnedObject>());
				}
				foreach (Circle c4 in extraList)
				{
					byTagList.Add(new SimSpawner.SpawnedObject(c4));
				}
			}
		}
		uint nextBatchNum = 0u;
		uint nextFleetNum = 0u;
		SimSpawner[] spawners = Spawners;
		foreach (SimSpawner spawner in spawners)
		{
			SimSpawner.SpawnConditions? conditions = spawner.Conditions;
			if (conditions == null || conditions.CheckConditions(sim, 0, rootLoc, spawnFlags))
			{
				spawner.Spawn(sim, rand, parentTree, 0, ref nextBatchNum, ref nextFleetNum, loadInstantly, cousins, byTag, spawnFlags, areaRadius);
			}
		}
		static void _AddTagCircle(SpawnedObjectCollection collection, ID<SimObjectSpawner> key, Circle loc)
		{
			if (!collection.TryGetValue(key, out List<SimSpawner.SpawnedObject> byTagList2))
			{
				collection.Add(key, byTagList2 = new List<SimSpawner.SpawnedObject>());
			}
			byTagList2.Add(new SimSpawner.SpawnedObject(loc));
		}
		static void _AddTagShip(SpawnedObjectCollection collection, ID<SimObjectSpawner> key, Ship ship2)
		{
			if (!collection.TryGetValue(key, out List<SimSpawner.SpawnedObject> byTagList2))
			{
				collection.Add(key, byTagList2 = new List<SimSpawner.SpawnedObject>());
			}
			byTagList2.Add(new SimSpawner.SpawnedObject(ship2, null, null));
		}
		static void _AddTagStasisSpawner(SpawnedObjectCollection collection, ID<SimObjectSpawner> key, StasisSpawner sp, Circle loc)
		{
			if (!collection.TryGetValue(key, out List<SimSpawner.SpawnedObject> byTagList2))
			{
				collection.Add(key, byTagList2 = new List<SimSpawner.SpawnedObject>());
			}
			byTagList2.Add(new SimSpawner.SpawnedObject(loc, null, sp));
		}
	}
}
