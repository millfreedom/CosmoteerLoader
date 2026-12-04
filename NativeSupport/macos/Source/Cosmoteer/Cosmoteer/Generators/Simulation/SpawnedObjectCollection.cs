using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Modes.Career.Missions;
using Halfling;
using Halfling.Geometry;
using Halfling.Random;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Contains a collection of spawned objects organized by their IDs.
/// </summary>
internal class SpawnedObjectCollection : Dictionary<ID<SimObjectSpawner>, List<SimSpawner.SpawnedObject>>
{
	/// <summary>
	/// Gets or sets the mission that was previously spawned.
	/// </summary>
	public Mission? PrevMission { get; set; }

	/// <summary>
	/// Returns the spawned object that best matches the specified search, or throws an exception if no matching objects are found.
	/// </summary>
	public SimSpawner.SpawnedObject FindObject(SpawnedObjectSearch search, Vector2 loc, Rand rand, IReadOnlyCollection<ID<FactionRules>>? enemyFactions = null)
	{
		if (search == null)
		{
			throw new ArgumentNullException("search");
		}
		if (TryFindObject(search, loc, rand, out SimSpawner.SpawnedObject found, enemyFactions))
		{
			return found;
		}
		throw new InvalidOperationException($"No objects exist yet matching search {search}.");
	}

	/// <summary>
	/// Attempts to find the spawned object that best matches the specified search.
	/// </summary>
	public bool TryFindObject(SpawnedObjectSearch search, Vector2 loc, Rand rand, [MaybeNullWhen(false)] out SimSpawner.SpawnedObject found, IReadOnlyCollection<ID<FactionRules>>? enemyFactions = null)
	{
		if (search == null)
		{
			throw new ArgumentNullException("search");
		}
		if (!TryGetValue(search.Tag, out List<SimSpawner.SpawnedObject> list) || list.Count == 0)
		{
			found = null;
			return false;
		}
		switch (search.Mode)
		{
		case SpawnedObjectSearchMode.First:
		{
			for (int j = 0; j < list.Count; j++)
			{
				SimSpawner.SpawnedObject so3 = list[j];
				if (_Validate(so3))
				{
					found = so3;
					return true;
				}
			}
			found = null;
			return false;
		}
		case SpawnedObjectSearchMode.Latest:
		{
			for (int i2 = list.Count - 1; i2 >= 0; i2--)
			{
				SimSpawner.SpawnedObject so2 = list[i2];
				if (_Validate(so2))
				{
					found = so2;
					return true;
				}
			}
			found = null;
			return false;
		}
		case SpawnedObjectSearchMode.Nearest:
		{
			float bestDist = float.PositiveInfinity;
			found = null;
			for (int i = 0; i < list.Count; i++)
			{
				SimSpawner.SpawnedObject so = list[i];
				float d = so.Location.DistanceTo(in loc);
				if (d < bestDist && _Validate(so))
				{
					found = so;
					bestDist = d;
				}
			}
			return found != null;
		}
		case SpawnedObjectSearchMode.Random:
			list = new List<SimSpawner.SpawnedObject>(list);
			rand.RandomizeOrder(list);
			goto case SpawnedObjectSearchMode.First;
		default:
			throw new ArgumentOutOfRangeException();
		}
		bool _Validate(SimSpawner.SpawnedObject spawnedObject)
		{
			if (search.OnlyOpposingFactions)
			{
				if (enemyFactions == null)
				{
					throw new InvalidOperationException("OnlyOpposingFactions was enabled but is unsupported in this context.");
				}
				ID<FactionRules>? faction = spawnedObject.Faction;
				if (faction.HasValue)
				{
					ID<FactionRules> faction2 = faction.GetValueOrDefault();
					if (!enemyFactions.Contains(faction2))
					{
						goto IL_0048;
					}
				}
				return false;
			}
			goto IL_0048;
			IL_0082:
			return true;
			IL_0048:
			if (search.OnlyFactions != null)
			{
				ID<FactionRules>? faction = spawnedObject.Faction;
				if (faction.HasValue)
				{
					ID<FactionRules> faction3 = faction.GetValueOrDefault();
					if (search.OnlyFactions.Contains(faction3))
					{
						goto IL_0082;
					}
				}
				return false;
			}
			goto IL_0082;
		}
	}

	/// <summary>
	/// Returns the spawned objects that best match the specified search.
	/// </summary>
	public IEnumerable<SimSpawner.SpawnedObject> FindObjects(MultiSpawnedObjectSearch search, Vector2 loc, Rand rand, IReadOnlyCollection<ID<FactionRules>>? enemyFactions = null)
	{
		if (search == null)
		{
			throw new ArgumentNullException("search");
		}
		if (!TryGetValue(search.Tag, out List<SimSpawner.SpawnedObject> list) || list.Count == 0)
		{
			yield break;
		}
		float maxSqrDist = search.Distance.Squared();
		switch (search.Mode)
		{
		case SpawnedObjectSearchMode.First:
		{
			int count = Mathx.Min(list.Count, search.Max);
			uint? batch = null;
			uint? fleet = null;
			for (int i = 0; i < count; i++)
			{
				SimSpawner.SpawnedObject obj2 = list[i];
				if (!_Validate(obj2))
				{
					continue;
				}
				if (search.LimitToBatch)
				{
					uint? batchNum = obj2.BatchNum;
					if (!batchNum.HasValue)
					{
						continue;
					}
					uint batchNum3 = batchNum.GetValueOrDefault();
					if (batch.HasValue)
					{
						uint b2 = batch.GetValueOrDefault();
						if (b2 != batchNum3)
						{
							continue;
						}
					}
					batch = batchNum3;
				}
				if (search.LimitToFleet)
				{
					uint? batchNum = obj2.FleetNum;
					if (!batchNum.HasValue)
					{
						continue;
					}
					uint fleetNum2 = batchNum.GetValueOrDefault();
					if (fleet.HasValue)
					{
						uint f2 = fleet.GetValueOrDefault();
						if (f2 != fleetNum2)
						{
							continue;
						}
					}
					fleet = fleetNum2;
				}
				yield return obj2;
			}
			break;
		}
		case SpawnedObjectSearchMode.Latest:
		{
			int count = Mathx.Min(list.Count, search.Max);
			uint? fleet = null;
			uint? batch = null;
			for (int i = 0; i < count; i++)
			{
				SimSpawner.SpawnedObject obj = list[list.Count - i - 1];
				if (!_Validate(obj))
				{
					continue;
				}
				if (search.LimitToBatch)
				{
					uint? batchNum = obj.BatchNum;
					if (!batchNum.HasValue)
					{
						continue;
					}
					uint batchNum2 = batchNum.GetValueOrDefault();
					if (fleet.HasValue)
					{
						uint b = fleet.GetValueOrDefault();
						if (b != batchNum2)
						{
							continue;
						}
					}
					fleet = batchNum2;
				}
				if (search.LimitToFleet)
				{
					uint? batchNum = obj.FleetNum;
					if (!batchNum.HasValue)
					{
						continue;
					}
					uint fleetNum = batchNum.GetValueOrDefault();
					if (batch.HasValue)
					{
						uint f = batch.GetValueOrDefault();
						if (f != fleetNum)
						{
							continue;
						}
					}
					batch = fleetNum;
				}
				yield return obj;
			}
			break;
		}
		case SpawnedObjectSearchMode.Nearest:
			list = new List<SimSpawner.SpawnedObject>(list);
			list.Sort((SimSpawner.SpawnedObject so1, SimSpawner.SpawnedObject so2) => so1.Location.DistanceSquaredTo(in loc).CompareTo(so2.Location.DistanceSquaredTo(in loc)));
			goto case SpawnedObjectSearchMode.First;
		case SpawnedObjectSearchMode.Random:
			list = new List<SimSpawner.SpawnedObject>(list);
			rand.RandomizeOrder(list);
			goto case SpawnedObjectSearchMode.First;
		default:
			throw new ArgumentOutOfRangeException();
		}
		bool _Validate(SimSpawner.SpawnedObject so)
		{
			if (so.Location.DistanceSquaredTo(in loc) > maxSqrDist)
			{
				return false;
			}
			if (search.OnlyOpposingFactions)
			{
				if (enemyFactions == null)
				{
					throw new InvalidOperationException("OnlyOpposingFactions was enabled but is unsupported in this context.");
				}
				ID<FactionRules>? faction = so.Faction;
				if (faction.HasValue)
				{
					ID<FactionRules> faction2 = faction.GetValueOrDefault();
					if (!enemyFactions.Contains(faction2))
					{
						goto IL_0063;
					}
				}
				return false;
			}
			goto IL_0063;
			IL_009d:
			return true;
			IL_0063:
			if (search.OnlyFactions != null)
			{
				ID<FactionRules>? faction = so.Faction;
				if (faction.HasValue)
				{
					ID<FactionRules> faction3 = faction.GetValueOrDefault();
					if (search.OnlyFactions.Contains(faction3))
					{
						goto IL_009d;
					}
				}
				return false;
			}
			goto IL_009d;
		}
	}
}
