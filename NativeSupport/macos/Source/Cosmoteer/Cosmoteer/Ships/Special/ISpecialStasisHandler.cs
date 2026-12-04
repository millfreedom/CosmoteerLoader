namespace Cosmoteer.Ships.Special;

/// <summary>
/// Allows special behavior to be implemented when a ship is supposed to be put into stasis.
/// </summary>
internal interface ISpecialStasisHandler
{
	/// <summary>
	/// Will be called by the stasis manager when the ship is about to be put into stasis.
	/// </summary>
	/// <returns> True if the ship should be put into normal stasis. False if this handler will handle any special stasis actions.</returns>
	bool OnEnteringStasis();
}
