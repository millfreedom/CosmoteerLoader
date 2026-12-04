namespace Halfling.Graphics;

/// <summary>
/// Specifies the format in which texture data is stored.
/// </summary>
public enum TextureFormat : byte
{
	/// <summary>
	/// The texture data is stored in 8-bit-per-channel BGRA format.
	/// This format is compatible with IntColor.
	/// </summary>
	B8G8R8A8,
	/// <summary>
	/// The texture data is stored in BC1 (DXT1) compressed format,
	/// 8 bytes per block of 4x4 pixels. Supports a 1-bit alpha channel.
	/// </summary>
	BC1,
	/// <summary>
	/// The texture data is stored in BC3 (DXT5) compressed format,
	/// 16 bytes per block of 4x4 pixels. Supports an 8-bit alpha channel.
	/// </summary>
	BC3
}
