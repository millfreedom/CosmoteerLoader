using Halfling.Geometry;

namespace Cosmoteer.Ships.Parts.UI;

public interface IPartUIStatusBar
{
	/// <summary>
	/// The status bar's preferred height.
	/// </summary>
	float StatusBarHeight { get; }

	/// <summary>
	/// Draws the UI status bar within a given <paramref name="uiRect" />.
	/// </summary>
	void DrawUIStatusBar(Rect uiRect);
}
