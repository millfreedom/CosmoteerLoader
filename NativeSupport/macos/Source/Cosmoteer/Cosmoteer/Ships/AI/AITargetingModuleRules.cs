using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for rules governing ship AI targeting modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class AITargetingModuleRules
{
	/// <summary>
	/// Returns a new AITargetingModule based on this rules object.
	/// </summary>
	public abstract AITargetingModule CreateModule(AIParameters? parameters);
}
