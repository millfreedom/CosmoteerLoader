using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for rules governing ship AI stasis modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class AIStasisModuleRules
{
	/// <summary>
	/// Returns a new AIStasisModule based on this rules object.
	/// </summary>
	public abstract AIStasisModule CreateModule(AIParameters? parameters);
}
