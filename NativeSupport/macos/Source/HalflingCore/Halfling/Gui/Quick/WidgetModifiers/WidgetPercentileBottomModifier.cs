namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileBottom property of a Widget.
/// </summary>
public sealed class WidgetPercentileBottomModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileBottomModifier>
{
	public WidgetPercentileBottomModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileBottom = value;
	}
}
