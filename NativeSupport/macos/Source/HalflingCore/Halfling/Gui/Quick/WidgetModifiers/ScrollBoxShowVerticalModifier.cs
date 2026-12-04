namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies when the vertical scroll bar of a ScrollBox is shown.
/// </summary>
public sealed class ScrollBoxShowVerticalModifier : BaseQuickWidgetModifier<ScrollBox<Widget>, ScrollBarShowMode, ScrollBoxShowVerticalModifier>
{
	public ScrollBoxShowVerticalModifier(ScrollBarShowMode value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBox<Widget> widget, ScrollBarShowMode value)
	{
		widget.ScrollBarController.ShowVertical = value;
	}
}
