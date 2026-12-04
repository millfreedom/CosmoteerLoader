namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies both the ToolTips.Text and ToolTips.InputDisabledText properties of a Widget.
/// </summary>
public sealed class WidgetToolTipTextModifier : BaseQuickWidgetModifier<Widget, string, WidgetToolTipTextModifier>
{
	public WidgetToolTipTextModifier(string value)
		: base(value)
	{
	}

	protected override void Modify(Widget widget, string value)
	{
		widget.ToolTips.Text = value;
		widget.ToolTips.InputDisabledText = value;
	}
}
