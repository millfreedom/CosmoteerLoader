namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode ListItem widget.
/// </summary>
public class ListItemType : IQuickWidgetType<ListItem>
{
	public static readonly ListItemType Instance = new ListItemType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode ListItem widget.
	/// </summary>
	public static ListItem DefaultListItem
	{
		get
		{
			if (field == null)
			{
				field = new ListItem(ListItem.Default);
			}
			return field;
		}
		set;
	}

	private ListItemType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ListItem widget.
	/// </summary>
	public ListItem Create()
	{
		return new ListItem(DefaultListItem);
	}
}
