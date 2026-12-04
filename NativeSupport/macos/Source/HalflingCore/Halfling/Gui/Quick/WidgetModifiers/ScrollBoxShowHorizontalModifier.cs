namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies when the horizontal scroll bar of a ScrollBox is shown.
/// </summary>
public sealed class ScrollBoxShowHorizontalModifier : BaseQuickWidgetModifier<ScrollBox<Widget>, ScrollBarShowMode, ScrollBoxShowHorizontalModifier>
{
	public ScrollBoxShowHorizontalModifier(ScrollBarShowMode value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBox<Widget> widget, ScrollBarShowMode value)
	{
		widget.ScrollBarController.ShowHorizontal = value;
	}
}
