using Halfling;
using Halfling.Developer.Editing;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// Stores modifications that should be applied to perlin noise values near the edges of the texture.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public class PerlinNoiseEdgeEffects
{
	[Serialize(AlternateAliases = new string[] { "LeftEdgeEffect" }, Optional = true)]
	[Editable]
	public float LeftAdd;

	[Serialize(Optional = true)]
	[Editable]
	public float LeftMultiply = 1f;

	[Serialize(AlternateAliases = new string[] { "LeftEdgeEffectExponent" }, Optional = true)]
	[Editable]
	public float LeftExponent = 1f;

	[Serialize(AlternateAliases = new string[] { "RightEdgeEffect" }, Optional = true)]
	[Editable]
	public float RightAdd;

	[Serialize(Optional = true)]
	[Editable]
	public float RightMultiply = 1f;

	[Serialize(AlternateAliases = new string[] { "RightEdgeEffectExponent" }, Optional = true)]
	[Editable]
	public float RightExponent = 1f;

	[Serialize(AlternateAliases = new string[] { "TopEdgeEffect" }, Optional = true)]
	[Editable]
	public float TopAdd;

	[Serialize(Optional = true)]
	[Editable]
	public float TopMultiply = 1f;

	[Serialize(AlternateAliases = new string[] { "TopEdgeEffectExponent" }, Optional = true)]
	[Editable]
	public float TopExponent = 1f;

	[Serialize(AlternateAliases = new string[] { "BottomEdgeEffect" }, Optional = true)]
	[Editable]
	public float BottomAdd;

	[Serialize(Optional = true)]
	[Editable]
	public float BottomMultiply = 1f;

	[Serialize(AlternateAliases = new string[] { "BottomEdgeEffectExponent" }, Optional = true)]
	[Editable]
	public float BottomExponent = 1f;

	/// <summary>
	/// Modifies the specified value according to these edge effects.
	/// </summary>
	public void ModifyValue(ref float value, float xf, float yf)
	{
		float t = Mathx.Pow(1f - xf, LeftExponent);
		value += LeftAdd * t;
		value *= Mathx.UnclampedLerp(1f, LeftMultiply, t);
		float t2 = Mathx.Pow(xf, RightExponent);
		value += RightAdd * t2;
		value *= Mathx.UnclampedLerp(1f, RightMultiply, t2);
		float t3 = Mathx.Pow(1f - yf, TopExponent);
		value += TopAdd * t3;
		value *= Mathx.UnclampedLerp(1f, TopMultiply, t3);
		float t4 = Mathx.Pow(yf, BottomExponent);
		value += BottomAdd * t4;
		value *= Mathx.UnclampedLerp(1f, BottomMultiply, t4);
	}
}
