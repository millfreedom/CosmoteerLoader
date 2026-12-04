using System.Threading.Tasks;
using Halfling.Geometry;
using Halfling.Gui;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Exposes members that must be implemented by all ship toolboxes.
/// </summary>
internal interface IShipToolbox
{
	/// <summary>
	/// Gets whether this toolbox is currently active.
	/// </summary>
	bool IsActive { get; }

	/// <summary>
	/// Gets or sets whether this toolbox is currently set to be active.
	/// </summary>
	bool SelfActive { get; set; }

	/// <summary>
	/// Gets the render settings for this toolbox.
	/// </summary>
	Widget.WidgetRenderSettings RenderSettings { get; }

	/// <summary>
	/// Gets whether the ship info card should be shown while this toolbox is visible.
	/// </summary>
	bool ShowShipCardWhenVisible => false;

	/// <summary>
	/// Gets the primary widget that should be used for determining placement of the tool buttons.
	/// </summary>
	Widget PrimaryWidget { get; }

	/// <summary>
	/// Closes any open sub-menus, if any.
	/// </summary>
	/// <returns>True if a sub-menu was closed.</returns>
	bool CloseSubMenu()
	{
		return false;
	}

	/// <summary>
	/// Closes this toolbox, but prompts the player
	/// in cases where doing so would cause them to lose work.
	/// </summary>
	Task<bool> RequestClose()
	{
		return Task.FromResult(result: true);
	}

	/// <summary>
	/// Adjusts the GUI-relative viewing rect to take this toolbox into consideration.
	/// </summary>
	void AdjustViewingRect(ref Rect viewRect)
	{
	}
}
