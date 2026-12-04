using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Status;
using Halfling.Gui.Components.ToolTips;

namespace Halfling.Gui.Components.Hierarchy;

/// <summary>
/// The base interface that must be implemented to be a parent of an IChildWidget.
/// </summary>
public interface IWidgetParent
{
	/// <summary>
	/// Gets the IRectProvider that provides the rect of this parent.
	/// </summary>
	IRectProvider RectProvider { get; }

	/// <summary>
	/// Gets the IWidgetStatus that provides the status of this parent.
	/// </summary>
	IWidgetStatus WidgetStatus { get; }

	/// <summary>
	/// Gets the IFrameEvents that provides per-frame events from this parent.
	/// </summary>
	IFrameEvents FrameEvents { get; }

	/// <summary>
	/// Gets the Widget to which this IWidgetParent object is attached, if any.
	/// </summary>
	Widget? Widget { get; }

	/// <summary>
	/// Gets the tool tip display object to use by default for displaying a tool tip when the child doesn't override it.
	/// </summary>
	IToolTipDisplay? ToolTipDisplay { get; }

	/// <summary>
	/// Returns whether auto-width should be suppressed for the specified child.
	/// </summary>
	bool SuppressChildAutoWidth(Widget widget);

	/// <summary>
	/// Returns whether auto-height should be suppressed for the specified child.
	/// </summary>
	bool SuppressChildAutoHeight(Widget widget);
}
