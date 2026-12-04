using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Construction;

/// <summary>
/// Manages the crew-based construction of ships
/// </summary>
internal class ConstructionManager : PermanentShipComponent
{
	/// <summary>
	/// Contains members of queued construction objects that should only be called by ConstructionManager.
	/// </summary>
	public interface IQueuedConstructionMembers
	{
		/// <summary>
		/// Re-checks whether the part is ready to be constructed and updates the job as appropriate.
		/// </summary>
		void RefreshReady(bool? forceReady = null);

		/// <summary>
		/// Should be called when part construction is canceled.
		/// </summary>
		void OnRemoved();
	}

	/// <summary>
	/// Contains methods that are called when a part is beginning or ending deconstruction.
	/// </summary>
	public interface IDeconstructionNotify
	{
		/// <summary>
		/// Will be called when the part is queued for deconstruction.
		/// </summary>
		void OnDeconstructing();

		/// <summary>
		/// Will be called when the part is no longer queued for deconstruction.
		/// </summary>
		void OnNotDeconstructing();
	}

	private readonly Dictionary<PartInfo, QueuedPartConstruction> _partAdds = new Dictionary<PartInfo, QueuedPartConstruction>();

	private readonly List<QueuedPartConstruction> _orderedPartAdds = new List<QueuedPartConstruction>();

	private readonly Dictionary<IntVector2, List<QueuedPartConstruction>> _partAddsByCell = new Dictionary<IntVector2, List<QueuedPartConstruction>>();

	private readonly Dictionary<(ID<ProhibitCategory>, IntVector2), List<QueuedPartConstruction>> _partAddsByProhibited = new Dictionary<(ID<ProhibitCategory>, IntVector2), List<QueuedPartConstruction>>();

	private readonly HashSet<QueuedPartConstruction> _blockedAdds = new HashSet<QueuedPartConstruction>();

	private readonly Dictionary<Part, QueuedPartDeconstruction> _partRemoves = new Dictionary<Part, QueuedPartDeconstruction>();

	private readonly List<QueuedPartDeconstruction> _orderedPartRemoves = new List<QueuedPartDeconstruction>();

	private readonly Dictionary<IntVector2, List<QueuedPartDeconstruction>> _partRemovesByCell = new Dictionary<IntVector2, List<QueuedPartDeconstruction>>();

	private readonly Dictionary<DoorInfo, QueuedDoorConstruction> _doorAdds = new Dictionary<DoorInfo, QueuedDoorConstruction>();

	private readonly List<QueuedDoorConstruction> _orderedDoorAdds = new List<QueuedDoorConstruction>();

	private readonly Dictionary<IntVector2, List<QueuedDoorConstruction>> _doorAddsByCell = new Dictionary<IntVector2, List<QueuedDoorConstruction>>();

	private readonly Dictionary<DoorLocation, QueuedDoorConstruction> _doorAddsByLoc = new Dictionary<DoorLocation, QueuedDoorConstruction>();

	private readonly Dictionary<DoorInfo, QueuedDoorDeconstruction> _doorRemoves = new Dictionary<DoorInfo, QueuedDoorDeconstruction>();

	private readonly List<QueuedDoorDeconstruction> _orderedDoorRemoves = new List<QueuedDoorDeconstruction>();

	private readonly Dictionary<IntVector2, List<QueuedDoorDeconstruction>> _doorRemovesByCell = new Dictionary<IntVector2, List<QueuedDoorDeconstruction>>();

	private readonly Dictionary<Part, QueuedPartRepair> _partRepairs = new Dictionary<Part, QueuedPartRepair>();

	private readonly List<QueuedPartRepair> _orderedPartRepairs = new List<QueuedPartRepair>();

	private readonly SortedDictionary<ID<ResourceRules>, int> _anticipatedResourceDeltas = new SortedDictionary<ID<ResourceRules>, int>(ResourceIDComparer.Instance);

	private readonly List<Nugget> _deconstructionNuggets = new List<Nugget>();

	private bool _isDoingBatchUpdate;

	private bool _allowCrewExit;

	private bool? _cachedHasHighPriorityParts;

	/// <summary>
	/// Gets all currently-queued part constructions.
	/// </summary>
	public IReadOnlyList<QueuedPartConstruction> QueuedPartConstructions => _orderedPartAdds;

	/// <summary>
	/// Gets all currently-queued part deconstructions.
	/// </summary>
	public IReadOnlyList<QueuedPartDeconstruction> QueuedPartDeconstructions => _orderedPartRemoves;

	/// <summary>
	/// Gets all currently-queued door constructions.
	/// </summary>
	public IReadOnlyList<QueuedDoorConstruction> QueuedDoorConstructions => _orderedDoorAdds;

	/// <summary>
	/// Gets all currently-queued door deconstructions.
	/// </summary>
	public IReadOnlyList<QueuedDoorDeconstruction> QueuedDoorDeconstructions => _orderedDoorRemoves;

	/// <summary>
	/// Gets all currently-queued part repairs.
	/// </summary>
	public IReadOnlyList<QueuedPartRepair> QueuedPartRepairs => _orderedPartRepairs;

	/// <summary>
	/// Gets whether there are any queued constructions, deconstructions, or repairs.
	/// </summary>
	public bool HasAnyQueued
	{
		get
		{
			if (_partAdds.Count <= 0 && _partRemoves.Count <= 0 && _doorAdds.Count <= 0 && _doorRemoves.Count <= 0)
			{
				return _partRepairs.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether there are any queued constructions or deconstructions (excluding repairs).
	/// </summary>
	public bool HasAnyNonRepairsQueued
	{
		get
		{
			if (_partAdds.Count <= 0 && _partRemoves.Count <= 0 && _doorAdds.Count <= 0)
			{
				return _doorRemoves.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether there are any queued constructions or repairs that might use resources.
	/// </summary>
	public bool HasAnyResourceUsageQueued
	{
		get
		{
			if (_partAdds.Count <= 0 && _doorAdds.Count <= 0)
			{
				return _partRepairs.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether there are any queued part constructions that are blocked by something in the way.
	/// </summary>
	public bool HasAnyBlocked => _blockedAdds.Count > 0;

	/// <summary>
	/// Gets all queued part constructions that are currently blocked because of something in the way.
	/// </summary>
	public IReadOnlyCollection<QueuedPartConstruction> BlockedPartConstructions => _blockedAdds;

	/// <summary>
	/// Gets whether there are any construction sinks that need resources.
	/// </summary>
	public bool HasSinksNeedingResources { get; private set; }

	/// <summary>
	/// Gets the current expected change in crew capacity due to construction.
	/// </summary>
	public int CrewCapacityDelta { get; private set; }

	/// <summary>
	/// Gets the nuggets that have spawned as a result of deconstruction and thus should be prioritized for use in construction.
	/// </summary>
	public IReadOnlyList<Nugget> DeconstructionNuggets => _deconstructionNuggets;

	/// <summary>
	/// Gets whether the ship has any high-priority parts that aren't under construction or queued for deconstruction.
	/// </summary>
	public bool HasHighPriorityParts
	{
		get
		{
			bool valueOrDefault = _cachedHasHighPriorityParts == true;
			if (!_cachedHasHighPriorityParts.HasValue)
			{
				valueOrDefault = Ship.Parts.Any((Part p) => p.Rules.IsLowPriorityDeconstruction && !p.IsUnderConstruction && !p.Ship.ConstructionManager.IsDeconstructionQueued(p, includeUnderlying: true));
				_cachedHasHighPriorityParts = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	/// <summary>
	/// Invoked when construction of a new part is queued.
	/// </summary>
	public event Action<QueuedPartConstruction>? PartConstructionQueued;

	/// <summary>
	/// Invoked when construction of a new part is removed from the construction queue.
	/// </summary>
	public event Action<QueuedPartConstruction>? PartConstructionUnqueued;

	/// <summary>
	/// Invoked when deconstruction of an existing part is queued.
	/// </summary>
	public event Action<QueuedPartDeconstruction>? PartDeconstructionQueued;

	/// <summary>
	/// Invoked when deconstruction of an existing part is removed from the deconstruction queue.
	/// </summary>
	public event Action<QueuedPartDeconstruction>? PartDeconstructionUnqueued;

	/// <summary>
	/// Invoked when construction of a new door is queued.
	/// </summary>
	public event Action<QueuedDoorConstruction>? DoorConstructionQueued;

	/// <summary>
	/// Invoked when construction of a new door is removed from the construction queue.
	/// </summary>
	public event Action<QueuedDoorConstruction>? DoorConstructionUnqueued;

	/// <summary>
	/// Invoked when deconstruction of an existing door is queued.
	/// </summary>
	public event Action<QueuedDoorDeconstruction>? DoorDeconstructionQueued;

	/// <summary>
	/// Invoked when deconstruction of an existing door is removed from the deconstruction queue.
	/// </summary>
	public event Action<QueuedDoorDeconstruction>? DoorDeconstructionUnqueued;

	/// <summary>
	/// Invoked when repairs for a part are queued.
	/// </summary>
	public event Action<QueuedPartRepair>? PartRepairQueued;

	/// <summary>
	/// Invoked when repairs for a part are removed from the repair queue.
	/// </summary>
	public event Action<QueuedPartRepair>? PartRepairUnqueued;

	/// <summary>
	/// Invoked when any construction or deconstruction is queued or unqueued.
	/// </summary>
	public event EventHandler<EventArgs>? AnyConstructionChanged;

	/// <summary>
	/// Creates the ConstructionManager for the specified ship.
	/// </summary>
	public ConstructionManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -16;
		FixedUpdatingEnabled = false;
		ship.Parts.PartAdded += OnPhysicalPartAdded;
		ship.Parts.PartRemoved += OnPhysicalPartRemoved;
		ship.Doors.DoorAdded += OnPhysicalDoorAdded;
		ship.Doors.DoorRemoved += OnPhysicalDoorRemoved;
	}

	/// <summary>
	/// Returns whether construction of the specified part is currently queued.
	/// </summary>
	public bool IsConstructionQueued(PartInfo part)
	{
		return _partAdds.ContainsKey(part);
	}

	/// <summary>
	/// Returns whether a part is queued for construction at the specified cell.
	/// </summary>
	public bool IsConstructionQueued(IntVector2 cell)
	{
		return _partAddsByCell.ContainsKey(cell);
	}

	/// <summary>
	/// Returns whether construction of the specified door is currently queued.
	/// </summary>
	public bool IsConstructionQueued(DoorInfo door)
	{
		return _doorAdds.ContainsKey(door);
	}

	/// <summary>
	/// Returns whether a door is queued for construction in the specified location.
	/// </summary>
	public bool IsConstructionQueued(DoorLocation doorLoc)
	{
		return _doorAddsByLoc.ContainsKey(doorLoc);
	}

	/// <summary>
	/// Returns whether deconstruction of the specified part is currently queued.
	/// </summary>
	/// <param name="includeUnderlying">If true, underlying parts that are queued to be replaced with a new part on top will also return true.</param>
	public bool IsDeconstructionQueued(Part part, bool includeUnderlying)
	{
		if (_partRemoves.ContainsKey(part))
		{
			return true;
		}
		if (includeUnderlying && _partAddsByCell.TryGetValue(part.Location, out List<QueuedPartConstruction> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				QueuedPartConstruction qpc = list[i];
				if (!qpc.IsUnderlying && part.IsUnderlyingOf(qpc.Part))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether a part is queued for deconstruction at the specified cell.
	/// </summary>
	public bool IsDeconstructionQueued(IntVector2 cell)
	{
		return _partRemovesByCell.ContainsKey(cell);
	}

	/// <summary>
	/// Returns whether deconstruction of the specified door is currently queued.
	/// </summary>
	public bool IsDeconstructionQueued(Door door)
	{
		return _doorRemoves.ContainsKey(door);
	}

	/// <summary>
	/// Returns whether the specified part may be fully deconstructed.
	/// </summary>
	public bool AllowFullDeconstruction(Part part)
	{
		if (_partRemoves.TryGetValue(part, out QueuedPartDeconstruction qpd))
		{
			return qpd.IsReady == QueuedPartDeconstruction.ReadyState.Full;
		}
		return false;
	}

	/// <summary>
	/// Returns whether repair of the specified part is currently queued.
	/// </summary>
	public bool IsRepairQueued(Part part)
	{
		return _partRepairs.ContainsKey(part);
	}

	/// <summary>
	/// Returns the QueuedPartConstruction object matching the specified part, if any.
	/// </summary>
	public QueuedPartConstruction? GetQueuedConstruction(PartInfo part)
	{
		return _partAdds.GetValueOrDefault(part);
	}

	/// <summary>
	/// Returns the QueuedPartConstruction for the part queued for construction in the specified cell, if any.
	/// </summary>
	public QueuedPartConstruction? GetQueuedConstruction(IntVector2 cell, bool includeUnderlying)
	{
		if (_partAddsByCell.TryGetValue(cell, out List<QueuedPartConstruction> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				QueuedPartConstruction qpc = list[i];
				if (includeUnderlying || !qpc.IsUnderlying)
				{
					return qpc;
				}
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the QueuedPartDeconstruction object matching the specified part, if any.
	/// </summary>
	public QueuedPartDeconstruction? GetQueuedDeconstruction(Part part)
	{
		return _partRemoves.GetValueOrDefault(part);
	}

	/// <summary>
	/// Returns the QueuedDoorConstruction object matching the specified door, if any.
	/// </summary>
	public QueuedDoorConstruction? GetQueuedConstruction(DoorInfo door)
	{
		return _doorAdds.GetValueOrDefault(door);
	}

	/// <summary>
	/// Returns the QueuedPartRepair object matching the specified part, if any.
	/// </summary>
	public QueuedPartRepair? GetQueuedRepair(Part part)
	{
		return _partRepairs.GetValueOrDefault(part);
	}

	/// <summary>
	/// Returns the QueuedDoorConstruction for the door queued for construction at the specified location, if any.
	/// </summary>
	public QueuedDoorConstruction? GetQueuedConstruction(DoorLocation doorLoc)
	{
		return _doorAddsByLoc.GetValueOrDefault(doorLoc);
	}

	/// <summary>
	/// Returns the QueuedDoorDeconstruction object matching the specified door, if any.
	/// </summary>
	public QueuedDoorDeconstruction? GetQueuedDeconstruction(DoorInfo door)
	{
		return _doorRemoves.GetValueOrDefault(door);
	}

	/// <summary>
	/// Queues the construction of the specified part.
	/// </summary>
	public void QueueConstructPart(PartInfo part, bool isRepair, bool allowPartialConstruction)
	{
		if (TryRemovePartDeconstruct(part))
		{
			Part existing = Ship.Parts.GetExactPart(part);
			if (!existing.IsUnderConstruction)
			{
				int dmg = existing.Rules.MaxHealth - existing.Health;
				if (dmg > 0 && existing.SalvageDamage >= dmg && !IsRepairQueued(existing))
				{
					QueueRepairPart(existing, allowPartialConstruction);
				}
				return;
			}
		}
		QueuedPartConstruction qpc = new QueuedPartConstruction(Ship, part, isUnderlying: false, isRepair, allowPartialConstruction);
		AddPartConstruct(qpc);
		if (Ship.Parts.GetExactPart(part) != null)
		{
			return;
		}
		foreach (PartInfo pi in part.GetUnderlyingConstructions())
		{
			Part existing2 = Ship.Parts.GetExactPart(pi);
			if (existing2 == null || !TryRemovePartDeconstruct(existing2) || existing2.IsUnderConstruction)
			{
				AddPartConstruct(new QueuedPartConstruction(Ship, pi, isUnderlying: true, isRepair, allowPartialConstruction));
			}
		}
	}

	/// <summary>
	/// Queues the deconstruction of the specified part.
	/// </summary>
	public void QueueDeconstructPart(PartInfo part)
	{
		foreach (PartInfo pi in part.GetUnderlyingConstructions())
		{
			TryRemovePartConstruct(pi);
			Part existing = Ship.Parts.GetExactPart(pi);
			if (existing != null)
			{
				AddPartDeconstruct(new QueuedPartDeconstruction(existing));
			}
		}
		if (TryRemovePartConstruct(part))
		{
			Part exactPart = Ship.Parts.GetExactPart(part);
			if (exactPart == null || !exactPart.IsUnderConstruction)
			{
				return;
			}
		}
		Part physicalPart = Ship.Parts.GetExactPart(part);
		if (physicalPart == null)
		{
			throw new InvalidOperationException("Attempted to queue a deconstruction for a non-existing part not queued for construction.");
		}
		TryRemovePartRepair(physicalPart);
		QueuedPartDeconstruction qpd = new QueuedPartDeconstruction(physicalPart);
		AddPartDeconstruct(qpd);
	}

	/// <summary>
	/// Queues the construction of the specified door.
	/// </summary>
	public void QueueConstructDoor(DoorInfo door, bool isRepair, bool allowPartialConstruction)
	{
		if (!TryRemoveDoorDeconstruct(door))
		{
			QueuedDoorConstruction qdc = new QueuedDoorConstruction(Ship, door, isRepair, allowPartialConstruction);
			AddDoorConstruct(qdc);
		}
	}

	/// <summary>
	/// Queues the deconstruction of the specified door.
	/// </summary>
	public void QueueDeconstructDoor(DoorInfo door)
	{
		if (TryRemoveDoorConstruct(door))
		{
			Door exactDoor = Ship.Doors.GetExactDoor(door);
			if (exactDoor == null || !exactDoor.IsUnderConstruction)
			{
				return;
			}
		}
		Door physicalDoor = Ship.Doors.GetExactDoor(door);
		if (physicalDoor == null)
		{
			throw new InvalidOperationException("Attempted to queue a deconstruction for a non-existing door not queued for construction.");
		}
		QueuedDoorDeconstruction qdd = new QueuedDoorDeconstruction(Ship, physicalDoor);
		AddDoorDeconstruct(qdd);
	}

	/// <summary>
	/// Queues the repair of the specified part.
	/// </summary>
	public void QueueRepairPart(Part part, bool allowPartialRepair)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		QueuedPartRepair qpr = new QueuedPartRepair(Ship, part, allowPartialRepair);
		AddPartRepair(qpr);
	}

	/// <summary>
	/// Cancels the queued repair for the specified part.
	/// </summary>
	public void CancelRepairPart(Part part)
	{
		if (!TryRemovePartRepair(part))
		{
			throw new InvalidOperationException("No queued part repair to cancel.");
		}
	}

	/// <summary>
	/// Cancels all queued constructions, deconstructions, and repairs.
	/// </summary>
	public void CancelAll(bool cancelPrePurchased = false, bool revertBlueprints = false)
	{
		if (cancelPrePurchased)
		{
			foreach (var (resourceType, delta) in _anticipatedResourceDeltas)
			{
				if (delta < 0)
				{
					CostedQuantityTotal canceled = Ship.Resources.CancelRefundableResources(resourceType, -delta);
					Game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AddMoney(canceled.TotalValue);
				}
			}
		}
		foreach (QueuedPartConstruction qpc in new List<QueuedPartConstruction>(_orderedPartAdds))
		{
			TryRemovePartConstruct(qpc.Part);
			if (qpc.IsRepair && !qpc.IsUnderlying && Ship.Parts.GetExactPart(qpc.Part) == null && !Ship.DestroyedParts.HasPartAt(qpc.Part.Rect))
			{
				Ship.DestroyedParts.CreateDestroyedPart(qpc.Part.Rules, qpc.Part.Location, qpc.Part.Rotation, qpc.Part.FlipX);
			}
		}
		foreach (QueuedPartDeconstruction qpd in new List<QueuedPartDeconstruction>(_orderedPartRemoves))
		{
			TryRemovePartDeconstruct(qpd.Part);
		}
		foreach (QueuedDoorConstruction qdc in new List<QueuedDoorConstruction>(_orderedDoorAdds))
		{
			TryRemoveDoorConstruct(qdc.Door);
			if (qdc.IsRepair && Ship.Doors.GetExactDoor(qdc.Door) == null)
			{
				Ship.DestroyedDoors.CreateDestroyedDoor(qdc.Door.Rules, qdc.Door.Location);
			}
		}
		foreach (QueuedDoorDeconstruction qdd in new List<QueuedDoorDeconstruction>(_orderedDoorRemoves))
		{
			TryRemoveDoorDeconstruct(qdd.Door);
		}
		foreach (QueuedPartRepair qpr in new List<QueuedPartRepair>(_orderedPartRepairs))
		{
			TryRemovePartRepair(qpr.Part);
		}
		_deconstructionNuggets.Clear();
		if (revertBlueprints)
		{
			using (ShipUpdateInfo sui = ShipUpdateInfo.Alloc(Ship))
			{
				sui.MatchBlueprintsToPhysical(matchDestroyed: true);
				Ship.BuildHistory.RegisterUpdate(sui);
				sui.ApplyBlueprints();
				Ship.Metadata.HasUnsavedChanges = true;
				Ship.UpdateBlueprintValidity();
			}
		}
	}

	/// <summary>
	/// Attempts to begin a batch update operation if one is not already in progress.
	/// </summary>
	/// <returns>Whether a batch update operation was started and thus should be stopped.</returns>
	public bool TryBeginBatchUpdate()
	{
		if (_isDoingBatchUpdate)
		{
			return false;
		}
		BeginBatchUpdate();
		return true;
	}

	/// <summary>
	/// Begins a batch part update operation that should not trigger construction/deconstruction readiness refreshed until
	/// EndBatchUpdate() is called.
	/// </summary>
	public void BeginBatchUpdate()
	{
		if (_isDoingBatchUpdate)
		{
			throw new InvalidOperationException("Already doing batch update.");
		}
		_isDoingBatchUpdate = true;
	}

	/// <summary>
	/// Ends a batch part update operation and triggers construction/deconstruction readiness refreshes in the specified region.
	/// </summary>
	public void EndBatchUpdate(IntRect region, IEnumerable<(ID<ProhibitCategory> Category, IntVector2 Cell)> prohibitedCells, IEnumerable<ID<ProhibitCategory>>? prohibitedBy, bool isUnderlying = false)
	{
		if (!_isDoingBatchUpdate)
		{
			throw new InvalidOperationException("Not doing a batch update.");
		}
		_isDoingBatchUpdate = false;
		RefreshPartRect(region, prohibitedCells, prohibitedBy);
		if (isUnderlying)
		{
			RefreshUnderlyingPartRemoves(region);
		}
	}

	/// <summary>
	/// Spawns all temporary construction tiles for the specified part.
	/// </summary>
	public void SpawnTempConstructionTiles(PartInfo part)
	{
		bool batchUpdate = TryBeginBatchUpdate();
		PartRules rules = Ship.Rules.PartsByID[part.Rules.TempConstructionPartPerTile];
		foreach (IntVector2 cell in part.PhysicalRect)
		{
			Part existing = Ship.Parts[cell];
			if (existing != null)
			{
				existing.Flags &= ~PartFlags.DontKill;
				existing.OnHit(existing.Health, DamageType.Salvage, null, spawnUnderlying: false);
			}
			Part newPart = Ship.Parts.CreatePart(rules, cell, 0, flipX: false, spawnedFromDestroyed: false, Ship.IsHumanPlayerShip, defaultToMinHealth: true, underConstruction: true);
			if (_partAdds.TryGetValue(newPart, out QueuedPartConstruction qpc))
			{
				RefreshReady(qpc);
			}
			else
			{
				QueueDeconstructPart(newPart);
			}
		}
		if (batchUpdate)
		{
			EndBatchUpdate(part.Rect, rules.GetProhibitedCells(part.Location, part.Rotation, part.FlipX), part.Rules.ProhibitedBy, rules.IsUnderlying);
		}
	}

	/// <summary>
	/// Attempts to spawn the temporary construction tiles for the specified part.
	/// This will only succeed if all the existing tiles are either empty or queued for deconstruction with 1 HP.
	/// </summary>
	public bool TrySpawnTempConstructionTiles(PartInfo part)
	{
		if (part.Rules.TempConstructionPartPerTile == default(ID<PartRules>))
		{
			return false;
		}
		foreach (IntVector2 cell in part.PhysicalRect)
		{
			Part existing = Ship.Parts[cell];
			if (existing != null)
			{
				if (existing.Health > 1)
				{
					return false;
				}
				if (!IsDeconstructionQueued(existing, includeUnderlying: true))
				{
					return false;
				}
			}
		}
		SpawnTempConstructionTiles(part);
		return true;
	}

	/// <summary>
	/// Attempts to spawn the temporary part construction tiles for any queued construction over the specified cell.
	/// </summary>
	public bool TrySpawnTempConstructionTiles(IntVector2 cell)
	{
		if (_partAddsByCell.TryGetValue(cell, out List<QueuedPartConstruction> list))
		{
			for (int i = 0; i < list.Count; i++)
			{
				QueuedPartConstruction qpc = list[i];
				if (TrySpawnTempConstructionTiles(qpc.Part))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Fills the specified list with all of the currently-active construction resource sinks.
	/// </summary>
	public void GetAllConstructionSinks(List<IResourceSink> sinks)
	{
		for (int i = 0; i < _orderedPartAdds.Count; i++)
		{
			QueuedPartConstruction qpc = _orderedPartAdds[i];
			if (qpc.IsReady)
			{
				for (int j = 0; j < qpc.ResourceSinks.Count; j++)
				{
					sinks.Add(qpc.ResourceSinks[j]);
				}
			}
		}
		for (int k = 0; k < _orderedDoorAdds.Count; k++)
		{
			QueuedDoorConstruction qdc = _orderedDoorAdds[k];
			if (qdc.IsReady)
			{
				for (int l = 0; l < qdc.ResourceSinks.Count; l++)
				{
					sinks.Add(qdc.ResourceSinks[l]);
				}
			}
		}
		for (int m = 0; m < _orderedPartRepairs.Count; m++)
		{
			QueuedPartRepair qpr = _orderedPartRepairs[m];
			if (qpr.IsReady)
			{
				for (int n = 0; n < qpr.ResourceSinks.Count; n++)
				{
					sinks.Add(qpr.ResourceSinks[n]);
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified list with all of the currently-active construction resource sinks.
	/// </summary>
	public void GetAllConstructionSinks(ID<ResourceRules> resourceType, List<IResourceSink> sinks)
	{
		for (int i = 0; i < _orderedPartAdds.Count; i++)
		{
			QueuedPartConstruction qpc = _orderedPartAdds[i];
			QueuedPartConstruction.PartConstructionSink sink = qpc.GetConstructionSink(resourceType);
			if (sink.CanReceive)
			{
				sinks.Add(sink);
			}
		}
		for (int j = 0; j < _orderedDoorAdds.Count; j++)
		{
			QueuedDoorConstruction qdc = _orderedDoorAdds[j];
			QueuedDoorConstruction.DoorConstructionSink sink2 = qdc.GetConstructionSink(resourceType);
			if (sink2.CanReceive)
			{
				sinks.Add(sink2);
			}
		}
		for (int k = 0; k < _orderedPartRepairs.Count; k++)
		{
			QueuedPartRepair qpr = _orderedPartRepairs[k];
			QueuedPartRepair.PartRepairSink sink3 = qpr.GetRepairSink(resourceType);
			if (sink3.CanReceive)
			{
				sinks.Add(sink3);
			}
		}
	}

	/// <summary>
	/// Returns the anticipated construction/deconstruction delta for the specified resource type.
	/// </summary>
	public int GetAnticipatedResourceDelta(ID<ResourceRules> resourceType)
	{
		return _anticipatedResourceDeltas.GetCount(resourceType);
	}

	/// <summary>
	/// Adds or subtracts the specified amount to or from the anticipated construction/deconstruction delta for the specified resource type.
	/// </summary>
	public void AddAnticipatedResourceDelta(ID<ResourceRules> resourceType, int delta)
	{
		_anticipatedResourceDeltas.AddCount(resourceType, delta);
	}

	/// <summary>
	/// Registers the specified nugget as one produced by deconstruction.
	/// This will make it eligible for retrieval back into storage.
	/// </summary>
	public void RegisterDeconstructionNugget(Nugget n)
	{
		if (n == null)
		{
			throw new ArgumentNullException("n");
		}
		_deconstructionNuggets.Add(n);
		RefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Returns whether the specified nugget is currently registered as one produced by deconstruction.
	/// </summary>
	public bool IsDeconstructionNugget(Nugget n)
	{
		if (n == null)
		{
			throw new ArgumentNullException("n");
		}
		return _deconstructionNuggets.Contains(n);
	}

	/// <summary>
	/// Fills the specified ShipCost object with the total anticipated cost of all construction activities.
	/// </summary>
	public void GetTotalAnticipatedCost(ShipCost cost)
	{
		if (cost == null)
		{
			throw new ArgumentNullException("cost");
		}
		foreach (var (resourceType, delta) in _anticipatedResourceDeltas)
		{
			cost.Resources.Add(resourceType, -delta);
		}
	}

	/// <summary>
	/// Returns the first part that should be constructed.
	/// </summary>
	public PartInfo? GetFirstPartToBuild()
	{
		PartInfo? first = null;
		for (int i = 0; i < _orderedPartAdds.Count; i++)
		{
			PartInfo pi = _orderedPartAdds[i].Part;
			if (first.HasValue)
			{
				PartInfo f = first.GetValueOrDefault();
				if (f.Rules.IsLowPriorityDeconstruction)
				{
					if (pi.Rules.IsLowPriorityDeconstruction && pi.CompareTo(f) < 0)
					{
						first = pi;
					}
				}
				else if (pi.Rules.IsLowPriorityDeconstruction || pi.CompareTo(f) < 0)
				{
					first = pi;
				}
			}
			else
			{
				first = pi;
			}
		}
		return first;
	}

	/// <summary>
	/// Writes the current state of this ConstructionManager to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("PartAdds", _orderedPartAdds);
		writer.WriteToPath("PartRemoves", _orderedPartRemoves);
		writer.WriteToPath("DoorAdds", _orderedDoorAdds);
		writer.WriteToPath("DoorRemoves", _orderedDoorRemoves);
		writer.WriteToPath("PartRepairs", _orderedPartRepairs);
		writer.WriteToPath("DeconstructionNuggets", _deconstructionNuggets);
	}

	/// <summary>
	/// Reads the current state of this ConstructionManager from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (reader.TryReadFromPath<List<QueuedPartConstruction>>("PartAdds", out var partAdds))
		{
			partAdds.Sort((QueuedPartConstruction p1, QueuedPartConstruction p2) => p1.Part.CompareTo(p2.Part));
			foreach (QueuedPartConstruction qpc in partAdds)
			{
				AddPartConstruct(qpc);
			}
		}
		if (reader.TryReadFromPath<List<QueuedPartDeconstruction>>("PartRemoves", out var partRemoves))
		{
			partRemoves.Sort((QueuedPartDeconstruction p1, QueuedPartDeconstruction p2) => PartComparer<Part>.Instance.Compare(p1.Part, p2.Part));
			foreach (QueuedPartDeconstruction qpd in partRemoves)
			{
				AddPartDeconstruct(qpd);
			}
		}
		if (reader.TryReadFromPath<List<QueuedDoorConstruction>>("DoorAdds", out var doorAdds))
		{
			doorAdds.Sort((QueuedDoorConstruction d1, QueuedDoorConstruction d2) => d1.Door.CompareTo(d2.Door));
			foreach (QueuedDoorConstruction qdc in doorAdds)
			{
				AddDoorConstruct(qdc);
			}
		}
		if (reader.TryReadFromPath<List<QueuedDoorDeconstruction>>("DoorRemoves", out var doorRemoves))
		{
			doorRemoves.Sort((QueuedDoorDeconstruction d1, QueuedDoorDeconstruction d2) => d1.Door.Location.CompareTo(d2.Door.Location));
			foreach (QueuedDoorDeconstruction qdd in doorRemoves)
			{
				AddDoorDeconstruct(qdd);
			}
		}
		if (reader.TryReadFromPath<List<QueuedPartRepair>>("PartRepairs", out var partRepairs))
		{
			partRepairs.RemoveAll((QueuedPartRepair queuedPartRepair) => queuedPartRepair == null);
			partRepairs.Sort((QueuedPartRepair p1, QueuedPartRepair p2) => PartComparer<Part>.Instance.Compare(p1.Part, p2.Part));
			foreach (QueuedPartRepair qpr in partRepairs)
			{
				AddPartRepair(qpr);
			}
		}
		reader.TryReadContentFromPath("DeconstructionNuggets", _deconstructionNuggets);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		bool prevAllowCrewExit = _allowCrewExit;
		_allowCrewExit = Ship.AllowAutoCrewExit;
		if (_allowCrewExit != prevAllowCrewExit)
		{
			RefreshAll();
		}
		if (!_allowCrewExit)
		{
			return;
		}
		using TempList<(IResourceSink, int)> sinksNeedingResources = TempList<(IResourceSink, int)>.Alloc();
		using TempList<IResourceSink> constructionSinks = TempList<IResourceSink>.Alloc();
		GetAllConstructionSinks(constructionSinks);
		bool disallowPartialConstruction = false;
		foreach (IResourceSink sink in constructionSinks)
		{
			int needed = sink.GetRemainingCapacity(sink.ResourceType, allowPreferredTypeMismatch: false);
			if (needed <= 0)
			{
				continue;
			}
			int scheduled = Ship.Resources.GetRequestedDelivery(sink, MPValueType.Confirmed);
			if (scheduled < needed)
			{
				sinksNeedingResources.Add((sink, needed - scheduled));
				if (!sink.AllowPartialConstruction)
				{
					disallowPartialConstruction = true;
				}
			}
		}
		HasSinksNeedingResources = sinksNeedingResources.Count > 0;
		for (int i = 0; i < Ship.Rules.ConstructionResourceSearchesPerTick; i++)
		{
			if (sinksNeedingResources.Count <= 0)
			{
				break;
			}
			var (sink2, amount) = Rand.RemoveElement(sinksNeedingResources);
			Ship.Resources.TransferConstructionResourcesTo(sink2.ResourceType, amount, sink2);
		}
		IReadOnlyList<QueuedPartDeconstruction> lowPriorityDeconstructions = QueuedPartDeconstruction.GetLowPriorityDeconstructions(Ship);
		for (int j = 0; j < lowPriorityDeconstructions.Count; j++)
		{
			RefreshReady(lowPriorityDeconstructions[j]);
		}
		if (disallowPartialConstruction && HasSinksNeedingResources && !Ship.Resources.HasConstructionTransferJobs() && !HasFullyReadyDeconstructions() && !HasFreeConstructionRepairProgress() && HasNegativeResources())
		{
			CancelAll(cancelPrePurchased: true);
		}
		if (_deconstructionNuggets.Count > 0 && !HasAnyResourceUsageQueued)
		{
			TempList<Nugget> toRemove = null;
			using TempDictionary<ID<ResourceRules>, int> excesses = TempDictionary<ID<ResourceRules>, int>.Alloc();
			int sinkSearchesRemaining = Ship.Rules.ConstructionNuggetSinkSearchesPerTick;
			int offset = Rand.Int32(0, _deconstructionNuggets.Count - 1);
			for (int k = 0; k < _deconstructionNuggets.Count; k++)
			{
				if (sinkSearchesRemaining <= 0)
				{
					break;
				}
				int index = Mathx.Wrap(k + offset, 0, _deconstructionNuggets.Count - 1);
				Nugget n = _deconstructionNuggets[index];
				if (n.Sim != Sim)
				{
					if (toRemove == null)
					{
						toRemove = TempList<Nugget>.Alloc();
					}
					toRemove.Add(n);
					continue;
				}
				if (!excesses.TryGetValue(n.ResourceType, out var excess))
				{
					excess = Ship.Resources.GetUsableConstructionResourceTotal(n.ResourceType, includeAnticipated: true) - Ship.Resources.GetResourceTotal(n.ResourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: true);
					excesses.Add(n.ResourceType, excess);
				}
				if (excess <= 0)
				{
					continue;
				}
				int anticipatedPickup = Ship.Resources.GetAnticipatedPickUp(n, MPValueType.Confirmed);
				int remainingQuantity = n.Quantity - anticipatedPickup;
				remainingQuantity = Mathx.Min(remainingQuantity, excess);
				while (remainingQuantity > 0 && sinkSearchesRemaining > 0)
				{
					IResourceSink sink3 = Ship.Resources.GetBestReceivingSink(n, remainingQuantity, MPValueType.Confirmed, out var capacity, allowDifferentShips: true, allowAirlockTraversal: true, excludeDeconstructionQueued: true);
					sinkSearchesRemaining--;
					if (sink3 != null)
					{
						int quantity = Mathx.Min(remainingQuantity, capacity);
						ResourceTransferJob transferJob = Ship.Resources.ManualResourceTransfer(n, sink3, quantity, sticky: false, TradeType.None, 0, autoCancel: false, confirmed: true, Ship.Jobs.AllocGlobalJobID());
						transferJob.PlayerTimeIssued = App.Clock.Time;
						remainingQuantity -= quantity;
						excess -= quantity;
						continue;
					}
					if (!HasAnyQueued)
					{
						_deconstructionNuggets.RemoveAt(index);
						k--;
					}
					break;
				}
				excesses[n.ResourceType] = excess;
				if (remainingQuantity <= 0)
				{
					_deconstructionNuggets.RemoveAt(index);
					k--;
				}
			}
			if (toRemove != null)
			{
				foreach (Nugget n2 in toRemove)
				{
					_deconstructionNuggets.Remove(n2);
				}
				toRemove.Dispose();
			}
		}
		if (!HasAnyQueued && _deconstructionNuggets.Count == 0)
		{
			RefreshFixedUpdatingEnabled();
		}
	}

	/// <summary>
	/// Returns whether this ships has negative anticipated construction resources.
	/// </summary>
	private bool HasNegativeResources()
	{
		foreach (ID<ResourceRules> resourceType in Ship.Rules.ConstructionResources)
		{
			int quantity = Ship.Resources.GetUsableConstructionResourceTotal(resourceType, includeAnticipated: true);
			if (quantity < 0)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there are any queued deconstructions currently ready.
	/// </summary>
	private bool HasFullyReadyDeconstructions()
	{
		if (!_orderedPartRemoves.Any((QueuedPartDeconstruction qpd) => qpd.IsReady == QueuedPartDeconstruction.ReadyState.Full))
		{
			return _orderedDoorRemoves.Any((QueuedDoorDeconstruction qdd) => qdd.IsReady);
		}
		return true;
	}

	/// <summary>
	/// Returns whether there are any ready part constructions or repairs where free progress can be made.
	/// </summary>
	private bool HasFreeConstructionRepairProgress()
	{
		for (int i = 0; i < _orderedPartAdds.Count; i++)
		{
			QueuedPartConstruction qpc = _orderedPartAdds[i];
			if (qpc.IsReady)
			{
				PartConstructionTracker tracker = qpc.GetTracker(out var _);
				if (tracker != null && tracker.Progress < tracker.MaxProgress)
				{
					return true;
				}
			}
		}
		for (int j = 0; j < _orderedPartRepairs.Count; j++)
		{
			QueuedPartRepair qpr = _orderedPartRepairs[j];
			if (qpr.IsReady)
			{
				PartRepairTracker tracker2 = PartRepairTracker.GetRepairTracker(qpr.Part);
				if (tracker2 != null && qpr.Part.Health < tracker2.MaxRepairHealth)
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Enables or disables fixed updating as necessary.
	/// </summary>
	private void RefreshFixedUpdatingEnabled()
	{
		FixedUpdatingEnabled = HasAnyQueued || _deconstructionNuggets.Count > 0;
	}

	/// <summary>
	/// Adds and tracks the specified QueuedPartConstruction.
	/// </summary>
	private void AddPartConstruct(QueuedPartConstruction qpc)
	{
		_partAdds.Add(qpc.Part, qpc);
		_orderedPartAdds.Add(qpc);
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			if (!_partAddsByCell.TryGetValue(cell, out List<QueuedPartConstruction> list))
			{
				_partAddsByCell.Add(cell, list = new List<QueuedPartConstruction>());
			}
			list.Add(qpc);
		}
		foreach (var cell2 in qpc.Part.Rules.GetProhibitedCells(qpc.Part.Location, qpc.Part.Rotation, qpc.Part.FlipX))
		{
			if (!_partAddsByProhibited.TryGetValue(cell2, out List<QueuedPartConstruction> list2))
			{
				_partAddsByProhibited.Add(cell2, list2 = new List<QueuedPartConstruction>());
			}
			list2.Add(qpc);
		}
		CrewCapacityDelta += qpc.Part.Rules.CrewCapacity;
		AddAnticipatedResourceDeltas(qpc.AnticipatedResourceDeltas);
		RefreshReady(qpc);
		RefreshPartRect(qpc.Part.Rect, null, null, doorsOnly: true);
		if (Ship.Parts.Count <= 1 && qpc.Part.Rules.IsLowPriorityDeconstruction)
		{
			for (int i = 0; i < _orderedPartAdds.Count; i++)
			{
				QueuedPartConstruction qpc2 = _orderedPartAdds[i];
				if (qpc2 != qpc && qpc2.IsReady)
				{
					RefreshReady(qpc2);
				}
			}
		}
		RefreshFixedUpdatingEnabled();
		if (qpc.IsBlocked)
		{
			_blockedAdds.Add(qpc);
		}
		qpc.ConstructionBlocked += OnPartConstructionBlocked;
		qpc.ConstructionUnblocked += OnPartConstructionUnblocked;
		PartConstructionQueued?.Invoke(qpc);
		AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Removes the <see cref="T:Cosmoteer.Ships.Construction.QueuedPartConstruction" /> associated with the specified PartInfo, if any.
	/// Immediately removes the queued construction from the construction manager and calls EnqueueDeterministic for all other behaviour.
	/// </summary>
	private bool TryRemovePartConstructDeterministic(PartInfo part)
	{
		if (!TryUntrackPartConstruct(part, out QueuedPartConstruction qpc))
		{
			return false;
		}
		Sim.EnqueueDeterministic(Ship.UniqueID, () =>
		{
			HandleRemovedPartConstruct(qpc);
		});
		return true;
	}

	/// <summary>
	/// Removes the QueuedPartConstruction associated with the specified PartInfo, if any.
	/// </summary>
	private bool TryRemovePartConstruct(PartInfo part)
	{
		if (!TryUntrackPartConstruct(part, out QueuedPartConstruction qpc))
		{
			return false;
		}
		HandleRemovedPartConstruct(qpc);
		return true;
	}

	/// <summary>
	/// Removes the <see cref="T:Cosmoteer.Ships.Construction.QueuedPartConstruction" /> associated with a <see cref="T:Cosmoteer.Ships.Parts.PartInfo" /> from the construction manager's collections, if it exists.
	/// </summary>
	private bool TryUntrackPartConstruct(PartInfo part, [NotNullWhen(true)] out QueuedPartConstruction? qpc)
	{
		if (!_partAdds.Remove(part, out qpc))
		{
			return false;
		}
		bool removed = _orderedPartAdds.Remove(qpc);
		foreach (IntVector2 cell in qpc.Part.Rect)
		{
			List<QueuedPartConstruction> list = _partAddsByCell[cell];
			removed = list.Remove(qpc);
			if (list.Count == 0)
			{
				_partAddsByCell.Remove(cell);
			}
		}
		foreach (var cell2 in qpc.Part.Rules.GetProhibitedCells(qpc.Part.Location, qpc.Part.Rotation, qpc.Part.FlipX))
		{
			List<QueuedPartConstruction> list2 = _partAddsByProhibited[cell2];
			removed = list2.Remove(qpc);
			if (list2.Count == 0)
			{
				_partAddsByProhibited.Remove(cell2);
			}
		}
		if (qpc.IsBlocked)
		{
			_blockedAdds.Remove(qpc);
		}
		qpc.ConstructionBlocked -= OnPartConstructionBlocked;
		qpc.ConstructionUnblocked -= OnPartConstructionUnblocked;
		return true;
	}

	/// <summary>
	/// Handles behaviour for a <see cref="T:Cosmoteer.Ships.Construction.QueuedPartConstruction" /> that has already been removed from the manager's collections.
	/// See <see cref="M:Cosmoteer.Ships.Construction.ConstructionManager.TryUntrackPartConstruct(Cosmoteer.Ships.Parts.PartInfo,Cosmoteer.Ships.Construction.QueuedPartConstruction@)" />.
	/// </summary>
	/// <param name="qpc"></param>
	private void HandleRemovedPartConstruct(QueuedPartConstruction qpc)
	{
		((IQueuedConstructionMembers)qpc).OnRemoved();
		RefreshPartRect(qpc.Part.Rect, null, null, doorsOnly: true);
		RefreshFixedUpdatingEnabled();
		if (Ship.Parts.Count <= 1 && qpc.IsReady)
		{
			RefreshAll();
		}
		SubtractAnticipatedResourceDeltas(qpc.AnticipatedResourceDeltas);
		CrewCapacityDelta -= qpc.Part.Rules.CrewCapacity;
		PartConstructionUnqueued?.Invoke(qpc);
		AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Adds and tracks the specified QueuedPartDeconstruction.
	/// </summary>
	private void AddPartDeconstruct(QueuedPartDeconstruction qpd)
	{
		_cachedHasHighPriorityParts = null;
		_partRemoves.Add(qpd.Part, qpd);
		_orderedPartRemoves.Add(qpd);
		foreach (IntVector2 cell in qpd.Part.Rect)
		{
			if (!_partRemovesByCell.TryGetValue(cell, out List<QueuedPartDeconstruction> list))
			{
				_partRemovesByCell.Add(cell, list = new List<QueuedPartDeconstruction>());
			}
			list.Add(qpd);
		}
		CrewCapacityDelta -= qpd.Part.Rules.CrewCapacity;
		AddAnticipatedResourceDeltas(qpd.AnticipatedResourceDeltas);
		RefreshReady(qpd);
		RefreshPartRect(qpd.Part.Rect, null, null, doorsOnly: true);
		RefreshFixedUpdatingEnabled();
		foreach (PartComponent pc in qpd.Part.Components)
		{
			(pc as IDeconstructionNotify)?.OnDeconstructing();
		}
		PartDeconstructionQueued?.Invoke(qpd);
		AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Removes the specified QueuedPartDeconstruction.
	/// </summary>
	private bool TryRemovePartDeconstruct(Part part)
	{
		if (_partRemoves.Remove(part, out QueuedPartDeconstruction qpd))
		{
			bool removed = _orderedPartRemoves.Remove(qpd);
			_cachedHasHighPriorityParts = null;
			foreach (IntVector2 cell in qpd.Part.Rect)
			{
				List<QueuedPartDeconstruction> list = _partRemovesByCell[cell];
				removed = list.Remove(qpd);
				if (list.Count == 0)
				{
					_partRemovesByCell.Remove(cell);
				}
			}
			((IQueuedConstructionMembers)qpd).OnRemoved();
			RefreshPartRect(qpd.Part.Rect, null, null, doorsOnly: true);
			RefreshFixedUpdatingEnabled();
			SubtractAnticipatedResourceDeltas(qpd.AnticipatedResourceDeltas);
			CrewCapacityDelta += qpd.Part.Rules.CrewCapacity;
			foreach (PartComponent pc in qpd.Part.Components)
			{
				(pc as IDeconstructionNotify)?.OnNotDeconstructing();
			}
			PartDeconstructionUnqueued?.Invoke(qpd);
			AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the specified QueuedPartDeconstruction.
	/// </summary>
	private bool TryRemovePartDeconstruct(PartInfo pi)
	{
		Part part = Ship.Parts.GetExactPart(pi);
		if (part != null)
		{
			return TryRemovePartDeconstruct(part);
		}
		return false;
	}

	/// <summary>
	/// Adds and tracks the specified QueuedDoorConstruction.
	/// </summary>
	private void AddDoorConstruct(QueuedDoorConstruction qdc)
	{
		_doorAdds.Add(qdc.Door, qdc);
		_orderedDoorAdds.Add(qdc);
		_AddToCell(qdc.Door.Location.Cell);
		_AddToCell(qdc.Door.Location.OppositeCell);
		_doorAddsByLoc.Add(qdc.Door.Location, qdc);
		AddAnticipatedResourceDeltas(qdc.AnticipatedResourceDeltas);
		RefreshReady(qdc);
		RefreshFixedUpdatingEnabled();
		DoorConstructionQueued?.Invoke(qdc);
		AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
		void _AddToCell(IntVector2 cell)
		{
			if (!_doorAddsByCell.TryGetValue(cell, out List<QueuedDoorConstruction> list))
			{
				_doorAddsByCell.Add(cell, list = new List<QueuedDoorConstruction>());
			}
			list.Add(qdc);
		}
	}

	/// <summary>
	/// Removes the QueuedDoorConstruction associated with the specified DoorInfo, if any.
	/// </summary>
	private bool TryRemoveDoorConstruct(DoorInfo door)
	{
		if (_doorAdds.Remove(door, out QueuedDoorConstruction qdc))
		{
			bool removed = _orderedDoorAdds.Remove(qdc);
			_RemoveFromCell(door.Location.Cell);
			_RemoveFromCell(door.Location.OppositeCell);
			_doorAddsByLoc.Remove(door.Location);
			((IQueuedConstructionMembers)qdc).OnRemoved();
			RefreshFixedUpdatingEnabled();
			SubtractAnticipatedResourceDeltas(qdc.AnticipatedResourceDeltas);
			DoorConstructionUnqueued?.Invoke(qdc);
			AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}
		return false;
		void _RemoveFromCell(IntVector2 cell)
		{
			List<QueuedDoorConstruction> list = _doorAddsByCell[cell];
			bool removed2 = list.Remove(qdc);
			if (list.Count == 0)
			{
				_doorAddsByCell.Remove(cell);
			}
		}
	}

	/// <summary>
	/// Adds and tracks the specified QueuedDoorDeconstruction.
	/// </summary>
	private void AddDoorDeconstruct(QueuedDoorDeconstruction qdd)
	{
		_doorRemoves.Add(qdd.Door, qdd);
		_orderedDoorRemoves.Add(qdd);
		_AddToCell(qdd.Door.Location.Cell);
		_AddToCell(qdd.Door.Location.OppositeCell);
		AddAnticipatedResourceDeltas(qdd.AnticipatedResourceDeltas);
		RefreshReady(qdd);
		RefreshFixedUpdatingEnabled();
		DoorDeconstructionQueued?.Invoke(qdd);
		AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
		void _AddToCell(IntVector2 cell)
		{
			if (!_doorRemovesByCell.TryGetValue(cell, out List<QueuedDoorDeconstruction> list))
			{
				_doorRemovesByCell.Add(cell, list = new List<QueuedDoorDeconstruction>());
			}
			list.Add(qdd);
		}
	}

	/// <summary>
	/// Removes the QueuedDoorDeconstruction associated with the specified DoorInfo, if any.
	/// </summary>
	private bool TryRemoveDoorDeconstruct(Door door)
	{
		if (_doorRemoves.Remove(door, out QueuedDoorDeconstruction qdd))
		{
			bool removed = _orderedDoorRemoves.Remove(qdd);
			_RemoveFromCell(door.Location.Cell);
			_RemoveFromCell(door.Location.OppositeCell);
			((IQueuedConstructionMembers)qdd).OnRemoved();
			RefreshFixedUpdatingEnabled();
			SubtractAnticipatedResourceDeltas(qdd.AnticipatedResourceDeltas);
			DoorDeconstructionUnqueued?.Invoke(qdd);
			AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}
		return false;
		void _RemoveFromCell(IntVector2 cell)
		{
			List<QueuedDoorDeconstruction> list = _doorRemovesByCell[cell];
			bool removed2 = list.Remove(qdd);
			if (list.Count == 0)
			{
				_doorRemovesByCell.Remove(cell);
			}
		}
	}

	/// <summary>
	/// Removes the specified QueuedDoorDeconstruction.
	/// </summary>
	private bool TryRemoveDoorDeconstruct(DoorInfo di)
	{
		Door door = Ship.Doors.GetExactDoor(di);
		if (door != null)
		{
			return TryRemoveDoorDeconstruct(door);
		}
		return false;
	}

	/// <summary>
	/// Adds and tracks the specified QueuedPartRepair.
	/// </summary>
	private void AddPartRepair(QueuedPartRepair qpr)
	{
		_partRepairs.Add(qpr.Part, qpr);
		_orderedPartRepairs.Add(qpr);
		AddAnticipatedResourceDeltas(qpr.AnticipatedResourceDeltas);
		RefreshReady(qpr);
		RefreshFixedUpdatingEnabled();
		PartRepairQueued?.Invoke(qpr);
		AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Removes the specified PartRepairState.
	/// </summary>
	private bool TryRemovePartRepair(Part part)
	{
		if (_partRepairs.Remove(part, out QueuedPartRepair qpr))
		{
			bool removed = _orderedPartRepairs.Remove(qpr);
			((IQueuedConstructionMembers)qpr).OnRemoved();
			RefreshFixedUpdatingEnabled();
			SubtractAnticipatedResourceDeltas(qpr.AnticipatedResourceDeltas);
			PartRepairUnqueued?.Invoke(qpr);
			AnyConstructionChanged?.Invoke(this, EventArgs.Empty);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when a physical part is added to the ship.
	/// </summary>
	private void OnPhysicalPartAdded(Part part)
	{
		_cachedHasHighPriorityParts = null;
		if (!_isDoingBatchUpdate)
		{
			RefreshPartRect(part.Rect, part.GetProhibitedCells(), part.Rules.ProhibitedBy);
		}
	}

	/// <summary>
	/// Called when a physical part is removed from the ship.
	/// </summary>
	private void OnPhysicalPartRemoved(Part part)
	{
		_cachedHasHighPriorityParts = null;
		if (_partRemoves.ContainsKey(part))
		{
			List<DoorInfo> doorsToRebuild = null;
			foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(part.Rect))
			{
				Door door = Ship.Doors[doorLoc];
				if (door != null && !_doorRemoves.ContainsKey(door))
				{
					if (doorsToRebuild == null)
					{
						doorsToRebuild = new List<DoorInfo>();
					}
					doorsToRebuild.Add(door);
				}
			}
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				if (TryRemovePartDeconstruct(part))
				{
					if (part.Rules.UnderlyingPart != default(ID<PartRules>) || part.Rules.UnderlyingPartPerTile != default(ID<PartRules>))
					{
						using TempHashSet<Part> tempHashSet = TempHashSet<Part>.Alloc();
						foreach (IntVector2 current in part.PhysicalRect)
						{
							Part part2 = Ship.Parts[current];
							if (part2 != null && tempHashSet.Add(part2) && !TryRemovePartConstruct(part2) && (part2.Rules.MatchesID(part.Rules.UnderlyingPart) || part2.Rules.MatchesID(part.Rules.UnderlyingPartPerTile)) && !IsDeconstructionQueued(part2, includeUnderlying: true))
							{
								AddPartDeconstruct(new QueuedPartDeconstruction(part2));
							}
						}
					}
					if (doorsToRebuild != null)
					{
						foreach (DoorInfo current2 in doorsToRebuild)
						{
							AddDoorConstruct(new QueuedDoorConstruction(Ship, current2, isRepair: false, allowPartialConstruction: false));
						}
					}
				}
			});
		}
		if (_partAdds.ContainsKey(part))
		{
			TryRemovePartConstructDeterministic(part);
		}
		else if (part.Health <= 0)
		{
			QueuedPartConstruction qpc = GetQueuedConstruction(part.Location, includeUnderlying: false);
			if (qpc != null)
			{
				PartInfo pi = qpc.Part;
				if (part.IsUnderlyingOf(pi, includeTempConstruction: false))
				{
					Sim.EnqueueDeterministic(Ship.UniqueID, () =>
					{
						if (TryRemovePartConstruct(pi))
						{
							foreach (PartInfo current in pi.GetUnderlyingConstructions())
							{
								TryRemovePartConstruct(current);
							}
							if (!Ship.DestroyedParts.HasPartAt(pi.Rect))
							{
								Ship.DestroyedParts.CreateDestroyedPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
							}
						}
					});
				}
			}
		}
		if (_partRepairs.ContainsKey(part))
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				TryRemovePartRepair(part);
			});
		}
		if (!_isDoingBatchUpdate)
		{
			RefreshPartRect(part.Rect, part.GetProhibitedCells(), part.Rules.ProhibitedBy);
			if (part.Rules.UnderlyingPart == default(ID<PartRules>) && part.Rules.UnderlyingPartPerTile == default(ID<PartRules>))
			{
				RefreshUnderlyingPartRemoves(part.Rect);
			}
		}
	}

	/// <summary>
	/// Called when a physical door as added to the ship.
	/// </summary>
	private void OnPhysicalDoorAdded(Door door)
	{
		if (!door.IsUnderConstruction)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				TryRemoveDoorConstruct(door);
			});
		}
	}

	/// <summary>
	/// Called when a physical door is removed from the ship.
	/// </summary>
	private void OnPhysicalDoorRemoved(Door door)
	{
		if ((door.Flags & DoorFlags.ConvertingToUnderConstruction) == 0)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				TryRemoveDoorDeconstruct(door);
			});
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		RefreshAll();
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		RefreshAll();
	}

	/// <summary>
	/// Called when a part's construction becomes blocked by something in its way.
	/// </summary>
	private void OnPartConstructionBlocked(object? sender, QueuedPartConstruction qpc)
	{
		lock (_blockedAdds)
		{
			_blockedAdds.Add(qpc);
		}
	}

	/// <summary>
	/// Called when a part's construction is no longer blocked.
	/// </summary>
	private void OnPartConstructionUnblocked(object? sender, QueuedPartConstruction qpc)
	{
		lock (_blockedAdds)
		{
			_blockedAdds.Remove(qpc);
		}
	}

	/// <summary>
	/// Refreshes the ready state of the specified object.
	/// </summary>
	private void RefreshReady(IQueuedConstructionMembers qcm)
	{
		qcm.RefreshReady(_allowCrewExit ? ((bool?)null) : new bool?(false));
	}

	/// <summary>
	/// Refreshes the ready state of all queued constructions, deconstructions, and repairs.
	/// </summary>
	private void RefreshAll()
	{
		for (int i = 0; i < _orderedPartAdds.Count; i++)
		{
			RefreshReady(_orderedPartAdds[i]);
		}
		for (int j = 0; j < _orderedPartRemoves.Count; j++)
		{
			RefreshReady(_orderedPartRemoves[j]);
		}
		for (int k = 0; k < _orderedDoorAdds.Count; k++)
		{
			RefreshReady(_orderedDoorAdds[k]);
		}
		for (int l = 0; l < _orderedDoorRemoves.Count; l++)
		{
			RefreshReady(_orderedDoorRemoves[l]);
		}
		for (int m = 0; m < _orderedPartRepairs.Count; m++)
		{
			RefreshReady(_orderedPartRepairs[m]);
		}
	}

	/// <summary>
	/// Refreshes the ready states of any constructions/deconstructions that may be affected
	/// by adding or removing the specified part.
	/// </summary>
	private void RefreshPartRect(IntRect partRect, IEnumerable<(ID<ProhibitCategory> Category, IntVector2 Cell)>? prohibitedCells = null, IEnumerable<ID<ProhibitCategory>>? prohibitedBy = null, bool doorsOnly = false)
	{
		if (!doorsOnly && Ship.Parts.Count <= 1)
		{
			RefreshAll();
			return;
		}
		foreach (IntVector2 adjCell in partRect.Inflate(1))
		{
			if (!doorsOnly)
			{
				if (_partAddsByCell.TryGetValue(adjCell, out List<QueuedPartConstruction> partAdds))
				{
					foreach (QueuedPartConstruction qpc in partAdds)
					{
						RefreshReady(qpc);
					}
				}
				if (prohibitedBy != null)
				{
					foreach (ID<ProhibitCategory> cat in prohibitedBy)
					{
						if (!_partAddsByProhibited.TryGetValue((cat, adjCell), out partAdds))
						{
							continue;
						}
						foreach (QueuedPartConstruction qpc2 in partAdds)
						{
							RefreshReady(qpc2);
						}
					}
				}
				if (_partRemovesByCell.TryGetValue(adjCell, out List<QueuedPartDeconstruction> partRemoves))
				{
					foreach (QueuedPartDeconstruction qpd in partRemoves)
					{
						RefreshReady(qpd);
					}
				}
			}
			if (_doorAddsByCell.TryGetValue(adjCell, out List<QueuedDoorConstruction> doorAdds))
			{
				foreach (QueuedDoorConstruction qdc in doorAdds)
				{
					RefreshReady(qdc);
				}
			}
			if (!_doorRemovesByCell.TryGetValue(adjCell, out List<QueuedDoorDeconstruction> doorRemoves))
			{
				continue;
			}
			foreach (QueuedDoorDeconstruction qdd in doorRemoves)
			{
				RefreshReady(qdd);
			}
		}
		if (doorsOnly || prohibitedCells == null)
		{
			return;
		}
		foreach (var prohibitedCell in prohibitedCells)
		{
			IntVector2 cell = prohibitedCell.Cell;
			if (_partAddsByCell.TryGetValue(cell, out List<QueuedPartConstruction> partAdds2))
			{
				foreach (QueuedPartConstruction qpc3 in partAdds2)
				{
					RefreshReady(qpc3);
				}
			}
			if (!_partRemovesByCell.TryGetValue(cell, out List<QueuedPartDeconstruction> partRemoves2))
			{
				continue;
			}
			foreach (QueuedPartDeconstruction qpd2 in partRemoves2)
			{
				RefreshReady(qpd2);
			}
		}
	}

	/// <summary>
	/// Refreshes the status of all underlying part removes that may be affected due to a change in the specified region.
	/// </summary>
	private void RefreshUnderlyingPartRemoves(IntRect affectedRegion)
	{
		using TempMinQueue<Part> queue = TempMinQueue<Part>.Alloc(Comparer<Part>.Create((Part p1, Part p2) =>
		{
			int num = p1.PhysicalRect.ManhattanDistanceTo(in affectedRegion);
			int value = p2.PhysicalRect.ManhattanDistanceTo(in affectedRegion);
			return num.CompareTo(value);
		}));
		using TempHashSet<Part> wanted = TempHashSet<Part>.Alloc();
		using TempHashSet<Part> found = TempHashSet<Part>.Alloc();
		foreach (IntVector2 cell in affectedRegion.Inflate(1))
		{
			Part part = Ship.Parts[cell, PartRectType.Physical];
			if (part != null)
			{
				if (found.Count == 0)
				{
					found.Add(part);
					queue.Enqueue(part);
				}
				else if (!found.Contains(part))
				{
					wanted.Add(part);
				}
			}
		}
		if (wanted.Count == 0)
		{
			return;
		}
		while (queue.Count > 0)
		{
			Part part2 = queue.Dequeue();
			if (_partRemoves.TryGetValue(part2, out QueuedPartDeconstruction qpd) && qpd.Part.Rules.IsUnderlying)
			{
				RefreshReady(qpd);
			}
			if (_partAddsByCell.TryGetValue(part2.Location, out List<QueuedPartConstruction> qpcList))
			{
				for (int i = 0; i < qpcList.Count; i++)
				{
					QueuedPartConstruction qpc = qpcList[i];
					if (qpc.Part.Rules.TempConstructionPartPerTile != default(ID<PartRules>))
					{
						RefreshReady(qpc);
					}
				}
			}
			AdjacencyFlags allowedAdj = part2.Rules.GetAllowedContiguity(part2.Rotation, part2.FlipX);
			foreach (var item in part2.PhysicalRect.GetAdjacentCellsWithAdjacency(allowedAdj))
			{
				var (cell2, adj) = item;
				if (affectedRegion.Contains(in cell2))
				{
					continue;
				}
				Part adjPart = Ship.Parts[cell2, PartRectType.Physical];
				if (adjPart == null)
				{
					continue;
				}
				AdjacencyFlags oppositeAdj = adjPart.Rules.GetAllowedContiguity(Mathx.Wrap(adjPart.Rotation + 2, 4), adjPart.FlipX);
				if ((adj & oppositeAdj) != 0 && found.Add(adjPart))
				{
					if (wanted.Remove(adjPart) && wanted.Count == 0)
					{
						return;
					}
					queue.Enqueue(adjPart);
				}
			}
		}
	}

	/// <summary>
	/// Adds the specified deltas to the total anticipated construction deltas.
	/// </summary>
	private void AddAnticipatedResourceDeltas(IReadOnlyDictionary<ID<ResourceRules>, int> deltas)
	{
		foreach (var (type, delta) in deltas)
		{
			_anticipatedResourceDeltas.AddCount(type, delta);
		}
	}

	/// <summary>
	/// Subtracts the specified deltas from the total anticipated construction deltas.
	/// </summary>
	private void SubtractAnticipatedResourceDeltas(IReadOnlyDictionary<ID<ResourceRules>, int> deltas)
	{
		foreach (var (type, delta) in deltas)
		{
			_anticipatedResourceDeltas.AddCount(type, -delta);
		}
	}
}
