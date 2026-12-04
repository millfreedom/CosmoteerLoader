using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part toggle trigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ToggleTrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartToggleTriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Toggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerWhenOn = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerWhenOff = true;

	/// <summary>
	/// Whether the component can trigger without being operational, as long as it has no operational toggle, or the toggle is already true.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowOperationalBypass;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartToggleTrigger(this);
	}
}
