namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode ListBox widget.
/// </summary>
public class ListBoxType : IQuickWidgetType<ListBox>
{
	public static readonly ListBoxType Instance = new ListBoxType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode ListBox widget.
	/// </summary>
	public static ListBox DefaultListBox
	{
		get
		{
			if (field == null)
			{
				field = new ListBox(ListBox.Default);
				field.Width = 100f;
				field.Height = 100f;
			}
			return field;
		}
		set;
	}

	private ListBoxType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ListBox widget.
	/// </summary>
	public ListBox Create()
	{
		return new ListBox(DefaultListBox);
	}
}
