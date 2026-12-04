using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode scroll region widget.
/// </summary>
public class ScrollRegionType : IQuickWidgetType<ScrollBox<Widget>>
{
	public static readonly ScrollRegionType Instance = new ScrollRegionType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode scroll region widget.
	/// </summary>
	public static ScrollBox DefaultScrollRegion
	{
		get
		{
			if (field == null)
			{
				field = new ScrollBox(ScrollBox.Default);
				field.Width = 100f;
				field.Height = 100f;
				field.NineSlice.Flags = NineSliceFlags.None;
				field.Children.WidgetPadding = new Vector2(2f, 2f);
				field.ScrollBarController.ShowHorizontal = ScrollBarShowMode.WhenNeeded;
				field.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
				field.HorizontalScrollBar.SelfActive = false;
				field.VerticalScrollBar.SelfActive = false;
			}
			return field;
		}
		set;
	}

	private ScrollRegionType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode scroll region widget.
	/// </summary>
	public ScrollBox<Widget> Create()
	{
		return new ScrollBox(DefaultScrollRegion);
	}
}
