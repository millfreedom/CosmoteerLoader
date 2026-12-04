using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// Tracks the resources and crew that were stored on a despawned ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class StoredResourcesMemory
{
	[Serialize(Optional = true)]
	private SortedDictionary<(IntVector2 Part, ID<PartComponentRules> ComponentID), (ID<ResourceRules> Type, int Stored, int Capacity)>? _storedRegularResources;

	[Serialize(Optional = true)]
	private SortedDictionary<IntVector2, (ID<ResourceRules> Type, int Amount)>? _storedTypedGridResources;

	[Serialize(Optional = true, AlternateAliases = new string[] { "_storedFlexGridResources" })]
	private SortedDictionary<IntVector2, (ID<ResourceRules>? Type, int Amount)>? _storedUntypedGridResources;

	[Serialize(Optional = true)]
	private List<uint>? _crewSeeds;

	/// <summary>
	/// Gets the total number of crew stored in this StoredResourcesMemory.
	/// </summary>
	public int CrewCount => _crewSeeds?.Count ?? 0;

	/// <summary>
	/// Gets or sets the ship's crew capacity.
	/// </summary>
	public int CrewCapacity { get; set; }

	/// <summary>
	/// Creates a new empty StoredResourcesMemory.
	/// </summary>
	public StoredResourcesMemory()
	{
	}

	/// <summary>
	/// Creates a new StoredResourcesMemory that remembers the current resources for the specified ship.
	/// </summary>
	public StoredResourcesMemory(Ship ship, bool onlyStackable)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		foreach (ResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(ship).OfType<ResourceStorage>())
		{
			if (!onlyStackable || storage.ResourceTypeRules.IsStackable)
			{
				if (_storedRegularResources == null)
				{
					_storedRegularResources = new SortedDictionary<(IntVector2, ID<PartComponentRules>), (ID<ResourceRules>, int, int)>();
				}
				(IntVector2, ID<PartComponentRules>) key = (storage.Part.Location, storage.Rules.ID);
				_storedRegularResources.Add(key, (storage.ResourceType, storage.Resources, storage.MaxResources));
			}
		}
		foreach (TypedResourceGrid trg in TypedResourceGrid.GetAllOnShip(ship))
		{
			if (_storedTypedGridResources == null)
			{
				_storedTypedGridResources = new SortedDictionary<IntVector2, (ID<ResourceRules>, int)>();
			}
			foreach (TypedResourceGrid.ResourceTile tile in trg)
			{
				_storedTypedGridResources.Add(tile.ShipCell, (trg.ResourceType, tile.Resources));
			}
		}
		foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(ship))
		{
			if (_storedUntypedGridResources == null)
			{
				_storedUntypedGridResources = new SortedDictionary<IntVector2, (ID<ResourceRules>?, int)>();
			}
			foreach (FlexResourceGrid.ResourceTile tile2 in frg)
			{
				if (tile2.PreferredResourceType.Confirmed.HasValue)
				{
					if (_storedTypedGridResources == null)
					{
						_storedTypedGridResources = new SortedDictionary<IntVector2, (ID<ResourceRules>, int)>();
					}
					_storedTypedGridResources.Add(tile2.ShipCell, (tile2.PreferredResourceType.Confirmed.Value, tile2.Resources));
				}
				else
				{
					_storedUntypedGridResources.Add(tile2.ShipCell, (tile2.ResourceType, tile2.Resources));
				}
			}
		}
		if (ship.Crew.Assigned.Count > 0)
		{
			_crewSeeds = new List<uint>();
			foreach (CrewSoul c in ship.Crew.Assigned)
			{
				_crewSeeds.Add(c.AppearanceSeed);
			}
		}
		CrewCapacity = ship.Crew.TotalCrewCapacity;
	}

	/// <summary>
	/// Reads a StoredResourcesMemory from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected StoredResourcesMemory(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		SortedDictionary<(IntVector2 Part, ID<PartComponentRules> ComponentID), (ID<ResourceRules> Type, int Stored, int Capacity)>? storedRegularResources = _storedRegularResources;
		if (storedRegularResources != null)
		{
			storedRegularResources.RemoveAll((KeyValuePair<(IntVector2 Part, ID<PartComponentRules> ComponentID), (ID<ResourceRules> Type, int Stored, int Capacity)> kvp) => !GameApp.Rules.HasResourceRules(kvp.Value.Type));
		}
		SortedDictionary<IntVector2, (ID<ResourceRules> Type, int Amount)>? storedTypedGridResources = _storedTypedGridResources;
		if (storedTypedGridResources != null)
		{
			storedTypedGridResources.RemoveAll((KeyValuePair<IntVector2, (ID<ResourceRules> Type, int Amount)> kvp) => !GameApp.Rules.HasResourceRules(kvp.Value.Type));
		}
		SortedDictionary<IntVector2, (ID<ResourceRules>? Type, int Amount)>? storedUntypedGridResources = _storedUntypedGridResources;
		if (storedUntypedGridResources == null)
		{
			return;
		}
		storedUntypedGridResources.RemoveAll((KeyValuePair<IntVector2, (ID<ResourceRules>? Type, int Amount)> kvp) =>
		{
			ID<ResourceRules>? item = kvp.Value.Type;
			if (item.HasValue)
			{
				ID<ResourceRules> valueOrDefault = item.GetValueOrDefault();
				return !GameApp.Rules.HasResourceRules(valueOrDefault);
			}
			return false;
		});
	}

	/// <summary>
	/// Sets the resources on the specified ship to match those remembered by this StoredResourcesMemory.
	/// </summary>
	public void RestoreResources(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (_storedRegularResources != null)
		{
			foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(ship))
			{
				if (!(storage is TypedResourceGrid))
				{
					(IntVector2, ID<PartComponentRules>) key = (storage.Part.Location, storage.Rules.ID);
					if (_storedRegularResources.TryGetValue(key, out (ID<ResourceRules>, int, int) resources))
					{
						storage.Resources = resources.Item2;
					}
				}
			}
		}
		if (_storedTypedGridResources != null)
		{
			foreach (TypedResourceGrid trg in TypedResourceGrid.GetAllOnShip(ship))
			{
				foreach (TypedResourceGrid.ResourceTile tile in trg)
				{
					if (_storedTypedGridResources.TryGetValue(tile.ShipCell, out (ID<ResourceRules>, int) resources2) && trg.ResourceType == resources2.Item1)
					{
						tile.Resources = resources2.Item2;
					}
				}
			}
		}
		if (_storedUntypedGridResources != null)
		{
			foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(ship))
			{
				foreach (FlexResourceGrid.ResourceTile tile2 in frg)
				{
					(ID<ResourceRules>, int) resources4;
					if (_storedUntypedGridResources.TryGetValue(tile2.ShipCell, out (ID<ResourceRules>?, int) resources3))
					{
						tile2.SetResources(resources3.Item2, resources3.Item1.GetValueOrDefault());
					}
					else if (_storedTypedGridResources != null && _storedTypedGridResources.TryGetValue(tile2.ShipCell, out resources4))
					{
						tile2.SetResources(resources4.Item2, resources4.Item1);
					}
				}
			}
		}
		if (_crewSeeds == null)
		{
			return;
		}
		int capacity = ship.Crew.RemainingCrewCapacity;
		using TempQueue<CrewSoul> soulCache = TempQueue<CrewSoul>.Alloc();
		for (int i = 0; i < capacity && i < _crewSeeds.Count; i++)
		{
			soulCache.Enqueue(new CrewSoul(null, _crewSeeds[i]));
		}
		ship.Crew.CreateCrewsAtRandomParts(soulCache.Count, soulCache);
	}

	/// <summary>
	/// Sets the amount of resources stored in the specified regular resource storage.
	/// </summary>
	public void SetRegularStorage(IntVector2 part, ID<PartComponentRules> componentID, ID<ResourceRules> resourceType, int amount, int capacity)
	{
		if (_storedRegularResources == null)
		{
			_storedRegularResources = new SortedDictionary<(IntVector2, ID<PartComponentRules>), (ID<ResourceRules>, int, int)>();
		}
		_storedRegularResources[(part, componentID)] = (resourceType, amount, capacity);
	}

	/// <summary>
	/// Sets the amount of resources stored in the specified typed grid cell.
	/// </summary>
	public void SetTypedGridCell(IntVector2 cell, ID<ResourceRules> resourceType, int amount)
	{
		if (_storedTypedGridResources == null)
		{
			_storedTypedGridResources = new SortedDictionary<IntVector2, (ID<ResourceRules>, int)>();
		}
		_storedTypedGridResources[cell] = (resourceType, amount);
	}

	/// <summary>
	/// Sets the amount and type of resources stored in the specified flex grid cell.
	/// </summary>
	public void SetFlexGridCell(IntVector2 cell, ID<ResourceRules> resourceType, int amount)
	{
		if (_storedUntypedGridResources == null)
		{
			_storedUntypedGridResources = new SortedDictionary<IntVector2, (ID<ResourceRules>?, int)>();
		}
		_storedUntypedGridResources[cell] = ((resourceType != default(ID<ResourceRules>)) ? new ID<ResourceRules>?(resourceType) : ((ID<ResourceRules>?)null), amount);
	}

	/// <summary>
	/// Adds the specified amount of resources of the specified type to the existing resource pools, up to their capacities.
	/// </summary>
	/// <returns>The amount actually added.</returns>
	public int AddResources(ID<ResourceRules> resourceType, int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			return 0;
		}
		int originalAmount = amount;
		if (_storedRegularResources != null)
		{
			using TempList<(IntVector2, ID<PartComponentRules>)> keys = TempList<(IntVector2, ID<PartComponentRules>)>.Alloc(_storedRegularResources.Keys);
			foreach (var key in keys)
			{
				var (type, stored, capacity) = _storedRegularResources[key];
				if (type == resourceType && stored < capacity)
				{
					int delta = Mathx.Min(capacity - stored, amount);
					int newStored = stored + delta;
					_storedRegularResources[key] = (type, newStored, capacity);
					amount -= delta;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
		}
		int stackCapacity = resourceType.GetResourceRules().MaxStackSize;
		if (_storedTypedGridResources != null)
		{
			using TempList<IntVector2> cells = TempList<IntVector2>.Alloc(_storedTypedGridResources.Keys);
			foreach (IntVector2 cell in cells)
			{
				var (type2, stored2) = _storedTypedGridResources[cell];
				if (type2 == resourceType && stored2 < stackCapacity)
				{
					int delta2 = Mathx.Min(stackCapacity - stored2, amount);
					int newStored2 = stored2 + delta2;
					_storedTypedGridResources[cell] = (resourceType, newStored2);
					amount -= delta2;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
		}
		if (_storedUntypedGridResources != null)
		{
			using TempList<IntVector2> cells2 = TempList<IntVector2>.Alloc(_storedUntypedGridResources.Keys);
			foreach (IntVector2 cell2 in cells2)
			{
				(ID<ResourceRules>? Type, int Amount) tuple3 = _storedUntypedGridResources[cell2];
				ID<ResourceRules>? type3 = tuple3.Type;
				int stored3 = tuple3.Amount;
				ID<ResourceRules>? iD = type3;
				if (iD.HasValue && iD.GetValueOrDefault() == resourceType && stored3 < stackCapacity)
				{
					int delta3 = Mathx.Min(stackCapacity - stored3, amount);
					int newStored3 = stored3 + delta3;
					_storedUntypedGridResources[cell2] = (resourceType, newStored3);
					amount -= delta3;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
			foreach (IntVector2 cell3 in cells2)
			{
				var (type4, stored4) = _storedUntypedGridResources[cell3];
				if (!type4.HasValue)
				{
					int delta4 = Mathx.Min(stackCapacity, amount);
					_storedUntypedGridResources[cell3] = (resourceType, delta4);
					amount -= delta4;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
		}
		return originalAmount - amount;
	}

	/// <summary>
	/// Removes the specified amount of resources of the specified type from the existing resource pools, up to their available quantities.
	/// </summary>
	/// <returns>The amount actually removed.</returns>
	public int RemoveResources(ID<ResourceRules> resourceType, int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			return 0;
		}
		int originalAmount = amount;
		if (_storedUntypedGridResources != null)
		{
			using TempList<IntVector2> cells = TempList<IntVector2>.Alloc(_storedUntypedGridResources.Keys);
			foreach (IntVector2 cell in cells)
			{
				var (type, stored) = _storedUntypedGridResources[cell];
				if (type == (ID<ResourceRules>?)resourceType)
				{
					int delta = Mathx.Min(stored, amount);
					int newStored = stored - delta;
					_storedUntypedGridResources[cell] = ((newStored > 0) ? type : ((ID<ResourceRules>?)null), newStored);
					amount -= delta;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
		}
		if (_storedTypedGridResources != null)
		{
			using TempList<IntVector2> cells2 = TempList<IntVector2>.Alloc(_storedTypedGridResources.Keys);
			foreach (IntVector2 cell2 in cells2)
			{
				var (type2, stored2) = _storedTypedGridResources[cell2];
				if (type2 == resourceType && stored2 > 0)
				{
					int delta2 = Mathx.Min(stored2, amount);
					int newStored2 = stored2 - delta2;
					_storedTypedGridResources[cell2] = (type2, newStored2);
					amount -= delta2;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
		}
		if (_storedRegularResources != null)
		{
			using TempList<(IntVector2, ID<PartComponentRules>)> keys = TempList<(IntVector2, ID<PartComponentRules>)>.Alloc(_storedRegularResources.Keys);
			foreach (var key in keys)
			{
				var (type3, stored3, capacity) = _storedRegularResources[key];
				if (type3 == resourceType && stored3 > 0)
				{
					int delta3 = Mathx.Min(stored3, amount);
					int newStored3 = stored3 - delta3;
					_storedRegularResources[key] = (type3, newStored3, capacity);
					amount -= delta3;
					if (amount <= 0)
					{
						return originalAmount;
					}
				}
			}
		}
		return originalAmount - amount;
	}

	/// <summary>
	/// Fills the specified dictionaries with the total amount of each resource type and capacity stored in this StoredResourcesMemory.
	/// </summary>
	public void GetTotalResources(Dictionary<ID<ResourceRules>, int> resources, Dictionary<ID<ResourceRules>, int> capacities)
	{
		if (resources == null)
		{
			throw new ArgumentNullException("resources");
		}
		if (capacities == null)
		{
			throw new ArgumentNullException("capacities");
		}
		if (_storedRegularResources != null)
		{
			foreach (var (type, stored, capacity) in _storedRegularResources.Values)
			{
				resources.AddCount(type, stored);
				capacities.AddCount(type, capacity);
			}
		}
		if (_storedTypedGridResources != null)
		{
			foreach (var value in _storedTypedGridResources.Values)
			{
				ID<ResourceRules> type2 = value.Type;
				int stored2 = value.Amount;
				int stackCapacity = type2.GetResourceRules().MaxStackSize;
				resources.AddCount(type2, stored2);
				capacities.AddCount(type2, stackCapacity);
			}
		}
		if (_storedUntypedGridResources == null)
		{
			return;
		}
		foreach (var (type3, stored3) in _storedUntypedGridResources.Values)
		{
			if (type3.HasValue)
			{
				ID<ResourceRules> t = type3.GetValueOrDefault();
				int stackCapacity2 = t.GetResourceRules().MaxStackSize;
				resources.AddCount(t, stored3);
				capacities.AddCount(t, stackCapacity2);
			}
			else
			{
				capacities.AddCount(default, 1);
			}
		}
	}

	/// <summary>
	/// Gets the total amount of tiles on the ship.
	/// </summary>
	public int GetStasisUntypedTileCount()
	{
		return _storedUntypedGridResources?.Count ?? 0;
	}

	/// <summary>
	/// Fills a dictionary with a count of the tiles that have a preferred type.
	/// </summary>
	public void GetStasisTypedTiles(Dictionary<ID<ResourceRules>, int> typedTiles)
	{
		if (_storedTypedGridResources == null)
		{
			return;
		}
		foreach (KeyValuePair<IntVector2, (ID<ResourceRules>, int)> storedTypedGridResource in _storedTypedGridResources)
		{
			typedTiles.AddCount(storedTypedGridResource.Value.Item1, 1);
		}
	}

	/// <summary>
	/// Adds the specified crew seeds to this StoredResourcesMemory.
	/// </summary>
	/// <returns>The number of crew actually added, which may be less than the number requested.</returns>
	public int AddCrew(IEnumerable<uint> crewSeeds)
	{
		if (crewSeeds == null)
		{
			throw new ArgumentNullException("crewSeeds");
		}
		if (CrewCount >= CrewCapacity)
		{
			return 0;
		}
		int added = 0;
		foreach (uint seed in crewSeeds)
		{
			if (_crewSeeds == null)
			{
				_crewSeeds = new List<uint>();
			}
			_crewSeeds.Add(seed);
			added++;
			if (CrewCount >= CrewCapacity)
			{
				break;
			}
		}
		return added;
	}

	/// <summary>
	/// Removes up to the specified number of crew from this StoredResourcesMemory, optionally using them to populate the specified soul cache.
	/// </summary>
	/// <returns>The number of crew that were removed.</returns>
	public int RemoveCrew(int amount, Queue<CrewSoul>? soulCache = null)
	{
		if (_crewSeeds == null)
		{
			return 0;
		}
		amount = Mathx.Min(amount, _crewSeeds.Count);
		int start = _crewSeeds.Count - amount;
		if (soulCache != null)
		{
			for (int i = start; i < _crewSeeds.Count; i++)
			{
				soulCache.Enqueue(new CrewSoul(null, _crewSeeds[i]));
			}
		}
		_crewSeeds.RemoveRange(start, amount);
		return amount;
	}
}
