namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the Height property of a Widget.
/// </summary>
public sealed class WidgetHeightModifier : BaseQuickWidgetModifier<Widget, float, WidgetHeightModifier>
{
	public WidgetHeightModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.Height = value;
	}
}
