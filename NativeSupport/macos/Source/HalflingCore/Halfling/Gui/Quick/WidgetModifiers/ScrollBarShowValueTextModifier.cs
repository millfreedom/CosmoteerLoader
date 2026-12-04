namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies whether the value number is shown on a ScrollBar's paddle.
/// </summary>
public sealed class ScrollBarShowValueTextModifier : BaseQuickWidgetModifier<ScrollBar, bool, ScrollBarShowValueTextModifier>
{
	public ScrollBarShowValueTextModifier(bool value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, bool value)
	{
		widget.Paddle.ShowValueText = value;
	}
}
