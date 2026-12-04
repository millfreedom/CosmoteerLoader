namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the method that will be used to determine the size of a ScrollBar's paddle.
/// </summary>
public sealed class ScrollBarPaddleSizeModeModifier : BaseQuickWidgetModifier<ScrollBar, PaddleSizeMode, ScrollBarPaddleSizeModeModifier>
{
	public ScrollBarPaddleSizeModeModifier(PaddleSizeMode value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, PaddleSizeMode value)
	{
		widget.Paddle.RectController.PaddleSizeMode = value;
	}
}
