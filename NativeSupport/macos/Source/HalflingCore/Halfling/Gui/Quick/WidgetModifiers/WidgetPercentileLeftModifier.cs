namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileLeft property of a Widget.
/// </summary>
public sealed class WidgetPercentileLeftModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileLeftModifier>
{
	public WidgetPercentileLeftModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileLeft = value;
	}
}
