namespace Halfling.Gui.Components.Graphics;

/// <summary>
/// Specifies how a sprite's UV coordinates will be calculated.
/// </summary>
public enum SpriteUVMode
{
	/// <summary>
	/// The sprite will appear stretched (or shrunk) to match the sprite's rect, whatever its size.
	/// </summary>
	Stretch,
	/// <summary>
	/// The sprite will appear cropped if the sprite's rect is smaller than the outer rect.
	/// </summary>
	Crop,
	/// <summary>
	/// The sprite will appear to repeat depending on the size of its rect.
	/// Uses the RepeatWidth and RepeatHeight properties to determine the size over which the sprite will repeat.
	/// Requires the texture to use wrapping UVs.
	/// </summary>
	Repeat
}
