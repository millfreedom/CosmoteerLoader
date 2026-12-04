namespace Halfling.Graphics.Text;

/// <summary>
/// Specifies whether and how text that is too big to fit in its rect will be modified to fit.
/// </summary>
public enum OversizeMode
{
	/// <summary>
	/// The text will not be modified, even if it is too big to fit in its rect.
	/// </summary>
	None,
	/// <summary>
	/// If the text's width is too big to fit in its rect, it will wrap to the next line.
	/// </summary>
	Wrap,
	/// <summary>
	/// If the text's width or height is too big to fit in its rect, it will be shrunk to fit.
	/// </summary>
	Shrink,
	/// <summary>
	/// If the text's width or height is too big to fit in its rect, the text will be trimmed and then appended with additional text to indicate as such (usually "...").
	/// </summary>
	Ellipses
}
