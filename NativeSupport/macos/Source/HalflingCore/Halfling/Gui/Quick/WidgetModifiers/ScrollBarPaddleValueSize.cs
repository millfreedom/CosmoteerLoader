namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the size (width or height) in value-relative units of a ScrollBar's paddle when its PaddleSizeMode is DynamicValue.
/// </summary>
public sealed class ScrollBarPaddleValueSize : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarPaddleValueSize>
{
	public ScrollBarPaddleValueSize(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.Paddle.RectController.PaddleValueSize = value;
	}
}
