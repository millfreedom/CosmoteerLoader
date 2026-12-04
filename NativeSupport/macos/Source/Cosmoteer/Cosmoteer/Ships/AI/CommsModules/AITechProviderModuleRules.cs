using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.CommsModules;

/// <summary>
/// Stores rules for AI comms modules that provide part techs.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TechProvider")]
[ReflectivePortableHashing(Explicit = true)]
internal class AITechProviderModuleRules : AICommsModuleRules
{
	/// <summary>
	/// Returns a new AICommsModule based on this rules object.
	/// </summary>
	public override AICommsModule CreateModule(AIParameters? parameters)
	{
		return new AITechProviderModule();
	}
}
