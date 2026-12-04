using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;

namespace Halfling.Gui.Components.ToolTips;

/// <summary>
/// Exposes properties that provide a tool tip source's text and position.
/// </summary>
public interface IToolTipSource
{
	/// <summary>
	/// Gets the ITextProvider object that provides the text to display on the tool tip.
	/// </summary>
	ITextProvider TextProvider { get; }

	/// <summary>
	/// Gets the IRectProvider object that provides the screen rect of the source object.
	/// </summary>
	IRectProvider RectProvider { get; }

	/// <summary>
	/// The boundary edges of the source rect that the tooltip should not cross, regardless of size.
	/// Only the flagged edges adjacent to the <see cref="P:Halfling.Gui.Components.ToolTips.WidgetToolTipDisplayController.ToolTipCorner" /> are used as constraints.
	/// </summary>
	Edges BoundingEdges { get; }

	/// <summary>
	/// Should be called when this tool tip source is about to have its tooltip displayed.
	/// </summary>
	void OnAboutToBeDisplayed();
}
