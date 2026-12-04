namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the maximum value of a ScrollBar.
/// </summary>
public sealed class ScrollBarMaxValueModifier : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarMaxValueModifier>
{
	public ScrollBarMaxValueModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.MaxValue = value;
	}
}
