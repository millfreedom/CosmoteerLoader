namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode empty widget.
/// </summary>
public class EmptyWidgetType : IQuickWidgetType<Widget>
{
	public static readonly EmptyWidgetType Instance = new EmptyWidgetType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode empty space widget.
	/// </summary>
	public static Widget DefaultEmptyWidget
	{
		get
		{
			if (field == null)
			{
				field = new Widget(Widget.Default);
			}
			return field;
		}
		set;
	}

	private EmptyWidgetType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode empty widget.
	/// </summary>
	public Widget Create()
	{
		return new Widget(DefaultEmptyWidget);
	}
}
