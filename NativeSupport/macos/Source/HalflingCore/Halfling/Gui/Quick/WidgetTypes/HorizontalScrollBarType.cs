namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode horizontal ScrollBar widget.
/// </summary>
public class HorizontalScrollBarType : IQuickWidgetType<ScrollBar>
{
	public static readonly HorizontalScrollBarType Instance = new HorizontalScrollBarType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode horizontal ScrollBar widget.
	/// </summary>
	public static ScrollBar DefaultHorizontalScrollBar
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBar(ScrollBar.DefaultHorizontal);
				field.Width = 100f;
				field.Height = 28f;
				field.Paddle.RectController.PaddlePixelSize = 28f;
			}
			return field;
		}
		set;
	}

	private HorizontalScrollBarType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ScrollBar widget.
	/// </summary>
	public ScrollBar Create()
	{
		return new ScrollBar(DefaultHorizontalScrollBar);
	}
}
