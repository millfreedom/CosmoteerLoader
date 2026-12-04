namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.MaxWidth property of a Widget.
/// </summary>
public sealed class WidgetMaxAutoWidthModifier : BaseQuickWidgetModifier<Widget, float, WidgetMaxAutoWidthModifier>
{
	public WidgetMaxAutoWidthModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.AutoSize.MaxWidth = value;
	}
}
