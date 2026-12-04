namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Specifies the frame of reference to use for FollowRotation.
/// </summary>
internal enum FollowRotationMode
{
	/// <summary>
	/// The follow rotation is specified relative to the world.
	/// </summary>
	WorldRelative,
	/// <summary>
	/// The follow rotation is specified relative to the FollowAngle.
	/// </summary>
	FollowAngleRelative,
	/// <summary>
	/// The follow rotation is specified relative to the target's rotation.
	/// </summary>
	TargetRotationRelative
}
