using System;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Halfling.Graphics.Text;

/// <summary>
/// A simple font effect that changes the color of the font.
/// </summary>
[SerialDerivedType(TypeName = "Color")]
[ReflectiveSerialization(Explicit = true)]
public class ColorFontEffect : IFontEffect
{
	/// <summary>
	/// Gets or sets the color that will be applied to the font.
	/// </summary>
	[Serialize]
	public Color Color { get; private set; }

	/// <summary>
	/// Applies this effect to a character in the specified TextureData object.
	/// </summary>
	/// <param name="data">The TextureData object containing the character to which this effect should be applied.</param>
	/// <param name="fontSize">The pixel size of the font.</param>
	/// <param name="baseGlyphRect">The pixel rectangle containing the character without any additional padding.</param>
	/// <param name="padding">The padding returned by GetExtraGlyphPadding().</param>
	void IFontEffect.ApplyEffect(TextureData data, int fontSize, IntRect baseGlyphRect, GlyphPadding padding)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		Parallel.For(baseGlyphRect.Top, baseGlyphRect.Bottom, (int y) =>
		{
			for (int i = baseGlyphRect.Left; i < baseGlyphRect.Right; i++)
			{
				byte a = data[i, y].A;
				Color color = Color;
				color.A *= (float)(int)a / 255f;
				data[i, y] = (IntColor)color;
			}
		});
	}
}
