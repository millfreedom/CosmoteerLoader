using Halfling.Serialization;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// A quantity with a specified per-unit price.
/// </summary>
public struct CostedQuantity(int quantity, int pricePerUnit)
{
	[Serialize(AlternateAliases = new string[] { "0" })]
	public int Quantity = quantity;

	[Serialize(AlternateAliases = new string[] { "1" })]
	public int PricePerUnit = pricePerUnit;

	public int TotalValue => Quantity * PricePerUnit;

	public void Deconstruct(out int quantity, out int price)
	{
		quantity = Quantity;
		price = PricePerUnit;
	}
}
