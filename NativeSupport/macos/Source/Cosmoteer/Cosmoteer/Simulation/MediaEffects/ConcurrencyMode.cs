namespace Cosmoteer.Simulation.MediaEffects;

/// <summary>
/// Specifies how the maximum number of concurrent sound effects of the same type will be calculated.
/// </summary>
internal enum ConcurrencyMode
{
	/// <summary>
	/// The maximum number of sound effects will be the total of all sounds of the same type in the simulation.
	/// </summary>
	Global,
	/// <summary>
	/// The maximum number of sound effects will be the total of all sounds of the same type played by the same ship.
	/// </summary>
	PerShip
}
