namespace Halfling.Graphics;

/// <summary>
/// Determines how a TextureData object will be resized.
/// </summary>
public enum ResizeMode
{
	/// <summary>
	/// The canvas will be resized, but the actual image contents will not.
	/// If necessary, the image contents will be cropped.
	/// </summary>
	CanvasOnly,
	/// <summary>
	/// The image itself will be stretched or shrunk to fill the area of the new canvas.
	/// </summary>
	Stretch
}
