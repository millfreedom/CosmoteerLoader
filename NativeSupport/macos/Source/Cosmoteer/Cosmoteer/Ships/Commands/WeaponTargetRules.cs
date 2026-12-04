using Cosmoteer.Simulation.Overlays;
using Halfling.Audio;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// Stores rules for explicit weapon targets.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class WeaponTargetRules
{
	[Serialize(Optional = true)]
	public ISoundEffect? IssueSound;

	[Serialize]
	public NineSlice TargetNineSlice;

	[Serialize]
	public CircleRenderer TargetCircle;

	[Serialize]
	public NineSlice TentativeTargetNineSlice;

	[Serialize]
	public CircleRenderer TentativeTargetCircle;

	[Serialize]
	public CappedLine TargetLine;

	[Serialize]
	public Time TargetLineFadeOutDuration;

	[Serialize]
	public Time TargetNineSliceShrinkDuration;

	[Serialize]
	public float TargetNineSliceShrinkFromInflate;

	[Serialize]
	public Time TargetCircleShrinkDuration;

	[Serialize]
	public float TargetCircleShrinkFromInflate;

	[Serialize]
	public ISprite ReticleSprite;
}
