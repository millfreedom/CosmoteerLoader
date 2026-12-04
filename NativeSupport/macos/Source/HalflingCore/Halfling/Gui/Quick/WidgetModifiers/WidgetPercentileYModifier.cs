namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the PercentileY property of a Widget.
/// </summary>
public sealed class WidgetPercentileYModifier : BaseQuickWidgetModifier<Widget, float, WidgetPercentileYModifier>
{
	public WidgetPercentileYModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.PercentileY = value;
	}
}
