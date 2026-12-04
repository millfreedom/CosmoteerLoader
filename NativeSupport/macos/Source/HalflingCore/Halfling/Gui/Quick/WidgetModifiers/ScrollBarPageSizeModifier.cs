namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the amount by which a ScrollBar will be increased or decreased when it is scrolled a page at a time.
/// </summary>
public sealed class ScrollBarPageSizeModifier : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarPageSizeModifier>
{
	public ScrollBarPageSizeModifier(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.PageSize = value;
	}
}
