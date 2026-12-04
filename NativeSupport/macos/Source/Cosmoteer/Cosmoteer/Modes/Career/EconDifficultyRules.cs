using Cosmoteer.Data;
using Cosmoteer.Localization;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for a particular difficulty level.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class EconDifficultyRules
{
	[Serialize]
	[PortableHash]
	public ID<EconDifficultyRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString TipKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsDefault;

	[Serialize]
	[PortableHash]
	public int StartingMoney;

	[Serialize]
	[PortableHash]
	public int StartingFame;

	[Serialize(Optional = true)]
	[PortableHash]
	public float EnemyResourceDropRateFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float SelfResourceDropRateFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MoneyRewardFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float FameRewardFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ReputationRewardFactor = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ResourceSaleRefund = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ConstructionMode ConstructionMode = ConstructionMode.CrewResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DisabledInIronmanMode;
}
