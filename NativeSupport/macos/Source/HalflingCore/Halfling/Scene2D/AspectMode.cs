namespace Halfling.Scene2D;

/// <summary>
/// Specifies how a camera's lens rect should be modified if its aspect ratio differs from the viewport's rect.
/// </summary>
public enum AspectMode
{
	/// <summary>
	/// The camera's lens rect should not be modified, meaning that the graphics will appear stretched if the aspect ratios differ.
	/// This is the default.
	/// </summary>
	Stretch,
	/// <summary>
	/// The larger of the two dimensions of the lens rect will be cropped to match the viewport rect's aspect ratio.
	/// </summary>
	Crop,
	/// <summary>
	/// The smaller of the two dimensions of the lens rect will be enlarged to match the viewport rect's aspect ratio.
	/// </summary>
	Enlarge,
	/// <summary>
	/// The x-dimension of the lens rect will be adjusted to match the viewport rect's aspect ratio.
	/// </summary>
	AdjustX,
	/// <summary>
	/// The y-dimension of the lens rect will be adjusted to match the viewport rect's aspect ratio.
	/// </summary>
	AdjustY,
	/// <summary>
	/// The larger of the two dimensions of the viewport rect will be cropped to match the camera lens rect's aspect ratio.
	/// </summary>
	Letterbox
}
