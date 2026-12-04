namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Specifies methods of creating <see cref="T:Halfling.Geometry.IntRect" /> hit areas.
/// </summary>
public enum PartHitAreaMode
{
	/// <summary>
	/// Do not calculate hit areas.
	/// </summary>
	None,
	/// <summary>
	/// Use the ship cell rect at a point as the hit area.
	/// </summary>
	HitPoint,
	/// <summary>
	/// Use a part's rect as the hit area.
	/// </summary>
	PartRect
}
