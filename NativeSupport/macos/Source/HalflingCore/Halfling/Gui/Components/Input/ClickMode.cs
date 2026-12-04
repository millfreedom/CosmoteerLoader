namespace Halfling.Gui.Components.Input;

/// <summary>
/// Specifies whether the player needs to press or release the input button to "click" a widget.
/// </summary>
public enum ClickMode
{
	/// <summary>
	/// The widget is considered "clicked" when the button is released.
	/// </summary>
	OnRelease,
	/// <summary>
	/// The widget is considered "clicked" when the button is pressed.
	/// </summary>
	OnPress
}
