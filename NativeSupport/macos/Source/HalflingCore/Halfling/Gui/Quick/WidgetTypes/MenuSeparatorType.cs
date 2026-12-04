namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode MenuSeparator widget.
/// </summary>
public class MenuSeparatorType : IQuickWidgetType<MenuSeparator>
{
	public static readonly MenuSeparatorType Instance = new MenuSeparatorType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode MenuSeparator widget.
	/// </summary>
	public static MenuSeparator DefaultMenuSeparator
	{
		get
		{
			if (field == null)
			{
				field = new MenuSeparator(MenuSeparator.Default);
			}
			return field;
		}
		set;
	}

	private MenuSeparatorType()
	{
	}

	/// <summary>
	/// Creates and returns a new quick-mode MenuSeparator widget.
	/// </summary>
	public MenuSeparator Create()
	{
		return new MenuSeparator(DefaultMenuSeparator);
	}
}
