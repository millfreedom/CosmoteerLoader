using Cosmoteer.Ships.AI;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Stores rules for AI trade ship modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TradeShip")]
[ReflectivePortableHashing(Explicit = true)]
internal class AITradeShipModuleRules : AIStrategyModuleRules
{
	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AITradeShipModule();
	}
}
