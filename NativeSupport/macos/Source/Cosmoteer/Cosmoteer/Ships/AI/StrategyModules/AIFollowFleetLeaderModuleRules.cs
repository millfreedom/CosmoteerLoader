using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that follow the fleet leader.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FollowFleetLeader")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIFollowFleetLeaderModuleRules : AIStrategyModuleRules
{
	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIFollowFleetLeaderModule();
	}
}
