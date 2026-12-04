namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode Image widget.
/// </summary>
public class ImageType : IQuickWidgetType<Image>
{
	public static readonly ImageType Instance = new ImageType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode Image widget.
	/// </summary>
	public static Image DefaultImage
	{
		get
		{
			if (field == null)
			{
				field = new Image(Image.Default);
				field.Width = 50f;
				field.Height = 50f;
			}
			return field;
		}
		set;
	}

	private ImageType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode Image widget.
	/// </summary>
	public Image Create()
	{
		return new Image(DefaultImage);
	}
}
