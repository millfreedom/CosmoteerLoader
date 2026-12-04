using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that patrol an area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaPatrol")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIAreaPatrolModuleRules : AIStrategyModuleRules
{
	[Serialize]
	[PortableHash]
	public float DefaultPatrolRadius;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? AvoidableDoodadTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AvoidableDoodadBuffer;

	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIAreaPatrolModule(this);
	}
}
