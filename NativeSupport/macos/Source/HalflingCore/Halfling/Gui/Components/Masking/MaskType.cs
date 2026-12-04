namespace Halfling.Gui.Components.Masking;

/// <summary>
/// Specifies which type of masking technique should be used.
/// </summary>
public enum MaskType
{
	/// <summary>
	/// Pixels whose corresponding mask alpha value is 0.0 will be fully transparent. Any pixels with a corresponding mask alpha greater than 0.0 will be fully opaque.
	/// This is the cheapest type but generally produces the least-attractive results.
	/// </summary>
	Stencil,
	/// <summary>
	/// Pixels will have an opacity equal to the alpha value of the corresponding mask pixel.
	/// This is the most expensive type but generally produces the most-attractive results.
	/// </summary>
	Alpha
}
