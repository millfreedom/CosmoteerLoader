using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that flee from nearby enemies.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FleeFromEnemies")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIFleeFromEnemiesModuleRules : AIStrategyModuleRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float FleeStartRange = float.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public float FleeStopRange = float.MaxValue;

	[Serialize]
	[PortableHash]
	public float FleeDistance;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RecallCrew;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<Time>? FtlAfter;

	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIFleeFromEnemiesModule(this);
	}
}
