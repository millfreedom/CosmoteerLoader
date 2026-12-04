using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for follow commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class FollowCommandRules : BaseFollowCommandRules
{
	[Serialize]
	[PortableHash]
	public float DefaultDistRadiusFactor;

	[Serialize]
	[PortableHash]
	public float JunkDistRadiusFactor;

	[Serialize]
	[PortableHash]
	public float StationFollowDistRadiusFactor;

	[Serialize]
	[PortableHash]
	public float AdHocFormationRadiusFactor;

	[Serialize]
	public CircleRenderer FinalCircle;

	[Serialize]
	public Time FinalCircleDuration;

	[Serialize]
	public float FinalCircleGrowFactor;
}
