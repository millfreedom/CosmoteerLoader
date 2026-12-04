namespace Halfling.Graphics;

/// <summary>
/// Specifies the format to use when compressing a texture.
/// </summary>
public enum CompressionFormat : byte
{
	/// <summary>
	/// The texture will not be compressed.
	/// </summary>
	None,
	/// <summary>
	/// The texture will be compressed without an alpha channel.
	/// This generally uses BC1/DXT1 compression and is smaller than FullAlpha.
	/// </summary>
	NoAlpha,
	/// <summary>
	/// The texture will be compressed with a 1-bit alpha channel.
	/// This generally uses BC1/DXT1 compression and is smaller than FullAlpha.
	/// </summary>
	AlphaCutout,
	/// <summary>
	/// The texture will be compressed with a full alpha channel.
	/// This generally uses BC3/DXT5 compression and is larger than NoAlpha or AlphaCutout.
	/// </summary>
	FullAlpha,
	/// <summary>
	/// The texture will be compressed as a normal map where the X value uses the alpha channel, the Y value uses the green channel, and the Z value is inferred from the X and Y values.
	/// This generally uses BC3/DXT5 compression.
	/// </summary>
	NormalMap
}
