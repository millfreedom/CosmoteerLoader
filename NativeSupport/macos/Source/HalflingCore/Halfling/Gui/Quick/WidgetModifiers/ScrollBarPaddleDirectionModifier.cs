namespace Halfling.Gui.Quick.WidgetModifiers;

/// <summary>
/// Modifies the direction in which a ScrollBar's paddle will move as its value increases.
/// </summary>
public sealed class ScrollBarPaddleDirectionModifier : BaseQuickWidgetModifier<ScrollBar, PaddleDirection, ScrollBarPaddleDirectionModifier>
{
	public ScrollBarPaddleDirectionModifier(PaddleDirection value)
		: base(value)
	{
	}

	protected override void Modify(ScrollBar widget, PaddleDirection value)
	{
		widget.Paddle.RectController.PaddleDirection = value;
	}
}
