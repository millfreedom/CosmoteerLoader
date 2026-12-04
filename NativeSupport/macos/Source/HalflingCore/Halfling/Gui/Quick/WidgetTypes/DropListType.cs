namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode DropList widget.
/// </summary>
public class DropListType : IQuickWidgetType<DropList>
{
	public static readonly DropListType Instance = new DropListType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode DropList widget.
	/// </summary>
	public static DropList DefaultDropList
	{
		get
		{
			if (field == null)
			{
				field = new DropList(DropList.Default);
				field.Width = 100f;
				field.Height = 28f;
			}
			return field;
		}
		set;
	}

	private DropListType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode DropList widget.
	/// </summary>
	public DropList Create()
	{
		return new DropList(DefaultDropList);
	}
}
