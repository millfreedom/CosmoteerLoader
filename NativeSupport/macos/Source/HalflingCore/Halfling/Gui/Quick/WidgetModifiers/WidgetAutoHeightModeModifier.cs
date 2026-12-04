namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the AutoSize.AutoHeightMode property of a Widget.
/// </summary>
public sealed class WidgetAutoHeightModeModifier : BaseQuickWidgetModifier<Widget, AutoSizeMode, WidgetAutoHeightModeModifier>
{
	public WidgetAutoHeightModeModifier(AutoSizeMode value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, AutoSizeMode value)
	{
		widget.AutoSize.AutoHeightMode = value;
	}
}
