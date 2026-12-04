namespace Cosmoteer.Bullets;

/// <summary>
/// Specifies what frame of reference to use for a bullet's hit and media effects.
/// </summary>
internal enum BulletFrameOfReference
{
	/// <summary>
	/// The frame of reference will be the background grid, i.e. zero velocity.
	/// </summary>
	Grid,
	/// <summary>
	/// The frame of reference should be the frame of reference of the object that spawned the bullet.
	/// If the spawner object is a ship, the frame of reference will be the ship's velocity.
	/// </summary>
	Inherit,
	/// <summary>
	/// The frame of reference should be the bullet's current velocity.
	/// </summary>
	Bullet,
	/// <summary>
	/// The frame of reference should be the hit object's velocity at the time of impact.
	/// </summary>
	HitObject
}
