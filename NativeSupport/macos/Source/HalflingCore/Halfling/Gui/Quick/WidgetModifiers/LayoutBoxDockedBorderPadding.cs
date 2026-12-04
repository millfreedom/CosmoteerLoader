namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the border padding of the docked children in a LayoutBox.
/// </summary>
public sealed class LayoutBoxDockedBorderPadding : BaseQuickWidgetModifier<LayoutBox<Widget, Widget>, Borders, LayoutBoxDockedBorderPadding>
{
	public LayoutBoxDockedBorderPadding(Borders value)
		: base(value)
	{
	}

	protected override void Modify(LayoutBox<Widget, Widget> widget, Borders value)
	{
		widget.DockedChildren.BorderPadding = value;
	}
}
