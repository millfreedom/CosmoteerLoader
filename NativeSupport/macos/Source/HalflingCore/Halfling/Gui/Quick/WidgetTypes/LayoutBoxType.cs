namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode LayoutBox widget.
/// </summary>
public class LayoutBoxType : IQuickWidgetType<LayoutBox<Widget, Widget>>
{
	public static readonly LayoutBoxType Instance = new LayoutBoxType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode LayoutBox widget.
	/// </summary>
	public static LayoutBox DefaultLayoutBox
	{
		get
		{
			if (field == null)
			{
				field = new LayoutBox(LayoutBox.Default);
				field.Width = 100f;
				field.Height = 100f;
			}
			return field;
		}
		set;
	}

	private LayoutBoxType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode LayoutBox widget.
	/// </summary>
	public LayoutBox<Widget, Widget> Create()
	{
		return new LayoutBox(DefaultLayoutBox);
	}
}
