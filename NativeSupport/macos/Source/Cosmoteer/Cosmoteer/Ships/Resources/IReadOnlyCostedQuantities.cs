using System.Collections;
using System.Collections.Generic;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// A collection of <see cref="T:Cosmoteer.Ships.Resources.CostedQuantity" /> entries in price-ascending order.
/// </summary>
public interface IReadOnlyCostedQuantities : IEnumerable<CostedQuantity>, IEnumerable
{
	/// <summary>
	/// Gets the element at the specified index.
	/// </summary>
	CostedQuantity this[int index] { get; }

	/// <summary>
	/// The number of <see cref="T:Cosmoteer.Ships.Resources.CostedQuantity" /> contained in the collection.
	/// </summary>
	int Count { get; }

	/// <summary>
	/// Calculates the total quantity and value in the collection.
	/// </summary>
	CostedQuantityTotal GetTotals();

	/// <summary>
	/// Calculates the total value in the collection.
	/// </summary>
	int GetTotalValue();

	/// <summary>
	/// Calculates the minimum (cheapest first) total value for the specified <paramref name="quantity" />.
	/// </summary>
	int GetTotalCost(int quantity);

	/// <summary>
	/// Calculates the maximum (most expensive first) total value for the specified <paramref name="quantity" />.
	/// </summary>
	int GetTotalRefund(int quantity);

	/// <summary>
	/// Calculates the total quantity in the collection.
	/// </summary>
	int GetTotalQuantity();
}
