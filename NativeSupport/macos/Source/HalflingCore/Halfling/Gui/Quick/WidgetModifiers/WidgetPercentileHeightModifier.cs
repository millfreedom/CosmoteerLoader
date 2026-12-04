namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileHeight property of a Widget.
/// </summary>
public sealed class WidgetPercentileHeightModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileHeightModifier>
{
	public WidgetPercentileHeightModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileHeight = value;
	}
}
