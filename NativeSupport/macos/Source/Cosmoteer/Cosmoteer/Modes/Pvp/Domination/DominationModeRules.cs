using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// Stores rules for multiplayer domination mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class DominationModeRules : PvpModeRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize]
	[PortableHash]
	public Time IncomeInterval;

	[Serialize]
	[PortableHash]
	public float SpawnSeparationRadiusFactor;

	[Serialize]
	[PortableHash]
	public float JunkDamageFractionPerTick;

	[Serialize]
	[PortableHash]
	public float JunkDamageChancePerTick;

	[Serialize]
	[PortableHash]
	public float PerimeterDistance;

	[Serialize]
	[PortableHash]
	public DominationMapRules[] MapStyles;

	[Serialize]
	[PortableHash]
	public CapturePointRules[] CapturePointTypes;

	[Serialize]
	[PortableHash]
	public SpawnPointRules SpawnPointType;
}
