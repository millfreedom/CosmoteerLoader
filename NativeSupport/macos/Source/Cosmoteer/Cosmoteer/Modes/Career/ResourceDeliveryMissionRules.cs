using Cosmoteer.Data;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Resources;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for dynamically generating resource delivery missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceDeliveryMissionRules
{
	/// <summary>
	/// Stores delivery mission rules for a specific resource type.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class DeliveryTypeRules
	{
		[Serialize]
		[PortableHash]
		public ID<ResourceRules> ResourceType;

		[Serialize(Optional = true)]
		[PortableHash]
		public float RandomWeight = 1f;

		[Serialize]
		[PortableHash]
		public Range<int> Quantity;

		[Serialize(Optional = true)]
		[PortableHash]
		public int RoundQuantityToMultiple = 1;
	}

	[Serialize]
	public ID<MissionMetatype> Metatype;

	[Serialize]
	[PortableHash]
	public Time TimeLimit;

	[Serialize]
	[PortableHash]
	public int SimultaneousMissionsPerStation;

	[Serialize]
	[PortableHash]
	public float RewardMoneyPerSellPrice;

	[Serialize(Optional = true)]
	[PortableHash]
	public int RoundRewardMoneyToMultiple = 1;

	[Serialize]
	[PortableHash]
	public DeliveryTypeRules[] DeliveryTypes;
}
