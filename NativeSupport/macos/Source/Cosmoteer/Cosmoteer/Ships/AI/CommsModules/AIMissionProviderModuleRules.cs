using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// Stores rules for AI comms modules that provide missions.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MissionProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIMissionProviderModuleRules : AICommsModuleRules
{
	/// <summary>
	/// Returns a new AICommsModule based on this rules object.
	/// </summary>
	public override AICommsModule CreateModule(AIParameters? parameters)
	{
		return new AIMissionProviderModule();
	}
}
