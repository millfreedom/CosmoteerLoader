namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileWidth property of a Widget.
/// </summary>
public sealed class WidgetPercentileWidthModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileWidthModifier>
{
	public WidgetPercentileWidthModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileWidth = value;
	}
}
