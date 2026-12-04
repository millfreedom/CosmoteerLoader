namespace Halfling.Gui;

/// <summary>
/// Specifies how a widget is automatically sized to match its contents.
/// </summary>
public enum AutoSizeMode
{
	/// <summary>
	/// The widget will not be automatically sized to match its contents.
	/// </summary>
	Disable,
	/// <summary>
	/// The widget will be automatically sized to match its contents.
	/// </summary>
	Enable,
	/// <summary>
	/// The widget will calculate its desired size but not actually set its own size.
	/// The parent widget may use the calculated size to resize itself.
	/// </summary>
	CalculateOnly
}
