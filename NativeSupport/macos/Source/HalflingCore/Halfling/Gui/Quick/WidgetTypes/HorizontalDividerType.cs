namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode horizontal divider widget.
/// </summary>
public class HorizontalDividerType : IQuickWidgetType<StaticWidget>
{
	public static readonly HorizontalDividerType Instance = new HorizontalDividerType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode horizontal divider widget.
	/// </summary>
	public static StaticWidget DefaultHorizontalDivider
	{
		get
		{
			if (field == null)
			{
				field = new StaticWidget(StaticWidget.Default);
				field.Height = 6f;
				field.NineSlice.Flags = NineSliceFlags.Center;
				field.NineSlice.CenterSprite.CopySettingsFrom(WindowBox.Default.NineSlice.TopSprite);
			}
			return field;
		}
		set;
	}

	private HorizontalDividerType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode divider horizontal widget.
	/// </summary>
	public StaticWidget Create()
	{
		return new StaticWidget(DefaultHorizontalDivider);
	}
}
