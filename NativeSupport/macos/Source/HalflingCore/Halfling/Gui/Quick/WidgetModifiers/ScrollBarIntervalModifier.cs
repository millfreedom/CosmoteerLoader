namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the interval of  a ScrollBar.
/// </summary>
public sealed class ScrollBarIntervalModifier : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarIntervalModifier>
{
	public ScrollBarIntervalModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.Interval = value;
	}
}
