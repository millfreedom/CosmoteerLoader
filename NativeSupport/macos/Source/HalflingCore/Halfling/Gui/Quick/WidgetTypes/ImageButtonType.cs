namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode ImageButton widget.
/// </summary>
public class ImageButtonType : IQuickWidgetType<ImageButton>
{
	public static readonly ImageButtonType Instance = new ImageButtonType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode ImageButton widget.
	/// </summary>
	public static ImageButton DefaultImageButton
	{
		get
		{
			if (field == null)
			{
				field = new ImageButton(ImageButton.Default);
				field.Width = 100f;
				field.Height = 50f;
			}
			return field;
		}
		set;
	}

	private ImageButtonType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ImageButton widget.
	/// </summary>
	public ImageButton Create()
	{
		return new ImageButton(DefaultImageButton);
	}
}
