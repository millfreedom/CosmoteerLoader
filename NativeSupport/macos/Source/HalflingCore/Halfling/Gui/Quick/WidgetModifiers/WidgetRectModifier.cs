using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Rect property of a Widget.
/// </summary>
public sealed class WidgetRectModifier : BaseQuickWidgetModifier<Widget, Rect, WidgetRectModifier>
{
	public WidgetRectModifier(Rect value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Rect value)
	{
		widget.Rect = value;
	}
}
