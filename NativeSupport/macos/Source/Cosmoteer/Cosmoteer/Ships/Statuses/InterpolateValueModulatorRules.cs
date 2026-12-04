using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "Interpolate")]
internal class InterpolateValueModulatorRules : ValueModulatorRules
{
	[Serialize]
	[PortableHash]
	public Range<float> InterpolationRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public float Exponent = 1f;

	[Serialize]
	[PortableHash]
	public override Range<float> AffectedValueRange { get; set; }

	protected override float GetModifierValue(in ValueModulationData data)
	{
		float tAffected = Mathx.Pow(Mathx.InverseLerp(AffectedValueRange, data.Value), Exponent);
		return Mathx.Lerp(InterpolationRange, tAffected);
	}
}
