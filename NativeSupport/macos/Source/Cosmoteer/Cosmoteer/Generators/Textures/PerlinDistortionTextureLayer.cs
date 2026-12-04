using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Generation;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that distorts the pixels of the layer underneath using perlin noise.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PerlinDistortion")]
[ReflectiveEditing(Explicit = true)]
internal class PerlinDistortionTextureLayer : TextureLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public float Distortion = 0.25f;

	[Serialize(Optional = true)]
	[Editable]
	public bool Wrap;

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
	public PerlinDistortionTextureLayer()
	{
		BlendMode = TextureLayerBlendMode.Replace;
	}

	/// <summary>
	/// Applies this layer onto the existing contents of the specified TextureData.
	/// </summary>
	public override void ApplyTo(TextureData td, UnmanagedFast2DArray<byte> clippingMask, uint seed, CancellationToken cancellationToken, bool multiThreaded, IDictionary<string, Fast2DArray<float>?>? heightmaps = null)
	{
		if (td == null)
		{
			throw new ArgumentNullException("td");
		}
		if (clippingMask == null)
		{
			throw new ArgumentNullException("clippingMask");
		}
		TextureData copy = td.Clone();
		try
		{
			if (multiThreaded)
			{
				ParallelOptions po = new ParallelOptions();
				po.CancellationToken = cancellationToken;
				Parallel.For(0, td.PixelSize.Y, po, _ApplyRow);
				return;
			}
			for (int y = 0; y < td.PixelSize.Y; y++)
			{
				_ApplyRow(y);
				if (cancellationToken.IsCancellationRequested)
				{
					break;
				}
			}
		}
		finally
		{
			if (copy != null)
			{
				((IDisposable)copy).Dispose();
			}
		}
		void _ApplyRow(int num)
		{
			float yf = (float)num / (float)td.PixelSize.Y;
			for (int x = 0; x < td.PixelSize.X; x++)
			{
				float xf = (float)x / (float)td.PixelSize.X;
				float u = xf + Distortion * PerlinNoise.GetValue(xf, yf, seed);
				float v = yf + Distortion * PerlinNoise.GetValue(xf, yf, ~seed);
				EdgeEffects.ModifyValue(ref u, xf, yf);
				EdgeEffects.ModifyValue(ref v, xf, yf);
				float u2 = u * (float)copy.PixelSize.X;
				float v2 = v * (float)copy.PixelSize.Y;
				float fu0 = Mathx.Floor(u2);
				float fv0 = Mathx.Floor(v2);
				int iu0;
				int iv0;
				int iu1;
				int iv1;
				if (Wrap)
				{
					iu0 = Mathx.Wrap((int)fu0, copy.PixelSize.X);
					iv0 = Mathx.Wrap((int)fv0, copy.PixelSize.Y);
					iu1 = (iu0 + 1) % copy.PixelSize.X;
					iv1 = (iv0 + 1) % copy.PixelSize.Y;
				}
				else
				{
					iu0 = Mathx.Clamp((int)fu0, 0, copy.PixelSize.X - 1);
					iv0 = Mathx.Clamp((int)fv0, 0, copy.PixelSize.Y - 1);
					iu1 = Mathx.Clamp(iu0 + 1, 0, copy.PixelSize.X - 1);
					iv1 = Mathx.Clamp(iv0 + 1, 0, copy.PixelSize.Y - 1);
				}
				IntColor c = IntColor.Lerp(IntColor.Lerp(copy[iu0, iv0], copy[iu1, iv0], u2 - fu0), IntColor.Lerp(copy[iu0, iv1], copy[iu1, iv1], u2 - fu0), v2 - fv0);
				ApplyColor(c, td, clippingMask, x, num);
			}
		}
	}
}
