using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for rules governing ship AI comms modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class AICommsModuleRules
{
	/// <summary>
	/// Returns a new AICommsModule based on this rules object.
	/// </summary>
	public abstract AICommsModule CreateModule(AIParameters? parameters);
}
