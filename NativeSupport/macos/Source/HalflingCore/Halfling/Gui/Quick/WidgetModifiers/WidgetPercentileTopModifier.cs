namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileTop property of a Widget.
/// </summary>
public sealed class WidgetPercentileTopModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileTopModifier>
{
	public WidgetPercentileTopModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileTop = value;
	}
}
