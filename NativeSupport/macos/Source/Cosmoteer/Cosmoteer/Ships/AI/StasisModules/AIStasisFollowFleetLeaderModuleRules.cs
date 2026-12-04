using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// Stores rules for AI stasis modules that follow the fleet leader while in stasis.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FollowFleetLeader")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIStasisFollowFleetLeaderModuleRules : AIStasisModuleRules
{
	[Serialize]
	[PortableHash]
	public float DefaultStasisSpeed;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? AvoidableDoodadTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AvoidableDoodadBuffer;

	/// <summary>
	/// Returns a new AIStasisModule based on this rules object.
	/// </summary>
	public override AIStasisModule CreateModule(AIParameters? parameters)
	{
		return new AIStasisFollowFleetLeaderModule(this);
	}
}
