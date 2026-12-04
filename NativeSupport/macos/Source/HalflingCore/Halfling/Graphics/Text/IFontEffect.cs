using Halfling.Geometry;
using Halfling.Serialization;

namespace Halfling.Graphics.Text;

/// <summary>
/// Exoses methods that allow an effect to be applied to a font characters.
/// </summary>
[SerialBaseType(Explicit = true, TypeFieldName = "Type", ValueFieldName = "")]
public interface IFontEffect
{
	/// <summary>
	/// Returns any extra padding needed to support this font effect.
	/// </summary>
	GlyphPadding GetExtraGlyphPadding(int fontSize)
	{
		return GlyphPadding.Zero;
	}

	/// <summary>
	/// Applies this effect to a character in the specified TextureData object.
	/// </summary>
	/// <param name="data">The TextureData object containing the character to which this effect should be applied.</param>
	/// <param name="fontSize">The pixel size of the font.</param>
	/// <param name="baseGlyphRect">The pixel rectangle containing the character without any additional padding.</param>
	/// <param name="padding">The padding returned by GetExtraGlyphPadding().</param>
	void ApplyEffect(TextureData data, int fontSize, IntRect baseGlyphRect, GlyphPadding padding);
}
