namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode vertical ScrollBar widget.
/// </summary>
public class VerticalScrollBarType : IQuickWidgetType<ScrollBar>
{
	public static readonly VerticalScrollBarType Instance = new VerticalScrollBarType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode vertical ScrollBar widget.
	/// </summary>
	public static ScrollBar DefaultVerticalScrollBar
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBar(ScrollBar.DefaultVertical);
				field.Width = 28f;
				field.Height = 100f;
				field.Paddle.RectController.PaddlePixelSize = 28f;
			}
			return field;
		}
		set;
	}

	private VerticalScrollBarType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ScrollBar widget.
	/// </summary>
	public ScrollBar Create()
	{
		return new ScrollBar(DefaultVerticalScrollBar);
	}
}
