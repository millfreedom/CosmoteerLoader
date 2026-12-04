using Cosmoteer.Localization;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for the reputation required to earn a specific title.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ReputationTitleRules
{
	[Serialize]
	[PortableHash]
	public int Reputation;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString TipKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MissionMoneyRewardFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ResourceBuyCostFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ResourceSellCostFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float CrewBuyCostFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float TechBuyCostFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float WantedDurationFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float WantedSearchRadiusFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public int WantedPoliceCount;

	[Serialize(Optional = true)]
	[PortableHash]
	public float WantedPayoffMultiple;
}
