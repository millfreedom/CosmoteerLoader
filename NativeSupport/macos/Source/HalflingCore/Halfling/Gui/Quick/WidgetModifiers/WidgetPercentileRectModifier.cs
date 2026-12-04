using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileRect property of a Widget.
/// </summary>
public sealed class WidgetPercentileRectModifier : BaseQuickWidgetModifier<Widget, Rect, WidgetPercentileRectModifier>
{
	public WidgetPercentileRectModifier(Rect value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Rect value)
	{
		widget.PercentileRect = value;
	}
}
