namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Specifies the direction in which a bullet should accelerate.
/// </summary>
internal enum AccelerationDirection
{
	/// <summary>
	/// The acceleration will happen in the direction that the bullet is facing. This is the default.
	/// </summary>
	Bullet,
	/// <summary>
	/// The acceleration will happen in the direction of the bullet to its target.
	/// </summary>
	Target,
	/// <summary>
	/// The acceleration will happen in the direction of the bullet's velocity.
	/// </summary>
	Velocity,
	/// <summary>
	/// The acceleration will happen in the direction of the bullet's velocity relative to its frame of reference.
	/// </summary>
	FrameOfReferenceVelocity
}
