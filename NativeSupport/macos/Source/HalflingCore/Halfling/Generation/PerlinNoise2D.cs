using System;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Generation;

/// <summary>
/// Generates two-dimensional Perlin noise.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public class PerlinNoise2D
{
	private static readonly Vector2[] GRADIENTS;

	/// <summary>
	/// Gets or sets a value used to hash the input coordinates.
	/// A PerlinNoise2D with the same seed value (and other properties)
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
	public Vector2 GridSize { get; set; } = Vector2.One;

	/// <summary>
	/// If not zero, the outputted values will repeat every this number of coordinate steps for the corresponding dimension.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public IntVector2 Repeat { get; set; }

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
	/// Static initializer.
	/// </summary>
	static PerlinNoise2D()
	{
		GRADIENTS = new Vector2[256];
		float factor = Vector2.One.Length;
		for (int i = 0; i < GRADIENTS.Length; i++)
		{
			float a = (float)Math.PI * 2f / (float)GRADIENTS.Length * (float)i;
			GRADIENTS[i] = Vector2.FromAngle(a) * factor;
		}
	}

	/// <summary>
	/// Returns the Perlin noise value at the specified point.
	/// </summary>
	public float GetValue(Vector2 point, uint extraSeed = 0u)
	{
		return GetValue(point.X, point.Y, extraSeed);
	}

	/// <summary>
	/// Returns the Perlin noise value at the specified point.
	/// Without any octaves, clamping, or scaling, the returned value will be in the range [-1, 1].
	/// </summary>
	public float GetValue(float x, float y, uint extraSeed = 0u)
	{
		float total = 0f;
		if (!OutputScale.Equals(0f))
		{
			x *= GridSize.X;
			y *= GridSize.Y;
			int frequency = 1;
			float amplitude = 1f;
			uint seed = Seed ^ GetHash(extraSeed);
			for (int i = 0; i < Octaves; i++)
			{
				float octaveVal = GetOctaveValue(x * (float)frequency, y * (float)frequency, Repeat.X * frequency, Repeat.Y * frequency, seed);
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
	private static float GetOctaveValue(float x, float y, int repeatX, int repeatY, uint seed)
	{
		int xi0 = (int)Mathx.Floor(x);
		int yi0 = (int)Mathx.Floor(y);
		int xi1 = xi0 + 1;
		int yi1 = yi0 + 1;
		float xf = x - (float)xi0;
		float yf = y - (float)yi0;
		float u = Fade(xf);
		float v = Fade(yf);
		if (repeatX > 0)
		{
			xi0 = Mathx.Wrap(xi0, repeatX);
			xi1 = Mathx.Wrap(xi1, repeatX);
		}
		if (repeatY > 0)
		{
			yi0 = Mathx.Wrap(yi0, repeatY);
			yi1 = Mathx.Wrap(yi1, repeatY);
		}
		int aa = GetByteHash(xi0, yi0, seed);
		int ba = GetByteHash(xi1, yi0, seed);
		int ab = GetByteHash(xi0, yi1, seed);
		int bb = GetByteHash(xi1, yi1, seed);
		float aaGrad = GetGradientVector(aa, xf, yf);
		float baGrad = GetGradientVector(ba, xf - 1f, yf);
		float abGrad = GetGradientVector(ab, xf, yf - 1f);
		float bbGrad = GetGradientVector(bb, xf - 1f, yf - 1f);
		return Lerp(Lerp(aaGrad, baGrad, u), Lerp(abGrad, bbGrad, u), v);
	}

	/// <summary>
	/// Computes the gradient dot product for the specified hash and coordinates.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float GetGradientVector(int hash, float x, float y)
	{
		Vector2 v = GRADIENTS[hash & 0xFF];
		return v.X * x + v.Y * y;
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
	/// Returns a single-byte hash for the specified x, y, and seed values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static byte GetByteHash(int x, int y, uint seed)
	{
		uint hash = GetHash((((seed * 397) ^ (uint)x) * 397) ^ (uint)y);
		return (byte)((hash & 0xFF) ^ ((hash & 0xFF00) >> 8) ^ ((hash & 0xFF0000) >> 16) ^ ((hash & 0xFF000000u) >> 24));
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
