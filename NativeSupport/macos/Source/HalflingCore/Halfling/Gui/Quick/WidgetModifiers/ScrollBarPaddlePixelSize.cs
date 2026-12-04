namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the size (width or height) in pixels of a ScrollBar's paddle when its PaddleSizeMode is FixedPixel.
/// </summary>
public sealed class ScrollBarPaddlePixelSize : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarPaddlePixelSize>
{
	public ScrollBarPaddlePixelSize(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.Paddle.RectController.PaddlePixelSize = value;
	}
}
