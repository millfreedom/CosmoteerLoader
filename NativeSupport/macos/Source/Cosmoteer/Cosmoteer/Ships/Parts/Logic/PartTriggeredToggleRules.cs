using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part triggered toggle component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TriggeredToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTriggeredToggleRules : OperationalPartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? OnTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? OffTrigger;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool StartsOn;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartTriggeredToggle(this);
	}
}
