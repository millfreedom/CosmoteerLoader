using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Stores rules controlling the probability that a tile spawns with a certain type of resources.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class TradeShipResourceRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize]
	[PortableHash]
	public float RandomWeight;

	[Serialize]
	[PortableHash]
	public Range<float> RandomQuantity;
}
