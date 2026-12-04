using Halfling;
using Halfling.Graphics;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Rendering;

/// <summary>
/// Stores information needed to generate a texture atlas.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AtlasTextureParams
{
	[Serialize(Optional = true)]
	public TextureSampleMode? SampleMode;

	[Serialize(Optional = true)]
	public IntColor? ColorKey;

	[Serialize(Optional = true)]
	public bool? MultiplyByAlpha;

	[Serialize(Optional = true)]
	public bool? FixTransparentColors;

	[Serialize(Optional = true)]
	public int? MipLevels;

	[Serialize(Optional = true)]
	public CompressionFormat? Compression;

	/// <summary>
	/// Returns the PostProcessParams that corresponds to this AtlasTextureParams.
	/// </summary>
	public PostProcessParams GetPostProcessParams()
	{
		return App.Graphics.Textures.GetPostProcessParams(MipLevels, ColorKey, MultiplyByAlpha, FixTransparentColors, Compression);
	}

	/// <summary>
	/// Returns the TextureSampleMode that corresponds to this AtlasTextureParams.
	/// </summary>
	public TextureSampleMode GetSampleMode()
	{
		return SampleMode ?? App.Graphics.Textures.DefaultSampleMode;
	}
}
