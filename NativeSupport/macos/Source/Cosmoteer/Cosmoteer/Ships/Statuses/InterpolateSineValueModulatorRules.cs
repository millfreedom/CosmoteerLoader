using System;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "InterpolateSine")]
internal class InterpolateSineValueModulatorRules : ValueModulatorRules
{
	[Serialize]
	[PortableHash]
	public Range<float> InterpolationRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertCurve;

	[Serialize]
	[PortableHash]
	public override Range<float> AffectedValueRange { get; set; }

	protected override float GetModifierValue(in ValueModulationData data)
	{
		float sinShift = (InvertCurve ? ((float)Math.PI / 2f) : 0f);
		float height = InterpolationRange.Max - InterpolationRange.Min;
		float offset = (InvertCurve ? InterpolationRange.Max : InterpolationRange.Min);
		float tAffected = Mathx.InverseLerp(AffectedValueRange, data.Value);
		return Mathx.Sin((float)Math.PI / 2f * tAffected - sinShift) * height + offset;
	}
}
