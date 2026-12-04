using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// <inheritdoc cref="T:Cosmoteer.Ships.Resources.IReadOnlyCostedResourceMap" />
/// </summary>
internal class CostedResourceMap : IReadOnlyCostedResourceMap, IEnumerable<(ID<ResourceRules> resourceType, IReadOnlyCostedQuantities purchases)>, IEnumerable, IDisposable
{
	[Serialize(Alias = "")]
	private readonly Dictionary<ID<ResourceRules>, CostedQuantities> _resources = new Dictionary<ID<ResourceRules>, CostedQuantities>();

	public int Count => _resources.Count;

	public IReadOnlyCostedQuantities GetResources(ID<ResourceRules> resourceType)
	{
		return _resources[resourceType];
	}

	public bool TryGetResources(ID<ResourceRules> resourceType, [MaybeNullWhen(false)] out IReadOnlyCostedQuantities resources)
	{
		if (_resources.TryGetValue(resourceType, out CostedQuantities collection))
		{
			resources = collection;
			return true;
		}
		resources = null;
		return false;
	}

	public int GetTotalQuantity(ID<ResourceRules> resourceType)
	{
		if (!_resources.TryGetValue(resourceType, out CostedQuantities quantities))
		{
			return 0;
		}
		int total = 0;
		foreach (var (quantity, _) in quantities)
		{
			total += quantity;
		}
		return total;
	}

	public int GetTotalValue()
	{
		int total = 0;
		foreach (CostedQuantities collection in _resources.Values)
		{
			total += collection.GetTotalValue();
		}
		return total;
	}

	/// <summary>
	/// Adds a purchase for <paramref name="quantity" /> of <paramref name="resourceType" /> at <paramref name="price" />.
	/// </summary>
	public void AddResources(ID<ResourceRules> resourceType, int quantity, int price)
	{
		if (!_resources.TryGetValue(resourceType, out CostedQuantities collection))
		{
			_resources.Add(resourceType, collection = CostedQuantities.Alloc());
		}
		collection.Add(quantity, price);
	}

	/// <summary>
	/// Removes up to <paramref name="quantity" /> from purchases of <paramref name="resourceType" />, beginning with the most expensive.
	/// </summary>
	/// <returns>The actual quantity removed and its total value.</returns>
	public CostedQuantityTotal RemoveResources(ID<ResourceRules> resourceType, int quantity)
	{
		if (!_resources.TryGetValue(resourceType, out CostedQuantities collection))
		{
			return default;
		}
		CostedQuantityTotal total = collection.RemoveQuantity(quantity);
		if (collection.Count == 0)
		{
			_resources.Remove(resourceType);
			collection.Dispose();
		}
		return total;
	}

	/// <summary>
	/// Removes all purchases of <paramref name="resourceType" />.
	/// </summary>
	/// <returns>The quantity removed and its total value.</returns>
	public CostedQuantityTotal RemoveResources(ID<ResourceRules> resourceType)
	{
		if (!_resources.Remove(resourceType, out CostedQuantities collection))
		{
			return default;
		}
		CostedQuantityTotal total = collection.GetTotals();
		collection.Dispose();
		return total;
	}

	public void Clear()
	{
		foreach (CostedQuantities collection in _resources.Values)
		{
			collection.Dispose();
		}
		_resources.Clear();
	}

	public IEnumerator<(ID<ResourceRules> resourceType, IReadOnlyCostedQuantities purchases)> GetEnumerator()
	{
		foreach (var (key, value) in _resources)
		{
			yield return (resourceType: key, purchases: value);
		}
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	public void Dispose()
	{
		Clear();
	}
}
