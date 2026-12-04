using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI;

/// <summary>
/// The base class for rules governing ship AI strategy modules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(TypeFieldName = "Type", ValueFieldName = "")]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class AIStrategyModuleRules
{
	/// <summary>
	/// Returns a new AIStrategyModule based on this rules object.
	/// </summary>
	public abstract AIStrategyModule CreateModule(AIParameters? parameters);
}
