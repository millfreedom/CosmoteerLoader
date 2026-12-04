namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents a type of quick-mode horizontal slider (ScrollBar) widget.
/// </summary>
internal class HorizontalSliderType : IQuickWidgetType<ScrollBar>
{
	public static readonly HorizontalSliderType Instance = new HorizontalSliderType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode horizontal slider widget.
	/// </summary>
	public static ScrollBar DefaultHorizontalSlider
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBar(ScrollBar.DefaultHorizontalSlider);
				field.Width = 100f;
			}
			return field;
		}
		set;
	}

	private HorizontalSliderType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ScrollBar widget.
	/// </summary>
	public ScrollBar Create()
	{
		return new ScrollBar(DefaultHorizontalSlider);
	}
}
