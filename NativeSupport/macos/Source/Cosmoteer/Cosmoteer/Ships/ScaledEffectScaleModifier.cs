using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ScaledEffectScale")]
internal class ScaledEffectScaleModifier : EffectScaleModifier
{
	[Serialize]
	[PortableHash]
	public float Scale;

	/// <summary>
	/// The value that <see cref="F:Cosmoteer.Ships.ScaledEffectScaleModifier.Scale" /> will scale the EffectScale towards.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public float Basis;

	public override float GetValue<TStatus>(float value, in ValueModificationData<TStatus> data)
	{
		float scaled = (data.EffectScale - Basis) * Scale + Basis;
		float adjustedEffectScale = Mathx.Pow(scaled, Exponent);
		return GetValue(value, adjustedEffectScale);
	}
}
