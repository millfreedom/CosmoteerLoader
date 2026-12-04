using System.Collections.Generic;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Stores rules for a nebula active effect that damages ships within the nebula.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "DamageShips")]
internal class NebulaDamageShipsEffectRules : NebulaActiveEffectRules
{
	[Serialize]
	[PortableHash]
	public float DamageChancePerPartPerTick;

	[Serialize]
	[PortableHash]
	public float DamageFractionPerPartPerTick;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinHealthRemaining;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? OnDamageMediaEffects;

	/// <summary>
	/// Called every tick to handle the nebula's active effects.
	/// </summary>
	public override void DoEffects(SimRoot sim, SimNebulasManager nebulas, NebulaTypeRules nebulaType, ref object? effectsState)
	{
		if (DamageChancePerPartPerTick <= 0f)
		{
			return;
		}
		IReadOnlyList<Ship> ships = nebulas.GetShipsInNebula(nebulaType.ID);
		for (int i = 0; i < ships.Count; i++)
		{
			Ship ship = ships[i];
			if (!ship.Rules.ImmuneToEnvDamage && !ship.IsInvulnerable)
			{
				ship.ApplyContinuousDamage(DamageChancePerPartPerTick * ship.Nebulas.GetNebulaStrength(nebulaType.ID), DamageFractionPerPartPerTick, OnDamageMediaEffects, null, MinHealthRemaining);
			}
		}
	}
}
