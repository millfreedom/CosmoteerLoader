using Cosmoteer.Ships.Commands;

namespace Cosmoteer.Ships.Special;

/// <summary>
/// Exposes methods that allow a special command to be executed when right-clicking on a ship.
/// </summary>
internal interface ISpecialCommandContext
{
	/// <summary>
	/// Creates the special context command for the specified ship.
	/// </summary>
	Command? CreateCommand(Ship commandedShip, bool isTentative);

	/// <summary>
	/// Draws the special context circle around the targeted ship.
	/// </summary>
	/// <returns>If true, the default command context will NOT be rendered.</returns>
	bool DrawContextCircle(Ship targetShip);

	/// <summary>
	/// Returns whether the tentative selection circle for the specified ship should NOT be rendered.
	/// </summary>
	bool SuppressTentativeSelectionCircle(Ship targetShip);
}
