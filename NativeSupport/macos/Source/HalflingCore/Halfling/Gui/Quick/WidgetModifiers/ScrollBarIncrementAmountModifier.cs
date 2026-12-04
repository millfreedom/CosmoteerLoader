namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the amount by which a ScrollBar will be incremented or decremented when one of its buttons is pressed.
/// </summary>
public sealed class ScrollBarIncrementAmountModifier : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarIncrementAmountModifier>
{
	public ScrollBarIncrementAmountModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.IncrementAmount = value;
	}
}
