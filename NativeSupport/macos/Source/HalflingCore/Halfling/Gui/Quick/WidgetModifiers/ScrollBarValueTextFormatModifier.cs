namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the format string used to format a ScrollBar's value text.
/// </summary>
public sealed class ScrollBarValueTextFormatModifier : BaseQuickWidgetModifier<ScrollBar, string, ScrollBarValueTextFormatModifier>
{
	public ScrollBarValueTextFormatModifier(string value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, string value)
	{
		widget.Paddle.ValueTextFormat = value;
	}
}
