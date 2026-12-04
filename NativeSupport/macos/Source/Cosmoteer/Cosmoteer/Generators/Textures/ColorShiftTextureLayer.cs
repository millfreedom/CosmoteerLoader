using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that shifts the colors of the layer underneath.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ColorShift")]
[ReflectiveEditing(Explicit = true)]
internal class ColorShiftTextureLayer : TextureLayer
{
	[Serialize(Optional = true)]
	[Editable]
	public uint Seed;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> HueShift;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> SatShift;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> ValShift;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> AlphaShift;

	/// <summary>
	/// Sets defaults.
	/// </summary>
	public ColorShiftTextureLayer()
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
		FastRand rand = new FastRand(seed ^ Seed);
		float hueShift = rand.Single(HueShift);
		float satShift = rand.Single(SatShift);
		float valShift = rand.Single(ValShift);
		float alphaShift = rand.Single(AlphaShift);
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
		void _ApplyRow(int y2)
		{
			for (int x = 0; x < td.PixelSize.X; x++)
			{
				td[x, y2].ToColor().ToHSVA(out var h, out var s, out var v, out var a);
				h = Mathx.Wrap(h + hueShift, 360f);
				s = Mathx.Clamp01(s + satShift);
				v = Mathx.Clamp01(v + valShift);
				a = Mathx.Clamp01(a + alphaShift);
				Color c = Color.FromHSVA(h, s, v, a);
				ApplyColor(c, td, clippingMask, x, y2);
			}
		}
	}
}
