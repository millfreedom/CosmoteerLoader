namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.MaxHeight property of a Widget.
/// </summary>
public sealed class WidgetMaxAutoHeightModifier : BaseQuickWidgetModifier<Widget, float, WidgetMaxAutoHeightModifier>
{
	public WidgetMaxAutoHeightModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.AutoSize.MaxHeight = value;
	}
}
