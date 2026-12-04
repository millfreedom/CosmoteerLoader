using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Geometry;

namespace Halfling.Graphics.Atlasing;

/// <summary>
/// Contains methods for generating texture and bitmap atlases.
/// </summary>
public static class AtlasGenerator
{
	/// <summary>
	/// Combines the specified textures into one large atlas texture.
	/// </summary>
	/// <param name="textureDatas">The TextureData objects to place into the new atlas.</param>
	/// <param name="maxSize">The maximum size of the atlas texture. Recommend 2048x2048.</param>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	/// <param name="resultRects">A collection that will be filled with the passed textures and their associated locations in the atlas.</param>
	/// <returns>The resulting atlas texture, or null if the specified textures could not fit in the atlas.</returns>
	public static Texture? CreateAtlasTexture(IEnumerable<TextureData> textureDatas, IntVector2 maxSize, int padding, ICollection<KeyValuePair<TextureData, IntRect>> resultRects, PostProcessParams postProcessParams, TextureSampleMode sampleMode = TextureSampleMode.Linear, TextureUVMode uMode = TextureUVMode.Clamp, TextureUVMode vMode = TextureUVMode.Clamp, PerformanceMode perfMode = PerformanceMode.Immutable)
	{
		using TextureData data = CreateAtlasTextureData(textureDatas, maxSize, padding, resultRects, postProcessParams);
		if (data == null)
		{
			return null;
		}
		return App.Graphics.Textures.Create(data, sampleMode, uMode, vMode, perfMode);
	}

	/// <summary>
	/// Combines the specified textures into one large atlas TextureData.
	/// </summary>
	/// <param name="textureDatas">The TextureData objects to place into the new atlas.</param>
	/// <param name="maxSize">The maximum size of the atlas texture. Recommend 2048x2048.</param>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	/// <param name="resultRects">A collection that will be filled with the passed textures and their associated locations in the atlas.</param>
	/// <returns>The resulting atlas texture, or null if the specified textures could not fit in the atlas.</returns>
	public static TextureData? CreateAtlasTextureData(IEnumerable<TextureData> textureDatas, IntVector2 maxSize, int padding, ICollection<KeyValuePair<TextureData, IntRect>> resultRects, PostProcessParams postProcessParams)
	{
		if (textureDatas == null)
		{
			throw new ArgumentNullException("textureDatas");
		}
		if (resultRects == null)
		{
			throw new ArgumentNullException("resultRects");
		}
		if (resultRects.Count > 0)
		{
			throw new ArgumentException("The specified resultRects collection must not contain any initial items.", "resultRects");
		}
		IEnumerable<KeyValuePair<TextureData, IntVector2>> sizes = textureDatas.Select((TextureData t) => new KeyValuePair<TextureData, IntVector2>(t, t.PixelSize));
		if (AtlasUtil.ComputeAtlasRects(sizes, maxSize, padding, resultRects, out var atlasSize))
		{
			TextureData atlas = TextureData.CreateEmpty(atlasSize);
			foreach (var (data, r) in resultRects)
			{
				IntRect fromRect = new IntRect(in IntVector2.Zero, r.Size);
				data.CopyTo(fromRect, atlas, r.Location);
			}
			atlas.ApplyPostProcessParams(postProcessParams);
			return atlas;
		}
		return null;
	}
}
