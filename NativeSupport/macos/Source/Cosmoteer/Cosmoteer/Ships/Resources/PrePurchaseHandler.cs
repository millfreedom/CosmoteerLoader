using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling.Collections;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Handles resource pre-purchase related data and operations.
/// </summary>
internal class PrePurchaseHandler : IDisposable
{
	private readonly Dictionary<Ship, CostedResourceMap> _prePurchases = new Dictionary<Ship, CostedResourceMap>();

	/// <summary>
	/// Whether the handler has any current pre-purchases.
	/// </summary>
	public bool HasPendingPrePurchasedResources => _prePurchases.Count > 0;

	/// <summary>
	/// The buyers with current pre-purchases.
	/// </summary>
	public IEnumerable<Ship> Buyers => _prePurchases.Keys;

	/// <summary>
	/// Invoked on addition or removal of pre-purchased resources.
	/// </summary>
	public event EventHandler<PrePurchaseEventArgs>? PrePurchasesChanged;

	public void WriteTo(GenericSerialWriter writer)
	{
		writer.Write(_prePurchases);
	}

	public void ReadFrom(GenericSerialReader reader)
	{
		_prePurchases.AddRange(reader.Read<Dictionary<Ship, CostedResourceMap>>());
	}

	/// <summary>
	/// Returns all pre-purchases in the handler, ignoring the <see cref="T:Cosmoteer.Ships.Ship" /> buyer.
	/// </summary>
	public IEnumerable<(ID<ResourceRules>, IReadOnlyCostedQuantities)> GetAllPrePurchases()
	{
		foreach (var (_, shipPurchases) in _prePurchases)
		{
			foreach (var (resourceType, purchases) in shipPurchases)
			{
				yield return (resourceType, purchases);
			}
		}
	}

	/// <summary>
	/// Returns all pre-purchases in the handler.
	/// </summary>
	public IEnumerable<(Ship, IReadOnlyCostedResourceMap)> GetPrePurchases()
	{
		foreach (var (key, value) in _prePurchases)
		{
			yield return (key, value);
		}
	}

	/// <summary>
	/// Returns all pre-purchases by the specified <paramref name="buyer" />.
	/// </summary>
	public IEnumerable<(ID<ResourceRules>, IReadOnlyCostedQuantities)> GetPrePurchases(Ship buyer)
	{
		if (!_prePurchases.TryGetValue(buyer, out CostedResourceMap resourceMap))
		{
			return Enumerable.Empty<(ID<ResourceRules>, IReadOnlyCostedQuantities)>();
		}
		return resourceMap;
	}

	/// <summary>
	/// Returns all pre-purchases of the specified <paramref name="resourceType" /> by the specified <paramref name="buyer" />.
	/// </summary>
	public IReadOnlyCostedQuantities GetPrePurchases(Ship buyer, ID<ResourceRules> resourceType)
	{
		return _prePurchases[buyer].GetResources(resourceType);
	}

	/// <summary>
	/// Returns whether a <see cref="T:Cosmoteer.Ships.Resources.CostedResourceMap" /> exists for <paramref name="buyer" /> and outputs it if so.
	/// </summary>
	public bool TryGetPrePurchases(Ship buyer, [MaybeNullWhen(false)] out IReadOnlyCostedResourceMap buyerPurchases)
	{
		bool succeeded = _prePurchases.TryGetValue(buyer, out CostedResourceMap map);
		buyerPurchases = map;
		return succeeded;
	}

	/// <summary>
	/// Returns whether an <see cref="T:Cosmoteer.Ships.Resources.IReadOnlyCostedQuantities" /> exists for <paramref name="buyer" /> and <paramref name="resourceType" /> and outputs it if so.
	/// </summary>
	public bool TryGetPrePurchases(Ship buyer, ID<ResourceRules> resourceType, [MaybeNullWhen(false)] out IReadOnlyCostedQuantities purchases)
	{
		purchases = null;
		if (_prePurchases.TryGetValue(buyer, out CostedResourceMap map))
		{
			return map.TryGetResources(resourceType, out purchases);
		}
		return false;
	}

	/// <summary>
	/// Returns the total quantity of resources of <paramref name="resourceType" /> currently pre-purchased by <paramref name="buyer" />.
	/// </summary>
	public int GetPrePurchasedQuantity(Ship buyer, ID<ResourceRules> resourceType)
	{
		if (!_prePurchases.TryGetValue(buyer, out CostedResourceMap shipPurchases))
		{
			return 0;
		}
		return shipPurchases.GetTotalQuantity(resourceType);
	}

	/// <summary>
	/// Adds a pre-purchase by <paramref name="buyer" /> for <paramref name="quantity" /> <paramref name="resourceType" /> at <paramref name="price" />.
	/// </summary>
	public void AddPrePurchase(Ship buyer, ID<ResourceRules> resourceType, int quantity, int price)
	{
		if (buyer == null)
		{
			throw new ArgumentNullException("buyer");
		}
		if (quantity < 0)
		{
			throw new ArgumentOutOfRangeException("quantity");
		}
		if (quantity != 0)
		{
			if (!_prePurchases.TryGetValue(buyer, out CostedResourceMap buyerPurchases))
			{
				_prePurchases.Add(buyer, buyerPurchases = new CostedResourceMap());
			}
			buyerPurchases.AddResources(resourceType, quantity, price);
			PrePurchasesChanged?.Invoke(this, new PrePurchaseEventArgs(resourceType, quantity, -quantity * price));
		}
	}

	/// <summary>
	/// Removes up to <paramref name="quantity" /> of <paramref name="resourceType" /> pre-purchased by <paramref name="buyer" />.
	/// </summary>
	/// <returns>The actual quantity of removed resources and their total value.</returns>
	public CostedQuantityTotal RemovePrePurchases(Ship buyer, ID<ResourceRules> resourceType, int quantity)
	{
		ArgumentNullException.ThrowIfNull(buyer, "buyer");
		if (quantity == 0)
		{
			return default;
		}
		if (!_prePurchases.TryGetValue(buyer, out CostedResourceMap map))
		{
			return default;
		}
		CostedQuantityTotal total = map.RemoveResources(resourceType, quantity);
		if (map.Count == 0)
		{
			_prePurchases.Remove(buyer);
			map.Dispose();
		}
		PrePurchasesChanged?.Invoke(this, new PrePurchaseEventArgs(resourceType, -total.Quantity, total.TotalValue));
		return total;
	}

	/// <summary>
	/// Removes all pre-purchases of <paramref name="resourceType" /> by <paramref name="buyer" />.
	/// </summary>
	/// <returns>The quantity of removed resources and their total value.</returns>
	public CostedQuantityTotal RemovePrePurchases(Ship buyer, ID<ResourceRules> resourceType)
	{
		ArgumentNullException.ThrowIfNull(buyer, "buyer");
		if (!_prePurchases.TryGetValue(buyer, out CostedResourceMap resourceMap))
		{
			return default;
		}
		CostedQuantityTotal total = resourceMap.RemoveResources(resourceType);
		if (resourceMap.Count == 0)
		{
			_prePurchases.Remove(buyer);
			resourceMap.Dispose();
		}
		return total;
	}

	/// <summary>
	/// Removes all pre-purchases by <paramref name="buyer" />.
	/// </summary>
	/// <returns>The quantity of removed resources and their total value.</returns>
	public CostedQuantityTotal RemovePrePurchases(Ship buyer)
	{
		ArgumentNullException.ThrowIfNull(buyer, "buyer");
		if (!_prePurchases.Remove(buyer, out CostedResourceMap resourceMap))
		{
			return default;
		}
		CostedQuantityTotal total = default;
		foreach (var item in resourceMap)
		{
			ID<ResourceRules> resourceType = item.resourceType;
			IReadOnlyCostedQuantities purchases = item.purchases;
			CostedQuantityTotal resourceTotal = purchases.GetTotals();
			total += resourceTotal;
			PrePurchasesChanged?.Invoke(this, new PrePurchaseEventArgs(resourceType, -resourceTotal.Quantity, resourceTotal.TotalValue));
		}
		resourceMap.Dispose();
		return total;
	}

	/// <summary>
	/// Clears the handler of all pre-purchases.
	/// </summary>
	public void ClearPrePurchases()
	{
		foreach (CostedResourceMap resourceMap in _prePurchases.Values)
		{
			resourceMap.Dispose();
		}
		_prePurchases.Clear();
	}

	public void Dispose()
	{
		ClearPrePurchases();
	}
}
