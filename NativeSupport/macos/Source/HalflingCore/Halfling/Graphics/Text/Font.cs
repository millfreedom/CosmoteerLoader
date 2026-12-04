using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Halfling.Graphics.Text;

/// <summary>
/// Generates and stores the texture atlas for a text font.
/// </summary>
[TrackMultipleReferences]
public abstract class Font : IDisposable
{
	/// <summary>
	/// Gets the texture that is used to render this font's characters.
	/// </summary>
	public abstract Texture Texture { get; }

	/// <summary>
	/// Gets a modifiable list of render passes used to render this font.
	/// The passes will be rendered in the order in which they appear in this list.
	/// Adding or removing passes may not work properly for already-rendered characters.
	/// There will always be one pass, even if this list is empty.
	/// </summary>
	public List<FontRenderPass> Passes { get; } = new List<FontRenderPass>();

	/// <summary>
	/// Gets the number of passes used to render this font.
	/// This will always be at least one, even if the Passes list is empty.
	/// </summary>
	public int PassCount => Mathx.Max(Passes.Count, 1);

	/// <summary>
	/// Gets or sets the maximum pixel size of characters. Using a larger size than this will cause the characters to use an up-scaled sprite.
	/// </summary>
	public int MaxPixelSize { get; set; } = 64;

	/// <summary>
	/// Gets a modifiable dictionary that forces the width of each 'key' character to match the width of the corresponding 'value' character.
	/// Modifying key characters may not work properly for already-rendered characters.
	/// </summary>
	public Dictionary<char, char> ForceSameWidths { get; } = new Dictionary<char, char>();

	/// <summary>
	/// Gets or sets the antialias quality of the font. (How much the character glyphs will be upscaled and then downscaled back to normal size.)
	/// Modifying antialiasing may not work properly for already-rendered characters.
	/// </summary>
	public int AntialiasQuality { get; set; } = 1;

	/// <summary>
	/// Can be set to a default font. Used by some other systems, such as Halfling.Gui.
	/// </summary>
	public static Font Default { get; set; }

	/// <summary>
	/// Releases the unmanaged resources allocated by this Font.
	/// </summary>
	public void Dispose()
	{
		Dispose(disposing: true);
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this Font.
	/// </summary>
	protected abstract void Dispose(bool disposing);

	/// <summary>
	/// Preloads the specified characters so that there will be no delays when the characters are used for the first time.
	/// </summary>
	public void PreloadDefaultCharacters(int pixelSize, FontStyle style)
	{
		PreloadCharacters(GetDefaultPreloadCharacters(), pixelSize, style);
	}

	/// <summary>
	/// Preloads the specified characters so that there will be no delays when the characters are used for the first time.
	/// </summary>
	public abstract void PreloadCharacters(IEnumerable<char> chars, int pixelSize, FontStyle style);

	/// <summary>
	/// Draws a character to the screen.
	/// </summary>
	/// <param name="backColor">Color of the background behind the character.</param>
	/// <param name="orthographic">Whether orthographic transformation matrices should be automatically set.</param>
	/// <returns>The rectangle bounding the drawn character.</returns>
	public Rect DrawChar(GraphicsManager gfx, char c, Vector2 loc, Color color, Color backColor = default(Color), int pixelSize = 16, float scale = 1f, FontStyle style = FontStyle.Regular, float depth = 0f, bool orthographic = false)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		if (orthographic)
		{
			gfx.PushTransform();
			gfx.Transform = Matrix.ProjectionOrthographic(App.Graphics);
		}
		Rect ret = Rect.Zero;
		for (int pass = 0; pass < PassCount; pass++)
		{
			GetCharacterInfo(pass, c, out var uvRect, out var baseSize, out var padding, out var offset, pixelSize, style);
			int fontHeight = GetLineHeight(pixelSize, style);
			Rect pos = (padding * scale).ExtendRect(new Rect(in loc, (Vector2)baseSize * scale));
			ret = ((pass != 0) ? Rect.BoundRects(in ret, in pos) : pos);
			if (pass == 0 && backColor.A > 0f)
			{
				gfx.SetToMaterial(null);
				Rect bgPos = new Rect(in loc, new Vector2(baseSize.X, fontHeight));
				Quad quad = new Quad(bgPos, backColor, uvRect);
				quad.SetZ(depth);
				gfx.Draw(in quad);
			}
			gfx.SetToMaterial(Texture);
			Quad quad2 = new Quad(new Rect(pos.Location + (Vector2)offset * scale, pos.Size), color, uvRect);
			quad2.SetZ(depth);
			gfx.Draw(in quad2);
		}
		if (orthographic)
		{
			gfx.PopTransform();
		}
		return ret;
	}

	/// <summary>
	/// Draws a string of text to the screen.
	/// </summary>
	/// <param name="backColor">Color of the background behind the text.</param>
	/// <param name="orthographic">Whether orthographic transformation matrices should be used.</param>
	/// <returns>The rectangle bounding the drawn text.</returns>
	public Rect DrawText(GraphicsManager gfx, string text, Vector2 loc, Color color, Color backColor = default(Color), int pixelSize = 16, float scale = 1f, FontStyle style = FontStyle.Regular, float depth = 0f, bool orthographic = false)
	{
		if (text == null)
		{
			throw new ArgumentNullException("text");
		}
		if (orthographic)
		{
			gfx.PushTransform();
			gfx.Transform = Matrix.ProjectionOrthographic(App.Graphics);
		}
		int fontHeight = GetLineHeight(pixelSize, style);
		Rect ret = IntRect.Zero;
		for (int pass = 0; pass < PassCount; pass++)
		{
			Rect curRect;
			char? prevChar;
			if (backColor.A > 0f)
			{
				gfx.SetToMaterial(null);
				curRect = new Rect(loc.X, loc.Y, 0f, (float)fontHeight * scale);
				prevChar = null;
				foreach (char c in text)
				{
					if (c == '\n')
					{
						curRect.Y += (float)fontHeight * scale;
						curRect.X = loc.X;
						curRect.Width = 0f;
						prevChar = null;
						continue;
					}
					GetCharacterInfo(pass, c, out var uvRect, out var baseSize, out var _, out var _, pixelSize, style);
					int kerning = GetKerningValue(pass, prevChar, c, pixelSize, style);
					curRect.X = curRect.Right;
					curRect.Width = (float)(baseSize.X + kerning) * scale;
					Quad quad = new Quad(curRect, backColor, uvRect);
					quad.SetZ(depth);
					gfx.Draw(in quad);
					prevChar = c;
				}
			}
			gfx.SetToMaterial(Texture);
			curRect = new Rect(loc.X, loc.Y, 0f, (float)fontHeight * scale);
			Rect region = curRect;
			prevChar = null;
			foreach (char c2 in text)
			{
				if (c2 == '\n')
				{
					curRect.Y += (float)fontHeight * scale;
					curRect.X = loc.X;
					curRect.Width = 0f;
					curRect.Height = (float)fontHeight * scale;
					if (curRect.Bottom > region.Bottom)
					{
						region.Bottom = curRect.Bottom;
					}
					prevChar = null;
					continue;
				}
				GetCharacterInfo(pass, c2, out var uvRect2, out var baseSize2, out var padding, out var offset2, pixelSize, style);
				padding *= scale;
				int kerning2 = GetKerningValue(pass, prevChar, c2, pixelSize, style);
				curRect.X = curRect.Right + (float)kerning2 * scale;
				if (curRect.Right > region.Right)
				{
					region.Right = curRect.Right;
				}
				curRect.Width = (float)baseSize2.X * scale;
				curRect.Height = (float)baseSize2.Y * scale;
				Quad quad2 = new Quad(padding.ExtendRect(new Rect(curRect.Location + (Vector2)offset2 * scale, curRect.Size)), color, uvRect2);
				quad2.SetZ(depth);
				gfx.Draw(in quad2);
				prevChar = c2;
			}
			ret = ((pass != 0) ? Rect.BoundRects(in ret, in region) : region);
		}
		if (orthographic)
		{
			gfx.PopTransform();
		}
		return ret;
	}

	/// <summary>
	/// Outputs the UV coordinate rectangle and pixel dimensions for the specified character of the specified pixel size and font style.
	/// The character will be written to the atlas texture if necessary.
	/// </summary>
	public abstract void GetCharacterInfo(int pass, char c, out Rect uvRect, out IntVector2 baseSize, out GlyphPadding effectPadding, out IntVector2 offset, int pixelSize = 16, FontStyle style = FontStyle.Regular);

	/// <summary>
	/// Returns the number of pixels to add to the X position of c2 depending on the previous character c1.
	/// The kerning value will typically be 0 or negative.
	/// </summary>
	public abstract int GetKerningValue(int pass, char? c1, char c2, int pixelSize = 16, FontStyle style = FontStyle.Regular);

	/// <summary>
	/// Returns the line height in pixels of this font at the specified pixel size and font style.
	/// </summary>
	public abstract int GetLineHeight(int pixelSize = 16, FontStyle style = FontStyle.Regular);

	/// <summary>
	/// Changes the specified character to the unknown character if it is potentially problematic.
	/// </summary>
	protected static void ReplaceProblematicChars([NotNullIfNotNull("c")] ref char? c)
	{
		if (c.HasValue)
		{
			char c2 = c.Value;
			ReplaceProblematicChars(ref c2);
			c = c2;
		}
	}

	/// <summary>
	/// Changes the specified character to the unknown character if it is potentially problematic.
	/// </summary>
	protected static void ReplaceProblematicChars(ref char c)
	{
		switch (c)
		{
		case '\u200b':
		case '\u200c':
		case '\u200d':
		case '\ufeff':
			c = '\ufffd';
			break;
		}
	}

	/// <summary>
	/// Returns all of the characters that should be pre-loaded.
	/// </summary>
	private static IEnumerable<char> GetDefaultPreloadCharacters()
	{
		for (char c = 'A'; c <= 'Z'; c = (char)(c + 1))
		{
			yield return c;
		}
		for (char c = 'a'; c <= 'z'; c = (char)(c + 1))
		{
			yield return c;
		}
		for (char c = '0'; c <= '9'; c = (char)(c + 1))
		{
			yield return c;
		}
	}
}
