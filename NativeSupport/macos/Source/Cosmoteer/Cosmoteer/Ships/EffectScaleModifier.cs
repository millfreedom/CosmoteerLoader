using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "EffectScale")]
internal class EffectScaleModifier : ValueModifier
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float Exponent = 1f;

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		float adjustedEffectScale = Mathx.Pow(data.EffectScale, Exponent);
		return GetValue(value, adjustedEffectScale);
	}
}
