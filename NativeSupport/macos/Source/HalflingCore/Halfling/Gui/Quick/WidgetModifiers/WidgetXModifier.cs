namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the X property of a Widget.
/// </summary>
public sealed class WidgetXModifier : BaseQuickWidgetModifier<Widget, float, WidgetXModifier>
{
	public WidgetXModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.X = value;
	}
}
