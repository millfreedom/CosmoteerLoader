using System;
using System.Collections.Generic;
using System.Threading;
using Halfling;
using Halfling.Developer.Editing;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Serialization;

namespace Cosmoteer.Generators.Textures;

/// <summary>
/// The base class for texture generator layers.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[ReflectiveEditing(Explicit = true)]
[EditorInstantiateSubclasses]
internal abstract class TextureLayer
{
	/// <summary>
	/// The name of this layer. Only used in the generator editor interface.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable(MultiLine = false)]
	public string Name { get; set; } = "";

	/// <summary>
	/// Whether this layer is enabled.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool Enabled { get; set; } = true;

	/// <summary>
	/// The opacity of this layer.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	[Ranged(0.0, 1.0, HasSlider = true)]
	public float Opacity { get; set; } = 1f;

	/// <summary>
	/// Specifies how this layer will be applied to the previous layer's results.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public TextureLayerBlendMode BlendMode { get; set; }

	/// <summary>
	/// The per-channel color scaling applied to this layer's color before it is blended onto the previous layer's results.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public Color ColorScale { get; set; } = Color.White;

	/// <summary>
	/// If true, the effects of this layer will be clipped to the alpha channel of the previous layer that has this set to false.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool ReadClippingMask { get; set; }

	/// <summary>
	/// If true, this layer's alpha values will be written to the clipping mask.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool WriteClippingMask { get; set; }

	/// <summary>
	/// If true, this layer will write to the texture.
	/// </summary>
	[Serialize(Optional = true)]
	[Editable]
	public bool WriteTexture { get; set; } = true;

	/// <summary>
	/// Applies this layer onto the existing contents of the specified TextureData.
	/// </summary>
	public abstract void ApplyTo(TextureData td, UnmanagedFast2DArray<byte> clippingMask, uint seed, CancellationToken cancellationToken, bool multiThreaded, IDictionary<string, Fast2DArray<float>?>? heightmaps = null);

	/// <summary>
	/// Returns the name of this object.
	/// </summary>
	public override string ToString()
	{
		if (string.IsNullOrEmpty(Name))
		{
			return GetType().Name;
		}
		return Name;
	}

	/// <summary>
	/// Applies the specified color onto the specified TextureData, handling alpha blending, color scaling, and alpha clipping.
	/// </summary>
	protected void ApplyColor(Color c, TextureData td, UnmanagedFast2DArray<byte> clippingMask, int x, int y)
	{
		c *= ColorScale;
		Color originalColor = td[x, y];
		Color newColor = default;
		switch (BlendMode)
		{
		case TextureLayerBlendMode.AlphaBlend:
			newColor.RGB = c.RGB * c.A + originalColor.RGB * (1f - c.A);
			newColor.A = c.A * (1f - originalColor.A) + originalColor.A;
			break;
		case TextureLayerBlendMode.Add:
			newColor = originalColor + c;
			break;
		case TextureLayerBlendMode.Subtract:
			newColor = originalColor - c;
			break;
		case TextureLayerBlendMode.Multiply:
			newColor = originalColor * c;
			break;
		case TextureLayerBlendMode.Replace:
			newColor = c;
			break;
		case TextureLayerBlendMode.Min:
			newColor = Color.Min(in originalColor, in c);
			break;
		case TextureLayerBlendMode.Max:
			newColor = Color.Max(in originalColor, in c);
			break;
		default:
			throw new NotSupportedException($"Unknown texture BlendMode '{BlendMode}'.");
		}
		float mask = Opacity;
		if (ReadClippingMask)
		{
			mask *= (float)(int)clippingMask[x, y] / 255f;
		}
		if (mask < 1f)
		{
			newColor = Color.Lerp(in originalColor, in newColor, mask);
		}
		if (WriteTexture)
		{
			IntColor newIntColor = newColor.ToIntColor();
			td[x, y] = newIntColor;
		}
		if (WriteClippingMask)
		{
			clippingMask[x, y] = (byte)(Mathx.Clamp01(newColor.A) * 255f);
		}
	}
}
