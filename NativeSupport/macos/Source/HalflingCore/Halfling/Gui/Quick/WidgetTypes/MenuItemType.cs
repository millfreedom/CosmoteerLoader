namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode MenuItem widget.
/// </summary>
public class MenuItemType : IQuickWidgetType<MenuItem>
{
	public static readonly MenuItemType Instance = new MenuItemType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode MenuItem widget.
	/// </summary>
	public static MenuItem DefaultMenuItem
	{
		get
		{
			if (field == null)
			{
				field = new MenuItem(MenuItem.Default);
			}
			return field;
		}
		set;
	}

	private MenuItemType()
	{
	}

	/// <summary>
	/// Creates and returns a new quick-mode MenuItem widget.
	/// </summary>
	public MenuItem Create()
	{
		return new MenuItem(DefaultMenuItem);
	}
}
