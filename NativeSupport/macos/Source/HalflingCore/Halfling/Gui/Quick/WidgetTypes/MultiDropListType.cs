namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode multiple-selection DropList widget.
/// </summary>
public class MultiDropListType : IQuickWidgetType<DropList>
{
	public static readonly MultiDropListType Instance = new MultiDropListType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode multiple-selection DropList widget.
	/// </summary>
	public static DropList DefaultMultiDropList
	{
		get
		{
			if (field == null)
			{
				field = new DropList(DropList.Default);
				field.Width = 100f;
				field.Height = 28f;
				field.ListBox.SelectionManager.MinSelected = 0;
				field.ListBox.SelectionManager.MaxSelected = int.MaxValue;
				field.HideListWhenSelected = false;
				field.MatchTextToSelection = false;
			}
			return field;
		}
		set;
	}

	private MultiDropListType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode multiple-selection DropList widget.
	/// </summary>
	public DropList Create()
	{
		return new DropList(DefaultMultiDropList);
	}
}
