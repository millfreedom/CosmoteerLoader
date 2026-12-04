using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// Stores rules for AI stasis modules that provide missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MissionProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIStasisMissionProviderModuleRules : AIStasisModuleRules
{
	/// <summary>
	/// Returns a new AIStasisModule based on this rules object.
	/// </summary>
	public override AIStasisModule CreateModule(AIParameters? parameters)
	{
		return new AIStasisMissionProviderModule();
	}
}
