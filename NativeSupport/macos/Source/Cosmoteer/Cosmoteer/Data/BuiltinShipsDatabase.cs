using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Factions;
using Halfling;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Data;

/// <summary>
/// Stores a database of built-in ships that can be spawned.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuiltinShipsDatabase : IEnumerable<BuiltinShipRules>, IEnumerable
{
	[Serialize(Alias = "")]
	[ParallelDeserialize]
	[PortableHash]
	private readonly List<BuiltinShipRules> _ships;

	private readonly Dictionary<ID<BuiltinShipRules>, BuiltinShipRules> _shipsByID = new Dictionary<ID<BuiltinShipRules>, BuiltinShipRules>();

	/// <summary>
	/// Returns the built-in ship that matches the specified ID.
	/// </summary>
	public BuiltinShipRules this[ID<BuiltinShipRules> id] => _shipsByID[id];

	/// <summary>
	/// Returns the built-in ship at the specified index.
	/// </summary>
	public BuiltinShipRules this[int index] => _ships[index];

	/// <summary>
	/// Returns the total number of built-in ships.
	/// </summary>
	public int Count => _ships.Count;

	/// <summary>
	/// Reads the BuiltinShipsDatabase from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected BuiltinShipsDatabase(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this);
		foreach (BuiltinShipRules bsr in _ships)
		{
			if (!_shipsByID.TryAdd(bsr.ID, bsr))
			{
				throw new DeserializeException($"Duplicate built-in ship ID '{bsr.ID}'.");
			}
			if (bsr.OtherIDs == null)
			{
				continue;
			}
			foreach (ID<BuiltinShipRules> id in bsr.OtherIDs)
			{
				if (!_shipsByID.TryAdd(id, bsr))
				{
					throw new DeserializeException($"Duplicate built-in ship ID '{bsr.ID}'.");
				}
			}
		}
	}

	/// <summary>
	/// Returns whether there is a built-in ship matching the specified ID.
	/// </summary>
	public bool HasShip(ID<BuiltinShipRules> id)
	{
		return _shipsByID.ContainsKey(id);
	}

	/// <summary>
	/// Attempts to retrieve the rules for the built-in ship matching the specified ID.
	/// </summary>
	public bool TryGetShip(ID<BuiltinShipRules> id, [MaybeNullWhen(false)] out BuiltinShipRules bsr)
	{
		return _shipsByID.TryGetValue(id, out bsr);
	}

	/// <summary>
	/// Fills the specified list with all of the built-in ships that match the specified criteria.
	/// </summary>
	public void GetMatchingShips(List<BuiltinShipRules> ships, IEnumerable<ID<FactionRules>>? factions = null, Range<int>? tier = null, Range<int>? difficulty = null, IEnumerable<ID<BuiltinShipTag>>? tags = null)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		for (int i = 0; i < _ships.Count; i++)
		{
			BuiltinShipRules bsr = _ships[i];
			if (factions != null)
			{
				bool success = false;
				foreach (ID<FactionRules> fid in factions)
				{
					if (bsr.Faction == (ID<FactionRules>?)fid)
					{
						success = true;
						break;
					}
				}
				if (!success)
				{
					continue;
				}
			}
			int? bsrTier = bsr.SpawnTier ?? bsr.Tier;
			if (tier.HasValue)
			{
				Range<int> t = tier.GetValueOrDefault();
				if (bsrTier < t.Min || bsrTier > t.Max)
				{
					continue;
				}
			}
			if (difficulty.HasValue)
			{
				Range<int> d = difficulty.GetValueOrDefault();
				if (bsr.Difficulty < d.Min || bsr.Difficulty > d.Max)
				{
					continue;
				}
			}
			if (tags != null)
			{
				bool hasTag = false;
				if (bsr.Tags != null)
				{
					foreach (ID<BuiltinShipTag> tag in tags)
					{
						if (bsr.Tags.Contains(tag))
						{
							hasTag = true;
							break;
						}
					}
				}
				if (!hasTag)
				{
					continue;
				}
			}
			ships.Add(bsr);
		}
	}

	/// <summary>
	/// Returns whether there is at least one ship that matches the specified criteria.
	/// </summary>
	public bool HasMatchingShips(IEnumerable<ID<FactionRules>>? factions = null, Range<int>? tier = null, Range<int>? difficulty = null, IEnumerable<ID<BuiltinShipTag>>? tags = null)
	{
		for (int i = 0; i < _ships.Count; i++)
		{
			BuiltinShipRules bsr = _ships[i];
			if (factions != null)
			{
				bool success = false;
				foreach (ID<FactionRules> fid in factions)
				{
					if (bsr.Faction == (ID<FactionRules>?)fid)
					{
						success = true;
						break;
					}
				}
				if (!success)
				{
					continue;
				}
			}
			int? bsrTier = bsr.SpawnTier ?? bsr.Tier;
			if (tier.HasValue)
			{
				Range<int> t = tier.GetValueOrDefault();
				if (bsrTier < t.Min || bsrTier > t.Max)
				{
					continue;
				}
			}
			if (difficulty.HasValue)
			{
				Range<int> d = difficulty.GetValueOrDefault();
				if (bsr.Difficulty < d.Min || bsr.Difficulty > d.Max)
				{
					continue;
				}
			}
			if (tags != null)
			{
				bool failed = false;
				foreach (ID<BuiltinShipTag> tag in tags)
				{
					if (bsr.Tags == null || !bsr.Tags.Contains(tag))
					{
						failed = true;
						break;
					}
				}
				if (failed)
				{
					continue;
				}
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns a random built-in ship that matches the specified criteria, or null if there are no such ships.
	/// </summary>
	public BuiltinShipRules? GetRandomMatchingShip(Rand rand, IEnumerable<ID<FactionRules>>? factions = null, Range<int>? tier = null, Range<int>? difficulty = null, IEnumerable<ID<BuiltinShipTag>>? tags = null)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		using TempList<BuiltinShipRules> ships = TempList<BuiltinShipRules>.Alloc();
		GetMatchingShips(ships, factions, tier, difficulty, tags);
		if (ships.Count > 0)
		{
			return rand.SelectElement(ships);
		}
		return null;
	}

	/// <summary>
	/// Returns a built-in ship that corresponds to the specified looping index into the set of ships that match the specified criteria, or null if there are no such ships.
	/// </summary>
	public BuiltinShipRules? GetMatchingShipAtLoopingIndex(int index, IEnumerable<ID<FactionRules>>? factions = null, Range<int>? tier = null, Range<int>? difficulty = null, IEnumerable<ID<BuiltinShipTag>>? tags = null)
	{
		using TempList<BuiltinShipRules> ships = TempList<BuiltinShipRules>.Alloc();
		GetMatchingShips(ships, factions, tier, difficulty, tags);
		if (ships.Count > 0)
		{
			return ships[Mathx.Wrap(index, 0, ships.Count - 1)];
		}
		return null;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all the built-in ships in deterministic order.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _ships.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerate that iterates through all the built-in ships in deterministic order.
	/// </summary>
	public IEnumerator<BuiltinShipRules> GetEnumerator()
	{
		return _ships.GetEnumerator();
	}
}
