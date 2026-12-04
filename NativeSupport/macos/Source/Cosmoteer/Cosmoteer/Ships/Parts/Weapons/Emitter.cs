using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui.Quick;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// The base class for emitters that attach to weapons.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class Emitter : OperationalChainablePartComponent, IEmitter, IPartComponentTrigger, IComponentTriggerProvider, WeaponManager.IEmitterMembers
{
	/// <summary>
	/// Contains methods of WeaponManager that should only be called by Emitter.
	/// </summary>
	public interface IWeaponManagerMembers
	{
		/// <summary>
		/// Should be called ONLY BY AN EMITTER when its firing has been delayed.
		/// </summary>
		void AddFireDelayedEmitter(Emitter emitter);

		/// <summary>
		/// Should be called ONLY BY AN EMITTER when its firing is no longer delayed.
		/// </summary>
		void RemoveFireDelayedEmitter(Emitter emitter);

		/// <summary>
		/// Should be called ONLY BY AN EMITTER when it fires.
		/// </summary>
		void OnEmitterFired(Emitter emitter);
	}

	private IComponentTriggerProvider? _fireTrigger;

	private Weapon? _getTargetFrom;

	private readonly IResourceStorage?[] _resourceStorages;

	private IPartComponentTime? _dynamicDelayPredictor;

	private IPartComponentValue? _resourceScaleFactor;

	[Serialize(Optional = true)]
	private Time? _fireDelayRemaining;

	[Serialize(Optional = true)]
	private float _deltaTimeOffset;

	[Serialize(Optional = true)]
	private int _burstRemaining;

	[Serialize(Optional = true)]
	private int _totalBurst;

	/// <summary>
	/// Gets the rules for this Emitter.
	/// </summary>
	public new EmitterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<EmitterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	protected float DeltaTimeOffset => _deltaTimeOffset;

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Initializes a new Emitter.
	/// </summary>
	protected Emitter(EmitterRules rules)
		: base(rules)
	{
		_resourceStorages = new IResourceStorage[rules.ResourceUsage.Count];
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_fireDelayRemaining?.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this emitter has the resources it needs to shoot.
	/// </summary>
	public bool HasResources(bool useAnticipated, IDictionary<IResourceStorage, int>? usedResources = null)
	{
		float resourceFactor = GetResourceUsageFactor();
		for (int i = 0; i < _resourceStorages.Length; i++)
		{
			IResourceStorage storage = _resourceStorages[i];
			int curResources = (useAnticipated ? storage.AnticipatedResources : storage.ResourcesReadyToUse);
			int alreadyUsed = 0;
			if (usedResources != null && usedResources.TryGetValue(storage, out alreadyUsed))
			{
				curResources -= alreadyUsed;
			}
			int needed = Rules.ResourceUsage[i].MinResourcesUsed?.GetValue(Part, 1f) ?? ((int)Mathx.Ceiling((float)Rules.ResourceUsage[i].ResourcesUsed.GetValue(Part, 1f) * resourceFactor));
			if (curResources < needed)
			{
				return false;
			}
			if (usedResources != null)
			{
				usedResources[storage] = alreadyUsed + needed;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the world-relative location at which the shot will be spawned.
	/// </summary>
	public Vector2 GetWorldSpawnLoc()
	{
		return DetWorldLocation;
	}

	/// <summary>
	/// Returns the world-relative rotation at which the shot will be spawned.
	/// </summary>
	public Direction GetWorldSpawnDir()
	{
		return DetWorldDirection;
	}

	/// <summary>
	/// Returns the ship-relative location at which the shot will be spawned.
	/// </summary>
	Vector2 IEmitter.GetLocalSpawnLoc()
	{
		return ShipLocation;
	}

	/// <summary>
	/// Returns the ship-relative rotation at which the shot will be spawned.
	/// </summary>
	Direction IEmitter.GetLocalSpawnDir()
	{
		return ShipDirection;
	}

	/// <summary>
	/// Returns the effective delay between when the emitter is triggered and the shot is actually spawned.
	/// </summary>
	public virtual Time GetFireDelay()
	{
		return Rules.FireDelay.GetValue(Part, 1f) + (_dynamicDelayPredictor?.Time ?? Time.Zero);
	}

	/// <summary>
	/// Attempts to calculate the location at which the weapon should aim in order to hit the target.
	/// </summary>
	/// <returns>True if the weapon can hit the target, otherwise false.</returns>
	public abstract bool TryGetAimLocation(ITarget target, bool considerDelay, out Vector2 aimLoc);

	/// <summary>
	/// Returns the standard maximum effective range of the emitted armament, which may not be the current range.
	/// </summary>
	public float GetStandardRange()
	{
		return Rules.GetRange<IStatusLocationInfo>(ValueModificationData.Create(Part?.Buffs, Part?.Statuses, null, 1f));
	}

	/// <summary>
	/// Returns the standard ideal effective range of the emitted armament given the specified radius of its target,
	/// which may not be the current range.
	/// </summary>
	public float GetStandardIdealRange(float targetRadius)
	{
		return Rules.GetIdealRange<IStatusLocationInfo>(targetRadius, ValueModificationData.Create(Part?.Buffs, Part?.Statuses, null, 1f));
	}

	/// <summary>
	/// Returns the current maximum effective range of the emitted armament.
	/// </summary>
	public virtual float GetCurrentRange()
	{
		return GetStandardRange();
	}

	/// <summary>
	/// Returns the currently active stretch range, or null if no stretch is active.
	/// </summary>
	public virtual float? GetStretchRange()
	{
		return null;
	}

	/// <summary>
	/// Returns the current ideal effective range of the emitted armament given the specified radius of its target.
	/// </summary>
	public virtual float GetCurrentIdealRange(float targetRadius)
	{
		return GetStandardIdealRange(targetRadius);
	}

	/// <summary>
	/// Returns the radius of the emitted object, or null if it has no size or is unknown.
	/// </summary>
	public virtual float? GetEmittedRadius()
	{
		return null;
	}

	/// <summary>
	/// Returns whether <see cref="M:Cosmoteer.Ships.Parts.Weapons.Emitter.TryGetAimLocation(Cosmoteer.Simulation.ITarget,System.Boolean,Halfling.Geometry.Vector2@)" /> leads the target to compensate for travel time, rather than always returning the target's center.
	/// </summary>
	public abstract bool AimLocationLeadsTarget();

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_resourceScaleFactor, "ResourceScaleFactor");
		for (int i = 0; i < _resourceStorages.Length; i++)
		{
			PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_resourceStorages[i], $"#{i}");
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		if (Rules.FireTrigger != null)
		{
			_fireTrigger = Rules.FireTrigger.Get(part);
			_fireTrigger.Triggered += OnFireTriggered;
		}
		if (Rules.GetTargetFrom.HasValue)
		{
			_getTargetFrom = part.GetComponent<Weapon>(Rules.GetTargetFrom.Value);
		}
		for (int i = 0; i < _resourceStorages.Length; i++)
		{
			_resourceStorages[i] = part.GetComponent<IResourceStorage>(Rules.ResourceUsage[i].ResourceStorage);
		}
		if (Rules.DynamicDelayPredictor.HasValue)
		{
			_dynamicDelayPredictor = part.GetComponent<IPartComponentTime>(Rules.DynamicDelayPredictor.Value);
		}
		if (Rules.ResourceScaleFactor.HasValue)
		{
			_resourceScaleFactor = part.GetComponent<IPartComponentValue>(Rules.ResourceScaleFactor.Value);
		}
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
		if (_fireTrigger != null)
		{
			_fireTrigger.Triggered -= OnFireTriggered;
			_fireTrigger = null;
		}
		_getTargetFrom = null;
		for (int i = 0; i < _resourceStorages.Length; i++)
		{
			_resourceStorages[i] = null;
		}
		_dynamicDelayPredictor = null;
		_resourceScaleFactor = null;
		OnRemovedFromPart4(part);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected virtual void OnRemovedFromPart4(Part part)
	{
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		if (_fireDelayRemaining.HasValue)
		{
			((IWeaponManagerMembers)Ship.Weapons).AddFireDelayedEmitter(this);
		}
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
		_burstRemaining = 0;
		if (_fireDelayRemaining.HasValue)
		{
			_fireDelayRemaining = null;
			((IWeaponManagerMembers)Ship.Weapons).RemoveFireDelayedEmitter(this);
		}
		OnNonOperational2();
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected virtual void OnNonOperational2()
	{
	}

	/// <summary>
	/// Called when this emitter should fire.
	/// </summary>
	private void OnFireTriggered(object? sender, TriggerEventArgs e)
	{
		if (!IsOperational || _burstRemaining > 0)
		{
			return;
		}
		Time delay = Rules.FireDelay.GetValue(Part, 1f);
		if (delay <= Time.Zero)
		{
			_deltaTimeOffset = e.Value;
			_burstRemaining = 0;
			Fire();
			if (_burstRemaining > 0)
			{
				((IWeaponManagerMembers)Ship.Weapons).AddFireDelayedEmitter(this);
			}
		}
		else if (!_fireDelayRemaining.HasValue)
		{
			_fireDelayRemaining = delay;
			_deltaTimeOffset = e.Value;
			_burstRemaining = 0;
			((IWeaponManagerMembers)Ship.Weapons).AddFireDelayedEmitter(this);
		}
	}

	/// <summary>
	/// Called every tick to count down the fire delay and possibly fire the shot.
	/// </summary>
	void WeaponManager.IEmitterMembers.DoDelayedFire()
	{
		_fireDelayRemaining = _fireDelayRemaining.Value - Sim.FixedUpdater.Interval;
		if (!(_fireDelayRemaining.Value <= 0f))
		{
			return;
		}
		Fire();
		if (_burstRemaining <= 0)
		{
			_fireDelayRemaining = null;
			if (IsOperational)
			{
				((IWeaponManagerMembers)Ship.Weapons).RemoveFireDelayedEmitter(this);
			}
		}
	}

	/// <summary>
	/// Fires the shot.
	/// </summary>
	private void Fire()
	{
		Ship ship = Ship;
		do
		{
			bool isInitial = _burstRemaining <= 0;
			if (HasResources(useAnticipated: false) && IsOperational)
			{
				if (isInitial)
				{
					int minBurst = Rules.Burst.Min.GetValue(Part, 1f);
					int maxBurst = Rules.Burst.Max.GetValue(Part, 1f);
					if (maxBurst <= minBurst)
					{
						_burstRemaining = minBurst;
					}
					else
					{
						_burstRemaining = Rand.Int32(minBurst, maxBurst);
					}
					_totalBurst = _burstRemaining;
				}
				_burstRemaining--;
				float burstProgress = ((_totalBurst > 1) ? ((float)(_totalBurst - 1 - _burstRemaining) / (float)(_totalBurst - 1)) : 0.5f);
				Emit(burstProgress);
				if (_burstRemaining > 0)
				{
					Time delay = Rules.BurstDelay.GetValue(Part, 1f);
					_fireDelayRemaining = ((delay > 0f) ? new Time?(delay) : ((Time?)null));
				}
				if (Rules.RevealsShip)
				{
					((IWeaponManagerMembers)ship.Weapons).OnEmitterFired(this);
				}
				Vector2 recoilImpulse = -Vector2.FromAngle(DetWorldDirection) * Rules.Recoil.GetValue(Part, 1f);
				Vector2 recoilLoc = DetWorldLocation;
				if (Rules.UseResourcePerShotInBurst || _burstRemaining == 0)
				{
					using TempArray<IResourceStorage> storages = TempArray<IResourceStorage>.AllocExact(_resourceStorages);
					float resourceFactor = GetResourceUsageFactor();
					for (int i = 0; i < _resourceStorages.Length; i++)
					{
						int resourcesUsed = (int)Mathx.Ceiling((float)Rules.ResourceUsage[i].ResourcesUsed.GetValue(Part, 1f) * resourceFactor);
						if (resourcesUsed > 0)
						{
							storages.Array[i].AddResources(-resourcesUsed);
						}
					}
				}
				Triggered?.Invoke(this, burstProgress);
				ship.Physics.Body.ApplyLinearImpulse(recoilImpulse, recoilLoc);
			}
			else
			{
				_burstRemaining = 0;
				_fireDelayRemaining = null;
			}
		}
		while (_burstRemaining > 0 && !_fireDelayRemaining.HasValue);
	}

	/// <summary>
	/// Emits an armament.
	/// </summary>
	protected abstract void Emit(float burstProgress);

	/// <summary>
	/// Returns the target of the emitted shot.
	/// </summary>
	/// <param name="checkProhibited">Whether to return null if the target is prohibited.</param>
	/// <param name="checkArc">Whether to return null if the target is outside the weapon's valid arc.</param>
	protected ITarget? GetFireTarget(bool checkProhibited, bool checkArc = false)
	{
		return _getTargetFrom?.GetFireTarget(checkRange: true, checkArc, checkProhibited, includeExplicitTarget: true);
	}

	/// <summary>
	/// Returns the ship being targeted, if any.
	/// </summary>
	protected Ship? GetShipTarget(bool checkProhibited)
	{
		return _getTargetFrom?.GetShipTarget(checkRange: true, checkProhibited);
	}

	/// <summary>
	/// Returns whether this emitter has permission to fire.
	/// </summary>
	protected bool HasPermissionToFire()
	{
		return _getTargetFrom?.HasPermissionToFire() ?? false;
	}

	/// <summary>
	/// Returns whether this emitter is considered to be under direct control.
	/// </summary>
	/// <returns></returns>
	protected bool IsUnderDirectControl()
	{
		return _getTargetFrom?.IsUnderDirectControl ?? false;
	}

	/// <summary>
	/// Returns whether this emitter should fire while under direct control.
	/// </summary>
	/// <returns></returns>
	protected bool DirectControlWantsToFire()
	{
		if (_getTargetFrom != null)
		{
			if (!_getTargetFrom.IsDirectControlBindingPressed)
			{
				return _getTargetFrom.IsAutoFiring;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns a multiplier applied to all resource usage by this emitter.
	/// </summary>
	protected virtual float GetResourceUsageFactor()
	{
		return _resourceScaleFactor?.Value ?? 1f;
	}
}
