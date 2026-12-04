using System;
using System.Runtime.CompilerServices;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling.Generation;

/// <summary>
/// Generates three-dimensional Perlin noise.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveEditing(Explicit = true)]
public class PerlinNoise3D
{
	private static readonly Vector3[] GRADIENTS;

	/// <summary>
	/// Gets or sets a value used to hash the input coordinates.
	/// A PerlinNoise3D with the same seed value (and other properties)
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
	public Vector3 GridSize { get; set; } = Vector3.One;

	/// <summary>
	/// If not zero, the outputted values will repeat every this number of coordinate steps for the corresponding dimension.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	[Editable]
	public IntVector3 Repeat { get; set; }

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
	static PerlinNoise3D()
	{
		GRADIENTS = new Vector3[256];
		float offset = 2f / (float)GRADIENTS.Length;
		float increment = (float)Math.PI * (3f - Mathx.Sqrt(5f));
		float factor = Vector3.One.Length;
		for (int i = 0; i < GRADIENTS.Length; i++)
		{
			float y = (float)i * offset - 1f + offset / 2f;
			float r = Mathx.Sqrt(1f - y * y);
			float phi = (float)i * increment;
			Mathx.SinCos(phi, out var sinPhi, out var cosPhi);
			float x = cosPhi * r;
			float z = sinPhi * r;
			GRADIENTS[i] = new Vector3(x, y, z) * factor;
		}
	}

	/// <summary>
	/// Returns the Perlin noise value at the specified point.
	/// </summary>
	public float GetValue(Vector3 point, uint extraSeed = 0u)
	{
		return GetValue(point.X, point.Y, point.Z, extraSeed);
	}

	/// <summary>
	/// Returns the Perlin noise value at the specified point.
	/// Without any octaves, clamping, or scaling, the returned value will be in the range [-1, 1].
	/// </summary>
	public float GetValue(float x, float y, float z, uint extraSeed = 0u)
	{
		float total = 0f;
		if (!OutputScale.Equals(0f))
		{
			x *= GridSize.X;
			y *= GridSize.Y;
			z *= GridSize.Z;
			int frequency = 1;
			float amplitude = 1f;
			uint seed = Seed ^ GetHash(extraSeed);
			for (int i = 0; i < Octaves; i++)
			{
				float octaveVal = GetOctaveValue(x * (float)frequency, y * (float)frequency, z * (float)frequency, Repeat.X * frequency, Repeat.Y * frequency, Repeat.Z * frequency, seed);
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
	private static float GetOctaveValue(float x, float y, float z, int repeatX, int repeatY, int repeatZ, uint seed)
	{
		int xi0 = (int)Mathx.Floor(x);
		int yi0 = (int)Mathx.Floor(y);
		int zi0 = (int)Mathx.Floor(z);
		int xi1 = xi0 + 1;
		int yi1 = yi0 + 1;
		int zi1 = zi0 + 1;
		float xf = x - (float)xi0;
		float yf = y - (float)yi0;
		float zf = z - (float)zi0;
		float u = Fade(xf);
		float v = Fade(yf);
		float w = Fade(zf);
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
		if (repeatZ > 0)
		{
			zi0 = Mathx.Wrap(zi0, repeatZ);
			zi1 = Mathx.Wrap(zi1, repeatZ);
		}
		int aaa = GetByteHash(xi0, yi0, zi0, seed);
		int baa = GetByteHash(xi1, yi0, zi0, seed);
		int aba = GetByteHash(xi0, yi1, zi0, seed);
		int bba = GetByteHash(xi1, yi1, zi0, seed);
		int aab = GetByteHash(xi0, yi0, zi1, seed);
		int bab = GetByteHash(xi1, yi0, zi1, seed);
		int abb = GetByteHash(xi0, yi1, zi1, seed);
		int bbb = GetByteHash(xi1, yi1, zi1, seed);
		float aaaGrad = GetGradientVector(aaa, xf, yf, zf);
		float baaGrad = GetGradientVector(baa, xf - 1f, yf, zf);
		float abaGrad = GetGradientVector(aba, xf, yf - 1f, zf);
		float bbaGrad = GetGradientVector(bba, xf - 1f, yf - 1f, zf);
		float aabGrad = GetGradientVector(aab, xf, yf, zf - 1f);
		float babGrad = GetGradientVector(bab, xf - 1f, yf, zf - 1f);
		float abbGrad = GetGradientVector(abb, xf, yf - 1f, zf - 1f);
		float bbbGrad = GetGradientVector(bbb, xf - 1f, yf - 1f, zf - 1f);
		return Lerp(Lerp(Lerp(aaaGrad, baaGrad, u), Lerp(abaGrad, bbaGrad, u), v), Lerp(Lerp(aabGrad, babGrad, u), Lerp(abbGrad, bbbGrad, u), v), w);
	}

	/// <summary>
	/// Computes the gradient dot product for the specified hash and coordinates.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static float GetGradientVector(int hash, float x, float y, float z)
	{
		Vector3 v = GRADIENTS[hash & 0xFF];
		return v.X * x + v.Y * y + v.Z * z;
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
	/// Returns a single-byte hash for the specified x, y, z, and seed values.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static byte GetByteHash(int x, int y, int z, uint seed)
	{
		uint hash = GetHash((((((seed * 397) ^ (uint)x) * 397) ^ (uint)y) * 397) ^ (uint)z);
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
