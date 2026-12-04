using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartValueChangeTrigger" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartValueChangeTrigger" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ValueChangeTrigger")]
internal class PartValueChangeTriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentValueReferenceRules ValueSource;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerOnIncrease = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool TriggerOnDecrease = true;

	public override PartComponent CreateComponent()
	{
		return new PartValueChangeTrigger(this);
	}
}
