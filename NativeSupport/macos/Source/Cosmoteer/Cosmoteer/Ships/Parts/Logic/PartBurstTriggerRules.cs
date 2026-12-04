using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartBurstTrigger" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartBurstTrigger" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "BurstTrigger")]
internal class PartBurstTriggerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentTriggerReferenceRules Trigger;

	[Serialize]
	[PortableHash]
	public ModifiableInt BurstCount;

	[Serialize]
	[PortableHash]
	public ModifiableTime BurstDelay;

	public override PartComponent CreateComponent()
	{
		return new PartBurstTrigger(this);
	}
}
