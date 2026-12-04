namespace Halfling.Application;

/// <summary>
/// Specifies how debug output is drawn by the Director.
/// </summary>
public enum DebugMode
{
	/// <summary>
	/// No Debug output is drawn to the screen.
	/// </summary>
	None,
	/// <summary>
	/// The FPS and frame duration are drawn to the upper-left corner of the screen.
	/// </summary>
	FpsInCorner,
	/// <summary>
	/// The FPS is drawn next to the cursor.
	/// </summary>
	FpsFollowsCursor,
	/// <summary>
	/// Detailed debug output is drawn to the upper-left corner of the screen.
	/// </summary>
	Full
}
