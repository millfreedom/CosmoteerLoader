namespace Cosmoteer.Modes;

/// <summary>
/// Specifies whether and why construction is legal or illegal.
/// </summary>
internal enum ConstructionLegality
{
	/// <summary>
	/// Construction is legal.
	/// </summary>
	Legal,
	/// <summary>
	/// Construction is illegal for an unknown reason.
	/// </summary>
	IllegalUnknown,
	/// <summary>
	/// Construction is illegal because the ship is in combat.
	/// </summary>
	IllegalInCombat,
	/// <summary>
	/// Construction is illegal because the ship is outside the spawn area.
	/// </summary>
	IllegalOutsideSpawnArea,
	/// <summary>
	/// Construction is illegal because the ship is self-destructing.
	/// </summary>
	IllegalSelfDestructing
}
