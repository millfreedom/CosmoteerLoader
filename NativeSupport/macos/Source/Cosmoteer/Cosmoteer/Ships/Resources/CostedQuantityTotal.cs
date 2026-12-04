using System.Collections.Generic;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// A quantity and its total value.
/// </summary>
public struct CostedQuantityTotal(int quantity, int totalValue)
{
	public int Quantity = quantity;

	public int TotalValue = totalValue;

	/// <summary>
	/// Returns a <see cref="T:Cosmoteer.Ships.Resources.CostedQuantityTotal" /> representing the total quantity and value of <paramref name="costedQuantity" />.
	/// </summary>
	public static CostedQuantityTotal From(CostedQuantity costedQuantity)
	{
		return new CostedQuantityTotal(costedQuantity.Quantity, costedQuantity.TotalValue);
	}

	/// <summary>
	/// Returns a <see cref="T:Cosmoteer.Ships.Resources.CostedQuantityTotal" /> representing the total quantity and value of <paramref name="costedQuantities" />.
	/// </summary>
	public static CostedQuantityTotal From(IEnumerable<CostedQuantity> costedQuantities)
	{
		CostedQuantityTotal total = default;
		foreach (CostedQuantity costedQuantity in costedQuantities)
		{
			total.Quantity += costedQuantity.Quantity;
			total.TotalValue += costedQuantity.TotalValue;
		}
		return total;
	}

	public void Deconstruct(out int totalQuantity, out int totalValue)
	{
		totalQuantity = Quantity;
		totalValue = TotalValue;
	}

	public static CostedQuantityTotal operator +(CostedQuantityTotal a, CostedQuantityTotal b)
	{
		return new CostedQuantityTotal(a.Quantity + b.Quantity, a.TotalValue + b.TotalValue);
	}

	public static CostedQuantityTotal operator -(CostedQuantityTotal a, CostedQuantityTotal b)
	{
		return new CostedQuantityTotal(a.Quantity - b.Quantity, a.TotalValue - b.TotalValue);
	}

	public static CostedQuantityTotal operator +(CostedQuantityTotal a, CostedQuantity b)
	{
		return new CostedQuantityTotal(a.Quantity + b.Quantity, a.TotalValue + b.TotalValue);
	}

	public static CostedQuantityTotal operator -(CostedQuantityTotal a, CostedQuantity b)
	{
		return new CostedQuantityTotal(a.Quantity - b.Quantity, a.TotalValue - b.TotalValue);
	}
}
