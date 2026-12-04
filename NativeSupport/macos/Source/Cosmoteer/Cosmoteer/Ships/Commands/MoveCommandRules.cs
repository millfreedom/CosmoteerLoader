using Cosmoteer.Simulation.Overlays;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for move commands.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class MoveCommandRules : BaseCommandRules
{
	[Serialize]
	[PortableHash]
	public float SeparationRadiusFactor;

	[Serialize]
	[PortableHash]
	public float SatisfiedDistanceAsRadiusFraction;

	[Serialize]
	public float RightClickAdjustPixelThreshold;

	[Serialize]
	public CircleRenderer Circle;

	[Serialize]
	public Time CircleDuration;

	[Serialize]
	public float CircleGrowFactor;

	[Serialize]
	public CappedLine PathLine;

	[Serialize]
	public float PathLineCamScaleExponent;

	[Serialize]
	public float MinPathLineSize;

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
	public ISprite MoveDistIcon;

	[Serialize]
	public ISprite StrafeDistIcon;
}
