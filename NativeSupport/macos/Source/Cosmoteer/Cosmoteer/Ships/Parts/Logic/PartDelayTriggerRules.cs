using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part delay trigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DelayTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartDelayTriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	[Serialize]
	[PortableHash]
	public ModifiableTime Delay;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartDelayTrigger(this);
	}
}
