namespace Cosmoteer;

/// <summary>
/// Specifies whether and how the view should pan when the player places the mouse cursor at the edge of the screen.
/// </summary>
internal enum EdgePanMode
{
	/// <summary>
	/// Edge pan is disabled.
	/// </summary>
	None,
	/// <summary>
	/// The edge will pan in the exact direction drawn from the center of the screen to the mouse cursor.
	/// </summary>
	Analog,
	/// <summary>
	/// The edge will pan in one of eight 45-degree-offset directions.
	/// </summary>
	EightWay
}
