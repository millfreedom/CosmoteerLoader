using Cosmoteer.Simulation.Overlays;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for FTL gate-jump commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class FtlGateJumpCommandRules : BaseFollowCommandRules
{
	[Serialize]
	public ISprite FtlReadinessIcon;

	[Serialize]
	[PortableHash]
	public float DefaultDistRadiusFactor;

	[Serialize]
	[PortableHash]
	public float DestinationSeparationRadiusFactor;

	[Serialize]
	public Color CommandColor;

	[Serialize]
	public CappedLine CourseLine;

	[Serialize]
	public float CourseLinePulseInterval;

	[Serialize]
	public Color CourseLinePulseColorFactor;

	[Serialize]
	public float CourseLineUOffsetSpeed;
}
