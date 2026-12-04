using Cosmoteer.Generators.Simulation;
using Halfling;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// Stores information about a specific capture point.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class CapturePointRules
{
	[Serialize]
	[PortableHash]
	public float Radius;

	[Serialize]
	[PortableHash]
	public Time TimeToCapture;

	[Serialize]
	[PortableHash]
	public Time TimeToUncapture;

	[Serialize]
	[PortableHash]
	public float IncomeRate;

	[Serialize]
	[PortableHash]
	public float CaptureBonus;

	[Serialize]
	[PortableHash]
	public float MinDistanceBuffer;

	[Serialize]
	[PortableHash]
	public float AreaExpand;

	[Serialize(Optional = true)]
	[PortableHash]
	public SimulationGenerator[]? RandomGenerators;

	[Serialize]
	public CircleRenderer Circle;

	[Serialize]
	public CircleRenderer ProgressCircle;

	[Serialize]
	public float TextYOffset;

	[Serialize]
	public Range<float> TextFadeZoomRange;

	[Serialize]
	public float MinimapThicknessScale;

	[Serialize]
	public Time ProgressCircleTransitionDuration;

	[Serialize]
	public Time ColorTransitionDuration;

	[Serialize]
	public Color TransitionColorMultiply;

	[Serialize]
	public ISprite NeutralIcon;

	[Serialize]
	public ISprite OwnedIcon;

	[Serialize]
	public ISoundEffect AlertSound;

	[Serialize]
	public ISoundEffect ActivateSound;

	[Serialize]
	public ISoundEffect DeactivateSound;
}
