using System;
using System.Collections.Generic;
using System.Numerics;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Stores and manages all of the parts on a single ship.
/// </summary>
internal class PartsManager : CommonBasePartsManager<Part>
{
	/// <summary>
	/// Species what action should be taken on crew present on a part being removed.
	/// </summary>
	public enum CrewAction
	{
		/// <summary>
		/// No action should be taken.
		/// </summary>
		None,
		/// <summary>
		/// The crew should be deleted without any effects.
		/// </summary>
		Delete,
		/// <summary>
		/// The crew should be killed (deleted with effects).
		/// </summary>
		Kill,
		/// <summary>
		/// The crew should be reset back to their quarters. If they have no quarters, they will be deleted.
		/// </summary>
		Reset,
		/// <summary>
		/// The crew should be ejected into space, converting to SpaceCrew.
		/// </summary>
		Eject,
		/// <summary>
		/// The crew should be ejected into space with a chance of killing them.
		/// </summary>
		EjectWithKillChance
	}

	/// <summary>
	/// Stores a list of callbacks that should be invoked during a specific Update bucket.
	/// </summary>
	private class UpdateCallbacks : SceneComponent
	{
		/// <summary>
		/// Gets a modifiable list of callbacks that should be invoked every update.
		/// </summary>
		public List<UpdateCallback> Callbacks { get; } = new List<UpdateCallback>();

		/// <summary>
		/// Creates a new UpdateCallbacks object for the specified bucket.
		/// </summary>
		public UpdateCallbacks(int bucket)
		{
			UpdateBucket = bucket;
		}

		/// <summary>
		/// Updates this component's logic. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's Updateables collection.
		/// </summary>
		protected override void Update(SceneRoot root)
		{
			using TempList<UpdateCallback> copy = TempList<UpdateCallback>.Alloc(Callbacks);
			for (int i = 0; i < copy.Count; i++)
			{
				copy[i](root);
			}
		}
	}

	/// <summary>
	/// Stores a list of callbacks that should be invoked during a specific FixedUpdate bucket.
	/// </summary>
	private class FixedUpdateCallbacks : SceneComponent
	{
		/// <summary>
		/// Gets a modifiable list of callbacks that should be invoked every fixed update.
		/// </summary>
		public List<FixedUpdateCallback> Callbacks { get; } = new List<FixedUpdateCallback>();

		/// <summary>
		/// Creates a new FixedUpdateCallbacks object for the specified bucket.
		/// </summary>
		public FixedUpdateCallbacks(int bucket)
		{
			FixedUpdateBucket = bucket;
		}

		/// <summary>
		/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's FixedUpdateables collection.
		/// </summary>
		protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			using TempList<FixedUpdateCallback> copy = TempList<FixedUpdateCallback>.Alloc(Callbacks);
			for (int i = 0; i < copy.Count; i++)
			{
				copy[i](fixedUpdater, root);
			}
		}
	}

	private readonly HashSet<Part> _unmatchedParts = new HashSet<Part>();

	private readonly Dictionary<BuffType, BuffManager> _buffManagers = new Dictionary<BuffType, BuffManager>();

	private readonly Dictionary<IntVector2, Action<Part>> _cellAddHandlers = new Dictionary<IntVector2, Action<Part>>();

	private readonly Dictionary<IntVector2, Action<Part>> _cellRemovingHandlers = new Dictionary<IntVector2, Action<Part>>();

	private readonly SortedDictionary<int, UpdateCallbacks> _updateCallbacks = new SortedDictionary<int, UpdateCallbacks>();

	private readonly SortedDictionary<int, FixedUpdateCallbacks> _fixedUpdateCallbacks = new SortedDictionary<int, FixedUpdateCallbacks>();

	private readonly RepairablePartsTracker _repairableParts;

	public IRepairablePartsTracker RepairableParts => _repairableParts;

	/// <summary>
	/// Gets all of the physical parts that do not have matching blueprint parts.
	/// </summary>
	public IReadOnlySet<Part> UnmatchedParts => _unmatchedParts;

	/// <summary>
	/// Gets whether the ship's physical parts and blueprint parts are of an identical configuration.
	/// </summary>
	public bool MatchesBlueprints
	{
		get
		{
			if (_unmatchedParts.Count == 0)
			{
				return Ship.BlueprintParts.UnmatchedParts.Count == 0;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the number of parts on the ship with "operational" health type.
	/// </summary>
	public int OperationalCount { get; private set; }

	/// <summary>
	/// Gets the number of parts on the ship with "structural" health type.
	/// </summary>
	public int StructuralCount { get; private set; }

	/// <summary>
	/// Creates a new parts manager component.
	/// </summary>
	public PartsManager(Ship ship)
		: base(ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		_repairableParts = new RepairablePartsTracker(this);
		ship.ComponentsCreated += OnShipComponentsCreated;
		PartAdded += OnPhysicalPartAdded;
		PartRemoved += OnPhysicalPartRemoved;
	}

	/// <summary>
	/// Generates the integrity hash for the ship's parts.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		Count.GetIntegrityHash(iHash);
		BoundingCircle?.Center.GetIntegrityHash(iHash);
		BoundingCircle?.Radius.GetIntegrityHash(iHash);
		Mass.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes the current state of the ship's parts to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("Parts", new List<Part>(this));
	}

	/// <summary>
	/// Reads the current state of the ship's parts from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		Part[] parts = reader.ReadFromPath<Part[]>("Parts");
		Array.Sort(parts, CommonBasePartsManager<Part>.CompareParts);
		Part[] array = parts;
		foreach (Part part in array)
		{
			if (part != null && !HasPartAt(part.Rect))
			{
				AddPart(part);
			}
		}
	}

	/// <summary>
	/// Creates and adds a new part at the specified location and rotation.
	/// </summary>
	public Part CreatePart(PartRules rules, IntVector2 loc, int rot, bool flipX, bool spawnedFromDestroyed = false, bool builtByPlayer = false, bool defaultToMinHealth = false, bool underConstruction = false)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		PartFlags flags = PartFlags.None;
		if (spawnedFromDestroyed)
		{
			flags |= PartFlags.SpawnedFromDestroyed;
		}
		if (builtByPlayer)
		{
			flags |= PartFlags.BuiltByPlayer;
		}
		if (underConstruction)
		{
			flags |= PartFlags.UnderConstruction;
		}
		Part part = new Part(rules, loc, rot, flipX, flags, defaultToMinHealth);
		AddPart(part);
		return part;
	}

	/// <summary>
	/// Clears the <see cref="F:Cosmoteer.Ships.Parts.PartFlags.SpawnedFromDestroyed" /> flag from the specified part, if set,
	/// so that it is treated as a normal part for the purposes of repairs and refunds.
	/// </summary>
	public void ClearSpawnedFromDestroyed(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if ((part.Flags & PartFlags.SpawnedFromDestroyed) != PartFlags.None)
		{
			part.Flags &= ~PartFlags.SpawnedFromDestroyed;
			if (part.Ship == Ship)
			{
				_repairableParts.OnPartSpawnedFromDestroyedCleared(part);
			}
		}
	}

	/// <summary>
	/// Adds the specified part to the ship.
	/// </summary>
	public void AddPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Ship.PartNetworks.BeginBatchOperation();
		AddPart(part, () =>
		{
			_repairableParts.OnPartAddedBeforeEvents(part);
			part.Destroyed += OnPartDestroyed;
		});
		Ship.PartNetworks.EndBatchOperation();
		switch (part.Rules.HealthType)
		{
		case HealthType.Operational:
			OperationalCount++;
			break;
		case HealthType.Structural:
			StructuralCount++;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		Body body = Ship.Physics.Body;
		if (body != null)
		{
			body.Awake = true;
		}
		using TempList<ShipCrew> crews = TempList<ShipCrew>.Alloc();
		crews.AddRange(Ship.Crew.GetCrewAt(part.Rect));
		for (int i = 0; i < crews.Count; i++)
		{
			crews[i].UpdateCurrentPart();
		}
		IntRect r = part.Rect;
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				IntVector2 cell = new IntVector2(x, y);
				if (_cellAddHandlers.TryGetValue(cell, out Action<Part> callback))
				{
					callback(part);
				}
			}
		}
		if (Ship.Metadata.WeaponSelfTargets.TryGetKeys(new PartSaveData(part), out IReadOnlyCollection<(PartSaveData, ID<PartComponentRules>)> weaponSelfTargets))
		{
			using TempList<(PartSaveData, ID<PartComponentRules>)> weaponKeys = TempList<(PartSaveData, ID<PartComponentRules>)>.Alloc(weaponSelfTargets);
			foreach (var item in weaponKeys)
			{
				PartSaveData weaponPsd = item.Item1;
				ID<PartComponentRules> weaponID = item.Item2;
				Part weaponPart = GetExactPart(weaponPsd);
				if (weaponPart != null && weaponPart.TryGetComponent<Weapon>(weaponID, out Weapon weapon))
				{
					WeaponTarget? curConfirmedTarget = weapon.ExplicitTargets.CurConfirmedTarget;
					if ((curConfirmedTarget == null || curConfirmedTarget.Target?.ExistsInSim(Sim) != true) && weapon.Rules.ShouldSaveSelfTargetPartCategories(part))
					{
						WeaponTarget wt = new WeaponTarget(weapon, part, new CommandID(null, int.MaxValue), true);
						weapon.ExplicitTargets.EnqueueTarget(wt, append: false, confirmed: true, refreshSelfTargetMetadata: false);
					}
				}
			}
		}
		if (part.Rules.CanBeCrewSourceTarget && Ship.Metadata.CrewSourceTargets.TryGetKeys(new PartSaveData(part), out IReadOnlyCollection<PartSaveData> sourcePsds))
		{
			foreach (PartSaveData sourcePsd in sourcePsds)
			{
				Part sourcePart = Ship.Parts.GetExactPart(sourcePsd);
				if (sourcePart != null)
				{
					CrewSource source = CrewSource.GetOnPart(sourcePart);
					if (source != null && !source.IsTargetingPart(part))
					{
						source.AddPartTarget(part);
					}
				}
			}
		}
		if (part.Rules.CanBeResourceSupplierForTypes == null || !Ship.Metadata.ResourceSupplierTargets.TryGetValues(new PartSaveData(part), out IReadOnlyCollection<PartSaveData> targetPsds))
		{
			return;
		}
		foreach (PartSaveData targetPsd in targetPsds)
		{
			Part targetPart = Ship.Parts.GetExactPart(targetPsd);
			if (targetPart == null || !part.Rules.CanBeResourceSupplierOf(targetPart.Rules))
			{
				continue;
			}
			foreach (ID<ResourceRules> resourceType in targetPart.Rules.CanBeResourceSupplierTargetForTypes)
			{
				if (!part.Rules.CanBeResourceSupplierForType(resourceType))
				{
					continue;
				}
				foreach (BaseResourceConsumer consumer in BaseResourceConsumer.GetAllOfTypeOnPart(resourceType, targetPart))
				{
					if (!consumer.IsTargetingSupplier(part))
					{
						consumer.AddSupplierTarget(part);
					}
				}
			}
		}
	}

	/// <summary>
	/// Removes the specified part from the ship.
	/// </summary>
	/// <param name="crewAction">What action to take, if any, for any crew present on the removed part.</param>
	/// <param name="destroyed">If true, the removed part (and any doors also removed) will be added to the list of destroyed parts (and doors).</param>
	/// <param name="removeDoors">If true, doors adjacent to the part will be destroyed.</param>
	public void RemovePart(Part part, CrewAction crewAction, bool destroyed, bool removeDoors, in PartReplacementInfo? replacingWith = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (removeDoors)
		{
			foreach (Door bd in part.GetDoors())
			{
				Ship.Doors.RemoveDoor(bd, destroyed);
			}
		}
		IntRect r = part.Rect;
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				IntVector2 cell = new IntVector2(x, y);
				if (_cellRemovingHandlers.TryGetValue(cell, out Action<Part> callback))
				{
					callback(part);
				}
			}
		}
		Ship.PartNetworks.BeginBatchOperation();
		RemovePart(part, in replacingWith, () =>
		{
			_repairableParts.OnPartRemovedBeforeEvents(part);
			part.Destroyed -= OnPartDestroyed;
		});
		Ship.PartNetworks.EndBatchOperation();
		switch (part.Rules.HealthType)
		{
		case HealthType.Operational:
			OperationalCount--;
			break;
		case HealthType.Structural:
			StructuralCount--;
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		Body body = Ship.Physics.Body;
		if (body != null)
		{
			body.Awake = true;
		}
		switch (crewAction)
		{
		case CrewAction.None:
		{
			using (TempList<ShipCrew> crews4 = TempList<ShipCrew>.Alloc())
			{
				crews4.AddRange(Ship.Crew.GetCrewAt(part.Rect));
				for (int i4 = 0; i4 < crews4.Count; i4++)
				{
					crews4[i4].UpdateCurrentPart();
				}
			}
			break;
		}
		case CrewAction.Delete:
		case CrewAction.Kill:
		{
			using (TempList<ShipCrew> crews3 = TempList<ShipCrew>.Alloc())
			{
				crews3.AddRange(Ship.Crew.GetCrewAt(part.Rect));
				for (int i3 = 0; i3 < crews3.Count; i3++)
				{
					if (crewAction == CrewAction.Kill)
					{
						crews3[i3].Soul.Kill(DeathCause.LostInSpace);
					}
					else
					{
						crews3[i3].Soul.Delete(killed: false);
					}
				}
			}
			break;
		}
		case CrewAction.Reset:
		{
			using (TempList<ShipCrew> crews2 = TempList<ShipCrew>.Alloc())
			{
				crews2.AddRange(Ship.Crew.GetCrewAt(part.Rect));
				for (int i2 = 0; i2 < crews2.Count; i2++)
				{
					CrewSoul c = crews2[i2].Soul;
					if (!c.ResetToSource())
					{
						c.Delete(killed: false);
					}
				}
			}
			break;
		}
		case CrewAction.Eject:
		case CrewAction.EjectWithKillChance:
		{
			using (TempList<ShipCrew> crews = TempList<ShipCrew>.Alloc())
			{
				crews.AddRange(Ship.Crew.GetCrewAt(part.Rect));
				for (int i = 0; i < crews.Count; i++)
				{
					if (crewAction == CrewAction.EjectWithKillChance && Rand.Single(0f, Mathx.BitDecrement(1f)) < part.Rules.CrewKillChanceWhenDestroyed)
					{
						crews[i].Soul.Kill(DeathCause.LostInSpace);
						continue;
					}
					SpaceCrew sc = crews[i].ConvertToSpaceCrew();
					sc.Soul.Job?.UnassignCrew(sc.Soul);
					sc.Physics.Body.LinearVelocity += (System.Numerics.Vector2)Halfling.Geometry.Vector2.FromAngle(Rand.Direction()) * part.Rules.CrewThrowSpeedWhenDestroyed;
				}
			}
			break;
		}
		default:
			throw new ArgumentOutOfRangeException("crewAction", crewAction, null);
		}
		if (part.Rules.CanBeCrewSourceTarget)
		{
			CrewSource.RemoveTargetPartFromAllSources(part);
		}
		if (destroyed && (part.Flags & PartFlags.SpawnedFromDestroyed) == 0 && !Ship.DestroyedParts.HasPartAt(part.Rect))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true))
			{
				Ship.DestroyedParts.CreateDestroyedPart(part.Rules, part.Location, part.Rotation, part.FlipX);
			}
		}
	}

	/// <summary>
	/// Returns the BuffManager that manages the specified type of buffs on this Ship.
	/// </summary>
	public BuffManager GetBuffManager(BuffType buffType)
	{
		if (buffType == null)
		{
			throw new ArgumentNullException("buffType");
		}
		if (!_buffManagers.TryGetValue(buffType, out BuffManager bm))
		{
			_buffManagers.Add(buffType, bm = new BuffManager(buffType));
		}
		return bm;
	}

	/// <summary>
	/// Registers a callback that will be called whenever a part is added to the specified cell.
	/// </summary>
	public void RegisterCellAddHandler(IntVector2 cell, Action<Part> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_cellAddHandlers.TryGetValue(cell, out Action<Part> curCallbacks);
		curCallbacks = (Action<Part>)Delegate.Combine(curCallbacks, callback);
		_cellAddHandlers[cell] = curCallbacks;
	}

	/// <summary>
	/// Unregisters a callback that will no longer be called whenever a part is added to the specified cell.
	/// </summary>
	public void UnregisterCellAddHandler(IntVector2 cell, Action<Part> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (_cellAddHandlers.TryGetValue(cell, out Action<Part> curCallbacks))
		{
			curCallbacks = (Action<Part>)Delegate.Remove(curCallbacks, callback);
			if (curCallbacks != null)
			{
				_cellAddHandlers[cell] = curCallbacks;
			}
			else
			{
				_cellAddHandlers.Remove(cell);
			}
		}
	}

	/// <summary>
	/// Registers a callback that will be called whenever a part is about to be removed from the specified cell.
	/// </summary>
	public void RegisterCellRemovingHandler(IntVector2 cell, Action<Part> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		_cellRemovingHandlers.TryGetValue(cell, out Action<Part> curCallbacks);
		curCallbacks = (Action<Part>)Delegate.Combine(curCallbacks, callback);
		_cellRemovingHandlers[cell] = curCallbacks;
	}

	/// <summary>
	/// Unregisters a callback that will no longer be called whenever a part is about to be removed from the specified cell.
	/// </summary>
	public void UnregisterCellRemovingHandler(IntVector2 cell, Action<Part> callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (_cellRemovingHandlers.TryGetValue(cell, out Action<Part> curCallbacks))
		{
			curCallbacks = (Action<Part>)Delegate.Remove(curCallbacks, callback);
			if (curCallbacks != null)
			{
				_cellRemovingHandlers[cell] = curCallbacks;
			}
			else
			{
				_cellRemovingHandlers.Remove(cell);
			}
		}
	}

	/// <summary>
	/// Registers the specified handler to receive a callback every update during the specified bucket.
	/// </summary>
	public void RegisterUpdateCallback(int bucket, SceneComponent.UpdateCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (!_updateCallbacks.TryGetValue(bucket, out UpdateCallbacks callbacks))
		{
			_updateCallbacks.Add(bucket, callbacks = new UpdateCallbacks(bucket));
			if (Sim != null)
			{
				Sim.EnqueueNonDeterministic(() =>
				{
					Ship.Components.Add(callbacks);
				});
			}
			else
			{
				Ship.Components.Add(callbacks);
			}
		}
		callbacks.Callbacks.Add(callback);
	}

	/// <summary>
	/// Registers the specified handler to receive a callback every fixed-update during the specified bucket.
	/// </summary>
	public void RegisterFixedUpdateCallback(int bucket, SceneComponent.FixedUpdateCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (!_fixedUpdateCallbacks.TryGetValue(bucket, out FixedUpdateCallbacks callbacks))
		{
			_fixedUpdateCallbacks.Add(bucket, callbacks = new FixedUpdateCallbacks(bucket));
			if (Sim != null)
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, () =>
				{
					Ship.Components.Add(callbacks);
				});
			}
			else
			{
				Ship.Components.Add(callbacks);
			}
		}
		callbacks.Callbacks.Add(callback);
	}

	/// <summary>
	/// Unregisters the specified handler to no longer receive a callback every update during the specified bucket.
	/// </summary>
	public void UnregisterUpdateCallback(int bucket, SceneComponent.UpdateCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (!_updateCallbacks.TryGetValue(bucket, out UpdateCallbacks callbacks) || !callbacks.Callbacks.Remove(callback))
		{
			throw new InvalidOperationException("The specified callback was not registered for the specified update bucket.");
		}
		if (callbacks.Callbacks.Count != 0)
		{
			return;
		}
		_updateCallbacks.Remove(bucket);
		if (Sim != null)
		{
			Sim.EnqueueNonDeterministic(() =>
			{
				Ship.Components.Remove(callbacks);
			});
		}
		else
		{
			Ship.Components.Remove(callbacks);
		}
	}

	/// <summary>
	/// Unregisters the specified handler to no longer receive a callback every fixed-update during the specified bucket.
	/// </summary>
	public void UnregisterFixedUpdateCallback(int bucket, SceneComponent.FixedUpdateCallback callback)
	{
		if (callback == null)
		{
			throw new ArgumentNullException("callback");
		}
		if (!_fixedUpdateCallbacks.TryGetValue(bucket, out FixedUpdateCallbacks callbacks) || !callbacks.Callbacks.Remove(callback))
		{
			throw new InvalidOperationException("The specified callback was not registered for the specified fixed-update bucket.");
		}
		if (callbacks.Callbacks.Count != 0)
		{
			return;
		}
		_fixedUpdateCallbacks.Remove(bucket);
		if (Sim != null)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				Ship.Components.Remove(callbacks);
			});
		}
		else
		{
			Ship.Components.Remove(callbacks);
		}
	}

	/// <summary>
	/// Will be called when the ConstructionManager component for the ship is created.
	/// </summary>
	public void OnConstructionManagerCreated(ConstructionManager cm)
	{
		cm.PartConstructionQueued += OnPartConstructionQueued;
		cm.PartConstructionUnqueued += OnPartConstructionUnqueued;
		cm.PartDeconstructionQueued += OnPartDeconstructionQueued;
		cm.PartDeconstructionUnqueued += OnPartDeconstructionUnqueued;
		_repairableParts.OnConstructionManagerCreated(cm);
	}

	/// <summary>
	/// Called after the ship's core components have been created.
	/// </summary>
	private void OnShipComponentsCreated(object? sender, EventArgs e)
	{
		Ship.BlueprintParts.PartAdded += OnBlueprintPartAdded;
		Ship.BlueprintParts.PartRemoving += OnBlueprintPartRemoving;
	}

	/// <summary>
	/// Called when a blueprint part is added to the blueprints.
	/// </summary>
	private void OnBlueprintPartAdded(BlueprintPart blueprintPart)
	{
		Part matching = GetMatchingPart(blueprintPart);
		if (matching != null)
		{
			_unmatchedParts.Remove(matching);
		}
	}

	/// <summary>
	/// Called when a blueprint part is removed from the blueprints.
	/// </summary>
	private void OnBlueprintPartRemoving(object? _, PartRemovalArgs<BlueprintPart> args)
	{
		Part matching = GetMatchingPart(args.Part);
		if (matching != null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(matching, includeUnderlying: true))
			{
				_unmatchedParts.Add(matching);
			}
		}
	}

	/// <summary>
	/// Called when a physical part is added to the ship.
	/// </summary>
	private void OnPhysicalPartAdded(Part part)
	{
		BlueprintPart matching = Ship.BlueprintParts.GetMatchingPart(part);
		if (matching == null)
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true))
			{
				_unmatchedParts.Add(part);
			}
		}
	}

	/// <summary>
	/// Called when a physical part is removed from the ship.
	/// </summary>
	private void OnPhysicalPartRemoved(Part part)
	{
		_unmatchedParts.Remove(part);
	}

	/// <summary>
	/// Called when a part has been destroyed.
	/// </summary>
	private void OnPartDestroyed(object? sender, EventArgs e)
	{
		Part part = (Part)sender;
		PartReplacementInfo? replacementInfo = _GetReplacementInfo(out var replacementPartHealth);
		CrewAction crewAction = _GetCrewAction();
		bool batchUpdate = Ship.OptionalConstructionManager?.TryBeginBatchUpdate() ?? false;
		ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
		bool markDestroyed = optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true);
		RemovePart(part, crewAction, markDestroyed, removeDoors: false, in replacementInfo);
		bool builtByPlayer = (part.Flags & PartFlags.BuiltByPlayer) != 0;
		TempDictionary<ID<ResourceRules>, int> reusedResources = null;
		if (replacementInfo.HasValue)
		{
			_CreateAllReplacementParts(replacementInfo.Value, ref reusedResources);
		}
		RotRect worldRect = Ship.DetTransformShapeToWorld((RotRect)part.PhysicalRect).Inflate(-0.25f, -0.25f);
		Halfling.Geometry.Vector2 velocity = Ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldRect.Center);
		if (part.Rules.Resources.Length != 0)
		{
			PartConstructionTracker tracker = (part.IsUnderConstruction ? PartConstructionTracker.GetConstructionTracker(part) : null);
			(ID<ResourceRules>, int)[] resources = part.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				var (type, quantity) = resources[i];
				int maxToDrop;
				if (tracker != null)
				{
					maxToDrop = tracker.GetStoredResources(type);
				}
				else
				{
					maxToDrop = quantity;
					if (reusedResources != null)
					{
						maxToDrop -= reusedResources.GetCount(type);
						if (maxToDrop < 0)
						{
							throw new InvalidOperationException($"The underlying parts of {part.Rules.ID} use more {type} resources than it does.");
						}
					}
				}
				Sim.Nuggets.DropNuggets(type, maxToDrop, worldRect, NuggetDropSource.Part, part.SalvageFraction, !_WasSalvaged(), builtByPlayer, Ship, velocity);
			}
		}
		reusedResources?.Dispose();
		reusedResources = null;
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(part.Rect))
		{
			Door door = Ship.Doors[doorLoc];
			if (door == null)
			{
				continue;
			}
			Part doorPart1 = base[doorLoc.Cell];
			Part doorPart2 = base[doorLoc.OppositeCell];
			if (PartRules.AllowsDoorBetween(doorLoc, doorPart1?.Rules, doorPart1?.Location ?? IntVector2.Zero, doorPart1?.Rotation ?? 0, doorPart1?.FlipX ?? false, doorPart2?.Rules, doorPart2?.Location ?? IntVector2.Zero, doorPart2?.Rotation ?? 0, doorPart2?.FlipX ?? false))
			{
				continue;
			}
			Ship.Doors.RemoveDoor(door, markDestroyed);
			DoorConstructionTracker tracker2 = (door.IsUnderConstruction ? DoorConstructionTracker.GetConstructionTracker(door) : null);
			if (door.Rules.Resources.Length != 0)
			{
				bool doorBuiltByPlayer = (door.Flags & DoorFlags.BuiltByPlayer) != 0;
				(ID<ResourceRules>, int)[] resources2 = door.Rules.Resources;
				for (int j = 0; j < resources2.Length; j++)
				{
					(ID<ResourceRules>, int) tuple2 = resources2[j];
					ID<ResourceRules> type2 = tuple2.Item1;
					int quantity2 = tuple2.Item2;
					int maxToDrop2 = tracker2?.GetStoredResources(type2) ?? quantity2;
					Sim.Nuggets.DropNuggets(type2, maxToDrop2, worldRect, NuggetDropSource.Part, part.SalvageFraction, !_WasSalvaged(), doorBuiltByPlayer, Ship, velocity);
				}
			}
		}
		if (part.Rules.TempConstructionPartPerTile != default(ID<PartRules>) && (part.Flags & PartFlags.Salvaged) != 0 && (part.Flags & PartFlags.SpawnUnderlying) != 0)
		{
			ConstructionManager cm = Ship.OptionalConstructionManager;
			if (cm != null && cm.IsDeconstructionQueued(part, includeUnderlying: true))
			{
				Ship.OptionalConstructionManager?.SpawnTempConstructionTiles(part);
			}
		}
		if (batchUpdate)
		{
			Ship.OptionalConstructionManager?.EndBatchUpdate(part.Rect, part.GetProhibitedCells(), part.Rules.ProhibitedBy, part.Rules.IsUnderlying);
		}
		void _CreateAllReplacementParts(PartReplacementInfo info, ref TempDictionary<ID<ResourceRules>, int>? underlyingResources)
		{
			if (info.ReplacePerTile)
			{
				foreach (IntVector2 cell in part.PhysicalRect)
				{
					_CreateSingleReplacementPart(info.Info.Rules, cell, info.Info.Rotation, info.Info.FlipX, ref underlyingResources);
				}
				return;
			}
			_CreateSingleReplacementPart(info.Info.Rules, info.Info.Location, info.Info.Rotation, info.Info.FlipX, ref underlyingResources);
		}
		void _CreateSingleReplacementPart(PartRules rules, IntVector2 loc, int rot, bool flipX, ref TempDictionary<ID<ResourceRules>, int>? underlyingResources)
		{
			Part createdPart = CreatePart(rules, loc, rot, flipX, markDestroyed, builtByPlayer);
			createdPart.Health = replacementPartHealth;
			if (underlyingResources == null)
			{
				underlyingResources = TempDictionary<ID<ResourceRules>, int>.Alloc();
			}
			(ID<ResourceRules>, int)[] resources3 = createdPart.Rules.Resources;
			for (int k = 0; k < resources3.Length; k++)
			{
				(ID<ResourceRules>, int) entry = resources3[k];
				underlyingResources.AddCount(entry.Item1, entry.Item2);
			}
		}
		CrewAction _GetCrewAction()
		{
			if (!replacementInfo.HasValue || replacementInfo.Value.Info.Rules.IsExternal)
			{
				if (!_WasSalvaged())
				{
					return CrewAction.EjectWithKillChance;
				}
				return CrewAction.Eject;
			}
			if (!replacementInfo.Value.Info.Rules.CrewSpeedFactor.IsNonZero)
			{
				return CrewAction.Kill;
			}
			return CrewAction.None;
		}
		int _GetHealth(PartRules rules)
		{
			float factor = Mathx.Lerp(part.Rules.DestroyedPartHealthFraction, 1f, part.SalvageFraction);
			return (int)((float)rules.MaxHealth * factor);
		}
		PartInfo _GetPartInfo(PartRules rules)
		{
			return new PartInfo(rules, part.Location, rules.IsRotateable ? part.Rotation : 0, rules.IsFlippable && part.FlipX);
		}
		PartReplacementInfo? _GetReplacementInfo(out int replacementHealth)
		{
			replacementHealth = 0;
			if (_IgnoreUnderlying())
			{
				return null;
			}
			if (part.Rules.UnderlyingPart != default(ID<PartRules>))
			{
				PartRules rules = Ship.Rules.PartsByID[part.Rules.UnderlyingPart];
				replacementHealth = _GetHealth(rules);
				return new PartReplacementInfo(_GetPartInfo(rules), replacePerTile: false);
			}
			if (part.Rules.UnderlyingPartPerTile != default(ID<PartRules>))
			{
				PartRules rules2 = Ship.Rules.PartsByID[part.Rules.UnderlyingPartPerTile];
				replacementHealth = _GetHealth(rules2);
				return new PartReplacementInfo(_GetPartInfo(rules2), replacePerTile: true);
			}
			return null;
		}
		bool _IgnoreUnderlying()
		{
			if (_RulesAllowUnderlying() && !part.Flags.HasFlag(PartFlags.SelfDestructing))
			{
				return !part.Flags.HasFlag(PartFlags.SpawnUnderlying);
			}
			return true;
		}
		bool _RulesAllowUnderlying()
		{
			if (!part.Rules.CreateUnderlyingWhenDestroyed)
			{
				return _WasSalvaged();
			}
			return true;
		}
		bool _WasSalvaged()
		{
			return part.Flags.HasFlag(PartFlags.Salvaged);
		}
	}

	/// <summary>
	/// Called when construction of a part has been queued in the ConstructionManager.
	/// </summary>
	private void OnPartConstructionQueued(QueuedPartConstruction qpc)
	{
		Part part = GetExactPart(qpc.Part);
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			part = base[cell];
			if (part != null)
			{
				_unmatchedParts.Remove(part);
			}
		}
	}

	/// <summary>
	/// Called when construction of a part has been removed from the ConstructionManager.
	/// </summary>
	private void OnPartConstructionUnqueued(QueuedPartConstruction qpc)
	{
		Part part = GetExactPart(qpc.Part);
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			part = base[cell];
			if (part != null && part.MatchingBlueprintPart == null && !Ship.ConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true))
			{
				_unmatchedParts.Add(part);
			}
		}
	}

	/// <summary>
	/// Called when deconstruction of a part has been queued in the ConstructionManager.
	/// </summary>
	private void OnPartDeconstructionQueued(QueuedPartDeconstruction qpd)
	{
		_unmatchedParts.Remove(qpd.Part);
	}

	/// <summary>
	/// Called when deconstruction of a part has been removed from the ConstructionManager.
	/// </summary>
	private void OnPartDeconstructionUnqueued(QueuedPartDeconstruction qpd)
	{
		if (qpd.Part.Ship == Ship && qpd.Part.MatchingBlueprintPart == null && !Ship.ConstructionManager.IsDeconstructionQueued(qpd.Part, includeUnderlying: true))
		{
			_unmatchedParts.Add(qpd.Part);
		}
	}
}
