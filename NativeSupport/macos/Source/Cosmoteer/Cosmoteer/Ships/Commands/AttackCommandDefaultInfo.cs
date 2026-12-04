using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Used for saving the attack command defaults and loading them.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class AttackCommandDefaultInfo
{
	[Serialize(Optional = true)]
	public float? EdgeToEdgeFollowRadius { get; private set; }

	[Serialize(Optional = true)]
	public Direction? Rotation { get; private set; }

	[Serialize(Optional = true)]
	public Direction? FollowAngle { get; private set; }

	public AttackCommandDefaultInfo(float? edgeToEdgeFollowRadius, Direction? rotation, Direction? followAngle)
	{
		EdgeToEdgeFollowRadius = edgeToEdgeFollowRadius;
		Rotation = rotation;
		FollowAngle = followAngle;
	}
}
