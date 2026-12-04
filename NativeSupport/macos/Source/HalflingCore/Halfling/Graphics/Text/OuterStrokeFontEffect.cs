using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Halfling.Graphics.Text;

/// <summary>
/// A font effect that applies a "stroke" of color around the edges of the font.
/// </summary>
[SerialDerivedType(TypeName = "OuterStroke")]
[ReflectiveSerialization(Explicit = true)]
internal class OuterStrokeFontEffect : IFontEffect
{
	/// <summary>
	/// Gets or sets the color that will be applied to the font's edges.
	/// </summary>
	[Serialize]
	public IntColor Color { get; set; }

	/// <summary>
	/// Gets or sets the thickness of the stroke effect relative to the size of the font.
	/// This will be added with AbsoluteThickness.
	/// </summary>
	[Serialize(Optional = true)]
	public float RelativeThickness { get; set; }

	/// <summary>
	/// Gets or sets the thickness of the stroke effect in pixels.
	/// This will be added with RelativeThickness.
	/// </summary>
	[Serialize(Optional = true)]
	public float AbsoluteThickness { get; set; }

	/// <summary>
	/// Gets or sets a number that indicates how quickly the stroke effect will disappear as the distance from the edge of the font increases.
	/// </summary>
	[Serialize(Optional = true)]
	public float Falloff { get; set; } = 1f;

	/// <summary>
	/// Returns any extra padding needed to support this font effect.
	/// </summary>
	/// <param name="fontSize">The pixel size of the font.</param>
	GlyphPadding IFontEffect.GetExtraGlyphPadding(int fontSize)
	{
		int thickness = (int)Mathx.Ceiling(GetThickness(fontSize));
		return new GlyphPadding(thickness);
	}

	/// <summary>
	/// Applies this effect to a character in the specified TextureData object.
	/// </summary>
	/// <param name="data">The TextureData object containing the character to which this effect should be applied.</param>
	/// <param name="fontSize">The pixel size of the font.</param>
	/// <param name="baseGlyphRect">The pixel rectangle containing the character without any additional padding.</param>
	/// <param name="padding">The padding returned by GetExtraGlyphPadding().</param>
	void IFontEffect.ApplyEffect(TextureData data, int fontSize, IntRect baseGlyphRect, GlyphPadding padding)
	{
		IntRect r = padding.ExtendRect(baseGlyphRect);
		float thickness = GetThickness(fontSize);
		Fast2DArray<(int SqrDist, IntVector2 NearestLoc)> distMap = new Fast2DArray<(int, IntVector2)>(r.Width, r.Height);
		InitDistMap(distMap, data, r.Location);
		float sqrThickness = thickness.Squared();
		Parallel.For(r.Top, r.Bottom, (int y) =>
		{
			for (int i = r.Left; i < r.Right; i++)
			{
				IntColor intColor = data[i, y];
				float value;
				if (intColor.A < byte.MaxValue && (value = distMap[i - r.Left, y - r.Top].SqrDist) < sqrThickness)
				{
					float num = Mathx.Sqrt(value);
					byte b = (byte)(Mathx.Pow(1f - num / thickness, Falloff) * 255f);
					IntColor color = Color;
					color.A = (byte)(color.A * b / 255);
					if (intColor.A > 0)
					{
						color.R = (byte)Mathx.Min(intColor.A * intColor.R / 255 + (255 - intColor.A) * color.R / 255, 255);
						color.G = (byte)Mathx.Min(intColor.A * intColor.G / 255 + (255 - intColor.A) * color.G / 255, 255);
						color.B = (byte)Mathx.Min(intColor.A * intColor.B / 255 + (255 - intColor.A) * color.B / 255, 255);
						color.A = (byte)Mathx.Min((255 - color.A) * intColor.A / 255 + color.A, 255);
					}
					data[i, y] = color;
				}
			}
		});
	}

	/// <summary>
	/// Initializes the distance map.
	/// </summary>
	private static void InitDistMap(Fast2DArray<(int SqrDist, IntVector2 NearestLoc)> distMap, TextureData data, IntVector2 dataOffset)
	{
		using TempQueue<IntVector2> queue = TempQueue<IntVector2>.Alloc();
		for (int y = 0; y < distMap.Height; y++)
		{
			for (int x = 0; x < distMap.Width; x++)
			{
				if (data[x + dataOffset.X, y + dataOffset.Y].A > 0)
				{
					IntVector2 loc = new IntVector2(x, y);
					distMap[x, y] = (SqrDist: 0, NearestLoc: loc);
					queue.Enqueue(loc);
				}
				else
				{
					distMap[x, y] = (SqrDist: int.MaxValue, NearestLoc: IntVector2.Zero);
				}
			}
		}
		while (queue.Count > 0)
		{
			IntVector2 loc2 = queue.Dequeue();
			(int, IntVector2) cur = distMap[loc2.X, loc2.Y];
			IntRect r = IntRect.FromEdges(Mathx.Max(loc2.X - 1, 0), Mathx.Max(loc2.Y - 1, 0), Mathx.Min(loc2.X + 1, distMap.Width - 1), Mathx.Min(loc2.Y + 1, distMap.Height - 1));
			for (int ny = r.Top; ny <= r.Bottom; ny++)
			{
				for (int nx = r.Left; nx <= r.Right; nx++)
				{
					if (nx == loc2.X && ny == loc2.Y)
					{
						continue;
					}
					(int, IntVector2) neighbor = distMap[nx, ny];
					if (cur.Item1 < neighbor.Item1)
					{
						int newSqrDist = (cur.Item2.X - nx).Squared() + (ny - cur.Item2.Y).Squared();
						if (newSqrDist < neighbor.Item1)
						{
							distMap[nx, ny] = (SqrDist: newSqrDist, NearestLoc: cur.Item2);
							queue.Enqueue(new IntVector2(nx, ny));
						}
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns the thickness of the stroke given the current settings.
	/// </summary>
	private float GetThickness(int fontSize)
	{
		return RelativeThickness * (float)fontSize + AbsoluteThickness;
	}
}
