using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Parts.Logic.PartSmoothedValue" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Parts.Logic.PartSmoothedValue" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "SmoothedValue")]
internal class PartSmoothedValueRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ComponentValueReferenceRules ValueSource;

	[Serialize]
	[PortableHash]
	public ModifiableFloat MaxDelta;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? StartValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Deterministic = true;

	public override PartComponent CreateComponent()
	{
		return new PartSmoothedValue(this);
	}
}
