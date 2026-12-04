namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode MenuSubCategory widget.
/// </summary>
public class MenuSubCategoryType : IQuickWidgetType<MenuSubCategory>
{
	public static readonly MenuSubCategoryType Instance = new MenuSubCategoryType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode MenuSubCategory widget.
	/// </summary>
	public static MenuSubCategory DefaultMenuSubCategory
	{
		get
		{
			if (field == null)
			{
				field = new MenuSubCategory(MenuSubCategory.Default);
			}
			return field;
		}
		set;
	}

	private MenuSubCategoryType()
	{
	}

	/// <summary>
	/// Creates and returns a new quick-mode MenuSubCategory widget.
	/// </summary>
	public MenuSubCategory Create()
	{
		return new MenuSubCategory(DefaultMenuSubCategory);
	}
}
