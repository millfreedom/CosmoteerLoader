namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Width property of a Widget.
/// </summary>
public sealed class WidgetWidthModifier : BaseQuickWidgetModifier<Widget, float, WidgetWidthModifier>
{
	public WidgetWidthModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Width = value;
	}
}
