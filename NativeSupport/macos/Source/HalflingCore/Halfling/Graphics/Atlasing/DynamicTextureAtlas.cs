using System;
using System.Collections.Generic;
using System.Linq;
using Halfling.Geometry;

namespace Halfling.Graphics.Atlasing;

/// <summary>
/// Automatically adds small images into a large texture atlas, allowing the texture coordinates of the individual images to be accessed by an arbitrary key.
/// </summary>
public class DynamicTextureAtlas<TKey> where TKey : notnull
{
	private readonly LinkedList<IntRect> _availableRects = new LinkedList<IntRect>();

	private readonly Dictionary<TKey, IntRect> _imageRects = new Dictionary<TKey, IntRect>();

	/// <summary>
	/// Gets the texture to which the atlased images are written.
	/// </summary>
	public Texture Texture { get; }

	/// <summary>
	/// Gets the number of pixels between each image in the atlas.
	/// </summary>
	public int Padding { get; }

	/// <summary>
	/// Gets all of the keys that map to images in the atlas.
	/// </summary>
	public IEnumerable<TKey> Keys => _imageRects.Keys;

	/// <summary>
	/// Gets the number of images in the atlas.
	/// </summary>
	public int Count => _imageRects.Count;

	/// <summary>
	/// Gets or sets the amount of edge bleed protection in pixels. This is the amount by which the source rectangle will be shrunk.
	/// The default value is 0.
	/// </summary>
	public float EdgeBleedProtection { get; set; }

	/// <summary>
	/// Creates a new DynamicTextureAtlas that writes images to the specified existing texture.
	/// </summary>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	public DynamicTextureAtlas(Texture tex, int padding)
	{
		if (tex == null)
		{
			throw new ArgumentNullException("tex");
		}
		Texture = tex;
		Padding = padding;
		EdgeBleedProtection = 0f;
		_availableRects.AddFirst(new IntRect(in IntVector2.Zero, Texture.ActualSize));
	}

	/// <summary>
	/// Creates a new DynamicTextureAtlas that writes images to a texture created from the specified GraphicsManager.
	/// </summary>
	/// <param name="texSize">The size of the texture that will be created.</param>
	/// <param name="padding">The number of pixels between each image in the atlas.</param>
	public DynamicTextureAtlas(GraphicsManager gfx, IntVector2 texSize, int padding, TextureSampleMode sampleMode = TextureSampleMode.Point, TextureUVMode uMode = TextureUVMode.Clamp, TextureUVMode vMode = TextureUVMode.Clamp, int mipLevels = 1, PerformanceMode perfMode = PerformanceMode.Static)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		Texture = gfx.Textures.Create(texSize, mipLevels, sampleMode, uMode, vMode, perfMode);
		Padding = padding;
		EdgeBleedProtection = 0f;
		_availableRects.AddFirst(new IntRect(in IntVector2.Zero, Texture.ActualSize));
	}

	/// <summary>
	/// Returns the pixel rectangle that maps from the specified key.
	/// </summary>
	public IntRect GetRect(TKey key)
	{
		return _imageRects[key];
	}

	/// <summary>
	/// Returns the UV coordinate rectangle that maps from the specified key.
	/// </summary>
	public Rect GetUVRect(TKey key)
	{
		Rect source = ((Rect)_imageRects[key]).Inflate(0f - EdgeBleedProtection, 0f - EdgeBleedProtection);
		return Texture.GetUVRect(source);
	}

	/// <summary>
	/// Attempts to retrieve the pixel rectangle that maps from the specified key.
	/// </summary>
	public bool TryGetRect(TKey key, out IntRect rect)
	{
		return _imageRects.TryGetValue(key, out rect);
	}

	/// <summary>
	/// Attempts to retrieve the UV coordinate rectangle that maps from the specified key.
	/// </summary>
	public bool TryGetUVRect(TKey key, out Rect uvRect)
	{
		if (_imageRects.TryGetValue(key, out var rect))
		{
			uvRect = Texture.GetUVRect(rect);
			return true;
		}
		uvRect = Rect.Zero;
		return false;
	}

	/// <summary>
	/// Returns whether there is an image associated with the specified key.
	/// </summary>
	public bool ContainsKey(TKey key)
	{
		return _imageRects.ContainsKey(key);
	}

	/// <summary>
	/// Adds the specified image to the atlas and makes it accessible by the specified key.
	/// </summary>
	/// <returns>Whether the source image was able to be added to the atlas.</returns>
	public bool AddImage(TKey key, TextureData sourceImage, IntRect sourceRect)
	{
		if (sourceImage == null)
		{
			throw new ArgumentNullException("sourceImage");
		}
		bool ret = AtlasUtil.AddAtlasRects(Enumerable.Repeat(new KeyValuePair<TKey, IntVector2>(key, sourceRect.Size), 1), Padding, _availableRects, _imageRects, out var _);
		if (_imageRects.TryGetValue(key, out var rect))
		{
			Texture.CopyFrom(sourceImage, sourceRect, rect.Location);
		}
		return ret;
	}

	/// <summary>
	/// Adds the specified image to the atlas and makes it accessible by the specified key.
	/// </summary>
	/// <returns>Whether the source image was able to be added to the atlas.</returns>
	public bool AddImage(TKey key, TextureData sourceImage)
	{
		if (sourceImage == null)
		{
			throw new ArgumentNullException("sourceImage");
		}
		bool ret = AtlasUtil.AddAtlasRects(Enumerable.Repeat(new KeyValuePair<TKey, IntVector2>(key, sourceImage.PixelSize), 1), Padding, _availableRects, _imageRects, out var _);
		if (_imageRects.TryGetValue(key, out var rect))
		{
			Texture.CopyFrom(sourceImage, new IntRect(in IntVector2.Zero, sourceImage.PixelSize), rect.Location);
		}
		return ret;
	}

	/// <summary>
	/// Adds the specified images to the atlas.
	/// </summary>
	/// <param name="sourceImages">Atlas keys that map to pairs of texture/source rectangles.</param>
	/// <returns>Whether all of the source images we able to be added to the atlas.</returns>
	public bool AddImages(IDictionary<TKey, (TextureData Image, IntRect Source)> sourceImages)
	{
		if (sourceImages == null)
		{
			throw new ArgumentNullException("sourceImages");
		}
		bool ret = AtlasUtil.AddAtlasRects(sourceImages.Select((KeyValuePair<TKey, (TextureData Image, IntRect Source)> s) => new KeyValuePair<TKey, IntVector2>(s.Key, s.Value.Source.Size)), Padding, _availableRects, _imageRects, out var _);
		foreach (KeyValuePair<TKey, (TextureData, IntRect)> sourceImage in sourceImages)
		{
			sourceImage.Deconstruct(out var key, out var value);
			(TextureData, IntRect) tuple = value;
			TKey key2 = key;
			var (image, source) = tuple;
			if (_imageRects.TryGetValue(key2, out var rect))
			{
				Texture.CopyFrom(image, source, rect.Location);
			}
		}
		return ret;
	}

	/// <summary>
	/// Adds the specified images to the atlas.
	/// </summary>
	/// <param name="sourceImages">Atlas keys that map to source textures.</param>
	/// <returns>Whether all of the source images we able to be added to the atlas.</returns>
	public bool AddImages(IDictionary<TKey, TextureData> sourceImages)
	{
		if (sourceImages == null)
		{
			throw new ArgumentNullException("sourceImages");
		}
		bool ret = AtlasUtil.AddAtlasRects(sourceImages.Select((KeyValuePair<TKey, TextureData> s) => new KeyValuePair<TKey, IntVector2>(s.Key, s.Value.PixelSize)), Padding, _availableRects, _imageRects, out var _);
		foreach (var (key, image) in sourceImages)
		{
			if (_imageRects.TryGetValue(key, out var rect))
			{
				Texture.CopyFrom(image, new IntRect(in IntVector2.Zero, image.PixelSize), rect.Location);
			}
		}
		return ret;
	}
}
