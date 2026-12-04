using Cosmoteer.Simulation.Overlays;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for FTL local jump commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class FtlLocalJumpCommandRules : BaseCommandRules
{
	[Serialize]
	public ISprite FtlReadinessIcon;

	[Serialize]
	[PortableHash]
	public Time PreJumpDelay;

	[Serialize]
	[PortableHash]
	public Time ShipRemoveDelay;

	[Serialize]
	[PortableHash]
	public Time ShipTransitDelay;

	[Serialize]
	[PortableHash]
	public float DestinationDistance;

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
