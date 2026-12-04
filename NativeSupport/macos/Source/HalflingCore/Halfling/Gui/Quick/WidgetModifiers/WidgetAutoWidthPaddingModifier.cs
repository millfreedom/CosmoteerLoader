namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.WidthPadding property of a Widget.
/// </summary>
public sealed class WidgetAutoWidthPaddingModifier : BaseQuickWidgetModifier<Widget, float, WidgetAutoWidthPaddingModifier>
{
	public WidgetAutoWidthPaddingModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.AutoSize.WidthPadding = value;
	}
}
