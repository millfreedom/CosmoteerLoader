using Halfling.Geometry;

namespace Cosmoteer.Modes.Creative.SelectionStates.SelectObjects;

/// <summary>
/// Exposes methods that allow an SOSWidget to render and handle input.
/// </summary>
internal interface ISOSWidget
{
	/// <summary>
	/// Handles player input.
	/// </summary>
	/// <returns>Whether this widget reacted to player input.</returns>
	bool Input(float pixelToWorldScale, Vector2 worldMouseLoc, bool alreadyReacted);

	/// <summary>
	/// Draws this widget's underlays to the screen.
	/// </summary>
	void DrawUnderlays(float pixelToWorldScale, Vector2 worldMouseLoc);

	/// <summary>
	/// Draws this widget's overlays to the screen.
	/// </summary>
	void DrawOverlays(float pixelToWorldScale, Vector2 worldMouseLoc);
}
