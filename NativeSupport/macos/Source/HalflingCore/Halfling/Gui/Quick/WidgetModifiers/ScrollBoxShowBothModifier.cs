namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies when both scroll bars of a ScrollBox are shown.
/// </summary>
public sealed class ScrollBoxShowBothModifier : BaseQuickWidgetModifier<ScrollBox<Widget>, ScrollBarShowMode, ScrollBoxShowBothModifier>
{
	public ScrollBoxShowBothModifier(ScrollBarShowMode value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBox<Widget> widget, ScrollBarShowMode value)
	{
		widget.ScrollBarController.ShowHorizontal = value;
		widget.ScrollBarController.ShowVertical = value;
	}
}
