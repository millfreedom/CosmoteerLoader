using Halfling.Gui.Components.Graphics;

namespace Halfling.Gui.Components.Menus;

/// <summary>
/// Exposes an IconSprite property common to all menus with icons.
/// </summary>
public interface IMenuWithIcon
{
	/// <summary>
	/// Gets the settings for the icon shown on this menu item.
	/// </summary>
	WidgetSingleSprite IconSprite { get; }
}
