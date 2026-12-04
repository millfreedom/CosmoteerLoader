namespace Halfling.Gui.Quick.WidgetTypes;

/// <summary>
/// Represents the type of a quick-mode MenuBar widget.
/// </summary>
public class MenuBarType : IQuickWidgetType<MenuBar>
{
	public static readonly MenuBarType Instance = new MenuBarType();

	/// <summary>
	/// Gets or sets the default settings for a quick-mode MenuBar widget.
	/// </summary>
	public static MenuBar DefaultMenuBar
	{
		get
		{
			if (field == null)
			{
				field = new MenuBar(MenuBar.Default);
			}
			return field;
		}
		set;
	}

	private MenuBarType()
	{
	}

	/// <summary>
	/// Creates and returns a new quick-mode MenuBar widget.
	/// </summary>
	public MenuBar Create()
	{
		return new MenuBar(DefaultMenuBar);
	}
}
