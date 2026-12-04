using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Kills ship crew at hit location.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "KillCrew")]
internal class KillCrewEffect : HitEffectRules
{
	/// <summary>
	/// The chance to kill a hit crew member.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ModifiableFloat KillChance;

	/// <summary>
	/// Whether entire parts are affected on hit, or just the hit cell.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool AffectEntireParts;

	/// <summary>
	/// Whether <see cref="F:Cosmoteer.Simulation.HitEffects.KillCrewEffect.ImmunityResources" /> should be treated as a blacklist rather than a whitelist.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ImmunityResourcesIsBlacklist;

	/// <summary>
	/// The list of resources that provide immunity from this effect when carried by a crew member.
	/// If <see cref="F:Cosmoteer.Simulation.HitEffects.KillCrewEffect.ImmunityResourcesIsBlacklist" /> is true, this behaviour is inverted.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<ResourceRules>[]? ImmunityResources;

	/// <summary>
	/// Whether a crew member is immune to this effect while not carrying any resources.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool ImmuneWhileEmptyHanded;

	/// <summary>
	/// The filter used to determine hit validity.
	/// </summary>
	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy);

	public override void DoEffect(HitEffectParams effectParams)
	{
		ArgumentNullException.ThrowIfNull(effectParams, "effectParams");
		float chance = KillChance.GetValue(effectParams);
		if (chance <= 0f || !ValidateFilter(effectParams))
		{
			return;
		}
		using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
		{
			if (AffectEntireParts)
			{
				DoEffectOnPart(effectParams, chance);
			}
			else
			{
				DoEffectOnCell(effectParams, chance);
			}
		}
	}

	private void DoEffectOnCell(HitEffectParams effectParams, float killChance)
	{
		Ship ship = effectParams.HitShip;
		Vector2 localPoint = ship.DetTransformPointFromWorld(effectParams.WorldPoint);
		IntVector2 cell = effectParams.HitPart.PhysicalRect.ClampPoint(Ship.GetCellFromShipLoc(localPoint));
		TryKillCrew(ship.Crew.GetCrewAt(cell), effectParams.Sim.Rand, killChance);
	}

	private void DoEffectOnPart(HitEffectParams effectParams, float killChance)
	{
		Ship ship = effectParams.HitShip;
		Part part = effectParams.HitPart;
		TryKillCrew(ship.Crew.GetCrewAt(part.PhysicalRect), effectParams.Sim.Rand, killChance);
	}

	private void TryKillCrew(IEnumerable<ShipCrew> affectedCrew, Rand rand, float killChance)
	{
		ShipCrew[] array = affectedCrew.ToArray();
		foreach (ShipCrew crew in array)
		{
			TryKillCrew(crew, rand, killChance);
		}
	}

	private void TryKillCrew(ShipCrew crew, Rand rand, float killChance)
	{
		if (rand.Single() < killChance && !IsCrewImmune(crew))
		{
			crew.Soul.Kill(DeathCause.Fire);
		}
	}

	private bool IsCrewImmune(ShipCrew crew)
	{
		if (crew.Soul.CarriedResource.Quantity == 0)
		{
			return ImmuneWhileEmptyHanded;
		}
		int? num = ImmunityResources?.Length;
		if (!num.HasValue || num.GetValueOrDefault() <= 0)
		{
			return ImmunityResourcesIsBlacklist;
		}
		if (ImmunityResources.Contains(crew.Soul.CarriedResource.Type))
		{
			return !ImmunityResourcesIsBlacklist;
		}
		return ImmunityResourcesIsBlacklist;
	}

	private bool ValidateFilter(HitEffectParams ep)
	{
		return Filter.ValidateHitShipAndPart(ep.HitShip, ep.HitPart, ep.SourceShip, ep.SourcePlayerIndex, ep.TargetShip, ep.Flags);
	}
}
