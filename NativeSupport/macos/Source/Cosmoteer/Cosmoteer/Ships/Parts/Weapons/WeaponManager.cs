using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Manages the set of weapons on a single ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class WeaponManager : PermanentShipComponent, Weapon.IWeaponManagerMembers, Emitter.IWeaponManagerMembers, BeamEmitter.IWeaponManagerMembers, TargetManager.IWeaponManagerMembers, IEnumerable<Weapon>, IEnumerable
{
	/// <summary>
	/// Contains methods of Emitter that should only be called by WeaponManager.
	/// </summary>
	public interface IEmitterMembers
	{
		/// <summary>
		/// Called every tick to count down the fire delay and possible fire the shot.
		/// </summary>
		void DoDelayedFire();
	}

	/// <summary>
	/// Contains methods of BeamEmitter that should only be called by WeaponManager.
	/// </summary>
	public interface IBeamEmitterMembers
	{
		/// <summary>
		/// Called every tick to emit a continuous beam.
		/// </summary>
		void DoEmitBeam();
	}

	private readonly List<Weapon> _weapons = new List<Weapon>();

	private readonly List<Weapon> _operationalWeapons = new List<Weapon>();

	private readonly List<Weapon> _shipWideTargetableWeapons = new List<Weapon>();

	private readonly List<Emitter> _delayedEmitters = new List<Emitter>();

	private readonly List<BeamEmitter> _emittingBeams = new List<BeamEmitter>();

	private readonly List<Weapon> _weaponsWithDisplayedExplicitTargets = new List<Weapon>();

	private readonly CustomFixedUpdateProxy _fireWeaponsDelayedProxy;

	private readonly CustomFixedUpdateProxy _fireWeaponsAsyncStepProxy;

	private readonly CustomFixedUpdateProxy _fireWeaponsSyncStepProxy;

	private readonly CustomFixedUpdateProxy _emitBeamsProxy;

	private ulong _randSeed;

	private int _operationalSalvageWeapons;

	private bool _needsRefreshFireWeaponsEnabled;

	private bool _needsRefreshFireDelayedWeaponsEnabled;

	[Serialize(Alias = "NextGlobalTargetID", Optional = true, DefaultValue = 0)]
	private int _nextGlobalTargetID = int.MinValue;

	[Serialize(Alias = "NextLocalTargetID", Optional = true, DefaultValue = 0)]
	private int _nextLocalTargetID = int.MinValue;

	/// <summary>
	/// Gets the total number of weapons on the ship.
	/// </summary>
	public int Count => _weapons.Count;

	/// <summary>
	/// Gets or sets whether weapons will automatically rotate even if they don't have targets.
	/// </summary>
	public bool AutoRotate { get; set; }

	/// <summary>
	/// Gets the collection. of all weapons on the ship that are currently operational.
	/// </summary>
	public ReadOnlyCollection<Weapon> OperationalWeapons { get; }

	/// <summary>
	/// Gets the most recent time at which a weapon was fired.
	/// </summary>
	[Serialize(Optional = true)]
	public Time LastWeaponFireTime { get; private set; }

	/// <summary>
	/// Gets whether any of this ship's weapons have explicit targets.
	/// </summary>
	public bool HasExplicitTargetsDisplayed => _weaponsWithDisplayedExplicitTargets.Count > 0;

	/// <summary>
	/// Gets or sets the input state of the player's direct weapons control, or null if the player isn't directly controlling any weapons.
	/// </summary>
	public WeaponDirectControlInput? DirectControlInput { get; set; }

	/// <summary>
	/// Gets whether the ship currently has any operational weapons that can salvage.
	/// </summary>
	public bool HasOperationalSalvageWeapons => _operationalSalvageWeapons > 0;

	/// <summary>
	/// Gets whether this ship has any nearby enemies that weapons may want to fire on.
	/// </summary>
	public bool HasNearbyEnemy { get; private set; }

	/// <summary>
	/// Gets or sets whether all weapons fire should be suppressed.
	/// </summary>
	public bool SuppressAllWeapons { get; set; }

	/// <summary>
	/// Creates a new weapon manager component.
	/// </summary>
	public WeaponManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = 16;
		RefreshAimWeaponsEnabled();
		_fireWeaponsDelayedProxy = new CustomFixedUpdateProxy(-7, FireWeaponsDelayed, ship);
		ship.Components.Add(_fireWeaponsDelayedProxy);
		RefreshFireDelayedWeaponsEnabled();
		_fireWeaponsAsyncStepProxy = new CustomFixedUpdateProxy(-6, FireWeaponsAsyncStep, ship);
		ship.Components.Add(_fireWeaponsAsyncStepProxy);
		_fireWeaponsSyncStepProxy = new CustomFixedUpdateProxy(-5, FireWeaponsSyncStep, ship);
		ship.Components.Add(_fireWeaponsSyncStepProxy);
		RefreshFireWeaponsEnabled();
		_emitBeamsProxy = new CustomFixedUpdateProxy(-4, EmitBeams, ship);
		ship.Components.Add(_emitBeamsProxy);
		RefreshEmitBeamsEnabled();
		OperationalWeapons = _operationalWeapons.AsReadOnly();
		ship.Components.Add(this);
		ship.StructureContiguity.ShipSplit += OnShipSplit;
		ship.Metadata.PlayerIndexChanged += delegate
		{
			RefreshAimWeaponsEnabled();
			RefreshFireWeaponsEnabled();
		};
	}

	/// <summary>
	/// Generates the integrity hash for the ship's weapons.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_emitBeamsProxy.FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_fireWeaponsDelayedProxy.FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_fireWeaponsAsyncStepProxy.FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_weapons.Count.GetIntegrityHash(iHash);
		_operationalWeapons.Count.GetIntegrityHash(iHash);
		_shipWideTargetableWeapons.Count.GetIntegrityHash(iHash);
		for (int i = 0; i < _operationalWeapons.Count; i++)
		{
			_operationalWeapons[i].GetIntegrityHash(iHash);
		}
		for (int j = 0; j < _delayedEmitters.Count; j++)
		{
			_delayedEmitters[j].GetIntegrityHash(iHash);
		}
		_nextGlobalTargetID.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Reads the current state of this ship component from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Writes the current state of this ship component to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the weapons on the ship.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the weapons on the ship.
	/// </summary>
	public IEnumerator<Weapon> GetEnumerator()
	{
		return _weapons.GetEnumerator();
	}

	/// <summary>
	/// Returns the weapons that should be given ship-wide explicit targets when right-clicking on enemy parts without a specific part selected.
	/// </summary>
	/// <param name="confirmed">Whether to use confirmed or displayed targets for determine which weapons can be given ship-wide targets.</param>
	public IEnumerable<Weapon> GetShipWideTargetableWeapons(bool confirmed)
	{
		foreach (Weapon w in _shipWideTargetableWeapons)
		{
			ITarget target = ((!confirmed) ? w.ExplicitTargets.CurDisplayedTarget?.Target : w.ExplicitTargets.CurConfirmedTarget?.Target);
			if (w.Rules.IsShipWideExplicitTargetingSuppressed(Ship, target))
			{
				continue;
			}
			if (w.Rules.AllowShipWideExplicitTargetsToggle.HasValue)
			{
				IPartComponentToggle toggle = w.Part.GetComponent<IPartComponentToggle>(w.Rules.AllowShipWideExplicitTargetsToggle.Value);
				if (toggle.IsToggleOn)
				{
					yield return w;
				}
			}
			else
			{
				yield return w;
			}
		}
	}

	/// <summary>
	/// Adds targets and target lines for all operational weapons to the specified collections.
	/// </summary>
	/// <param name="isWholeShip">If true, the target info is being shown for the whole ship and not just for a selected part.</param>
	public void GetTargetInfo(Dictionary<TargetOverlayInfo, Time> targets, IDictionary<TargetLineOverlayInfo, Time> targetLines, bool isWholeShip, Predicate<Weapon>? condition = null)
	{
		if (targets == null)
		{
			throw new ArgumentNullException("targets");
		}
		if (targetLines == null)
		{
			throw new ArgumentNullException("targetLines");
		}
		for (int i = 0; i < _weaponsWithDisplayedExplicitTargets.Count; i++)
		{
			Weapon w = _weaponsWithDisplayedExplicitTargets[i];
			if (w.ExplicitTargets.Count > 0 && (condition == null || condition(w)))
			{
				w.ExplicitTargets.GetTargetInfo(targets, targetLines, isWholeShip);
			}
		}
	}

	/// <summary>
	/// Fills the specified dictionary with the weapons and their current confirmed targets.
	/// Weapons that do not have targets or are not targeting their own ship will not be added to the dictionary.
	/// </summary>
	/// <param name="confirmed">Whether to use confirmed or displayed targets.</param>
	public void GetSelfTargetMap(IDictionary<Weapon, Part> selfTargetMap, bool confirmed)
	{
		if (selfTargetMap == null)
		{
			throw new ArgumentNullException("selfTargetMap");
		}
		for (int i = 0; i < _weapons.Count; i++)
		{
			Weapon w = _weapons[i];
			ITarget target = ((!confirmed) ? w.ExplicitTargets.CurDisplayedTarget?.Target : w.ExplicitTargets.CurConfirmedTarget?.Target);
			if (target is Part part && part.Ship == Ship)
			{
				selfTargetMap.Add(w, part);
			}
		}
	}

	/// <summary>
	/// Instantly aims all weapons to face their targets.
	/// </summary>
	public void InstantAimAtTargets()
	{
		for (int i = 0; i < _weapons.Count; i++)
		{
			Weapon w = _weapons[i];
			w.InstantAimAtTarget();
		}
	}

	/// <summary>
	/// Should be called when a multiplayer game is resynced to copy any local data from the old WeaponManager as needed.
	/// </summary>
	public void OnResyncedFrom(WeaponManager from)
	{
		_nextLocalTargetID = from._nextLocalTargetID;
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for simulation-generated targets.
	/// Will be unique within all targets for this ship.
	/// </summary>
	public CommandID AllocGlobalTargetID()
	{
		return new CommandID(null, _nextGlobalTargetID++);
	}

	/// <summary>
	/// Allocates and returns a new CommandID that can be used for commands generated by the local player.
	/// Will be unique within all commands for this ship.
	/// </summary>
	public CommandID AllocLocalTargetID()
	{
		return new CommandID(Game?.NetManager.LocalPlayerID ?? default(MessengerID), _nextLocalTargetID++);
	}

	public float GetTotalFirePower()
	{
		using (TempReversibleDictionary<Weapon, Part> selfTargetMap = TempReversibleDictionary<Weapon, Part>.Alloc())
		{
			using TempDictionary<Weapon, float> cache = TempDictionary<Weapon, float>.Alloc();
			GetSelfTargetMap(selfTargetMap, confirmed: true);
			using TempList<Weapon> weapons = TempList<Weapon>.Alloc(_weapons);
			using TempList<float> weaponFirepowers = TempList<float>.Alloc();
			using TempWrapper<(TempReversibleDictionary<Weapon, Part>, TempDictionary<Weapon, float>, TempList<Weapon>, TempList<float>)> data = TempWrapper<(TempReversibleDictionary<Weapon, Part>, TempDictionary<Weapon, float>, TempList<Weapon>, TempList<float>)>.Alloc((selfTargetMap, cache, weapons, weaponFirepowers));
			if (FastParallel.IsRunning)
			{
				FastParallel.For(0, weapons.Count, (int from, int to, object? obj) =>
				{
					(TempReversibleDictionary<Weapon, Part>, TempDictionary<Weapon, float>, TempList<Weapon>, TempList<float>) value = ((TempWrapper<(TempReversibleDictionary<Weapon, Part>, TempDictionary<Weapon, float>, TempList<Weapon>, TempList<float>)>)obj).Value;
					TempReversibleDictionary<Weapon, Part> item = value.Item1;
					TempDictionary<Weapon, float> item2 = value.Item2;
					TempList<Weapon> item3 = value.Item3;
					TempList<float> item4 = value.Item4;
					for (int j = from; j < to; j++)
					{
						Weapon weapon2 = item3[j];
						if (_ShouldAddWeaponFirepower(item, weapon2))
						{
							float aIFirepowerRating = weapon2.GetAIFirepowerRating(item, item2);
							lock (item4)
							{
								item4.Add(aIFirepowerRating);
							}
						}
					}
				}, data, copyStackData: false, null, "GetTotalFirePower");
			}
			else
			{
				for (int i = 0; i < weapons.Count; i++)
				{
					Weapon weapon = weapons[i];
					if (_ShouldAddWeaponFirepower(selfTargetMap, weapon))
					{
						float firepower = weapon.GetAIFirepowerRating(selfTargetMap, cache);
						weaponFirepowers.Add(firepower);
					}
				}
			}
			weaponFirepowers.Sort();
			float totalFirepower = 0f;
			for (int i2 = 0; i2 < weaponFirepowers.Count; i2++)
			{
				totalFirepower += weaponFirepowers[i2];
			}
			return totalFirepower;
		}
		static bool _ShouldAddWeaponFirepower(TempReversibleDictionary<Weapon, Part> tempReversibleDictionary, Weapon weapon2)
		{
			if (weapon2.Rules.IncludeInFirepowerEstimation)
			{
				return !tempReversibleDictionary.ContainsKey(weapon2);
			}
			return false;
		}
	}

	/// <summary>
	/// Removes all weapon targets that are aimed at the specified ship.
	/// </summary>
	public void ClearAllWeaponTargetsAtPlayerIndex(int playerIndex)
	{
		foreach (Weapon weapon in _weapons)
		{
			weapon.ExplicitTargets.RemoveAllTargetsAimedAtPlayerIndex(playerIndex);
			if (weapon is TurretWeapon { Target: not null } turretWeapon)
			{
				Ship? ship = turretWeapon.Target.Ship;
				if (ship != null && ship.Metadata.PlayerIndex == playerIndex)
				{
					turretWeapon.ClearTarget();
				}
			}
		}
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it is added to a ship.
	/// </summary>
	void Weapon.IWeaponManagerMembers.OnWeaponAdded(Weapon weapon)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		_weapons.Add(weapon);
		if (weapon.Rules.CanBeGivenExplicitTarget && weapon.Rules.AllowShipWideExplicitTargets)
		{
			_shipWideTargetableWeapons.Add(weapon);
		}
		RefreshAimWeaponsEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it is removed from a ship.
	/// </summary>
	void Weapon.IWeaponManagerMembers.OnWeaponRemoved(Weapon weapon)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		if (weapon.Rules.CanBeGivenExplicitTarget && weapon.Rules.AllowShipWideExplicitTargets)
		{
			_shipWideTargetableWeapons.Remove(weapon);
		}
		_weapons.Remove(weapon);
		RefreshAimWeaponsEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it becomes operational.
	/// </summary>
	void Weapon.IWeaponManagerMembers.OnWeaponOperational(Weapon weapon)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		_operationalWeapons.Add(weapon);
		RefreshFireWeaponsEnabled();
		if (weapon.Rules.CanSalvage)
		{
			_operationalSalvageWeapons++;
		}
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it becomes non-operational.
	/// </summary>
	void Weapon.IWeaponManagerMembers.OnWeaponNonOperational(Weapon weapon)
	{
		if (weapon == null)
		{
			throw new ArgumentNullException("weapon");
		}
		_operationalWeapons.Remove(weapon);
		RefreshFireWeaponsEnabled();
		if (weapon.Rules.CanSalvage)
		{
			_operationalSalvageWeapons--;
		}
	}

	/// <summary>
	/// Should be called ONLY BY AN EMITTER when its firing has been delayed.
	/// </summary>
	void Emitter.IWeaponManagerMembers.AddFireDelayedEmitter(Emitter emitter)
	{
		if (emitter == null)
		{
			throw new ArgumentNullException("emitter");
		}
		_delayedEmitters.Add(emitter);
		RefreshFireDelayedWeaponsEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY AN EMITTER when its firing is no longer delayed.
	/// </summary>
	void Emitter.IWeaponManagerMembers.RemoveFireDelayedEmitter(Emitter emitter)
	{
		if (emitter == null)
		{
			throw new ArgumentNullException("emitter");
		}
		_delayedEmitters.Remove(emitter);
		RefreshFireDelayedWeaponsEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY AN EMITTER when it fires.
	/// </summary>
	void Emitter.IWeaponManagerMembers.OnEmitterFired(Emitter emitter)
	{
		LastWeaponFireTime = Sim.LogicalTime;
	}

	/// <summary>
	/// Should be called ONLY BY A BEAM EMITTER when it is emitting a continuous beam.
	/// </summary>
	void BeamEmitter.IWeaponManagerMembers.AddEmittingBeam(BeamEmitter beamEmitter)
	{
		_emittingBeams.Add(beamEmitter);
		RefreshEmitBeamsEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY A BEAM EMITTER when it is no longer emitting a continuous beam.
	/// </summary>
	void BeamEmitter.IWeaponManagerMembers.RemoveEmittingBeam(BeamEmitter beamEmitter)
	{
		_emittingBeams.Remove(beamEmitter);
		RefreshEmitBeamsEnabled();
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when a target is about to be inserted, either displayed or confirmed.
	/// </summary>
	void TargetManager.IWeaponManagerMembers.OnWeaponTargetInserting(WeaponTarget target)
	{
		if (target.UniqueID.PlayerID.HasValue)
		{
			_nextLocalTargetID = Mathx.Max(_nextLocalTargetID, target.UniqueID.SequenceNum + 1);
		}
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it gains an explicit target.
	/// </summary>
	void TargetManager.IWeaponManagerMembers.OnWeaponGainedExplicitTargetDisplayed(Weapon w)
	{
		_weaponsWithDisplayedExplicitTargets.Add(w);
	}

	/// <summary>
	/// Should be called ONLY BY A WEAPON when it no longer has any explicit targets.
	/// </summary>
	void TargetManager.IWeaponManagerMembers.OnWeaponLostExplicitTargetDisplayed(Weapon w)
	{
		bool removed = _weaponsWithDisplayedExplicitTargets.Remove(w);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		for (int i = 0; i < _weapons.Count; i++)
		{
			Weapon w = _weapons[i];
			w.ExplicitTargets.CullInvalid();
		}
		if (!SuppressAllWeapons && _operationalWeapons.Count > 0)
		{
			_randSeed = Rand.UInt64();
			FastParallel.For(0, _operationalWeapons.Count, (int start, int end, object? data) =>
			{
				((WeaponManager)data).AdjustAimAsyncStep(start, end);
			}, this, copyStackData: false, null, "FixedUpdate");
			for (int i2 = 0; i2 < _operationalWeapons.Count; i2++)
			{
				_operationalWeapons[i2].AdjustAimSyncStep();
			}
		}
	}

	/// <summary>
	/// Adjusts the aim of the specified weapon.
	/// </summary>
	private void AdjustAimAsyncStep(int startIndex, int endIndex)
	{
		for (int i = startIndex; i < endIndex; i++)
		{
			_operationalWeapons[i].AdjustAimAsyncStep(Sim.FixedUpdater.Interval, _randSeed);
		}
	}

	/// <summary>
	/// Attempts to fire all of the operational weapons.
	/// </summary>
	private void FireWeaponsDelayed(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (SuppressAllWeapons || _delayedEmitters.Count <= 0)
		{
			return;
		}
		using TempList<Emitter> emitters = TempList<Emitter>.Alloc();
		emitters.AddRange(_delayedEmitters);
		for (int i = 0; i < emitters.Count; i++)
		{
			Emitter e = emitters[i];
			if (e.IsOperational)
			{
				((IEmitterMembers)e).DoDelayedFire();
			}
		}
	}

	/// <summary>
	/// Attempts to fire all of the operational weapons.
	/// </summary>
	private void FireWeaponsAsyncStep(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (SuppressAllWeapons)
		{
			HasNearbyEnemy = false;
			return;
		}
		Circle enemySearch = new Circle(Ship.DetWorldCenter, Ship.WorldBoundingRadius + Ship.Rules.WeaponActivationEnemyCheckRadius);
		HasNearbyEnemy = Sim.Ships.DetHasIntersectingWith(enemySearch, approximate: true, false, (Ship s) => s.CanBeAttackedBy(Ship) && s.IsEnemiesWith(Ship) && s.IsWithinSightOfTeam(Ship.Metadata.Team));
		if (_operationalWeapons.Count > 0)
		{
			FastParallel.For(0, _operationalWeapons.Count, (int start, int end, object? data) =>
			{
				((WeaponManager)data).TryFireAsyncStep(start, end);
			}, this, copyStackData: false, null, "FireWeaponsAsyncStep");
		}
	}

	/// <summary>
	/// Attempts to fire all of the operational weapons.
	/// </summary>
	private void FireWeaponsSyncStep(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (SuppressAllWeapons || _operationalWeapons.Count <= 0)
		{
			return;
		}
		using TempList<Weapon> opWeaps = TempList<Weapon>.Alloc();
		opWeaps.AddRange(_operationalWeapons);
		for (int i = 0; i < opWeaps.Count; i++)
		{
			Weapon w = opWeaps[i];
			if (w.IsOperational)
			{
				w.TryFireSyncStep(fixedUpdater);
			}
		}
	}

	/// <summary>
	/// Emits beams from all firing beam emitters.
	/// </summary>
	private void EmitBeams(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (SuppressAllWeapons || _emittingBeams.Count <= 0)
		{
			return;
		}
		using TempList<BeamEmitter> emitters = TempList<BeamEmitter>.Alloc();
		emitters.AddRange(_emittingBeams);
		for (int i = 0; i < emitters.Count; i++)
		{
			((IBeamEmitterMembers)emitters[i]).DoEmitBeam();
		}
	}

	/// <summary>
	/// Calls TryFireAsyncStep() for the specified weapon.
	/// </summary>
	private void TryFireAsyncStep(int startIndex, int endIndex)
	{
		for (int i = startIndex; i < endIndex; i++)
		{
			_operationalWeapons[i].TryFireAsyncStep();
		}
	}

	/// <summary>
	/// Called when the ship splits into another ship.
	/// </summary>
	private void OnShipSplit(Ship oldShip, Ship newShip)
	{
		newShip.Weapons._nextGlobalTargetID = _nextGlobalTargetID;
		newShip.Weapons._nextLocalTargetID = _nextLocalTargetID;
	}

	/// <summary>
	/// Refreshes whether weapon aiming is enabled or disabled.
	/// </summary>
	private void RefreshAimWeaponsEnabled()
	{
		FixedUpdatingEnabled = _weapons.Count > 0 && !Ship.IsJunk;
	}

	/// <summary>
	/// Refreshes whether weapon firing is enabled or disabled.
	/// </summary>
	private void RefreshFireWeaponsEnabled()
	{
		if (Sim == null)
		{
			_Refresh();
		}
		else if (!_needsRefreshFireWeaponsEnabled)
		{
			_needsRefreshFireWeaponsEnabled = true;
			Sim.EnqueueDeterministic(Ship.UniqueID, _Refresh);
		}
		void _Refresh()
		{
			bool enabled = _operationalWeapons.Count > 0 && !Ship.IsJunk;
			_fireWeaponsAsyncStepProxy.FixedUpdatingEnabled = enabled;
			_fireWeaponsSyncStepProxy.FixedUpdatingEnabled = enabled;
			if (!enabled)
			{
				HasNearbyEnemy = false;
			}
			_needsRefreshFireWeaponsEnabled = false;
		}
	}

	/// <summary>
	/// Refreshes whether weapon firing is enabled or disabled.
	/// </summary>
	private void RefreshFireDelayedWeaponsEnabled()
	{
		if (Sim == null)
		{
			_Refresh();
		}
		else if (!_needsRefreshFireDelayedWeaponsEnabled)
		{
			_needsRefreshFireDelayedWeaponsEnabled = true;
			Sim.EnqueueDeterministic(Ship.UniqueID, _Refresh);
		}
		void _Refresh()
		{
			_fireWeaponsDelayedProxy.FixedUpdatingEnabled = _delayedEmitters.Count > 0;
			_needsRefreshFireDelayedWeaponsEnabled = false;
		}
	}

	/// <summary>
	/// Refreshes whether beam emission is enabled or disabled.
	/// </summary>
	private void RefreshEmitBeamsEnabled()
	{
		_emitBeamsProxy.FixedUpdatingEnabled = _emittingBeams.Count > 0;
	}
}
