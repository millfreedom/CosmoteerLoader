using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.Graphics.Text;

/// <summary>
/// Contains static methods for adding and retrieving text assets such as fonts and textures by name.
/// </summary>
public static class TextAssetLibrary
{
	private static readonly Dictionary<string, Font> _fonts = new Dictionary<string, Font>();

	private static readonly Dictionary<string, (ISprite Sprite, bool ProportionalSize)> _images = new Dictionary<string, (ISprite, bool)>();

	/// <summary>
	/// Adds a font that can be referenced in text by the specified name.
	/// </summary>
	public static void AddFont(string name, Font font)
	{
		if (font == null)
		{
			throw new ArgumentNullException("font");
		}
		lock (_fonts)
		{
			_fonts.Add(name, font);
		}
	}

	/// <summary>
	/// Attempts to get the font that corresponds with the specified name.
	/// </summary>
	public static bool TryGetFont(string name, [MaybeNullWhen(false)] out Font font)
	{
		lock (_fonts)
		{
			return _fonts.TryGetValue(name, out font);
		}
	}

	/// <summary>
	/// Adds an image that can be referenced in text by the specified name.
	/// </summary>
	public static void AddImage(string name, ISprite sprite, bool proportionalSize)
	{
		if (sprite == null)
		{
			throw new ArgumentNullException("sprite");
		}
		lock (_images)
		{
			_images.Add(name, (sprite, proportionalSize));
		}
	}

	/// <summary>
	/// Attempts to get the image that corresponds with the specified name.
	/// </summary>
	public static bool TryGetImage(string name, [MaybeNullWhen(false)] out ISprite sprite, out bool proportionalSize)
	{
		lock (_images)
		{
			if (!_images.TryGetValue(name, out (ISprite, bool) info))
			{
				sprite = null;
				proportionalSize = false;
				return false;
			}
			(sprite, proportionalSize) = info;
			return true;
		}
	}
}
