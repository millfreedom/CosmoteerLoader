using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartPolledValue" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartPolledValue" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "PolledValue")]
internal class PartPolledValueRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentValueReferenceRules ValueSource;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? DefaultValue;

	public override PartComponent CreateComponent()
	{
		return new PartPolledValue(this);
	}
}
