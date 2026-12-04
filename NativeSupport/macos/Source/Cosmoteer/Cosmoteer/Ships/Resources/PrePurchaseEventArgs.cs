using Cosmoteer.Data;
using Cosmoteer.Resources;

namespace Cosmoteer.Ships.Resources;

internal class PrePurchaseEventArgs(ID<ResourceRules> resourceType, int quantityDelta, int moneyDelta)
{
	public ID<ResourceRules> ResourceType = resourceType;

	public int QuantityDelta = quantityDelta;

	public int MoneyDelta = moneyDelta;
}
