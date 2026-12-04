namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode MenuCategory widget.
/// </summary>
public class MenuCategoryType : IQuickWidgetType<MenuCategory>
{
	public static readonly MenuCategoryType Instance = new MenuCategoryType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode MenuCategory widget.
	/// </summary>
	public static MenuCategory DefaultMenuCategory
	{
		get
		{
			if (field == null)
			{
				field = new MenuCategory(MenuCategory.Default);
			}
			return field;
		}
		set;
	}

	private MenuCategoryType()
	{
	}

	/// <summary>
	/// Creates and returns a new quick-mode MenuCategory widget.
	/// </summary>
	public MenuCategory Create()
	{
		return new MenuCategory(DefaultMenuCategory);
	}
}
