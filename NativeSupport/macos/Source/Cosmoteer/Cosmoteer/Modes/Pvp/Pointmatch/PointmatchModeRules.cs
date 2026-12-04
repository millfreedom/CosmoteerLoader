using Halfling.Audio;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch;

/// <summary>
/// The base class for PvP pointmatch-style mode rules.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class PointmatchModeRules : PvpModeRules
{
	[Serialize]
	[PortableHash]
	public int MinGoalPoints;

	[Serialize]
	[PortableHash]
	public int MaxGoalPoints;

	[Serialize]
	[PortableHash]
	public int DefaultGoalPoints;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time ShipSpawnInvulnerabilityDuration;

	[Serialize]
	public ISoundEffect PointsTickUpSound;

	[Serialize]
	public ISoundEffect PointsTickDownSound;
}
