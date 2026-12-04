using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AnchorRect property of a Widget.
/// </summary>
public sealed class WidgetAnchorRectModifier : BaseQuickWidgetModifier<Widget, Rect, WidgetAnchorRectModifier>
{
	public WidgetAnchorRectModifier(Rect value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Rect value)
	{
		widget.AnchorRect = value;
	}
}
