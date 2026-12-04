using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Stores rules for controlling what resources stations desire to buy or sell to trade ships.
/// </summary>
internal class StationResourceRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize]
	[PortableHash]
	public Range<float> PercentOfTypedTiles;

	[Serialize]
	[PortableHash]
	public Range<float> PercentOfUntypedTiles;
}
