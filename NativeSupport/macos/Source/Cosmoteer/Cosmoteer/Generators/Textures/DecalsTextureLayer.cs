using System.Collections.Concurrent;
using System.Collections.Generic;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.IO;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// A texture generator layer that stamps decals at random over the texture.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Decals")]
[ReflectiveEditing(Explicit = true)]
internal class DecalsTextureLayer : BaseDecalsTextureLayer<DecalsTextureLayer.DecalInfo>
{
	/// <summary>
	/// Stores information about a randomly-selected decal.
	/// </summary>
	public struct DecalInfo(TextureData decal, Color baseColor)
	{
		public TextureData Decal = decal;

		public Color BaseColor = baseColor;
	}

	private static readonly ConcurrentDictionary<AbsolutePath, TextureData> s_decalsCache = new ConcurrentDictionary<AbsolutePath, TextureData>();

	[Serialize(Optional = true, ReadContentOnly = true)]
	public List<AbsolutePath> DecalFiles { get; } = new List<AbsolutePath>();

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Hue { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Sat { get; set; }

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Val { get; set; } = 1f;

	[Serialize(Optional = true)]
	[Editable]
	public Range<float> Alpha { get; set; } = 1f;

	/// <summary>
	/// Randomly selects a decal to paint onto the texture.
	/// </summary>
	protected override DecalInfo GetDecal(Vector2 loc, Vector2 scale, TextureData td, Rand rand)
	{
		AbsolutePath decalPath = rand.SelectElement(DecalFiles);
		TextureData decal = LoadDecal(decalPath);
		Color baseColor = Color.FromHSVA(Mathx.Wrap(rand.Single(Hue), 360f), Mathx.Clamp01(rand.Single(Sat)), Mathx.Clamp01(rand.Single(Val)), Mathx.Clamp01(rand.Single(Alpha)));
		return new DecalInfo(decal, baseColor);
	}

	/// <summary>
	/// Returns the data for the decal at the specified file path.
	/// </summary>
	private static TextureData LoadDecal(AbsolutePath path)
	{
		return s_decalsCache.GetOrAdd(path, (AbsolutePath p) => TextureData.LoadFrom(path));
	}

	/// <summary>
	/// Returns the pixel color for the specified decal at the specified location.
	/// </summary>
	protected override Color GetDecalColor(DecalInfo decal, float decalU, float decalV, TextureData td, int tdX, int tdY, Rand rand)
	{
		TextureData d = decal.Decal;
		int u = (int)(decalU * (float)d.PixelSize.X);
		int v = (int)(decalV * (float)d.PixelSize.Y);
		return (Color)d[u, v] * decal.BaseColor;
	}
}
