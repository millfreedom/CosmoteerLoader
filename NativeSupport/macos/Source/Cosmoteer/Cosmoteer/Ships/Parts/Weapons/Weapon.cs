using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// The base class for all types of weapon components.
/// </summary>
internal abstract class Weapon : OperationalChainablePartComponent, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentToggle, IComponentToggleProvider, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Contains methods of WeaponManager that should only be called by Weapon.
	/// </summary>
	public interface IWeaponManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY A WEAPON when it is added to a ship.
		/// </summary>
		void OnWeaponAdded(Weapon weapon);

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it is removed from a ship.
		/// </summary>
		void OnWeaponRemoved(Weapon weapon);

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it becomes operational.
		/// </summary>
		void OnWeaponOperational(Weapon weapon);

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it becomes non-operational.
		/// </summary>
		void OnWeaponNonOperational(Weapon weapon);
	}

	/// <summary>
	/// Contains methods of TargetManager that should only be called by Weapon.
	/// </summary>
	public interface ITargetManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY A WEAPON when it is about to be attached to a ship.
		/// </summary>
		void OnPartAttaching(Ship ship);

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it has been attached to a ship.
		/// </summary>
		void OnPartAttached();

		/// <summary>
		/// Should be called ONLY BY A WEAPON when it is detached from a ship.
		/// </summary>
		void OnPartDetached(Ship ship);
	}

	/// <summary>
	/// Implements IEmitter for use when the weapon's emitter is null.
	/// </summary>
	private class NullEmitter : IEmitter, IPartComponentTrigger, IComponentTriggerProvider
	{
		private readonly Weapon _weapon;

		event EventHandler<TriggerEventArgs>? IComponentTriggerProvider.Triggered
		{
			add
			{
			}
			remove
			{
			}
		}

		public NullEmitter(Weapon weapon)
		{
			_weapon = weapon;
		}

		/// <summary>
		/// Returns whether this emitter has the resources it needs to shoot.
		/// </summary>
		public bool HasResources(bool useAnticipated, IDictionary<IResourceStorage, int>? usedResources = null)
		{
			return false;
		}

		/// <summary>
		/// Returns the standard maximum effective range of the emitted armament, which may not be the current range.
		/// </summary>
		public float GetStandardRange()
		{
			return float.PositiveInfinity;
		}

		/// <summary>
		/// Returns the standard ideal effective range of the emitted armament given the specified radius of its target,
		/// which may not be the current range.
		/// </summary>
		public float GetStandardIdealRange(float targetRadius)
		{
			return float.PositiveInfinity;
		}

		/// <summary>
		/// Returns the current maximum effective range of the emitted armament.
		/// </summary>
		public float GetCurrentRange()
		{
			return float.PositiveInfinity;
		}

		/// <summary>
		/// Returns the currently active stretch range, or null if no stretch is active.
		/// </summary>
		public float? GetStretchRange()
		{
			return null;
		}

		/// <summary>
		/// Returns the current ideal effective range of the emitted armament given the specified radius of its target.
		/// </summary>
		public float GetCurrentIdealRange(float targetRadius)
		{
			return float.PositiveInfinity;
		}

		/// <summary>
		/// Returns the radius of the emitted object, or null if it has no size or is unknown.
		/// </summary>
		public float? GetEmittedRadius()
		{
			return null;
		}

		/// <summary>
		/// Returns whether <see cref="M:Cosmoteer.Ships.Parts.Weapons.Weapon.NullEmitter.TryGetAimLocation(Cosmoteer.Simulation.ITarget,System.Boolean,Halfling.Geometry.Vector2@)" /> leads the target to compensate for travel time, rather than always returning the target's center.
		/// </summary>
		public bool AimLocationLeadsTarget()
		{
			return false;
		}

		/// <summary>
		/// Returns the ship-relative location at which the shot will be spawned.
		/// </summary>
		public Vector2 GetLocalSpawnLoc()
		{
			return _weapon.ShipLocation;
		}

		/// <summary>
		/// Returns the ship-relative rotation at which the shot will be spawned.
		/// </summary>
		public Direction GetLocalSpawnDir()
		{
			return _weapon.ShipDirection;
		}

		/// <summary>
		/// Returns the world-relative location at which the shot will be spawned.
		/// </summary>
		public Vector2 GetWorldSpawnLoc()
		{
			return _weapon.DetWorldLocation;
		}

		/// <summary>
		/// Returns the world-relative rotation at which the shot will be spawned.
		/// </summary>
		public Direction GetWorldSpawnDir()
		{
			return _weapon.DetWorldDirection;
		}

		/// <summary>
		/// Returns the effective delay between when the emitter is triggered and the shot is actually spawned.
		/// </summary>
		public Time GetFireDelay()
		{
			return Time.Zero;
		}

		/// <summary>
		/// Attempts to calculate the location at which the weapon should aim in order to hit the target.
		/// </summary>
		/// <returns>True if the weapon can hit the target, otherwise false.</returns>
		public bool TryGetAimLocation(ITarget target, bool considerDelay, out Vector2 aimLoc)
		{
			aimLoc = target.DetWorldCenter;
			return true;
		}
	}

	private static readonly ConditionalWeakTable<Part, List<Weapon>> s_partWeapons = new ConditionalWeakTable<Part, List<Weapon>>();

	private IPartComponentToggle? _firePermissionToggle;

	private IPartComponentToggle? _autoFireToggle;

	private readonly IEmitter?[] _resourceCheckEmitters;

	private IEmitter? _targetingEmitter;

	protected readonly Func<Fixture, Vector2, bool> _raycastForTarget;

	[Serialize(Optional = true)]
	private Time _reloadTimeRemaining;

	private bool _wantsToFire;

	/// <summary>
	/// Gets the rules for this weapon.
	/// </summary>
	public new WeaponRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<WeaponRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the queue of explicit targets for this weapon.
	/// </summary>
	public TargetManager ExplicitTargets { get; }

	/// <summary>
	/// Gets or sets the binding used to fire this weapon in direct control mode.
	/// </summary>
	[Serialize(Optional = true)]
	public int? DirectControlBinding
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (Ship != null && Rules.AllowDirectControl)
			{
				(PartSaveData, ID<PartComponentRules>) key = (new PartSaveData(Part), Rules.ID);
				if (value == Rules.DefaultDirectControlBinding)
				{
					Ship.Metadata.WeaponDirectControlBindings.Remove(key);
				}
				else
				{
					Ship.Metadata.WeaponDirectControlBindings[key] = value;
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets whether this weapon should be included in firepower estimations.
	/// </summary>
	public bool ShouldEstimateFirepower
	{
		get
		{
			if (Rules.IsDefensiveOnly || !Rules.IncludeInFirepowerEstimation)
			{
				return false;
			}
			if (Rules.EstimateFirepowerToggle.HasValue)
			{
				IPartComponentToggle toggle = Part.GetComponent<IPartComponentToggle>(Rules.EstimateFirepowerToggle.Value);
				if (!toggle.IsToggleOn)
				{
					return false;
				}
			}
			if (Rules.IsFirepowerEstimationSuppressed(Ship, ExplicitTargets.CurConfirmedTarget?.Target))
			{
				return false;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	float IComponentValueProvider.Value => Mathx.Clamp01(1f - _reloadTimeRemaining / Rules.FireInterval.GetValue(Part, 1f));

	/// <summary>
	/// Gets whether this weapon is currently under the player's direct control.
	/// </summary>
	public bool IsUnderDirectControl
	{
		get
		{
			if (Rules.AllowDirectControl && DirectControlBinding.HasValue && Ship.Weapons.DirectControlInput.HasValue && !Rules.IsDirectControlSuppressed(Ship, ExplicitTargets.CurConfirmedTarget?.Target))
			{
				if (Rules.AllowDirectControlToggle.HasValue)
				{
					return Part.GetComponent<IPartComponentToggle>(Rules.AllowDirectControlToggle.Value).IsToggleOn;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether the direct control binding for this weapon is currently being pressed.
	/// Should only be called when under direct control.
	/// </summary>
	public bool IsDirectControlBindingPressed
	{
		get
		{
			int flag = 1 << DirectControlBinding.Value;
			WeaponDirectControlInput dci = Ship.Weapons.DirectControlInput.Value;
			if ((dci.FireFlags & flag) != 0)
			{
				if (dci.FireOnlyWeapons != null)
				{
					return dci.FireOnlyWeapons.Contains(Part.Location);
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Whether this weapon is currently auto-firing.
	/// </summary>
	public bool IsAutoFiring => _autoFireToggle?.IsToggleOn ?? false;

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			throw new NotSupportedException("Weapons do not support being used as a value source for components that require change notifications.");
		}
		remove
		{
			throw new NotSupportedException("Weapons do not support being used as a value source for components that require change notifications.");
		}
	}

	/// <summary>
	/// Initializes a new Weapon.
	/// </summary>
	protected Weapon(WeaponRules rules)
		: base(rules)
	{
		ExplicitTargets = new TargetManager(this);
		DirectControlBinding = rules.DefaultDirectControlBinding;
		_resourceCheckEmitters = new IEmitter[rules.ResourceCheckEmitters.Count];
		_raycastForTarget = (Fixture f, Vector2 p) => RaycastForTarget(f, p);
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		Part.Location.GetIntegrityHash(iHash);
		_reloadTimeRemaining.GetIntegrityHash(iHash);
		GetCustomWeaponCoverage(MPValueType.Confirmed)?.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		ExplicitTargets.WriteTo(writer.GetWriterForPath("ExplicitTargets"));
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		ExplicitTargets.ReadFrom(reader.GetReaderForPath("ExplicitTargets"));
	}

	/// <summary>
	/// Returns whether the ship-relative point is within firing coverage of this weapon.
	/// </summary>
	public abstract bool IsInCoverage(Vector2 localPoint, WeaponCoverageMode coverageMode, bool checkLOS, float? radiusForIdealRange);

	/// <summary>
	/// Returns whether the ship-relative circle is within firing coverage of this weapon.
	/// </summary>
	public abstract bool IsInCoverage(Circle localCircle, WeaponCoverageMode coverageMode, bool checkLOS, float? radiusForIdealRange);

	/// <summary>
	/// When overridden, causes this weapon to adjust its aim to fire at its current target.
	/// Called on the thread pool before AdjustAimSyncStep().
	/// </summary>
	public virtual void AdjustAimAsyncStep(Time dt, ulong randSeed)
	{
	}

	/// <summary>
	/// When overridden, causes this weapon to adjust its aim to fire at its current target.
	/// Called on the main thread after AdjustAimAsyncStep().
	/// </summary>
	public virtual void AdjustAimSyncStep()
	{
	}

	/// <summary>
	/// When overridden, causes this weapon to instantly aim at its target.
	/// </summary>
	public virtual void InstantAimAtTarget()
	{
	}

	/// <summary>
	/// Called on the thread pool to determine whether this weapon should fire.
	/// </summary>
	public void TryFireAsyncStep()
	{
		IncrementalReload(Sim.FixedUpdater.Interval);
		_wantsToFire = WantsToFire(_wantsToFire);
	}

	/// <summary>
	/// Called on the main thread to possibly fire this weapon.
	/// </summary>
	public void TryFireSyncStep(FixedUpdater fixedUpdater)
	{
		bool readyToFireExceptReload = _wantsToFire && HasPermissionToFire() && HasResources(useAnticipated: false);
		if (_reloadTimeRemaining <= 0f)
		{
			if (readyToFireExceptReload)
			{
				_Fire();
			}
			else
			{
				_reloadTimeRemaining = 0f;
			}
		}
		IsToggleOn = Rules.ToggleOnMode switch
		{
			WeaponRules.WeaponToggleOnMode.WantsAndReadyToFire => readyToFireExceptReload, 
			WeaponRules.WeaponToggleOnMode.WantsToFire => _wantsToFire, 
			WeaponRules.WeaponToggleOnMode.HasTarget => GetFireTarget(checkRange: false, checkArc: false, checkProhibited: false, includeExplicitTarget: false) != null && !IsUnderDirectControl, 
			WeaponRules.WeaponToggleOnMode.IsReloaded => _reloadTimeRemaining <= 0f, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		void _Fire()
		{
			float interval = Rules.FireInterval.GetValue(Part, 1f);
			if (_reloadTimeRemaining <= 0f - interval && interval > 0f)
			{
				_FireMultiple(interval);
			}
			else
			{
				_reloadTimeRemaining += (Time)interval;
				Triggered?.Invoke(this, TriggerEventArgs.Default);
			}
		}
		void _FireMultiple(float interval)
		{
			int count = 0;
			while (_reloadTimeRemaining <= 0f)
			{
				count++;
				_reloadTimeRemaining += (Time)interval;
			}
			for (int i = 0; i < count; i++)
			{
				float deltaTimeOffset = (float)i / (float)count * (float)fixedUpdater.Interval;
				Triggered?.Invoke(this, new TriggerEventArgs(deltaTimeOffset));
			}
		}
	}

	/// <summary>
	/// Returns the specific target at which this weapon is firing.
	/// </summary>
	/// <param name="checkRange">Whether to return null if the current target is out of range.</param>
	/// <param name="checkArc">Whether to return null if the current target is outside this weapon's arc.</param>
	/// <param name="checkProhibited">Whether to return null if the current target is prohibited.</param>
	public virtual ITarget? GetFireTarget(bool checkRange, bool checkArc, bool checkProhibited, bool includeExplicitTarget)
	{
		if (!includeExplicitTarget)
		{
			return null;
		}
		ITarget target = ExplicitTargets.CurConfirmedTarget?.Target;
		if (target != null && !target.ExistsInSim(Sim))
		{
			target = null;
		}
		if (target == null && IsUnderDirectControl)
		{
			target = Ship.Weapons.DirectControlInput.Value.AimAssistTarget;
			if (target != null && !target.ExistsInSim(Sim))
			{
				target = null;
			}
		}
		if (target != null)
		{
			if (checkRange)
			{
				float range = GetEffectiveRange(WeaponCoverageMode.Confirmed, allowStretchedRange: true);
				if (DetWorldLocation.DistanceSquaredTo(target.DetWorldCenter) > range.Squared())
				{
					return null;
				}
			}
			if (checkProhibited && Rules.IsTargetProhibited(Ship, target))
			{
				return null;
			}
		}
		return target;
	}

	/// <summary>
	/// Returns the ship being targeted by this weapon or by its ship.
	/// </summary>
	/// <param name="checkRange">Whether to return null if the current target is out of range.</param>
	/// <param name="checkProhibited">Whether to return null if the current target is prohibited.</param>
	public virtual Ship? GetShipTarget(bool checkRange, bool checkProhibited)
	{
		Ship target = GetFireTarget(checkRange, checkArc: false, checkProhibited, includeExplicitTarget: true)?.Ship;
		if (target != null)
		{
			return target;
		}
		target = (Ship.Commands.CurConfirmedCommand as IAttackCommand)?.Target;
		if (target != null && target.ExistsInSim(Sim))
		{
			if (checkRange)
			{
				float range = GetEffectiveRange(WeaponCoverageMode.Confirmed, allowStretchedRange: true);
				if (DetWorldLocation.DistanceSquaredTo(target.DetWorldCenter) > range.Squared())
				{
					return null;
				}
			}
			if (checkProhibited && Rules.IsTargetProhibited(Ship, target))
			{
				return null;
			}
		}
		return target;
	}

	/// <summary>
	/// Returns whether this weapon currently has permission to fire from its toggle.
	/// </summary>
	public virtual bool HasPermissionToFire()
	{
		if (_firePermissionToggle != null)
		{
			return _firePermissionToggle.IsToggleOn;
		}
		return true;
	}

	/// <summary>
	/// Returns whether this weapon's emitters have the resources they need to shoot.
	/// </summary>
	public bool HasResources(bool useAnticipated)
	{
		if (_resourceCheckEmitters.Length == 0)
		{
			return true;
		}
		if (Rules.ResourceCheckRequiresAllEmitters)
		{
			using (TempDictionary<IResourceStorage, int> usedResources = TempDictionary<IResourceStorage, int>.Alloc())
			{
				for (int i = 0; i < _resourceCheckEmitters.Length; i++)
				{
					if (!_resourceCheckEmitters[i].HasResources(useAnticipated, usedResources))
					{
						return false;
					}
				}
				return true;
			}
		}
		for (int j = 0; j < _resourceCheckEmitters.Length; j++)
		{
			if (_resourceCheckEmitters[j].HasResources(useAnticipated))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns this weapon's effective range.
	/// </summary>
	public abstract float GetEffectiveRange(WeaponCoverageMode coverageMode, bool allowStretchedRange = false, float? radiusForIdealRange = null);

	/// <summary>
	/// Clamps the specified raw range to this weapon's coverage range for the selected mode.
	/// </summary>
	public float ClampRangeToWeaponCoverage(float rawRange, WeaponCoverageMode coverageMode)
	{
		float? coverageRange = GetWeaponCoverage(coverageMode)?.Range;
		if (!coverageRange.HasValue)
		{
			return rawRange;
		}
		return Mathx.Min(rawRange, coverageRange.Value);
	}

	/// <summary>
	/// Returns the selected customization overlaid on authored defaults, or null for unrestricted physical coverage.
	/// </summary>
	public WeaponCoverage? GetWeaponCoverage(WeaponCoverageMode coverageMode)
	{
		WeaponCoverage? weaponCoverage;
		switch (coverageMode)
		{
		case WeaponCoverageMode.Displayed:
			weaponCoverage = GetCustomWeaponCoverage(MPValueType.Displayed);
			break;
		case WeaponCoverageMode.Confirmed:
			weaponCoverage = GetCustomWeaponCoverage(MPValueType.Confirmed);
			break;
		case WeaponCoverageMode.Default:
		case WeaponCoverageMode.Physical:
			weaponCoverage = null;
			break;
		default:
			throw new ArgumentOutOfRangeException("coverageMode", coverageMode, null);
		}
		WeaponCoverage? coverage = weaponCoverage;
		WeaponCoverage? defaultCoverage = ((coverageMode == WeaponCoverageMode.Physical) ? ((WeaponCoverage?)null) : Rules.DefaultWeaponCoverage);
		if (coverage.HasValue && defaultCoverage.HasValue)
		{
			return new WeaponCoverage(coverage.Value.Range ?? defaultCoverage.Value.Range, coverage.Value.Arc ?? defaultCoverage.Value.Arc, coverage.Value.RestPosition ?? defaultCoverage.Value.RestPosition);
		}
		return coverage ?? defaultCoverage;
	}

	/// <summary>
	/// Returns whether the specified player is currently allowed to change this weapon's custom coverage.
	/// This requires that the weapon's coverage is editable and, like part toggles, that the ship can execute commands from the player,
	/// unless changed from build mode while construction is legal.
	/// </summary>
	public bool CanPlayerEditCustomCoverage(int playerIndex, bool isBuildMode)
	{
		if (Ship == null || !Rules.CanEditCustomCoverage)
		{
			return false;
		}
		if (isBuildMode && Ship.IsConstructionLegal)
		{
			return Ship.Commands.IsCommandableBy(playerIndex);
		}
		return Ship.Commands.CanExecuteCommandsFrom(playerIndex);
	}

	/// <summary>
	/// Gets whether the specified custom coverage can be applied to this weapon.
	/// </summary>
	public bool CanApplyCustomCoverage(WeaponCoverage proposal)
	{
		if ((Rules.CanEditCustomCoverage || proposal == default(WeaponCoverage)) && (!proposal.Range.HasValue || (Rules.AllowCustomCoverageRangeEditing && float.IsFinite(proposal.Range.Value) && proposal.Range.Value >= Game.Rules.GameGui.AdjustWeaponCoverage.CoverageMinimumRange && proposal.Range.Value <= GetEffectiveRange(WeaponCoverageMode.Physical))) && (!proposal.Arc.HasValue || (this is TurretWeapon turret && turret.Rules.AllowCustomCoverageArcEditing && (!turret.Rules.ForceCustomCoverageWidthZero || proposal.Arc.Value.Width == 0f))))
		{
			if (proposal.RestPosition.HasValue)
			{
				if (this is TurretWeapon restTurret && restTurret.Rules.CanEditCustomCoverageRestPosition)
				{
					float value = proposal.RestPosition.Value;
					if (value >= 0f)
					{
						return value <= 1f;
					}
					return false;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns this weapon's custom coverage from the selected multiplayer value lane, or null if none is stored.
	/// </summary>
	public WeaponCoverage? GetCustomWeaponCoverage(MPValueType valueType, bool allowMatch = true)
	{
		ID<PartComponentRules> componentID = ((!allowMatch) ? Rules.ID : (Rules.MatchWeaponCoverage ?? Rules.ID));
		if (Ship.Metadata.CustomWeaponCoverages.TryGetValue((new PartSaveData(Part), componentID), out var coverage))
		{
			WeaponCoverage value = coverage.GetValue(valueType);
			if (!(value != default(WeaponCoverage)))
			{
				return null;
			}
			return value;
		}
		return null;
	}

	/// <summary>
	/// Returns the standard maximum effective range of the weapon, which may not be the current range.
	/// </summary>
	public float GetStandardRange()
	{
		return _targetingEmitter.GetStandardRange();
	}

	/// <summary>
	/// Returns the current AI firepower rating for this weapon.
	/// </summary>
	public float GetAIFirepowerRating(ReversibleDictionary<Weapon, Part> selfTargetMap, Dictionary<Weapon, float> aiFirepowerRatingCache)
	{
		if (selfTargetMap == null)
		{
			throw new ArgumentNullException("selfTargetMap");
		}
		if (aiFirepowerRatingCache == null)
		{
			throw new ArgumentNullException("aiFirepowerRatingCache");
		}
		lock (aiFirepowerRatingCache)
		{
			if (aiFirepowerRatingCache.TryGetValue(this, out var cached))
			{
				return cached;
			}
		}
		float ret = Rules.AIFirepowerRating.GetValue(Part, 1f);
		if (Rules.AddAIFirepowerRatingsWhenTargetedByPartCategories != null && selfTargetMap.TryGetKeys(Part, out IReadOnlyCollection<Weapon> targetedByWeapons))
		{
			foreach (Weapon weapon in targetedByWeapons)
			{
				if (Rules.ShouldAddAIFirepowerRatingFromWeapon(weapon))
				{
					ret += weapon.GetAIFirepowerRating(selfTargetMap, aiFirepowerRatingCache);
				}
			}
		}
		lock (aiFirepowerRatingCache)
		{
			aiFirepowerRatingCache.TryAdd(this, ret);
			return ret;
		}
	}

	/// <summary>
	/// Draws this weapon's coverage area to the screen given the specified ship location and rotation.
	/// </summary>
	public abstract void DrawCoverageArea(Vector2 shipLoc, Direction shipRot, Color colorFactor);

	/// <summary>
	/// Draws a resolved world-space coverage line with this weapon's configured appearance.
	/// </summary>
	public void DrawCoverageLine(Segment worldSegment, Color colorFactor, float thicknessEmphasis)
	{
		CappedLine coverageLine = Rules.CoverageLine ?? Sim.Rules.SimGui.DefaultWeaponCoverageLine;
		coverageLine.Draw(worldSegment.Point1, worldSegment.Point2, colorFactor, Mathx.Pow(Sim.Camera.WorldUniformScale, 0.25f) * thicknessEmphasis);
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		gui.Label($"<white>Reload Time Remaining:</white> {_reloadTimeRemaining:0.0#}");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_firePermissionToggle, "FirePermissionToggle");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_autoFireToggle, "AutoFireToggle");
	}

	/// <summary>
	/// Returns all of the Weapon components attached to the specified part.
	/// </summary>
	public static IEnumerable<Weapon> GetAllOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partWeapons.TryGetValue(part, out List<Weapon> partWeapons))
		{
			return partWeapons;
		}
		return Enumerable.Empty<Weapon>();
	}

	/// <summary>
	/// Returns whether the specified part has any Weapon components attached to it.
	/// </summary>
	public static bool HasOnPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (s_partWeapons.TryGetValue(part, out List<Weapon> partWeapons))
		{
			return partWeapons.Count > 0;
		}
		return false;
	}

	/// <summary>
	/// Returns the world-space length of the specified world-space coverage line after clipping it against this weapon's own ship.
	/// </summary>
	protected float ClipCoverageLineLength(Segment worldSegment)
	{
		if (!worldSegment.IsValid)
		{
			return 0f;
		}
		Category cat = Category.None;
		if (!Rules.IgnoreFriendlyShipLowLOSChecks)
		{
			cat |= Category.Cat4;
		}
		if (!Rules.IgnoreFriendlyShipHighLOSChecks)
		{
			cat |= Category.Cat5;
		}
		if (cat == Category.None)
		{
			return worldSegment.Length;
		}
		float radius = GetTargetingEmitter().GetEmittedRadius() ?? 0.001f;
		if (Sim.PhysicsWorld.RayCastFirst(worldSegment.Point1, worldSegment.Point2, out var worldPoint, out var _, cat, radius, _Raycast)?.Body?.UserData == Ship)
		{
			return worldSegment.Point1.DistanceTo(in worldPoint);
		}
		return worldSegment.Length;
		bool _Raycast(Fixture f, Vector2 p)
		{
			if (f.Body.UserData != Ship)
			{
				return false;
			}
			if ((f.CollisionCategories & Category.Cat3) != 0)
			{
				return !Rules.IgnoreFriendlyStructureLOSChecks;
			}
			return true;
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		_reloadTimeRemaining = Rules.FireInterval.GetValue(part, 1f);
		if (Rules.FirePermissionToggle.HasValue)
		{
			_firePermissionToggle = Part.GetComponent<IPartComponentToggle>(Rules.FirePermissionToggle.Value);
		}
		if (Rules.AutoFireToggle.HasValue)
		{
			_autoFireToggle = Part.GetComponent<IPartComponentToggle>(Rules.AutoFireToggle.Value);
		}
		for (int i = 0; i < _resourceCheckEmitters.Length; i++)
		{
			_resourceCheckEmitters[i] = part.GetComponent<IEmitter>(Rules.ResourceCheckEmitters[i]);
		}
		if (Rules.TargetingEmitter.HasValue)
		{
			_targetingEmitter = part.GetComponent<IEmitter>(Rules.TargetingEmitter.Value);
		}
		else
		{
			_targetingEmitter = new NullEmitter(this);
		}
		List<Weapon> partWeapons = s_partWeapons.GetValue(part, (Part _) => new List<Weapon>());
		partWeapons.Add(this);
		OnAddedToPart4(part);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected virtual void OnAddedToPart4(Part part)
	{
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		_firePermissionToggle = null;
		_autoFireToggle = null;
		for (int i = 0; i < _resourceCheckEmitters.Length; i++)
		{
			_resourceCheckEmitters[i] = null;
		}
		_targetingEmitter = null;
		if (!s_partWeapons.TryGetValue(part, out List<Weapon> partWeapons) || !partWeapons.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with a part.");
		}
		OnRemovedFromPart4(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart4(Part part)
	{
	}

	/// <summary>
	/// Called when this component's part is about to be added to a ship.
	/// </summary>
	protected sealed override void OnPartAttaching(Ship ship)
	{
		if (Rules.AllowDirectControl && ship.Metadata.WeaponDirectControlBindings.TryGetValue((new PartSaveData(Part), Rules.ID), out var binding))
		{
			DirectControlBinding = binding;
		}
		((IWeaponManagerMembers)ship.Weapons).OnWeaponAdded(this);
		((ITargetManagerMembers)ExplicitTargets).OnPartAttaching(ship);
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		((ITargetManagerMembers)ExplicitTargets).OnPartAttached();
		OnPartAttached2();
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected virtual void OnPartAttached2()
	{
	}

	/// <summary>
	/// Called when this component's part has been detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetached(Ship ship)
	{
		((ITargetManagerMembers)ExplicitTargets).OnPartDetached(ship);
		((IWeaponManagerMembers)ship.Weapons).OnWeaponRemoved(this);
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		((IWeaponManagerMembers)Ship.Weapons).OnWeaponOperational(this);
		OnOperational2();
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected virtual void OnOperational2()
	{
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		((IWeaponManagerMembers)Ship.Weapons).OnWeaponNonOperational(this);
		IsToggleOn = false;
		OnNonOperational2();
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected virtual void OnNonOperational2()
	{
	}

	/// <summary>
	/// Performs the specified amount of reload.
	/// </summary>
	protected void IncrementalReload(Time deltaTime)
	{
		if (_reloadTimeRemaining > 0f)
		{
			_reloadTimeRemaining -= deltaTime;
		}
	}

	/// <summary>
	/// Returns whether this weapon wants to fire if it can.
	/// </summary>
	protected virtual bool WantsToFire(bool alreadyWantsToFire)
	{
		return IsAutoFiring;
	}

	/// <summary>
	/// Returns whether the specified world-relative firing segment intersects the part's physical rectangle, offset for the supplied aim location.
	/// This does not check for intervening ships or parts.
	/// </summary>
	protected bool HasSpecificPartInSights(Part part, Segment worldFireSegment, Vector2 worldAimLoc)
	{
		if (!part.IsAlive || !worldFireSegment.IsValid)
		{
			return false;
		}
		Vector2 offset = ((ITarget)part).DetWorldCenter - worldAimLoc;
		Segment offsetFireSegment = new Segment(worldFireSegment.Point1 + offset, worldFireSegment.Point2 + offset);
		Segment partRelFireSegment = part.Ship.DetTransformShapeFromWorld(offsetFireSegment);
		float dist = worldFireSegment.Point1.DistanceTo(in worldAimLoc);
		float skipDistance = Mathx.Abs(Ship.Physics.Body.AngularVelocity * dist * (float)Sim.FixedUpdater.Interval);
		Rect partRect = part.PhysicalRect;
		return Rect.CenteredOn(partRect.Center, Vector2.Max(partRect.Size + new Vector2(0.001f, 0.001f), new Vector2(skipDistance, skipDistance))).IntersectsWith(in partRelFireSegment);
	}

	/// <summary>
	/// Returns the Emitter that should be used for this weapon's targeting algorithms.
	/// </summary>
	protected IEmitter GetTargetingEmitter()
	{
		return _targetingEmitter;
	}

	/// <summary>
	/// A delegate that can be passed to a raycast call to ignore ships as appropriate.
	/// If checkForStructure is true, enemy structure is included regardless of the targeting rule.
	/// </summary>
	protected bool RaycastForTarget(Fixture f, Vector2 p, bool checkForStructure = false)
	{
		Ship shipTarget;
		if (f.Body.UserData is Ship ship)
		{
			shipTarget = null;
			if (Rules.IgnoreFriendlyShipLowLOSChecks && (f.CollisionCategories & Category.Cat4) != 0 && !ship.CanBeDamagedBy(Ship, _GetShipTarget(), HealthType.Structural))
			{
				return false;
			}
			if (Rules.IgnoreFriendlyShipHighLOSChecks && (f.CollisionCategories & Category.Cat5) != 0 && !ship.CanBeDamagedBy(Ship, _GetShipTarget(), HealthType.Structural))
			{
				return false;
			}
			if (ship.IsJunk)
			{
				if (!Rules.IgnoreJunkLOSChecks && ship.Rules.JunkBlocksWeaponLOS)
				{
					Ship? ship2 = _GetShipTarget();
					if (ship2 == null || !ship2.Rules.JunkBlocksWeaponLOS)
					{
						goto IL_00dd;
					}
				}
				if (ship != Ship && ship != _GetShipTarget())
				{
					return false;
				}
			}
			goto IL_00dd;
		}
		goto IL_0123;
		IL_00dd:
		if ((f.CollisionCategories & Category.Cat3) != 0)
		{
			if (!ship.CanBeDamagedBy(Ship, _GetShipTarget(), HealthType.Structural))
			{
				return !Rules.IgnoreFriendlyStructureLOSChecks;
			}
			if (!checkForStructure)
			{
				return Rules.AllowEnemyStructureAutoTargeting;
			}
			return true;
		}
		goto IL_0123;
		IL_0123:
		return true;
		Ship? _GetShipTarget()
		{
			return shipTarget ?? (shipTarget = GetShipTarget(checkRange: false, checkProhibited: true));
		}
	}
}
