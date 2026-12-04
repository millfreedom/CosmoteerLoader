using System;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A heightmap generator layer that "swirls" the underlying heightmap.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Swirl")]
[ReflectiveEditing(Explicit = true)]
internal class SwirlHeightMapLayer : BaseDecalsHeightMapLayer<Rect>
{
	[ThreadStatic]
	private static Fast2DArray<float>? s_copiedHeightmap;

	[Serialize(Optional = true)]
	[Editable]
	public float SwirlAmount { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public float SwirlExponent { get; set; } = 1f;

	/// <summary>
	/// Sets defaults.
	/// </summary>
	public SwirlHeightMapLayer()
	{
		BlendMode = HeightMapLayerBlendMode.Replace;
	}

	/// <summary>
	/// Randomly selects a decal to paint onto the heightmap.
	/// </summary>
	protected override Rect GetDecal(Vector2 loc, Vector2 scale, Fast2DArray<float> heightmap, Rand rand)
	{
		return new Rect(in loc, scale * (Vector2)new IntVector2(heightmap.Width, heightmap.Height));
	}

	/// <summary>
	/// Applies the specified decal to the specified location.
	/// </summary>
	protected override void ApplyDecal(Rand rand, Fast2DArray<float> heightmap, Vector2 loc)
	{
		s_copiedHeightmap = heightmap.Clone();
		base.ApplyDecal(rand, heightmap, loc);
		s_copiedHeightmap = null;
	}

	/// <summary>
	/// Returns the height value for the specified decal at the specified location.
	/// </summary>
	protected override float GetDecalHeight(Rect decalRect, float decalU, float decalV, Fast2DArray<float> heightmap, int tdX, int tdY, Rand rand)
	{
		Vector2 uv = new Vector2(decalU, decalV) * 2f - Vector2.One;
		float t = Mathx.Pow(Mathx.Clamp01(1f - uv.Length), SwirlExponent);
		float r = SwirlAmount * ((float)Math.PI * 2f) * t;
		uv = (uv.RotateAroundOrigin(r) + Vector2.One) / 2f;
		int x = (int)Mathx.Lerp(decalRect.XRange, uv.X);
		int y = (int)Mathx.Lerp(decalRect.YRange, uv.Y);
		IntVector2 heightmapSize = new IntVector2(heightmap.Width, heightmap.Height);
		x = ((!WrapX) ? Mathx.Clamp(x, 0, heightmapSize.X - 1) : Mathx.Wrap(x, heightmapSize.X));
		y = ((!WrapY) ? Mathx.Clamp(y, 0, heightmapSize.Y - 1) : Mathx.Wrap(y, heightmapSize.Y));
		return s_copiedHeightmap[x, y];
	}
}
