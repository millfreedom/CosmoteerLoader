namespace Halfling.Graphics;

/// <summary>
/// Specifies how texture UV coordinates are used to lookup a particular sample in a texture.
/// </summary>
public enum TextureUVMode
{
	/// <summary>
	/// If the UV coordinates are out of the [0, 1] range, then they will be clamped to the nearest edge of that range.
	/// </summary>
	Clamp,
	/// <summary>
	/// If the UV coordinates are out of the [0, 1] range, then they will be wrapped as if the texture repeatedly infinitely in all directions.
	/// </summary>
	Wrap
}
