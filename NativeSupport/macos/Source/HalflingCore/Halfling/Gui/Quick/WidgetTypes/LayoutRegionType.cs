using Halfling.Geometry;

namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode layout region widget.
/// </summary>
public class LayoutRegionType : IQuickWidgetType<LayoutBox<Widget, Widget>>
{
	public static readonly LayoutRegionType Instance = new LayoutRegionType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode layout region widget.
	/// </summary>
	public static LayoutBox DefaultLayoutRegion
	{
		get
		{
			if (field == null)
			{
				field = new LayoutBox(LayoutBox.Default);
				field.NineSlice.Flags = NineSliceFlags.None;
				field.Children.WidgetPadding = new Vector2(2f, 2f);
				field.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				field.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			}
			return field;
		}
		set;
	}

	private LayoutRegionType()
	{
	}

	/// <summary>
	/// Creates a new quick-mode layout region widget.
	/// </summary>
	public LayoutBox<Widget, Widget> Create()
	{
		return new LayoutBox(DefaultLayoutRegion);
	}
}
