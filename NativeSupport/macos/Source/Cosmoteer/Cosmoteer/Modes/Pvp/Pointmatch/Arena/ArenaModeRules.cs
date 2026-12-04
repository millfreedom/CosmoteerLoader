using Halfling.Audio;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch.Arena;

/// <summary>
/// Stores rules for multiplayer arena mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ArenaModeRules : PointmatchModeRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize]
	[PortableHash]
	public float ValuePerPoint;

	[Serialize]
	[PortableHash]
	public Time RollingDamageTime;

	[Serialize]
	[PortableHash]
	public Time RespawnDelay;

	[Serialize]
	[PortableHash]
	public Time ManualRespawnCooldown;

	[Serialize]
	[PortableHash]
	public float NotRespawningPenaltyFractionPerSecond;

	[Serialize]
	[PortableHash]
	public float NotRespawningPenaltyDelay;

	[Serialize]
	[PortableHash]
	public Time RespawnSelfDestructDuration;

	[Serialize]
	[PortableHash]
	public float MinRespawnDistanceFromCenter;

	[Serialize]
	[PortableHash]
	public float MinRespawnDistanceFromOthers;

	[Serialize]
	[PortableHash]
	public Angle RespawnCheckAngleIncrement;

	[Serialize]
	[PortableHash]
	public float RespawnCheckDistanceIncrement;

	[Serialize]
	[PortableHash]
	public float JunkDamageFractionPerTick;

	[Serialize]
	[PortableHash]
	public float JunkDamageChancePerTick;

	[Serialize]
	public ISoundEffect EnemyDefeatedSound;
}
