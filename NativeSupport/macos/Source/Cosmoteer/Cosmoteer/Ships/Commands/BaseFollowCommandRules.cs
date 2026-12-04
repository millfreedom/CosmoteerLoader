using Cosmoteer.Simulation.Overlays;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for base follow commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BaseFollowCommandRules : BaseCommandRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public float MaxFollowRadiusFactor = float.PositiveInfinity;

	[Serialize]
	[PortableHash]
	public float MatchVelocityFactor;

	[Serialize]
	[PortableHash]
	public float AvoidanceLookaheadTime;

	[Serialize]
	public float RightClickAdjustPixelThreshold;

	[Serialize]
	public Angle RightClickSetsAngleThreshold;

	[Serialize]
	public CircleRenderer Circle;

	[Serialize]
	public float CircleAddedRadius;

	[Serialize]
	public Time CircleDuration;

	[Serialize]
	public float CircleShrinkFromFactor;

	[Serialize(Optional = true)]
	public CircleRenderer? RadiusAngleCircle;

	[Serialize(Optional = true)]
	public CappedLine? RadiusAngleLines;

	[Serialize]
	public CappedLine MovePathLine;

	[Serialize]
	public float MovePathLineCamScaleExponent;

	[Serialize]
	public float MinMovePathLineSize;

	[Serialize(Optional = true)]
	public CappedLine? TargetPathLine;

	[Serialize]
	public float TargetPathLineCamScaleExponent;

	[Serialize]
	public float MinTargetPathLineSize;

	[Serialize]
	public CappedLine RotationTargetLine;

	[Serialize]
	public Color GhostColorFactor;

	[Serialize]
	public Color GhostBlinkColorFactor;

	[Serialize]
	public float BlinkInterval;

	[Serialize]
	public int BlinkCount;

	[Serialize]
	public float FadeMinDistance;

	[Serialize]
	public float FadeMaxDistance;

	[Serialize]
	public Angle FadeMinAngle;

	[Serialize]
	public Angle FadeMaxAngle;

	[Serialize]
	public CommandWidgetRules MoverWidget;

	[Serialize]
	public CommandWidgetRules RotatorWidget;

	[Serialize]
	public CommandWidgetRules DeleterWidget;

	[Serialize]
	public ISprite DistIcon;
}
