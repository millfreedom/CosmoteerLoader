namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the minimum size (width or height) in pixels of a ScrollBar's paddle when its PaddleSizeMode is DynamicValue.
/// </summary>
public sealed class ScrollBarMinPaddlePixelSize : BaseQuickWidgetModifier<ScrollBar, float, ScrollBarMinPaddlePixelSize>
{
	public ScrollBarMinPaddlePixelSize(float value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, float value)
	{
		widget.Paddle.RectController.MinPaddlePixelSize = value;
	}
}
