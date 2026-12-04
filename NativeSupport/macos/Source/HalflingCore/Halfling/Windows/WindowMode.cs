namespace Halfling.Windows;

/// <summary>
/// Specifies how the game window will be displayed.
/// </summary>
public enum WindowMode
{
	/// <summary>
	/// The game window will be displayed on the desktop with a titlebar and border but may not be resized by the player.
	/// </summary>
	FixedWindow,
	/// <summary>
	/// The game window will be displayed on the desktop with a titlebar and border and may be resized by the player.
	/// </summary>
	ResizableWindow,
	/// <summary>
	/// The game window will be displayed on the desktop but without any titlebar or border. The position and size of the window will exactly match the screen size.
	/// </summary>
	BorderlessFullScreen,
	/// <summary>
	/// The game window will be displayed in exclusive full-screen, occupying the entire screen and possibly using a non-desktop resolution.
	/// </summary>
	ExclusiveFullScreen
}
