using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation;

/// <summary>
/// Stores rules for filtering hit and media effects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[TrackMultipleReferences]
internal class EffectFilter
{
	/// <summary>
	/// Specifies the default EffectFilter to create.
	/// </summary>
	public enum Defaults
	{
		All,
		Enemy,
		None,
		CollisionsOff
	}

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Ships;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool OperationalHealth;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool StructuralHealth;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartCategory>>? OnlyPartCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartCategory>>? ExcludePartCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Shields;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Bullets;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<BulletTargetableRules>>? OnlyBulletCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<BulletTargetableRules>>? ExcludeBulletCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueFilter[]? OnlyStatuses;

	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueFilter[]? ExcludeStatuses;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Crew;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Nuggets;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreInvulnerability;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? Self;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? TargetedSelf;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? Friendlies;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? TargetedFriendlies;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? Enemies;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? TargetedEnemies;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? Neutrals;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? TargetedNeutrals;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? Junk;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? TargetedJunk;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool? Deconstruction;

	/// <summary>
	/// Gets whether it is possible for this EffectFilter to effect bullets.
	/// </summary>
	public bool AffectsBullets
	{
		get
		{
			if (Bullets)
			{
				if (Self != true && TargetedSelf != true && Friendlies != true && TargetedFriendlies != true && Enemies != true && TargetedEnemies != true && Neutrals != true && TargetedNeutrals != true && Junk != true)
				{
					return TargetedJunk == true;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether it is possible for this EffectFilter to effect crew.
	/// </summary>
	public bool AffectsCrew
	{
		get
		{
			if (Crew)
			{
				if (Self != true && TargetedSelf != true && Friendlies != true && TargetedFriendlies != true && Enemies != true && TargetedEnemies != true && Neutrals != true && TargetedNeutrals != true && Junk != true)
				{
					return TargetedJunk == true;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new EffectFilter that does not filter out anything.
	/// </summary>
	public EffectFilter()
		: this(Defaults.All)
	{
	}

	/// <summary>
	/// Creates a new EffectFilter using the specified default.
	/// </summary>
	public EffectFilter(Defaults defaults)
	{
		switch (defaults)
		{
		case Defaults.All:
			Ships = true;
			OperationalHealth = true;
			StructuralHealth = true;
			Shields = true;
			Bullets = true;
			Crew = true;
			Nuggets = true;
			IgnoreInvulnerability = true;
			Friendlies = true;
			Enemies = true;
			Neutrals = true;
			Junk = true;
			break;
		case Defaults.Enemy:
			Ships = true;
			OperationalHealth = true;
			StructuralHealth = true;
			Shields = true;
			Bullets = true;
			Crew = true;
			Nuggets = true;
			break;
		case Defaults.None:
			Ships = false;
			OperationalHealth = false;
			StructuralHealth = false;
			Shields = false;
			Bullets = false;
			Crew = false;
			Nuggets = false;
			Friendlies = false;
			Enemies = false;
			Neutrals = false;
			Junk = false;
			break;
		case Defaults.CollisionsOff:
			Ships = true;
			OperationalHealth = true;
			StructuralHealth = true;
			Shields = true;
			Bullets = true;
			Crew = true;
			Nuggets = true;
			IgnoreInvulnerability = true;
			Friendlies = false;
			Enemies = false;
			Neutrals = false;
			Junk = false;
			break;
		default:
			throw new ArgumentOutOfRangeException("defaults", defaults, null);
		}
	}

	/// <summary>
	/// Returns whether the specified hit part and its ship passes this filter.
	/// </summary>
	public bool ValidateHitShipAndPart([NotNullWhen(true)] Ship? hitShip, [NotNullWhen(true)] Part? hitPart, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags = HitEffectFlags.None, bool isDetachedPartValid = false)
	{
		if (ValidateHitShip(hitShip, sourceShip, sourcePlayerIndex, targetShip, hitPart?.Rules.HealthType))
		{
			return ValidateHitPart(hitPart, flags, isDetachedPartValid);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified hit ship passes this filter.
	/// </summary>
	public bool ValidateHitShip([NotNullWhen(true)] Ship? hitShip, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HealthType? healthType = null)
	{
		if (hitShip == null)
		{
			return false;
		}
		if (!Ships)
		{
			return false;
		}
		if (!IgnoreInvulnerability && hitShip.IsInvulnerable)
		{
			return false;
		}
		if (sourceShip != null && !ValidateAllegiance(hitShip, sourceShip, sourcePlayerIndex ?? sourceShip.Metadata.PlayerIndex, targetShip, healthType))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified hit part passes this filter without checking any ship-specific filters.
	/// </summary>
	public bool ValidateHitPart([NotNullWhen(true)] Part? hitPart, HitEffectFlags flags = HitEffectFlags.None, bool isDetachedPartValid = false)
	{
		if (hitPart == null)
		{
			return false;
		}
		if (!isDetachedPartValid && hitPart.Ship == null)
		{
			return false;
		}
		bool? deconstruction = Deconstruction;
		if (deconstruction.HasValue)
		{
			if (deconstruction == true)
			{
				if ((flags & HitEffectFlags.IsDeconstruction) == 0)
				{
					return false;
				}
			}
			else if ((flags & HitEffectFlags.IsDeconstruction) != 0)
			{
				return false;
			}
		}
		switch (hitPart.Rules.HealthType)
		{
		case HealthType.Operational:
			if (!OperationalHealth)
			{
				return false;
			}
			break;
		case HealthType.Structural:
			if (!StructuralHealth)
			{
				return false;
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		if (OnlyPartCategories != null && !_CategoriesMatch(OnlyPartCategories))
		{
			return false;
		}
		if (ExcludePartCategories != null && _CategoriesMatch(ExcludePartCategories))
		{
			return false;
		}
		if (OnlyStatuses != null && !_StatusesMatch(OnlyStatuses))
		{
			return false;
		}
		if (ExcludeStatuses != null && !_StatusesMatch(ExcludeStatuses))
		{
			return false;
		}
		return true;
		bool _CategoriesMatch(HashSet<ID<PartCategory>> categories)
		{
			foreach (ID<PartCategory> cat in hitPart.Rules.TypeCategories)
			{
				if (categories.Contains(cat))
				{
					return true;
				}
			}
			return false;
		}
		bool _StatusesMatch(StatusValueFilter[] statusFilters)
		{
			foreach (StatusValueFilter statusFilter in statusFilters)
			{
				if (statusFilter.IsMatch(hitPart))
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether the specified hit shield passes this filter.
	/// </summary>
	public bool ValidateHitShield([NotNullWhen(true)] ArcShield? hitShield, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip)
	{
		Ship hitShip = hitShield?.Ship;
		if (hitShip?.Sim == null)
		{
			return false;
		}
		if (!Shields)
		{
			return false;
		}
		if (!IgnoreInvulnerability && hitShip.IsInvulnerable && (sourceShip == null || targetShip != hitShip || !sourceShip.IsEnemiesWith(hitShip)))
		{
			return false;
		}
		if (sourceShip != null && !ValidateAllegiance(hitShip, sourceShip, sourcePlayerIndex ?? sourceShip.Metadata.PlayerIndex, targetShip))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified hit bullet passes this filter.
	/// </summary>
	public bool ValidateHitBullet([NotNullWhen(true)] BulletTargetable? hitBullet, Ship? sourceShip)
	{
		if (hitBullet?.Sim == null)
		{
			return false;
		}
		if (!Bullets)
		{
			return false;
		}
		if (OnlyBulletCategories != null && !hitBullet.MatchesCategories(OnlyBulletCategories))
		{
			return false;
		}
		if (ExcludeBulletCategories != null && hitBullet.MatchesCategories(ExcludeBulletCategories))
		{
			return false;
		}
		Ship? sourceShip2 = hitBullet.Bullet.SourceShip;
		if (sourceShip2 != null && sourceShip2.ExistsInSim(hitBullet.Sim) && sourceShip != null && !ValidateAllegiance(sourceShip, hitBullet.Bullet.SourceShip, hitBullet.Bullet.SourceShip.Metadata.PlayerIndex, hitBullet.Bullet.TargetShip))
		{
			return false;
		}
		return true;
	}

	public bool ValidateHitBullet([NotNullWhen(true)] Bullet? hitBullet, Ship? sourceShip)
	{
		if (hitBullet?.Sim == null)
		{
			return false;
		}
		if (!Bullets)
		{
			return false;
		}
		Ship? sourceShip2 = hitBullet.SourceShip;
		if (sourceShip2 != null && sourceShip2.ExistsInSim(hitBullet.Sim) && sourceShip != null && !ValidateAllegiance(sourceShip, hitBullet.SourceShip, hitBullet.SourceShip.Metadata.PlayerIndex, hitBullet.TargetShip))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified hit crew passes this filter.
	/// </summary>
	public bool ValidateHitCrew([NotNullWhen(true)] SpaceCrew? hitCrew, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip)
	{
		if (hitCrew?.Sim == null)
		{
			return false;
		}
		if (!Crew)
		{
			return false;
		}
		Ship? homeShip = hitCrew.Soul.HomeShip;
		if (homeShip != null && homeShip.ExistsInSim(hitCrew.Sim))
		{
			if (sourceShip != null && !ValidateAllegiance(hitCrew.Soul.HomeShip, sourceShip, sourcePlayerIndex ?? sourceShip.Metadata.PlayerIndex, targetShip))
			{
				return false;
			}
		}
		else if (sourceShip != null && !ValidateAllegiance(hitCrew.Sim, hitCrew.Soul.PlayerIndex, sourceShip))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified hit nugget passes this filter.
	/// </summary>
	public bool ValidateHitNugget([NotNullWhen(true)] Nugget? hitNugget)
	{
		if (hitNugget?.Sim == null)
		{
			return false;
		}
		return Nuggets;
	}

	/// <summary>
	/// Returns whether the specified media effect parameters pass this filter.
	/// </summary>
	public bool ValidateMediaEffect(MediaEffectParams effectParams)
	{
		if (effectParams.HitShield != null)
		{
			return ValidateHitShield(effectParams.HitShield, effectParams.SourceShip, null, effectParams.TargetShip);
		}
		if (effectParams.HitPart != null)
		{
			Ship hitShip = effectParams.HitShip ?? effectParams.HitPart.Ship;
			if (ValidateHitShip(hitShip, effectParams.SourceShip, null, effectParams.TargetShip, effectParams.HitPart.Rules.HealthType))
			{
				return ValidateHitPart(effectParams.HitPart, HitEffectFlags.None, isDetachedPartValid: true);
			}
			return false;
		}
		if (effectParams.HitBullet != null)
		{
			return ValidateHitBullet(effectParams.HitBullet, effectParams.SourceShip);
		}
		if (effectParams.HitCrew != null)
		{
			return ValidateHitCrew(effectParams.HitCrew, effectParams.SourceShip, null, effectParams.TargetShip);
		}
		return true;
	}

	/// <summary>
	/// Validates that the specified ship can be damaged by the specified source ship with the specified target ship.
	/// </summary>
	private bool ValidateAllegiance(Ship hitShip, Ship sourceShip, int sourcePlayerIndex, Ship? targetShip, HealthType? healthType = null)
	{
		if (hitShip == sourceShip)
		{
			if (hitShip == targetShip)
			{
				return TargetedSelf ?? Self ?? TargetedFriendlies ?? Friendlies ?? hitShip.CanBeDamagedBy(sourceShip, targetShip, healthType);
			}
			return Self ?? Friendlies ?? hitShip.CanBeDamagedBy(sourceShip, targetShip, healthType);
		}
		if (hitShip.IsJunk)
		{
			if (hitShip == targetShip)
			{
				return TargetedJunk ?? Junk ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
			}
			return Junk ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
		}
		if (hitShip.IsEnemiesWith(sourcePlayerIndex))
		{
			if (hitShip == targetShip)
			{
				return TargetedEnemies ?? Enemies ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
			}
			return Enemies ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
		}
		if (hitShip.IsAlliesWith(sourcePlayerIndex))
		{
			if (hitShip == targetShip)
			{
				return TargetedFriendlies ?? Friendlies ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
			}
			return Friendlies ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
		}
		if (hitShip == targetShip)
		{
			return TargetedNeutrals ?? Neutrals ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
		}
		return Neutrals ?? hitShip.CanBeDamagedBy(sourcePlayerIndex, targetShip, healthType);
	}

	/// <summary>
	/// Validates that the specified player index can be damaged by the specified source ship with the specified target ship.
	/// </summary>
	private bool ValidateAllegiance(SimRoot sim, int hitPlayerIndex, Ship sourceShip, HealthType? healthType = null)
	{
		if (hitPlayerIndex == sourceShip.Metadata.PlayerIndex)
		{
			return Self ?? Friendlies ?? sim.Mode.CanDamage(sourceShip.Metadata.PlayerIndex, hitPlayerIndex, healthType, isExplicitlyTargeted: false, isSameShip: false);
		}
		if (hitPlayerIndex == -3)
		{
			return Junk ?? sim.Mode.CanDamage(sourceShip.Metadata.PlayerIndex, hitPlayerIndex, healthType, isExplicitlyTargeted: false, isSameShip: false);
		}
		if (sim.Mode.AreEnemies(hitPlayerIndex, sourceShip.Metadata.PlayerIndex))
		{
			return Enemies ?? sim.Mode.CanDamage(sourceShip.Metadata.PlayerIndex, hitPlayerIndex, healthType, isExplicitlyTargeted: false, isSameShip: false);
		}
		return Friendlies ?? sim.Mode.CanDamage(sourceShip.Metadata.PlayerIndex, hitPlayerIndex, healthType, isExplicitlyTargeted: false, isSameShip: false);
	}
}
