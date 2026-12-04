using Halfling.Geometry;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Game.Gui;

/// <summary>
/// Provides properties required for an in-game object to be able to display a tool-tip.
/// </summary>
internal interface IGameObjectToolTip
{
	/// <summary>
	/// Gets the text to display on the tool-tip, or null to not display a tool-tip.
	/// </summary>
	ITextProvider? ToolTipText { get; }

	/// <summary>
	/// Gets the text to display on the secondary tool-tip, or null to not display a secondary tool-tip.
	/// If this is non-null, <see cref="P:Cosmoteer.Game.Gui.IGameObjectToolTip.ToolTipText" /> should also be non-null.
	/// </summary>
	ITextProvider? SecondaryToolTipText => null;

	/// <summary>
	/// Gets the world-relative rectangle next to which the tool-tip should be displayed.
	/// </summary>
	RotRect WorldRect { get; }

	/// <summary>
	/// Gets whether this game object should display a tool-tip.
	/// </summary>
	bool IsValid { get; }
}
