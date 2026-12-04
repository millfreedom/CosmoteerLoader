namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Y property of a Widget.
/// </summary>
public sealed class WidgetYModifier : BaseQuickWidgetModifier<Widget, float, WidgetYModifier>
{
	public WidgetYModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Y = value;
	}
}
