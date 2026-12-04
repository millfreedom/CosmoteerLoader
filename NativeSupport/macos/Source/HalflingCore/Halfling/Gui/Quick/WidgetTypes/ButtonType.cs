namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode Button widget.
/// </summary>
public class ButtonType : IQuickWidgetType<Button>
{
	public static readonly ButtonType Instance = new ButtonType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode Button widget.
	/// </summary>
	public static Button DefaultButton
	{
		get
		{
			if (field == null)
			{
				field = new Button(Button.Default);
				field.Width = 100f;
				field.Height = 28f;
			}
			return field;
		}
		set;
	}

	private ButtonType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode Button widget.
	/// </summary>
	public Button Create()
	{
		return new Button(DefaultButton);
	}
}
