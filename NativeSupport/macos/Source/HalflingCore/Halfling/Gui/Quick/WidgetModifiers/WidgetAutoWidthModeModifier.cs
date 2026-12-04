namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.AutoWidthMode property of a Widget.
/// </summary>
public sealed class WidgetAutoWidthModeModifier : BaseQuickWidgetModifier<Widget, AutoSizeMode, WidgetAutoWidthModeModifier>
{
	public WidgetAutoWidthModeModifier(AutoSizeMode value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, AutoSizeMode value)
	{
		widget.AutoSize.AutoWidthMode = value;
	}
}
