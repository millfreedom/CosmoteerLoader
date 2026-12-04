namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Left property of a Widget.
/// </summary>
public sealed class WidgetLeftModifier : BaseQuickWidgetModifier<Widget, float, WidgetLeftModifier>
{
	public WidgetLeftModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Left = value;
	}
}
