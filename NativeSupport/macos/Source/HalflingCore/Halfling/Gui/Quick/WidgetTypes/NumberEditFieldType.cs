namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode NumberEditField widget.
/// </summary>
public class NumberEditFieldType : IQuickWidgetType<TextEditField>
{
	public static readonly NumberEditFieldType Instance = new NumberEditFieldType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode NumberEditField widget.
	/// </summary>
	public static TextEditField DefaultNumberEditField
	{
		get
		{
			if (field == null)
			{
				field = new TextEditField(TextEditField.DefaultSingleLine);
				field.Width = 100f;
				field.Height = 28f;
			}
			return field;
		}
		set;
	}

	private NumberEditFieldType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode NumberEditField widget.
	/// </summary>
	public TextEditField Create()
	{
		return new TextEditField(DefaultNumberEditField);
	}
}
