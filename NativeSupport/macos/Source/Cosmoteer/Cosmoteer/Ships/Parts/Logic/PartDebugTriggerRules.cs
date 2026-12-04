using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for debug trigger components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DebugTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDebugTriggerRules : PartComponentRules
{
	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDebugTrigger(this);
	}
}
