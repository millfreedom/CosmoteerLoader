using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Stores rules related to the automated NPC trade routes between FTL gates and stations.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class TradeRoutesRules
{
	[Serialize]
	[PortableHash]
	public float MaxTradeShipsPerEndpoint;

	[Serialize]
	[PortableHash]
	public int MaxSimultaneousTradeShipsPerStation;

	[Serialize]
	[PortableHash]
	public Range<Time> TradeShipSpawnInterval;

	[Serialize]
	[PortableHash]
	public float DestinationReachedDistance;

	[Serialize]
	[PortableHash]
	public float DestinationReachedSpeed;

	[Serialize]
	[PortableHash]
	public Time FtlRemoveDelay;

	[Serialize]
	[PortableHash]
	public float MinTradeShipSpawnDistFromEndpoints;

	[Serialize]
	[PortableHash]
	public StationResourceRules[] StationResourceTradeDeltas;
}
