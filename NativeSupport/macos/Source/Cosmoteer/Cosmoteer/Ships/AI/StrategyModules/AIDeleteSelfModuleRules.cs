using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that cause the ship to immediately delete itself.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeleteSelf")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIDeleteSelfModuleRules : AIStrategyModuleRules
{
	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIDeleteSelfModule();
	}
}
