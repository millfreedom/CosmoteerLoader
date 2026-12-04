using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileLocation property of a Widget.
/// </summary>
public sealed class WidgetPercentileLocationModifier : BaseQuickWidgetModifier<Widget, Vector2, WidgetPercentileLocationModifier>
{
	public WidgetPercentileLocationModifier(Vector2 value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, Vector2 value)
	{
		widget.PercentileLocation = value;
	}
}
