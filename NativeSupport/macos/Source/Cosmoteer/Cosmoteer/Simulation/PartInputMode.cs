namespace Cosmoteer.Simulation;

/// <summary>
/// Specifies whether and how the player is selecting parts.
/// </summary>
internal enum PartInputMode
{
	/// <summary>
	/// The player is not selecting any parts.
	/// </summary>
	Off,
	/// <summary>
	/// The player is selecting parts on only the currently-selected single ship.
	/// </summary>
	SelectedShipOnly,
	/// <summary>
	/// The player is selecting parts on any controllable ships.
	/// </summary>
	On
}
