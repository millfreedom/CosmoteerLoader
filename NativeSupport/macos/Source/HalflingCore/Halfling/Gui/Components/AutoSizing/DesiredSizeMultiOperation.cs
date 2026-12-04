namespace Halfling.Gui.Components.AutoSizing;

/// <summary>
/// Specifies how the sizes of a specific dimension (width or height) of multiple IDesiredSizeProvider objects will be combined together
/// to produce an overall desired size.
/// </summary>
public enum DesiredSizeMultiOperation
{
	/// <summary>
	/// The desired size will be the result of adding together the sizes of the multiple IDesiredSizeProvider objects.
	/// </summary>
	Add,
	/// <summary>
	/// The desired size will be the result of taking the maximum size of the multiple IDesiredSizeProvider objects.
	/// </summary>
	Max,
	/// <summary>
	/// The desired size will be the result of taking the minimum size of the multiple IDesiredSizeProvider objects.
	/// </summary>
	Min
}
