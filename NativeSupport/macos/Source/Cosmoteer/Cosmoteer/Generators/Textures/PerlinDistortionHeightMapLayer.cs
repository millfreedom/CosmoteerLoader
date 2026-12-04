using System;
using System.Threading;
using System.Threading.Tasks;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A heightmap generator layer that distorts the heights of pixels underneath using perlin noise.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PerlinDistortion")]
[ReflectiveEditing(Explicit = true)]
internal class PerlinDistortionHeightMapLayer : HeightMapLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public float Distortion = 0.25f;

	[Serialize(ReadContentOnly = true)]
	[Editable]
	public PerlinNoise2D PerlinNoise { get; } = new PerlinNoise2D
	{
		GridSize = new Vector2(4f, 4f)
	};

	[Serialize(Optional = true, ReadContentOnly = true)]
	[Editable]
	public PerlinNoiseEdgeEffects EdgeEffects { get; } = new PerlinNoiseEdgeEffects();

	/// <summary>
	/// Sets defaults.
	/// </summary>
	public PerlinDistortionHeightMapLayer()
	{
		BlendMode = HeightMapLayerBlendMode.Replace;
	}

	/// <summary>
	/// Applies this layer onto the existing contents of the specified heightmap.
	/// </summary>
	public override void ApplyTo(Fast2DArray<float> heightmap, uint seed, CancellationToken cancellationToken, bool multithreaded)
	{
		if (heightmap == null)
		{
			throw new ArgumentNullException("heightmap");
		}
		Fast2DArray<float> copy = heightmap.Clone();
		if (multithreaded)
		{
			ParallelOptions po = new ParallelOptions();
			po.CancellationToken = cancellationToken;
			Parallel.For(0, heightmap.Height, po, _ApplyRow);
			return;
		}
		for (int y = 0; y < heightmap.Height; y++)
		{
			_ApplyRow(y);
			if (cancellationToken.IsCancellationRequested)
			{
				break;
			}
		}
		void _ApplyRow(int num)
		{
			float yf = (float)num / (float)heightmap.Height;
			for (int x = 0; x < heightmap.Width; x++)
			{
				float xf = (float)x / (float)heightmap.Width;
				float u = xf + Distortion * PerlinNoise.GetValue(xf, yf, seed);
				float v = yf + Distortion * PerlinNoise.GetValue(xf, yf, ~seed);
				EdgeEffects.ModifyValue(ref u, xf, yf);
				EdgeEffects.ModifyValue(ref v, xf, yf);
				float u2 = u * (float)copy.Width;
				float v2 = v * (float)copy.Height;
				float fu0 = Mathx.Floor(u2);
				float fv0 = Mathx.Floor(v2);
				int iu0 = Mathx.Wrap((int)fu0, copy.Width);
				int iv0 = Mathx.Wrap((int)fv0, copy.Height);
				int iu1 = (iu0 + 1) % copy.Width;
				int iv1 = (iv0 + 1) % copy.Height;
				float h = Mathx.Lerp(Mathx.Lerp(copy[iu0, iv0], copy[iu1, iv0], u2 - fu0), Mathx.Lerp(copy[iu0, iv1], copy[iu1, iv1], u2 - fu0), v2 - fv0);
				ApplyValue(h, heightmap, x, num);
			}
		}
	}
}
