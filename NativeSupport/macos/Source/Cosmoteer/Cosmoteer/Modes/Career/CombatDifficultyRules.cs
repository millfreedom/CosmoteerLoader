using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Statuses;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for a particular difficulty level.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class CombatDifficultyRules
{
	[Serialize]
	[PortableHash]
	public ID<CombatDifficultyRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize]
	public KeyString TipKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsDefault;

	[Serialize(Optional = true)]
	[PortableHash]
	public float DamageVsEnemies = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float DamageFromEnemies = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsPlayerInvulnerable;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ResourceDrainVsEnemies = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ResourceDrainFromEnemies = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DisabledInIronmanMode;

	/// <summary>
	/// The chance and value factors for status types when applied to enemies.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public Dictionary<ID<StatusType>, StatusFactors> StatusFactorsVsEnemies = new Dictionary<ID<StatusType>, StatusFactors>();

	/// <summary>
	/// The chance and value factors for status types when applied by enemies.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public Dictionary<ID<StatusType>, StatusFactors> StatusFactorsFromEnemies = new Dictionary<ID<StatusType>, StatusFactors>();

	[Serialize]
	[PortableHash]
	public float EnemyCombatNoBuildRadius;

	[Serialize]
	[PortableHash]
	public Time EnemyCombatNoBuildDuration;
}
