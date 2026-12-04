namespace Halfling.Gui;

/// <summary>
/// Specifies the method that will be used to determine the size of a scroll bar's paddle.
/// </summary>
public enum PaddleSizeMode
{
	/// <summary>
	/// The paddle's size will be fixed to the number of pixels specified by the PaddlePixelSize property.
	/// </summary>
	FixedPixel,
	/// <summary>
	/// The paddle's size will be adjusted dynamically based on the range of possible values and the PaddleValueSize property.
	/// </summary>
	DynamicValue
}
