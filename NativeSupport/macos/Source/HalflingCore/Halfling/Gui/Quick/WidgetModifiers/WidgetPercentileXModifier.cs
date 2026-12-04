namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileX property of a Widget.
/// </summary>
public sealed class WidgetPercentileXModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileXModifier>
{
	public WidgetPercentileXModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileX = value;
	}
}
