using System;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that "swirls" the underlying texture.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Swirls")]
[ReflectiveEditing(Explicit = true)]
internal class SwirlTextureLayer : BaseDecalsTextureLayer<Rect>
{
	[ThreadStatic]
	private static TextureData? s_copiedData;

	[Serialize(Optional = true)]
	[Editable]
	public float SwirlAmount { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public float SwirlExponent { get; set; } = 1f;

	/// <summary>
	/// Randomly selects a decal to paint onto the texture.
	/// </summary>
	protected override Rect GetDecal(Vector2 loc, Vector2 scale, TextureData td, Rand rand)
	{
		return new Rect(in loc, scale * (Vector2)td.PixelSize);
	}

	/// <summary>
	/// Applies the specified decal to the specified location.
	/// </summary>
	protected override void ApplyDecal(Rand rand, TextureData td, UnmanagedFast2DArray<byte> clippingMask, Vector2 loc)
	{
		s_copiedData = td.Clone();
		base.ApplyDecal(rand, td, clippingMask, loc);
		s_copiedData.Dispose();
		s_copiedData = null;
	}

	/// <summary>
	/// Returns the pixel color for the specified decal at the specified location.
	/// </summary>
	protected override Color GetDecalColor(Rect decalRect, float decalU, float decalV, TextureData td, int tdX, int tdY, Rand rand)
	{
		Vector2 uv = new Vector2(decalU, decalV) * 2f - Vector2.One;
		float t = Mathx.Pow(Mathx.Clamp01(1f - uv.Length), SwirlExponent);
		float r = SwirlAmount * ((float)Math.PI * 2f) * t;
		uv = (uv.RotateAroundOrigin(r) + Vector2.One) / 2f;
		int x = (int)Mathx.Lerp(decalRect.XRange, uv.X);
		int y = (int)Mathx.Lerp(decalRect.YRange, uv.Y);
		x = ((!WrapX) ? Mathx.Clamp(x, 0, td.PixelSize.X - 1) : Mathx.Wrap(x, td.PixelSize.X));
		y = ((!WrapY) ? Mathx.Clamp(y, 0, td.PixelSize.Y - 1) : Mathx.Wrap(y, td.PixelSize.Y));
		return s_copiedData[x, y];
	}
}
