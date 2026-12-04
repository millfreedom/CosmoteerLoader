using Cosmoteer.Game.Gui.Brushes;

namespace Cosmoteer.Game.Gui.Build;

/// <summary>
/// Exposes information needed by some build mode tools.
/// </summary>
internal interface IBuildModeProvider
{
	/// <summary>
	/// Gets or sets whether the player is editing the blueprints as opposed to the ship itself.
	/// </summary>
	bool IsEditingBlueprints { get; }

	/// <summary>
	/// Gets the current brush to use when adding parts to the ship.
	/// </summary>
	TileBrush Brush { get; }
}
