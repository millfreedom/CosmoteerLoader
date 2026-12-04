using Halfling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.ValueCombination;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NormalizedAdd")]
internal class NormalizedAddCombinerRules : ValueCombinerRules
{
	/// <summary>
	/// The range to use for lerp and inverse-lerp operations.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ValueRange = new Range<float>(float.MinValue, float.MaxValue);

	/// <summary>
	/// The exponent applied to (1-normalizedBaseValue) before multiplication with the normalizedOtherValue.
	/// </summary>
	[Serialize]
	[PortableHash]
	public float InverseValueExponent;

	/// <summary>
	/// Whether positive input values should be reduced by the inverse value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ReducePositiveValues = true;

	/// <summary>
	/// Whether negative input values should be reduced by the inverse value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ReduceNegativeValues = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public float MinFactor;

	public override float Combine(float baseValue, float otherValue)
	{
		float normalizedBase = Mathx.UnclampedInverseLerp(ValueRange, baseValue);
		float normalizedOther = Mathx.UnclampedInverseLerp(ValueRange, otherValue);
		float normalizedCombined = normalizedBase + normalizedOther * CalculateModifier(normalizedBase, otherValue);
		return Mathx.Lerp(ValueRange, normalizedCombined);
	}

	private float CalculateModifier(float normalizedBase, float otherValue)
	{
		if ((otherValue >= 0f && ReducePositiveValues) || (otherValue < 0f && ReduceNegativeValues))
		{
			return Mathx.Pow(1f - normalizedBase * (1f - MinFactor), InverseValueExponent);
		}
		return 1f;
	}
}
