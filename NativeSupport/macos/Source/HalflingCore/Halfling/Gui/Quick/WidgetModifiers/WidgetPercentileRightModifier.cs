namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileRight property of a Widget.
/// </summary>
public sealed class WidgetPercentileRightModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileRightModifier>
{
	public WidgetPercentileRightModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileRight = value;
	}
}
