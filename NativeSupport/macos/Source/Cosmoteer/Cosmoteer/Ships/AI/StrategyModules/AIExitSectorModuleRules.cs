using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// Stores rules for AI strategy modules that cause the ship to exit the sector
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ExitSector")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIExitSectorModuleRules : AIStrategyModuleRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsActivated;

	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public override AIStrategyModule CreateModule(AIParameters? parameters)
	{
		return new AIExitSectorModule();
	}
}
