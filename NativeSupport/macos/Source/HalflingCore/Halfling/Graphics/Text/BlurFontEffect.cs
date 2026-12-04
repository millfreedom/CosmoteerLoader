using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Halfling.Graphics.Text;

/// <summary>
/// A font effect that applies a Gaussian blur to a font.
/// </summary>
[SerialDerivedType(TypeName = "Blur")]
[ReflectiveSerialization(Explicit = true)]
internal class BlurFontEffect : IFontEffect
{
	private static readonly float SQRT_2PI = Mathx.Sqrt((float)Math.PI * 2f);

	private static readonly Dictionary<float, int[]> s_cachedKernels = new Dictionary<float, int[]>();

	/// <summary>
	/// Gets or sets the amount of blur.
	/// </summary>
	[Serialize]
	public float BlurAmount { get; set; }

	/// <summary>
	/// Returns any extra padding needed to support this font effect.
	/// </summary>
	GlyphPadding IFontEffect.GetExtraGlyphPadding(int fontSize)
	{
		int pixels = (int)Mathx.Ceiling(GetDeviation(fontSize) * 3f);
		return new GlyphPadding(pixels);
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
		int[] kernel = GetKernel(GetDeviation(fontSize));
		int half = kernel.Length / 2;
		IntRect rect = padding.ExtendRect(baseGlyphRect);
		Parallel.For(rect.Top, rect.Bottom, (int y) =>
		{
			IntColor[] array;
			using (TempArray<IntColor>.AllocMin(rect.Width, out array))
			{
				for (int i = rect.Left; i < rect.Right; i++)
				{
					int num = 0;
					int num2 = 0;
					int num3 = 0;
					int num4 = 0;
					for (int j = 0; j < kernel.Length; j++)
					{
						int num5 = i + j - half;
						if (num5 >= rect.Left && num5 < rect.Right)
						{
							IntColor intColor = data[num5, y];
							int num6 = kernel[j];
							num += intColor.R * num6;
							num2 += intColor.G * num6;
							num3 += intColor.B * num6;
							num4 += intColor.A * num6;
						}
					}
					array[i - rect.Left] = new IntColor((byte)(num / 65535), (byte)(num2 / 65535), (byte)(num3 / 65535), (byte)(num4 / 65535));
				}
				for (int k = rect.Left; k < rect.Right; k++)
				{
					data[k, y] = array[k - rect.Left];
				}
			}
		});
		Parallel.For(rect.Left, rect.Right, (int x) =>
		{
			IntColor[] array;
			using (TempArray<IntColor>.AllocMin(rect.Height, out array))
			{
				for (int i = rect.Top; i < rect.Bottom; i++)
				{
					int num = 0;
					int num2 = 0;
					int num3 = 0;
					int num4 = 0;
					for (int j = 0; j < kernel.Length; j++)
					{
						int num5 = i + j - half;
						if (num5 >= rect.Top && num5 < rect.Bottom)
						{
							IntColor intColor = data[x, num5];
							int num6 = kernel[j];
							num += intColor.R * num6;
							num2 += intColor.G * num6;
							num3 += intColor.B * num6;
							num4 += intColor.A * num6;
						}
					}
					array[i - rect.Top] = new IntColor((byte)(num / 65535), (byte)(num2 / 65535), (byte)(num3 / 65535), (byte)(num4 / 65535));
				}
				for (int k = rect.Top; k < rect.Bottom; k++)
				{
					data[x, k] = array[k - rect.Top];
				}
			}
		});
	}

	/// <summary>
	/// Returns the blur deviation to use for the specified font size.
	/// </summary>
	private float GetDeviation(int fontSize)
	{
		return BlurAmount * (float)fontSize / 3f;
	}

	/// <summary>
	/// Returns the kernal to use for the specified blur amount.
	/// </summary>
	private static int[] GetKernel(float deviation)
	{
		lock (s_cachedKernels)
		{
			if (s_cachedKernels.TryGetValue(deviation, out int[] ret))
			{
				return ret;
			}
		}
		int size = (int)Mathx.Ceiling(deviation * 3f) * 2 + 1;
		float[] kernel = new float[size];
		int half = size / 2;
		float sum = 0f;
		for (int i = 0; i < size; i++)
		{
			sum += (kernel[i] = 1f / (SQRT_2PI * deviation) * Mathx.Exp((float)(-(i - half) * (i - half)) / (2f * deviation * deviation)));
		}
		int[] intKernel = new int[size];
		for (int j = 0; j < size; j++)
		{
			float k = kernel[j] / sum;
			intKernel[j] = (int)(k * 65535f);
		}
		lock (s_cachedKernels)
		{
			s_cachedKernels[deviation] = intKernel;
			return intKernel;
		}
	}
}
