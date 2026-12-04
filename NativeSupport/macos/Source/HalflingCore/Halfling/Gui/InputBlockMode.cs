namespace Halfling.Gui;

/// <summary>
/// Specifies when a widget will block input to widgets underneath.
/// </summary>
public enum InputBlockMode
{
	/// <summary>
	/// Whether or not the widget will block input will be determined by its components.
	/// </summary>
	Auto,
	/// <summary>
	/// The widget will always block input to widgets underneath, regardless of its components.
	/// </summary>
	Always,
	/// <summary>
	/// The widget will never block input to widgets underneath, regardless of its components.
	/// </summary>
	Never
}
