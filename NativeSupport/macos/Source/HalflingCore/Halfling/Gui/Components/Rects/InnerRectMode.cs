namespace Halfling.Gui.Components.Rects;

/// <summary>
/// Specifies how and where the inner rect will be located inside the provided rect.
/// </summary>
public enum InnerRectMode
{
	/// <summary>
	/// The inner rect will fill the outer rect, minus the border padding.
	/// </summary>
	Fill,
	/// <summary>
	/// The inner rect will be located in the top-left corner of the outer rect.
	/// </summary>
	TopLeft,
	/// <summary>
	/// The inner rect will be located on the top edge of the outer rect.
	/// </summary>
	Top,
	/// <summary>
	/// The inner rect will be located in the top-right corner of the outer rect.
	/// </summary>
	TopRight,
	/// <summary>
	/// The inner rect will be located on the left edge of the outer rect.
	/// </summary>
	Left,
	/// <summary>
	/// The inner rect will be located in the center of the outer rect.
	/// </summary>
	Center,
	/// <summary>
	/// The inner rect will be located on the right edge of the outer rect.
	/// </summary>
	Right,
	/// <summary>
	/// The inner rect will be located in the bottom-left corner of the outer rect.
	/// </summary>
	BottomLeft,
	/// <summary>
	/// The inner rect will be located on the bottom edge of the outer rect.
	/// </summary>
	Bottom,
	/// <summary>
	/// The inner rect will be located in the bottom-right corner of the outer rect.
	/// </summary>
	BottomRight,
	/// <summary>
	/// The inner rect will be stretched to cover the left edge of the outer rect.
	/// </summary>
	LeftStretch,
	/// <summary>
	/// The inner rect will be stretched to cover the right edge of the outer rect.
	/// </summary>
	RightStretch,
	/// <summary>
	/// The inner rect will be stretched to cover the top edge of the outer rect.
	/// </summary>
	TopStretch,
	/// <summary>
	/// The inner rect will be stretched to cover the bottom edge of the outer rect.
	/// </summary>
	BottomStretch
}
