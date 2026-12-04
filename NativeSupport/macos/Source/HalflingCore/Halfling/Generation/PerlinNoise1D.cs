using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Generation;

/// <summary>
/// Generates one-dimensional Perlin noise.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public class PerlinNoise1D
{
	/// <summary>
	/// Gets or sets a value used to hash the input coordinates.
	/// A PerlinNoise1D with the same seed value (and other properties)
	/// will always produce the same output for a given input coordinate.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public uint Seed { get; set; }

	/// <summary>
	/// Gets or sets the size in units of the underlying Perlin noise grid.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float GridSize { get; set; } = 1f;

	/// <summary>
	/// If not zero, the outputted values will repeat every this number
	/// of coordinate steps.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int Repeat { get; set; }

	/// <summary>
	/// Gets or sets the number of iterations used to generate the final noise value.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public int Octaves { get; set; } = 1;

	/// <summary>
	/// Gets or sets the factor by which the strength each further octave iteration will be multiplied.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float Persistence { get; set; } = 0.5f;

	/// <summary>
	/// Gets or sets the power to which output values are raised before they are scaled, shifted, and clamped.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float OutputExponent { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the factor by which output values are multiplied after they are exponentiated and before they are shifted and clamped.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float OutputScale { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the amount added to the output values after they are exponentiated and scaled and before they are clamped.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public float OutputShift { get; set; }

	/// <summary>
	/// Gets or sets the range to which output values will be clamped after they are exponentiated, scaled, and shifted.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public Range<float> ClampOutput { get; set; } = new Range<float>(-1f, 1f);

	/// <summary>
	/// Returns the Perlin noise value at the specified point.
	/// Without any octaves, clamping, or scaling, the returned value will be in the range [-1, 1].
	/// </summary>
	public float GetValue(float x, uint extraSeed = 0u)
	{
		float total = 0f;
		if (!OutputScale.Equals(0f))
		{
			x *= GridSize;
			int frequency = 1;
			float amplitude = 1f;
			uint seed = Seed ^ GetHash(extraSeed);
			for (int i = 0; i < Octaves; i++)
			{
				float octaveVal = GetOctaveValue(x * (float)frequency, Repeat * frequency, seed);
				total += octaveVal * amplitude;
				amplitude *= Persistence;
				frequency *= 2;
			}
		}
		total = Mathx.Pow(Mathx.Abs(total), OutputExponent) * (float)Mathx.Sign(total);
		total *= OutputScale;
		total += OutputShift;
		return Mathx.Clamp(total, ClampOutput.Min, ClampOutput.Max);
	}

	/// <summary>
	/// Returns the perlin noise value for a particular octave level.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float GetOctaveValue(float x, int repeat, uint seed)
	{
		int xi0 = (int)Mathx.Floor(x);
		int xi1 = xi0 + 1;
		float u = Fade(x - (float)xi0);
		if (repeat > 0)
		{
			xi0 = Mathx.Wrap(xi0, repeat);
			xi1 = Mathx.Wrap(xi1, repeat);
		}
		return Lerp(GetGradientValue(xi0, seed), GetGradientValue(xi1, seed), u);
	}

	/// <summary>
	/// Returns a gradient value for the specified coordiantes.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float GetGradientValue(int x, uint seed)
	{
		uint hash = GetHash((seed * 397) ^ (uint)x);
		return (float)hash / 4.2949673E+09f * 2f - 1f;
	}

	/// <summary>
	/// Returns a hash for the specified value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static uint GetHash(uint x)
	{
		x = ((x >> 16) ^ x) * 73244475;
		x = ((x >> 16) ^ x) * 73244475;
		x = (x >> 16) ^ x;
		return x;
	}

	/// <summary>
	/// Perlin noise fade function.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float Fade(float t)
	{
		return t * t * t * (t * (t * 6f - 15f) + 10f);
	}

	/// <summary>
	/// Returns 'from' linearly interpolated towards 'to' by 't'.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float Lerp(float from, float to, float t)
	{
		return from + (to - from) * t;
	}
}
