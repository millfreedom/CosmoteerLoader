using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// Stores rules for an AI stasis modules that causes the spawner to immediately delete itself.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DeleteSelf")]
[ReflectivePortableHashing(Explicit = true)]
internal class AIStasisDeleteSelfModuleRules : AIStasisModuleRules
{
	/// <summary>
	/// Returns a new AIStasisModule based on this rules object.
	/// </summary>
	public override AIStasisModule CreateModule(AIParameters? parameters)
	{
		return new AIStasisDeleteSelfModule();
	}
}
