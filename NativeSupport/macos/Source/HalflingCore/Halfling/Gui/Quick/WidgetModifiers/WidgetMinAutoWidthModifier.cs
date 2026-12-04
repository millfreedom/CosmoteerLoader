namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.MinWidth property of a Widget.
/// </summary>
public sealed class WidgetMinAutoWidthModifier : BaseQuickWidgetModifier<Widget, float, WidgetMinAutoWidthModifier>
{
	public WidgetMinAutoWidthModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.AutoSize.MinWidth = value;
	}
}
