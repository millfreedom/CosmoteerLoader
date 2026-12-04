namespace Cosmoteer.Simulation.Stasis;

/// <summary>
/// Identifies how a ship should be put into stasis or affect the stasis of other ships.
/// </summary>
internal enum StasisMode
{
	/// <summary>
	/// The ship is eligible to be completely removed from the game simulation when not near a root.
	/// </summary>
	Normal,
	/// <summary>
	/// The ship acts as a "root" near which other ships should *not* be in stasis.
	/// </summary>
	Root,
	/// <summary>
	/// The ship cannot be put into stasis.
	/// </summary>
	Exempt
}
