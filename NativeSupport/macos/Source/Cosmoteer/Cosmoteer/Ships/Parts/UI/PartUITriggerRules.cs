using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.UI;

/// <summary>
/// Stores rules for a part UI trigger component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UITrigger")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartUITriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<PartTriggerGuiRules> TriggerID;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequiresCommand = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ComponentTriggerReferenceRules? AutoTrigger;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartUITrigger(this);
	}
}
