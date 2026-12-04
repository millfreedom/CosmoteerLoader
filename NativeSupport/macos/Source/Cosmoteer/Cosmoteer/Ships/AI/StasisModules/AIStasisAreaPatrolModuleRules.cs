using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// Stores rules for AI stasis modules that patrol an area while in stasis.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaPatrol")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIStasisAreaPatrolModuleRules : AIStasisModuleRules
{
	[Serialize]
	[PortableHash]
	public float DefaultPatrolRadius;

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
		return new AIStasisAreaPatrolModule(this);
	}
}
