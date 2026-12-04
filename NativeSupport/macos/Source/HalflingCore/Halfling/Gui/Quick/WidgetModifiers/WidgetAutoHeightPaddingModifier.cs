namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.HeightPadding property of a Widget.
/// </summary>
public sealed class WidgetAutoHeightPaddingModifier : BaseQuickWidgetModifier<Widget, float, WidgetAutoHeightPaddingModifier>
{
	public WidgetAutoHeightPaddingModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, float value)
	{
		widget.AutoSize.HeightPadding = value;
	}
}
