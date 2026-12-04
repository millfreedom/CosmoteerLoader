using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules common to all weapons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class WeaponRules : OperationalChainablePartComponentRules
{
	/// <summary>
	/// Specifies under what conditions a Weapon component will be toggled on.
	/// </summary>
	public enum WeaponToggleOnMode
	{
		/// <summary>
		/// The weapon will be toggled on when it wants to fire and is also ready to fire.
		/// </summary>
		WantsAndReadyToFire,
		/// <summary>
		/// The weapon will be toggled on when it wants to fire but is not necessarily ready to fire.
		/// </summary>
		WantsToFire,
		/// <summary>
		/// The weapon will be toggled on when it has a target.
		/// </summary>
		HasTarget,
		/// <summary>
		/// The weapon will be toggled on when it has finished reloading.
		/// </summary>
		IsReloaded
	}

	[Serialize]
	[PortableHash]
	public ModifiableTime FireInterval;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? FirePermissionToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? TargetingEmitter;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public List<ID<PartComponentRules>> ResourceCheckEmitters = new List<ID<PartComponentRules>>();

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ResourceCheckRequiresAllEmitters;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat AIFirepowerRating = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartCategory>>? AddAIFirepowerRatingsWhenTargetedByPartCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CanBeGivenExplicitTarget = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowShipWideExplicitTargets = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AllowShipWideExplicitTargetsToggle;

	[Serialize(Optional = true)]
	public bool ShowExplicitTarget = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ShowTargetButtons = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowDirectControl = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AllowDirectControlToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? DefaultDirectControlBinding;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool CanSalvage;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsDefensiveOnly;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInFirepowerEstimation = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? EstimateFirepowerToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AutoFireToggle;

	[Serialize(Optional = true)]
	public bool AlwaysShowCoverage;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowCustomCoverageEditing = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowCustomCoverageRangeEditing = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public WeaponCoverage? DefaultWeaponCoverage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? MatchWeaponCoverage;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool MatchWeaponCoverageStrictFire;

	[Serialize(Optional = true)]
	public CappedLine? CoverageLine;

	[Serialize(Optional = true, AlternateAliases = new string[] { "IgnoreSourceShipLowLOSChecks" })]
	[PortableHash]
	public bool IgnoreFriendlyShipLowLOSChecks;

	[Serialize(Optional = true, AlternateAliases = new string[] { "IgnoreSourceShipHighLOSChecks" })]
	[PortableHash]
	public bool IgnoreFriendlyShipHighLOSChecks;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreFriendlyStructureLOSChecks = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IgnoreJunkLOSChecks;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowEnemyStructureAutoTargeting;

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? ProhibitTargetPartsFilter;

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? SuppressShipWideExplicitTargetsWhenTargetingPartsFilter;

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? SuppressDirectControlWhenTargetingPartsFilter;

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? SuppressFirepowerEstimationWhenTargetingPartsFilter;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<PartCategory>>? SaveSelfTargetPartCategories;

	[Serialize(Optional = true)]
	[PortableHash]
	public WeaponToggleOnMode ToggleOnMode;

	[Serialize(Optional = true)]
	public NineSlice? OverrideTargetNineSlice;

	[Serialize(Optional = true)]
	public CircleRenderer? OverrideTargetCircle;

	[Serialize(Optional = true)]
	public CappedLine? OverrideTargetLine;

	[Serialize(Optional = true)]
	public Sprite? OverrideReticleSprite;

	/// <summary>
	/// Gets whether this component owns editable custom coverage.
	/// </summary>
	public bool CanEditCustomCoverage
	{
		get
		{
			if (AllowCustomCoverageEditing)
			{
				return !MatchWeaponCoverage.HasValue;
			}
			return false;
		}
	}

	/// <summary>
	/// Reads a WeaponRules from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected WeaponRules(GenericSerialReader reader)
	{
		DefaultDirectControlBinding = GetDefaultDirectControlBinding();
		reader.ReflectiveRead(this);
		if (reader.TryReadFromPath<ID<PartComponentRules>>("Emitter", out var emitter))
		{
			ID<PartComponentRules> valueOrDefault = TargetingEmitter.GetValueOrDefault();
			if (!TargetingEmitter.HasValue)
			{
				valueOrDefault = emitter;
				TargetingEmitter = valueOrDefault;
			}
			ResourceCheckEmitters.Add(emitter);
		}
		if (reader.TryReadFromPath<ID<PartComponentRules>>("ResourceCheckEmitter", out var rcEmitter))
		{
			ResourceCheckEmitters.Add(rcEmitter);
		}
	}

	/// <summary>
	/// Returns whether the specified potential target has been prohibited.
	/// </summary>
	public bool IsTargetProhibited(Ship sourceShip, ITarget target)
	{
		if (ProhibitTargetPartsFilter == null)
		{
			return false;
		}
		if (!(target is Part part))
		{
			return false;
		}
		return ProhibitTargetPartsFilter.ValidateHitShipAndPart(part.Ship, part, sourceShip, null, part.Ship);
	}

	/// <summary>
	/// Returns whether ship-wide explicit targeting should be suppressed for a weapon with the specified target.
	/// </summary>
	public bool IsShipWideExplicitTargetingSuppressed(Ship sourceShip, ITarget? curTarget)
	{
		if (SuppressShipWideExplicitTargetsWhenTargetingPartsFilter == null)
		{
			return false;
		}
		if (!(curTarget is Part part))
		{
			return false;
		}
		return SuppressShipWideExplicitTargetsWhenTargetingPartsFilter.ValidateHitShipAndPart(part.Ship, part, sourceShip, null, part.Ship);
	}

	/// <summary>
	/// Returns whether direct control should be suppressed for a weapon with the specified target.
	/// </summary>
	public bool IsDirectControlSuppressed(Ship sourceShip, ITarget? curTarget)
	{
		if (SuppressDirectControlWhenTargetingPartsFilter == null)
		{
			return false;
		}
		if (!(curTarget is Part part))
		{
			return false;
		}
		return SuppressDirectControlWhenTargetingPartsFilter.ValidateHitShipAndPart(part.Ship, part, sourceShip, null, part.Ship);
	}

	/// <summary>
	/// Returns whether firepower estimation should be suppressed for a weapon with the specified target.
	/// </summary>
	public bool IsFirepowerEstimationSuppressed(Ship sourceShip, ITarget? curTarget)
	{
		if (SuppressFirepowerEstimationWhenTargetingPartsFilter == null)
		{
			return false;
		}
		if (!(curTarget is Part part))
		{
			return false;
		}
		return SuppressFirepowerEstimationWhenTargetingPartsFilter.ValidateHitShipAndPart(part.Ship, part, sourceShip, null, part.Ship);
	}

	/// <summary>
	/// Returns whether the specified target should be saved in the ship design if the weapon is targeting its own ship.
	/// </summary>
	public bool ShouldSaveSelfTargetPartCategories(ITarget? curTarget)
	{
		if (SaveSelfTargetPartCategories != null && curTarget is Part part)
		{
			foreach (ID<PartCategory> cat in part.Rules.TypeCategories)
			{
				if (SaveSelfTargetPartCategories.Contains(cat))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns if AI should add the firepower rating from a weapon
	/// </summary>
	public bool ShouldAddAIFirepowerRatingFromWeapon(Weapon weapon)
	{
		if (AddAIFirepowerRatingsWhenTargetedByPartCategories != null)
		{
			foreach (ID<PartCategory> cat in weapon.Part.Rules.TypeCategories)
			{
				if (AddAIFirepowerRatingsWhenTargetedByPartCategories.Contains(cat))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the default direct control binding for a weapon of this class.
	/// </summary>
	protected virtual int? GetDefaultDirectControlBinding()
	{
		return 0;
	}
}
