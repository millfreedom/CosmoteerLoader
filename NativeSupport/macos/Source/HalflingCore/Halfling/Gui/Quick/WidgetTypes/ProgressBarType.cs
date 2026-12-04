namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode ProgressBar widget.
/// </summary>
public class ProgressBarType : IQuickWidgetType<ProgressBar>
{
	public static readonly ProgressBarType Instance = new ProgressBarType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode Button widget.
	/// </summary>
	public static ProgressBar DefaultProgressBar
	{
		get
		{
			if (field == null)
			{
				field = new ProgressBar(ProgressBar.Default);
				field.Width = 100f;
				field.Height = 28f;
			}
			return field;
		}
		set;
	}

	private ProgressBarType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode ProgressBar widget.
	/// </summary>
	public ProgressBar Create()
	{
		return new ProgressBar(DefaultProgressBar);
	}
}
