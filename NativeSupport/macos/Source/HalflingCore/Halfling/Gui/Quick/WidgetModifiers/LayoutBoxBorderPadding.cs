namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the border padding of the regular children in a LayoutBox.
/// </summary>
public sealed class LayoutBoxBorderPadding : BaseQuickWidgetModifier<LayoutBox<Widget, Widget>, Borders, LayoutBoxBorderPadding>
{
	public LayoutBoxBorderPadding(Borders value)
		: base(value)
	{
	}

	protected override void Modify(LayoutBox<Widget, Widget> widget, Borders value)
	{
		widget.Children.BorderPadding = value;
	}
}
