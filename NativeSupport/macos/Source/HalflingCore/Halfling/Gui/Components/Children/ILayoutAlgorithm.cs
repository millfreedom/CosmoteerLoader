using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Gui.Components.Children;

/// <summary>
/// Exposes methods that allow a set of children to be automatically arranged.
/// Layout algorithms should be unmodifiable once created.
/// </summary>
public interface ILayoutAlgorithm
{
	/// <summary>
	/// Called to arrange the specified children.
	/// </summary>
	/// <param name="children">The children whose rects should be arranged by this algorithm.</param>
	/// <param name="containerRect">The rect in which the children should be arranged relative to their parent.</param>
	/// <param name="widgetPadding">The amount of padding that should be inserted between the children.</param>
	void DoLayout(IEnumerable<Widget> children, Rect containerRect, Vector2 widgetPadding, Vector2 maxContainerSize);

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child widget.
	/// </summary>
	bool ShouldSuppressAutoWidth(Widget widget);

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child widget.
	/// </summary>
	bool ShouldSuppressAutoHeight(Widget widget);
}
