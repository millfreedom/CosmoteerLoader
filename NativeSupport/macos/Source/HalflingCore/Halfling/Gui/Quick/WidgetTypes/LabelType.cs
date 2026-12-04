using Halfling.Graphics.Text;

namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode Label widget.
/// </summary>
public class LabelType : IQuickWidgetType<Label>
{
	public static readonly LabelType Instance = new LabelType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode Label widget.
	/// </summary>
	public static Label DefaultLabel
	{
		get
		{
			if (field == null)
			{
				field = new Label(Label.Default);
				field.Width = 100f;
				field.Height = 28f;
				field.TextRenderer.OversizeMode = OversizeMode.None;
			}
			return field;
		}
		set;
	}

	private LabelType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode Label widget.
	/// </summary>
	public Label Create()
	{
		return new Label(DefaultLabel);
	}
}
