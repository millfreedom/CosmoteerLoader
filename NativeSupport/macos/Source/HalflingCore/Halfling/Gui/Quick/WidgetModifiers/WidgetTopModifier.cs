namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Top property of a Widget.
/// </summary>
public sealed class WidgetTopModifier : BaseQuickWidgetModifier<Widget, float, WidgetTopModifier>
{
	public WidgetTopModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Top = value;
	}
}
