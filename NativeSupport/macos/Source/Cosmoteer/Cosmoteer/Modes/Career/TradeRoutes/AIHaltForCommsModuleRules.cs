using Cosmoteer.Ships.AI;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Stores rules for AI "halt for comms" modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "HaltForComms")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIHaltForCommsModuleRules : AIStrategyModuleRules
{
	[Serialize]
	[PortableHash]
	public bool HaltForTrade;

	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIHaltForCommsModule(this);
	}
}
