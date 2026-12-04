namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode ScrollBox widget.
/// </summary>
public class ScrollBoxType : IQuickWidgetType<ScrollBox<Widget>>
{
	public static readonly ScrollBoxType Instance = new ScrollBoxType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode ScrollBox widget.
	/// </summary>
	public static ScrollBox DefaultScrollBox
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBox(ScrollBox.Default);
				field.Width = 100f;
				field.Height = 100f;
			}
			return field;
		}
		set;
	}

	private ScrollBoxType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ScrollBox widget.
	/// </summary>
	public ScrollBox<Widget> Create()
	{
		return new ScrollBox(DefaultScrollBox);
	}
}
