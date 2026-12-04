namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Bottom property of a Widget.
/// </summary>
public sealed class WidgetBottomModifier : BaseQuickWidgetModifier<Widget, float, WidgetBottomModifier>
{
	public WidgetBottomModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Bottom = value;
	}
}
