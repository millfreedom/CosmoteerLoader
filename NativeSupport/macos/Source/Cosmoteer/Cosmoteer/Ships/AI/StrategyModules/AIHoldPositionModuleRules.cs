using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that hold their spawn position.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "HoldPosition")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIHoldPositionModuleRules : AIStrategyModuleRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool HoldRotation;

	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIHoldPositionModule(this);
	}
}
