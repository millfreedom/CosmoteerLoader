namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode multiple-selection ListBox widget.
/// </summary>
public class MultiListBoxType : IQuickWidgetType<ListBox>
{
	public static readonly MultiListBoxType Instance = new MultiListBoxType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode multiple-selection ListBox widget.
	/// </summary>
	public static ListBox DefaultQuickListBox
	{
		get
		{
			if (field == null)
			{
				field = new ListBox(ListBox.Default);
				field.Width = 100f;
				field.Height = 100f;
				field.SelectionManager.MinSelected = 0;
				field.SelectionManager.MaxSelected = int.MaxValue;
			}
			return field;
		}
		set;
	}

	private MultiListBoxType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode multiple-selection ListBox widget.
	/// </summary>
	public ListBox Create()
	{
		return new ListBox(DefaultQuickListBox);
	}
}
