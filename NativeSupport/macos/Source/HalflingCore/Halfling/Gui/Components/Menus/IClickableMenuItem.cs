using System;

namespace Halfling.Gui.Components.Menus;

/// <summary>
/// Exposes an event that is fired when a menu item somewhere down the menu hierarchy has been clicked.
/// </summary>
public interface IClickableMenuItem
{
	/// <summary>
	/// Will be invoked when a menu item somewhere down the menu hierarchy has been clicked.
	/// </summary>
	event EventHandler<EventArgs> MenuItemClicked;
}
