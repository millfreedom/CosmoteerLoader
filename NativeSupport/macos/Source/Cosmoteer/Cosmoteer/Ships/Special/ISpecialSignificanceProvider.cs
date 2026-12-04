namespace Cosmoteer.Ships.Special;

/// <summary>
/// Exposes member that override the default determination of if a ship is significant
/// </summary>
internal interface ISpecialSignificanceProvider
{
	/// <summary>
	/// Returns whether the ship should always be significant
	/// </summary>
	bool? IsSignificant { get; }
}
