namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.MinHeight property of a Widget.
/// </summary>
public sealed class WidgetMinAutoHeightModifier : BaseQuickWidgetModifier<Widget, float, WidgetMinAutoHeightModifier>
{
	public WidgetMinAutoHeightModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.AutoSize.MinHeight = value;
	}
}
