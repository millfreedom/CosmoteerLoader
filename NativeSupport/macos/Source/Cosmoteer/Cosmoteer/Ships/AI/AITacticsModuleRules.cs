using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for rules governing ship AI tactics modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class AITacticsModuleRules
{
	/// <summary>
	/// Returns a new AITacticsModule based on this rules object.
	/// </summary>
	public abstract AITacticsModule CreateModule(AIParameters? parameters);
}
