using Cosmoteer.Game.Gui.Brushes;

namespace Cosmoteer.Game.Gui.Paint;

/// <summary>
/// Exposes information needed by some paint mode tools.
/// </summary>
internal interface IPaintModeProvider
{
	/// <summary>
	/// Gets the current brush to use when adding decals to the ship.
	/// </summary>
	TileBrush Brush { get; }
}
