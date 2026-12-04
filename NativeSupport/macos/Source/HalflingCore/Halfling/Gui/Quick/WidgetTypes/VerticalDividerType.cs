namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode vertical divider widget.
/// </summary>
public class VerticalDividerType : IQuickWidgetType<StaticWidget>
{
	public static readonly VerticalDividerType Instance = new VerticalDividerType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode vertical divider widget.
	/// </summary>
	public static StaticWidget DefaultVerticalDivider
	{
		get
		{
			if (field == null)
			{
				field = new StaticWidget(StaticWidget.Default);
				field.Width = 6f;
				field.NineSlice.Flags = NineSliceFlags.Center;
				field.NineSlice.CenterSprite.CopySettingsFrom(WindowBox.Default.NineSlice.LeftSprite);
			}
			return field;
		}
		set;
	}

	private VerticalDividerType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode divider vertical widget.
	/// </summary>
	public StaticWidget Create()
	{
		return new StaticWidget(DefaultVerticalDivider);
	}
}
