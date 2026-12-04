namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the minimum value of a ScrollBar.
/// </summary>
public sealed class ScrollBarMinValueModifier : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarMinValueModifier>
{
	public ScrollBarMinValueModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.MinValue = value;
	}
}
