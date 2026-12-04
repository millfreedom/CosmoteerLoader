namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Right property of a Widget.
/// </summary>
public sealed class WidgetRightModifier : BaseQuickWidgetModifier<Widget, float, WidgetRightModifier>
{
	public WidgetRightModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Right = value;
	}
}
