using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Nebulas;

/// <summary>
/// Stores rules for a nebula active effect that damages crew within the nebula.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "DamageCrew")]
internal class NebulaDamageCrewEffectRules : NebulaActiveEffectRules
{
	[Serialize]
	[PortableHash]
	public float DamageChancePerCrewPerTick;

	[Serialize]
	[PortableHash]
	public int DamagePerCrewPerTick;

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
		if (DamageChancePerCrewPerTick <= 0f)
		{
			return;
		}
		IReadOnlyList<SpaceCrew> crew = nebulas.GetCrewInNebula(nebulaType.ID);
		TempList<SpaceCrew> toDamage = null;
		for (int i = 0; i < crew.Count; i++)
		{
			SpaceCrew sc = crew[i];
			float strength = nebulas.GetInsideStrength(sc.DetWorldLocation, nebulaType.ID);
			float chance = DamageChancePerCrewPerTick * strength;
			if (chance > 0f && sim.Rand.Single() <= chance)
			{
				if (toDamage == null)
				{
					toDamage = TempList<SpaceCrew>.Alloc();
				}
				toDamage.Add(sc);
			}
		}
		if (toDamage == null)
		{
			return;
		}
		foreach (SpaceCrew sc2 in toDamage)
		{
			int newHealth = Mathx.Max(sc2.Health - DamagePerCrewPerTick, MinHealthRemaining);
			int dmg = sc2.Health - newHealth;
			if (dmg != 0)
			{
				sc2.OnHit(dmg);
				if (OnDamageMediaEffects != null)
				{
					MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(OnDamageMediaEffects, sim, sc2.Location, sc2.Rotation);
					fx.Parameters.WorldVelocity = sc2.Physics.LinearVelocity;
					fx.Parameters.HitCrew = sc2;
					fx.PlayOneShot();
				}
			}
		}
	}
}
