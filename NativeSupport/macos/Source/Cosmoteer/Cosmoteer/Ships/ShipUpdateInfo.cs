using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Repairs;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships;

/// <summary>
/// Contains information about changes to be made to a single ship physical state or blueprints.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class ShipUpdateInfo : ReferenceCounted, ICloneable<ShipUpdateInfo>, ICloneable
{
	[Serialize]
	public readonly SortedSet<DoorInfo> DoorsToRemove = new SortedSet<DoorInfo>();

	[Serialize]
	public readonly SortedSet<PartInfo> PartsToRemove = new SortedSet<PartInfo>();

	[Serialize]
	public readonly SortedSet<PartInfo> PartsToAdd = new SortedSet<PartInfo>();

	[Serialize]
	public readonly SortedSet<DoorInfo> DoorsToAdd = new SortedSet<DoorInfo>();

	[Serialize]
	public readonly SortedSet<PartInfo> PartsToRepair = new SortedSet<PartInfo>();

	[Serialize]
	public int CrewToHireOrFire;

	[Serialize]
	public readonly SortedSet<ObjectID> CrewIDsToFire = new SortedSet<ObjectID>();

	[Serialize]
	public readonly HashSet<DoorInfo> BlueprintDoorsToRemove = new HashSet<DoorInfo>();

	[Serialize]
	public readonly HashSet<PartInfo> BlueprintPartsToRemove = new HashSet<PartInfo>();

	[Serialize]
	public readonly HashSet<PartInfo> BlueprintPartsToAdd = new HashSet<PartInfo>();

	[Serialize]
	public readonly HashSet<DoorInfo> BlueprintDoorsToAdd = new HashSet<DoorInfo>();

	[Serialize(Alias = "Ship")]
	private Ship? p_ship;

	/// <summary>
	/// Gets the Ship associated with this ShipUpdateInfo, or throws an exception if it is not associated with a ship.
	/// </summary>
	public Ship Ship => p_ship ?? throw new InvalidOperationException("ShipUpdateInfo isn't associated with a ship.");

	/// <summary>
	/// Gets whether this ShipUpdateInfo is associated with a ship.
	/// </summary>
	[MemberNotNullWhen(true, "p_ship")]
	public bool HasShip
	{
		[MemberNotNullWhen(true, "p_ship")]
		get
		{
			return p_ship != null;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will make any modifications to the ship's physical design.
	/// </summary>
	public bool HasPhysicalDesignModifications
	{
		get
		{
			if (DoorsToRemove.Count <= 0 && PartsToRemove.Count <= 0 && PartsToAdd.Count <= 0)
			{
				return DoorsToAdd.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will make any physical ship modifications.
	/// </summary>
	public bool HasPhysicalModifications
	{
		get
		{
			if (!HasPhysicalDesignModifications)
			{
				return PartsToRepair.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will make any modifications to a ship's crew.
	/// </summary>
	public bool HasCrewModifications
	{
		get
		{
			if (CrewToHireOrFire == 0)
			{
				return CrewIDsToFire.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will add crew to the ship.
	/// </summary>
	public bool HasCrewAdditions => CrewToHireOrFire > 0;

	/// <summary>
	/// Gets whether this ShipUpdateInfo will remove crew from the ship.
	/// </summary>
	public bool HasCrewRemovals
	{
		get
		{
			if (CrewToHireOrFire >= 0)
			{
				return CrewIDsToFire.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will make any ship blueprint modifications.
	/// </summary>
	public bool HasBlueprintModifications
	{
		get
		{
			if (BlueprintDoorsToRemove.Count <= 0 && BlueprintPartsToRemove.Count <= 0 && BlueprintPartsToAdd.Count <= 0)
			{
				return BlueprintDoorsToAdd.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will make any ship modifications.
	/// </summary>
	public bool HasModifications
	{
		get
		{
			if (!HasPhysicalModifications && !HasCrewModifications)
			{
				return HasBlueprintModifications;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets whether this ShipUpdateInfo will *add* anything to the ship's blueprints.
	/// </summary>
	public bool HasBlueprintAdditions
	{
		get
		{
			if (BlueprintPartsToAdd.Count <= 0)
			{
				return BlueprintDoorsToAdd.Count > 0;
			}
			return true;
		}
	}

	/// <summary>
	/// Sets up the recycler to work with ShipUpdateInfo.
	/// </summary>
	static ShipUpdateInfo()
	{
		ObjectPool<ShipUpdateInfo>.Allocator = () => new ShipUpdateInfo();
		ObjectPool<ShipUpdateInfo>.Initializer = delegate(ref ShipUpdateInfo sui)
		{
			sui._refCount = 1;
		};
	}

	/// <summary>
	/// Private constructor to enforce Alloc/Release pattern.
	/// </summary>
	private ShipUpdateInfo()
	{
	}

	/// <summary>
	/// Returns whether the physical updates of this ShipUpdateInfo exactly match those in the specified other ShipUpdateInfo.
	/// </summary>
	public bool MatchesPhysicalUpdates(ShipUpdateInfo other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (Ship == other.Ship && DoorsToRemove.SetEquals(other.DoorsToRemove) && PartsToRemove.SetEquals(other.PartsToRemove) && PartsToAdd.SetEquals(other.PartsToAdd) && DoorsToAdd.SetEquals(other.DoorsToAdd) && PartsToRepair.SetEquals(other.PartsToRepair) && CrewToHireOrFire == other.CrewToHireOrFire)
		{
			return CrewIDsToFire.SetEquals(other.CrewIDsToFire);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the blueprint updates of this ShipUpdateInfo exactly match those in the specified other ShipUpdateInfo.
	/// </summary>
	public bool MatchesBlueprintUpdates(ShipUpdateInfo other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (Ship == other.Ship && BlueprintDoorsToRemove.SetEquals(other.BlueprintDoorsToRemove) && BlueprintPartsToRemove.SetEquals(other.BlueprintPartsToRemove) && BlueprintPartsToAdd.SetEquals(other.BlueprintPartsToAdd))
		{
			return BlueprintDoorsToAdd.SetEquals(other.BlueprintDoorsToAdd);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the updates of this ShipUpdateInfo exactly match those in the specified other ShipUpdateInfo.
	/// </summary>
	public bool MatchesUpdates(ShipUpdateInfo other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		if (MatchesPhysicalUpdates(other))
		{
			return MatchesBlueprintUpdates(other);
		}
		return false;
	}

	/// <summary>
	/// Creates a copy of this ShipUpdateInfo.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Creates a copy of this ShipUpdateInfo.
	/// </summary>
	public ShipUpdateInfo Clone()
	{
		ShipUpdateInfo ret = Alloc(Ship);
		ret.DoorsToRemove.AddRange(DoorsToRemove);
		ret.PartsToRemove.AddRange(PartsToRemove);
		ret.PartsToAdd.AddRange(PartsToAdd);
		ret.DoorsToAdd.AddRange(DoorsToAdd);
		ret.PartsToRepair.AddRange(PartsToRepair);
		ret.CrewToHireOrFire = CrewToHireOrFire;
		ret.CrewIDsToFire.AddRange(CrewIDsToFire);
		ret.BlueprintDoorsToRemove.AddRange(BlueprintDoorsToRemove);
		ret.BlueprintPartsToRemove.AddRange(BlueprintPartsToRemove);
		ret.BlueprintPartsToAdd.AddRange(BlueprintPartsToAdd);
		ret.BlueprintDoorsToAdd.AddRange(BlueprintDoorsToAdd);
		return ret;
	}

	/// <summary>
	/// Removes all of the data from this ShipUpdateInfo.
	/// </summary>
	public void Clear()
	{
		DoorsToRemove.Clear();
		PartsToRemove.Clear();
		PartsToAdd.Clear();
		DoorsToAdd.Clear();
		PartsToRepair.Clear();
		CrewToHireOrFire = 0;
		CrewIDsToFire.Clear();
		BlueprintDoorsToRemove.Clear();
		BlueprintPartsToRemove.Clear();
		BlueprintPartsToAdd.Clear();
		BlueprintDoorsToAdd.Clear();
	}

	/// <summary>
	/// Returns a ShipUpdateInfo that will revert the changes made by this ShipUpdateInfo.
	/// The caller will be responsible for releasing the returned ShipUpdateInfo.
	/// </summary>
	public ShipUpdateInfo Reverse()
	{
		ShipUpdateInfo ret = Alloc(Ship);
		foreach (DoorInfo di in DoorsToRemove)
		{
			ret.DoorsToAdd.Add(di);
		}
		foreach (PartInfo pi in PartsToRemove)
		{
			ret.PartsToAdd.Add(pi);
		}
		foreach (PartInfo pi2 in PartsToAdd)
		{
			ret.PartsToRemove.Add(pi2);
		}
		foreach (DoorInfo di2 in DoorsToAdd)
		{
			ret.DoorsToRemove.Add(di2);
		}
		ret.CrewToHireOrFire = -CrewToHireOrFire + CrewIDsToFire.Count;
		foreach (DoorInfo di3 in BlueprintDoorsToRemove)
		{
			ret.BlueprintDoorsToAdd.Add(di3);
		}
		foreach (PartInfo pi3 in BlueprintPartsToRemove)
		{
			ret.BlueprintPartsToAdd.Add(pi3);
		}
		foreach (PartInfo pi4 in BlueprintPartsToAdd)
		{
			ret.BlueprintPartsToRemove.Add(pi4);
		}
		foreach (DoorInfo di4 in BlueprintDoorsToAdd)
		{
			ret.BlueprintDoorsToRemove.Add(di4);
		}
		return ret;
	}

	/// <summary>
	/// Removes all updates in the specified ShipUpdateInfo from this ShipUpdateInfo.
	/// </summary>
	public void Exclude(ShipUpdateInfo excluded)
	{
		if (excluded == null)
		{
			throw new ArgumentNullException("excluded");
		}
		foreach (DoorInfo di in excluded.DoorsToRemove)
		{
			DoorsToRemove.Remove(di);
		}
		foreach (PartInfo pi in excluded.PartsToRemove)
		{
			PartsToRemove.Remove(pi);
		}
		foreach (PartInfo pi2 in excluded.PartsToAdd)
		{
			PartsToAdd.Remove(pi2);
		}
		foreach (DoorInfo di2 in excluded.DoorsToAdd)
		{
			DoorsToAdd.Remove(di2);
		}
		foreach (PartInfo pi3 in excluded.PartsToRepair)
		{
			PartsToRepair.Remove(pi3);
		}
		CrewToHireOrFire -= excluded.CrewToHireOrFire;
		foreach (ObjectID id in excluded.CrewIDsToFire)
		{
			CrewIDsToFire.Remove(id);
		}
		foreach (DoorInfo di3 in excluded.BlueprintDoorsToRemove)
		{
			BlueprintDoorsToRemove.Remove(di3);
		}
		foreach (PartInfo pi4 in excluded.BlueprintPartsToRemove)
		{
			BlueprintPartsToRemove.Remove(pi4);
		}
		foreach (PartInfo pi5 in excluded.BlueprintPartsToAdd)
		{
			BlueprintPartsToAdd.Remove(pi5);
		}
		foreach (DoorInfo di4 in excluded.BlueprintDoorsToAdd)
		{
			BlueprintDoorsToAdd.Remove(di4);
		}
	}

	/// <summary>
	/// Sets the physical ship modifications to match the blueprint modifications.
	/// </summary>
	public void SetPhysicalToBlueprints()
	{
		PartsToAdd.Clear();
		PartsToAdd.AddRange(BlueprintPartsToAdd);
		PartsToRemove.Clear();
		PartsToRemove.AddRange(BlueprintPartsToRemove);
		DoorsToAdd.Clear();
		DoorsToAdd.AddRange(BlueprintDoorsToAdd);
		DoorsToRemove.Clear();
		DoorsToRemove.AddRange(BlueprintDoorsToRemove);
	}

	/// <summary>
	/// Returns whether the physical updates in this ShipUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApplyPhysical()
	{
		int crewCapacity = Ship.Crew.RemainingCrewCapacityWithConstruction;
		foreach (DoorInfo di in DoorsToRemove)
		{
			if (Ship.Doors.GetExactDoor(di.Rules, di.Location) == null)
			{
				return false;
			}
		}
		foreach (PartInfo pi in PartsToRemove)
		{
			Part part = Ship.Parts.GetExactPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
			if (part == null)
			{
				return false;
			}
			foreach (Door adjDoor in part.GetDoors())
			{
				if (!DoorsToRemove.Contains(adjDoor) && !_AllowsDoor(adjDoor.Location))
				{
					return false;
				}
			}
			crewCapacity -= pi.Rules.CrewCapacity;
		}
		bool isRepair = IsRepairOnly();
		ITextProvider tooltip;
		foreach (PartInfo pi2 in PartsToAdd)
		{
			if (Ship.Parts.HasPartAt(pi2.Rect, PartRectType.Normal, (Part p) => !PartsToRemove.Contains(p)))
			{
				return false;
			}
			if (Ship.Game.Mode.IsPartLocked(pi2.Rules, hasExisting: false, isRepair, out tooltip, Ship.Metadata.PlayerIndex))
			{
				return false;
			}
			crewCapacity += pi2.Rules.CrewCapacity;
		}
		foreach (DoorInfo di2 in DoorsToAdd)
		{
			if (Ship.Doors.HasDoorAt(di2.Location, (Door d) => !DoorsToRemove.Contains(d)))
			{
				return false;
			}
			if (!_AllowsDoor(di2.Location))
			{
				return false;
			}
			if (Ship.Game.Mode.IsDoorLocked(di2.Rules, hasExisting: false, isRepair, out tooltip))
			{
				return false;
			}
		}
		foreach (PartInfo pi3 in PartsToRepair)
		{
			if (Ship.Parts.GetExactPart(pi3.Rules, pi3.Location, pi3.Rotation, pi3.FlipX) == null)
			{
				return false;
			}
		}
		int crewDelta = CrewToHireOrFire - CrewIDsToFire.Count;
		if (crewDelta > 0)
		{
			if (crewDelta > crewCapacity)
			{
				return false;
			}
		}
		else if (crewDelta < 0 && -crewDelta > Ship.Crew.Assigned.Count)
		{
			return false;
		}
		if (CrewIDsToFire.Count > 0)
		{
			int crewIDsFound = 0;
			foreach (CrewSoul c in Ship.Crew.Assigned)
			{
				if (CrewIDsToFire.Contains(c.UniqueID))
				{
					crewIDsFound++;
				}
			}
			if (crewIDsFound < CrewIDsToFire.Count)
			{
				return false;
			}
		}
		return true;
		bool _AllowsDoor(DoorLocation doorLoc)
		{
			PartInfo? adjPart1 = GetCurrentPhysicalPartAtCell(doorLoc.Cell);
			PartInfo? adjPart2 = GetCurrentPhysicalPartAtCell(doorLoc.OppositeCell);
			return PartRules.AllowsDoorBetween(doorLoc, adjPart1?.Rules, adjPart1?.Location ?? IntVector2.Zero, adjPart1?.Rotation ?? 0, adjPart1?.FlipX ?? false, adjPart2?.Rules, adjPart2?.Location ?? IntVector2.Zero, adjPart2?.Rotation ?? 0, adjPart2?.FlipX ?? false);
		}
	}

	/// <summary>
	/// Returns whether the physical updates in this ShipUpdateInfo can be queued to the ConstructionManager without error.
	/// </summary>
	public bool CanQueuePhysical()
	{
		foreach (DoorInfo di in DoorsToRemove)
		{
			if (!HasExistingOrQueuedDoor(di))
			{
				return false;
			}
		}
		foreach (PartInfo pi in PartsToRemove)
		{
			if (!HasExistingOrQueuedPart(pi))
			{
				return false;
			}
			foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(pi.Rect))
			{
				DoorInfo? existingOrQueuedDoor = GetExistingOrQueuedDoor(doorLoc);
				if (existingOrQueuedDoor.HasValue)
				{
					DoorInfo adjDoor = existingOrQueuedDoor.GetValueOrDefault();
					if (!DoorsToRemove.Contains(adjDoor) && !_AllowsDoor(adjDoor.Location))
					{
						return false;
					}
				}
			}
		}
		bool isRepair = IsRepairOnly();
		foreach (PartInfo pi2 in PartsToAdd)
		{
			if (GetExistingOrQueuedPartsInside(pi2.Rect).Any((PartInfo p) => !PartsToRemove.Contains(p)))
			{
				return false;
			}
			if (Ship.Game.Mode.IsPartLocked(pi2.Rules, hasExisting: false, isRepair, out ITextProvider _, Ship.Metadata.PlayerIndex))
			{
				return false;
			}
		}
		foreach (DoorInfo di2 in DoorsToAdd)
		{
			DoorInfo? existingOrQueuedDoor = GetExistingOrQueuedDoor(di2.Location);
			if (existingOrQueuedDoor.HasValue)
			{
				DoorInfo existing = existingOrQueuedDoor.GetValueOrDefault();
				if (!DoorsToRemove.Contains(existing))
				{
					return false;
				}
			}
			if (!_AllowsDoor(di2.Location))
			{
				return false;
			}
		}
		foreach (PartInfo pi3 in PartsToRepair)
		{
			Part existing2 = Ship.Parts.GetExactPart(pi3.Rules, pi3.Location, pi3.Rotation, pi3.FlipX);
			if (existing2 == null)
			{
				return false;
			}
			if (!existing2.NeedsRepair)
			{
				return false;
			}
			if (existing2.IsUnderConstruction)
			{
				ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
				if (optionalConstructionManager != null && optionalConstructionManager.IsConstructionQueued(existing2))
				{
					return false;
				}
			}
			ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
			if (optionalConstructionManager2 != null && optionalConstructionManager2.IsDeconstructionQueued(existing2, includeUnderlying: true))
			{
				return false;
			}
			ConstructionManager? optionalConstructionManager3 = Ship.OptionalConstructionManager;
			if (optionalConstructionManager3 != null && optionalConstructionManager3.IsRepairQueued(existing2))
			{
				return false;
			}
		}
		return true;
		bool _AllowsDoor(DoorLocation doorLoc2)
		{
			PartInfo? adjPart1 = GetCurrentPhysicalOrQueuedPartAtCell(doorLoc2.Cell);
			PartInfo? adjPart2 = GetCurrentPhysicalOrQueuedPartAtCell(doorLoc2.OppositeCell);
			return PartRules.AllowsDoorBetween(doorLoc2, adjPart1?.Rules, adjPart1?.Location ?? IntVector2.Zero, adjPart1?.Rotation ?? 0, adjPart1?.FlipX ?? false, adjPart2?.Rules, adjPart2?.Location ?? IntVector2.Zero, adjPart2?.Rotation ?? 0, adjPart2?.FlipX ?? false);
		}
	}

	/// <summary>
	/// Returns whether the blueprint updates in this ShipUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApplyBlueprints()
	{
		foreach (DoorInfo di in BlueprintDoorsToRemove)
		{
			if (Ship.BlueprintDoors.GetExactDoor(di.Rules, di.Location) == null)
			{
				return false;
			}
		}
		foreach (PartInfo pi in BlueprintPartsToRemove)
		{
			BlueprintPart part = Ship.BlueprintParts.GetExactPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
			if (part == null)
			{
				return false;
			}
			foreach (BlueprintDoor adjDoor in part.GetBlueprintDoors())
			{
				if (!BlueprintDoorsToRemove.Contains(adjDoor) && !_AllowsDoor(adjDoor.Location))
				{
					return false;
				}
			}
		}
		foreach (PartInfo pi2 in BlueprintPartsToAdd)
		{
			if (Ship.BlueprintParts.HasPartAt(pi2.Rect, PartRectType.Normal, (BlueprintPart p) => !BlueprintPartsToRemove.Contains(p)))
			{
				return false;
			}
		}
		foreach (DoorInfo di2 in BlueprintDoorsToAdd)
		{
			if (Ship.BlueprintDoors.HasDoorAt(di2.Location, (BlueprintDoor d) => !BlueprintDoorsToRemove.Contains(d)))
			{
				return false;
			}
			if (!_AllowsDoor(di2.Location))
			{
				return false;
			}
			PartInfo? part2 = GetCurrentBlueprintPartAtCell(di2.Location.Cell);
			PartInfo? part3 = GetCurrentBlueprintPartAtCell(di2.Location.OppositeCell);
			if (part2.HasValue && CountBlueprintDoors(part2.Value) > part2.Value.Rules.MaxDoors)
			{
				return false;
			}
			if (part3.HasValue && CountBlueprintDoors(part3.Value) > part3.Value.Rules.MaxDoors)
			{
				return false;
			}
		}
		return true;
		bool _AllowsDoor(DoorLocation doorLoc)
		{
			PartInfo? adjPart1 = GetCurrentBlueprintPartAtCell(doorLoc.Cell);
			PartInfo? adjPart2 = GetCurrentBlueprintPartAtCell(doorLoc.OppositeCell);
			return PartRules.AllowsDoorBetween(doorLoc, adjPart1?.Rules, adjPart1?.Location ?? IntVector2.Zero, adjPart1?.Rotation ?? 0, adjPart1?.FlipX ?? false, adjPart2?.Rules, adjPart2?.Location ?? IntVector2.Zero, adjPart2?.Rotation ?? 0, adjPart2?.FlipX ?? false);
		}
	}

	/// <summary>
	/// Returns whether the updates in this ShipUpdateInfo can be applied without error.
	/// </summary>
	public bool CanApply(ConstructionMode constructionMode = ConstructionMode.InstantFree)
	{
		if (constructionMode == ConstructionMode.CrewResources)
		{
			return CanApplyBlueprints() && CanQueuePhysical();
		}
		return CanApplyBlueprints() && CanApplyPhysical();
	}

	/// <summary>
	/// Returns whether this ShipUpdateInfo makes only repairs.
	/// </summary>
	public bool IsRepairOnly()
	{
		if (HasBlueprintModifications || (!HasPhysicalModifications && !HasCrewModifications))
		{
			return false;
		}
		foreach (PartInfo pi in PartsToRemove)
		{
			Part part = Ship.Parts.GetExactPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
			if (part == null || ((part.Flags & PartFlags.SpawnedFromDestroyed) == 0 && !part.IsUnderlyingOfDestroyed))
			{
				return false;
			}
		}
		foreach (PartInfo pi2 in PartsToAdd)
		{
			if (Ship.DestroyedParts.GetExactPart(pi2.Rules, pi2.Location, pi2.Rotation, pi2.FlipX) == null)
			{
				return false;
			}
		}
		foreach (DoorInfo di in DoorsToAdd)
		{
			if (Ship.DestroyedDoors.GetExactDoor(di.Rules, di.Location) == null)
			{
				return false;
			}
		}
		if (CrewToHireOrFire < 0 || CrewIDsToFire.Count > 0)
		{
			return false;
		}
		if (CrewToHireOrFire > Ship.Crew.KilledCrew)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether any removed parts or doors will only give a partial resource refund.
	/// </summary>
	public bool IsPartialDeconstructionRefund()
	{
		SimModeManager mode = Ship.Sim.Mode;
		foreach (PartInfo item in PartsToRemove)
		{
			Part part = item.GetPart(Ship);
			if (part != null && mode.IsPartialDeconstructionRefund(part))
			{
				return true;
			}
		}
		foreach (PartInfo item2 in BlueprintPartsToRemove)
		{
			Part part2 = item2.GetPart(Ship);
			if (part2 != null && mode.IsPartialDeconstructionRefund(part2))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Applies the physical modifications of this update to the ship that it affects.
	/// Does *not* update the player's current money to reflect expenses or refunds.
	/// </summary>
	/// <param name="destroyBlocking">If true, any parts on other ships that are blocking construction will be destroyed.</param>
	public void ApplyPhysical(bool destroyBlocking = false, bool builtByPlayer = false, bool updateDestroyed = false, bool refreshShip = true)
	{
		if (!HasPhysicalModifications && !HasCrewModifications)
		{
			return;
		}
		Ship.PartNetworks.BeginBatchOperation();
		if (CrewIDsToFire.Count > 0)
		{
			using TempList<CrewSoul> crewToFire = TempList<CrewSoul>.Alloc();
			foreach (CrewSoul c in Ship.Crew.Assigned)
			{
				if (CrewIDsToFire.Contains(c.UniqueID))
				{
					crewToFire.Add(c);
				}
			}
			foreach (CrewSoul c2 in crewToFire)
			{
				c2.Delete(killed: false);
			}
		}
		int crewDelta = CrewToHireOrFire;
		foreach (DoorInfo item in DoorsToRemove)
		{
			Door door = item.GetDoor(Ship);
			if (door == null)
			{
				throw new Exception("Door to remove doesn't exist!");
			}
			Ship.Doors.RemoveDoor(door, destroyed: false);
		}
		using TempQueue<CrewSoul> soulCache = TempQueue<CrewSoul>.Alloc();
		foreach (PartInfo item2 in PartsToRemove)
		{
			Part part = item2.GetPart(Ship);
			if (part == null)
			{
				throw new Exception("Part to remove doesn't exist!");
			}
			IReadOnlyList<ShipCrew>? crewPresent = part.CrewPresent;
			if (crewPresent != null && crewPresent.Count > 0)
			{
				while (part.CrewPresent.Count > 0)
				{
					CrewSoul c3 = part.CrewPresent[0].Soul;
					if (c3.HomeShip == Ship && Ship.Sim.Mode.AllowRemoveCrew(Ship, automatic: true, out var _))
					{
						crewDelta++;
						soulCache.Enqueue(c3);
						c3.Delete(killed: false);
					}
					else
					{
						c3.ShipCrew.ConvertToSpaceCrew();
					}
				}
			}
			if (crewDelta < 0)
			{
				CrewSource source = CrewSource.GetOnPart(part);
				if (source != null)
				{
					while (source.AssignedCrew.Count > 0)
					{
						ReadOnlyCollection<CrewSoul> assignedCrew = source.AssignedCrew;
						CrewSoul c4 = assignedCrew[assignedCrew.Count - 1];
						c4.Delete(killed: false);
						crewDelta++;
					}
				}
			}
			Ship.Parts.RemovePart(part, PartsManager.CrewAction.Reset, destroyed: false, removeDoors: false, (PartReplacementInfo?)null);
		}
		foreach (PartInfo pi in PartsToAdd)
		{
			Part newPart = Ship.Parts.CreatePart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX, spawnedFromDestroyed: false, builtByPlayer);
			if (crewDelta > 0 && pi.Rules.CrewCapacity > 0)
			{
				CrewSource source2 = CrewSource.GetOnPart(newPart);
				int toSpawn = Mathx.Min(crewDelta, source2.Rules.Crew);
				Ship.Crew.CreateCrewsAtSource(source2, toSpawn, soulCache);
				crewDelta -= toSpawn;
			}
			if (updateDestroyed)
			{
				DestroyedPart dp = Ship.DestroyedParts.GetExactPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
				if (dp != null)
				{
					Ship.DestroyedParts.RemoveDestroyedPart(dp);
				}
			}
			if (!destroyBlocking)
			{
				continue;
			}
			RotRect rr = pi.Rect;
			rr = Ship.DetTransformShapeToWorld(rr);
			using TempList<Ship> blockingShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			Ship.Sim.Ships.DetFindIntersectingWith(rr, blockingShips, approximate: false, null, (Ship ship) => ship != Ship);
			foreach (Ship s in blockingShips)
			{
				using TempList<Part> blockingParts = TempList<Part>.Alloc();
				s.Parts.FindIntersectsWithWorldShape(rr, blockingParts);
				foreach (Part part2 in blockingParts)
				{
					part2.Flags |= PartFlags.SelfDestructing;
					part2.Health = 0;
				}
			}
		}
		foreach (DoorInfo di in DoorsToAdd)
		{
			Ship.Doors.CreateDoor(di.Rules, di.Location, builtByPlayer);
			if (updateDestroyed)
			{
				DestroyedDoor dd = Ship.DestroyedDoors[di.Location];
				if (dd != null && dd.Rules == di.Rules && dd.Location == di.Location)
				{
					Ship.DestroyedDoors.RemoveDestroyedDoor(dd);
				}
			}
		}
		foreach (PartInfo item3 in PartsToRepair)
		{
			Part part3 = item3.GetPart(Ship);
			if (part3 == null)
			{
				throw new Exception("Part to repair doesn't exist!");
			}
			PartRepairTracker.CompleteRepair(part3);
			if (part3.IsUnderConstruction)
			{
				PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part3);
				tracker.CompleteConstruction(instant: true, null);
			}
		}
		if (crewDelta > 0)
		{
			int crewTohire = Mathx.Min(crewDelta, Ship.Crew.RemainingCrewCapacityWithConstruction);
			Ship.Crew.CreateCrewsAtRandomParts(crewTohire, soulCache);
			Ship.Crew.KilledCrew = Mathx.Max(Ship.Crew.KilledCrew - crewTohire, 0);
		}
		else if (crewDelta < 0)
		{
			int crewToFire2 = Mathx.Min(-crewDelta, Ship.Crew.Assigned.Count);
			Ship.Crew.DeleteRandomAssigned(crewToFire2);
		}
		Ship.Crew.KilledCrew = Mathx.Min(Ship.Crew.KilledCrew, Ship.Crew.RemainingCrewCapacityWithConstruction + Ship.DestroyedParts.TotalCrewCapacity);
		Ship.PathContiguity.UpdateContiguity();
		foreach (CrewSoul c5 in Ship.Crew.Assigned)
		{
			CrewSource source3 = c5.CrewSource;
			if (source3 != null && !c5.HasPathTo(source3))
			{
				c5.ResetToSource();
			}
		}
		Ship.PartNetworks.EndBatchOperation();
		if (refreshShip)
		{
			RefreshShip();
		}
	}

	/// <summary>
	/// Refreshes the ship's fixtures and position after a ship update.
	/// This is done automatically by default unless turned off.
	/// </summary>
	public void RefreshShip()
	{
		Ship.Physics.ForceUpdateFixtures();
		Ship.Sim?.Ships.RefreshShipPosition(Ship);
	}

	/// <summary>
	/// Queues the physical modifications of this update with the ship's ConstructionManager.
	/// </summary>
	public void QueuePhysical(bool updateDestroyed = false, bool isRepair = false, bool allowPartialConstruction = false)
	{
		if (!HasPhysicalModifications && !HasCrewModifications)
		{
			return;
		}
		Ship.PartNetworks.BeginBatchOperation();
		if (CrewIDsToFire.Count > 0)
		{
			using TempList<CrewSoul> crewToFire = TempList<CrewSoul>.Alloc();
			foreach (CrewSoul c in Ship.Crew.Assigned)
			{
				if (CrewIDsToFire.Contains(c.UniqueID))
				{
					crewToFire.Add(c);
				}
			}
			foreach (CrewSoul c2 in crewToFire)
			{
				c2.Delete(killed: false);
			}
		}
		int crewDelta = CrewToHireOrFire;
		foreach (DoorInfo di in DoorsToRemove)
		{
			Ship.ConstructionManager.QueueDeconstructDoor(di);
		}
		foreach (PartInfo pi in PartsToRemove)
		{
			Ship.ConstructionManager.QueueDeconstructPart(pi);
			if (!(pi.Rules.UnderlyingPart != default(ID<PartRules>)) && !(pi.Rules.UnderlyingPartPerTile != default(ID<PartRules>)))
			{
				continue;
			}
			foreach (PartInfo underlying in GetExistingOrQueuedPartsInside(pi.Rect))
			{
				if ((underlying.Rules.MatchesID(pi.Rules.UnderlyingPart) || underlying.Rules.MatchesID(pi.Rules.UnderlyingPartPerTile)) && !PartsToRemove.Contains(underlying) && !PartsToAdd.Contains(underlying))
				{
					Ship.ConstructionManager.QueueDeconstructPart(underlying);
				}
			}
		}
		foreach (PartInfo pi2 in PartsToAdd)
		{
			Ship.ConstructionManager.QueueConstructPart(pi2, isRepair, allowPartialConstruction);
			if (updateDestroyed)
			{
				DestroyedPart dp = Ship.DestroyedParts.GetExactPart(pi2.Rules, pi2.Location, pi2.Rotation, pi2.FlipX);
				if (dp != null)
				{
					Ship.DestroyedParts.RemoveDestroyedPart(dp);
				}
			}
		}
		foreach (DoorInfo di2 in DoorsToAdd)
		{
			Ship.ConstructionManager.QueueConstructDoor(di2, isRepair, allowPartialConstruction);
			if (updateDestroyed)
			{
				DestroyedDoor dd = Ship.DestroyedDoors[di2.Location];
				if (dd != null && dd.Rules == di2.Rules && dd.Location == di2.Location)
				{
					Ship.DestroyedDoors.RemoveDestroyedDoor(dd);
				}
			}
		}
		foreach (PartInfo item in PartsToRepair)
		{
			Part part = item.GetPart(Ship);
			if (part == null)
			{
				throw new Exception("Part to repair doesn't exist!");
			}
			if (part.IsUnderConstruction)
			{
				Ship.ConstructionManager.QueueConstructPart(part, isRepair, allowPartialConstruction);
			}
			else
			{
				Ship.ConstructionManager.QueueRepairPart(part, allowPartialConstruction);
			}
		}
		if (crewDelta > 0)
		{
			int crewTohire = Mathx.Min(crewDelta, Ship.Crew.RemainingCrewCapacityWithConstruction);
			Ship.Crew.CreateCrewsAtRandomParts(crewTohire);
			Ship.Crew.KilledCrew = Mathx.Max(Ship.Crew.KilledCrew - crewTohire, 0);
		}
		else if (crewDelta < 0)
		{
			int crewToFire2 = Mathx.Min(-crewDelta, Ship.Crew.Assigned.Count);
			Ship.Crew.DeleteRandomAssigned(crewToFire2);
		}
		Ship.Crew.KilledCrew = Mathx.Min(Ship.Crew.KilledCrew, Ship.Crew.RemainingCrewCapacityWithConstruction + Ship.DestroyedParts.TotalCrewCapacity);
		Ship.PartNetworks.EndBatchOperation();
	}

	/// <summary>
	/// Temporarily applies the blueprint modifications of this update to the ship that it affects.
	/// </summary>
	public void ApplyBlueprints(Dictionary<PartInfo, BlueprintPart>? blueprintPartCache = null, Dictionary<DoorInfo, BlueprintDoor>? blueprintDoorCache = null, bool updateDestroyed = false)
	{
		if (!HasBlueprintModifications)
		{
			return;
		}
		Ship.BlueprintPartNetworks.BeginBatchOperation();
		foreach (DoorInfo di in BlueprintDoorsToRemove)
		{
			BlueprintDoor d = di.GetBlueprintDoor(Ship);
			if (d == null)
			{
				throw new Exception("Blueprint door to remove doesn't exist!");
			}
			Ship.BlueprintDoors.RemoveBlueprintDoor(d);
			blueprintDoorCache?.Add(di, d);
			if (updateDestroyed)
			{
				DestroyedDoor dd = Ship.DestroyedDoors[di.Location];
				if (dd != null && dd.Rules == di.Rules && dd.Location == di.Location)
				{
					Ship.DestroyedDoors.RemoveDestroyedDoor(dd);
				}
			}
		}
		foreach (PartInfo pi in BlueprintPartsToRemove)
		{
			BlueprintPart p = pi.GetBlueprintPart(Ship);
			if (p == null)
			{
				throw new Exception("Blueprint part to remove doesn't exist!");
			}
			Ship.BlueprintParts.RemoveBlueprintPart(p, removeDoors: false);
			blueprintPartCache?.Add(pi, p);
			if (updateDestroyed)
			{
				DestroyedPart dp = Ship.DestroyedParts.GetExactPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX);
				if (dp != null)
				{
					Ship.DestroyedParts.RemoveDestroyedPart(dp);
				}
			}
		}
		foreach (PartInfo pi2 in BlueprintPartsToAdd)
		{
			if (blueprintPartCache != null && blueprintPartCache.Remove(pi2, out BlueprintPart p2))
			{
				Ship.BlueprintParts.AddBlueprintPart(p2);
			}
			else
			{
				Ship.BlueprintParts.CreateBlueprintPart(pi2.Rules, pi2.Location, pi2.Rotation, pi2.FlipX);
			}
		}
		foreach (DoorInfo di2 in BlueprintDoorsToAdd)
		{
			if (blueprintDoorCache != null && blueprintDoorCache.Remove(di2, out BlueprintDoor d2))
			{
				Ship.BlueprintDoors.AddBlueprintDoor(d2, force: true);
			}
			else
			{
				Ship.BlueprintDoors.CreateBlueprintDoor(di2.Rules, di2.Location, force: true);
			}
		}
		Ship.BlueprintPartNetworks.EndBatchOperation();
	}

	/// <summary>
	/// Applies this update to the ship that it affects.
	/// Does *not* update the player's current money to reflect expenses or refunds.
	/// </summary>
	/// <param name="destroyBlocking">If true, any parts on other ships that are blocking construction will be destroyed.</param>
	public void Apply(ConstructionMode constructionMode = ConstructionMode.InstantFree, bool destroyBlocking = false, bool builtByPlayer = false, bool updateDestroyed = false, bool isRepair = false, bool allowPartialConstruction = false, Dictionary<PartInfo, BlueprintPart>? blueprintPartCache = null, Dictionary<DoorInfo, BlueprintDoor>? blueprintDoorCache = null)
	{
		switch (constructionMode)
		{
		case ConstructionMode.InstantFree:
		case ConstructionMode.InstantCredits:
		case ConstructionMode.InstantResources:
			ApplyBlueprints(blueprintPartCache, blueprintDoorCache, updateDestroyed);
			ApplyPhysical(destroyBlocking, builtByPlayer, updateDestroyed);
			break;
		case ConstructionMode.CrewResources:
			ApplyBlueprints(blueprintPartCache, blueprintDoorCache, updateDestroyed);
			QueuePhysical(updateDestroyed, isRepair, allowPartialConstruction);
			break;
		default:
			throw new ArgumentOutOfRangeException("constructionMode", constructionMode, null);
		}
	}

	/// <summary>
	/// Tests whether this update will leave the ship in a valid state.
	/// </summary>
	/// <param name="considerDestroyed">If true, then destroyed parts will be considered non-existing for the purpose of contiguity checking.</param>
	/// <param name="onInvalidPart">If not null, will be called for every invalid part.</param>
	public bool TestValidity(bool considerDestroyed, out InvalidReasons reasons, Action<BlueprintPart>? onInvalidPart = null)
	{
		using TempDictionary<PartInfo, BlueprintPart> blueprintPartCache = TempDictionary<PartInfo, BlueprintPart>.Alloc();
		using TempDictionary<DoorInfo, BlueprintDoor> blueprintDoorCache = TempDictionary<DoorInfo, BlueprintDoor>.Alloc();
		using (Ship.BlueprintParts.StartTempValidityCheckUpdate())
		{
			ApplyBlueprints(blueprintPartCache, blueprintDoorCache);
			bool valid = Ship.UpdateBlueprintValidity();
			reasons = Ship.BlueprintParts.InvalidReasons;
			if ((valid & considerDestroyed) && Ship.DestroyedParts.Count > 0)
			{
				using TempList<BlueprintPart> removedBlueprintParts = TempList<BlueprintPart>.Alloc();
				using TempList<BlueprintPart> addedBlueprintParts = TempList<BlueprintPart>.Alloc();
				foreach (DestroyedPart dp in Ship.DestroyedParts)
				{
					if (PartsToAdd.Contains(dp))
					{
						continue;
					}
					BlueprintPart bp = Ship.BlueprintParts.GetExactPart(new PartSaveData(dp));
					if (bp == null)
					{
						continue;
					}
					Ship.BlueprintContiguity.SimulateRemovePart(bp);
					removedBlueprintParts.Add(bp);
					foreach (PartInfo pi in GetExistingOrQueuedPartsInside(dp.Rect))
					{
						if (!PartsToRemove.Contains(pi))
						{
							BlueprintPart spawnedBP = new BlueprintPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX, isDoingTempValidityCheckUpdate: true);
							Ship.BlueprintContiguity.SimulateAddPart(spawnedBP);
							addedBlueprintParts.Add(spawnedBP);
						}
					}
				}
				valid = Ship.UpdateBlueprintValidity();
				reasons = Ship.BlueprintParts.InvalidReasons;
				foreach (BlueprintPart bp2 in removedBlueprintParts)
				{
					Ship.BlueprintContiguity.UndoSimulateRemovePart(bp2);
				}
				foreach (BlueprintPart spawnedBP2 in addedBlueprintParts)
				{
					Ship.BlueprintContiguity.UndoSimulateAddPart(spawnedBP2);
				}
			}
			if (!valid && onInvalidPart != null)
			{
				foreach (BlueprintPart bp3 in Ship.BlueprintParts.InvalidParts)
				{
					onInvalidPart(bp3);
				}
			}
			using ShipUpdateInfo rsui = Reverse();
			rsui.ApplyBlueprints(blueprintPartCache, blueprintDoorCache);
			Ship.UpdateBlueprintValidity();
			return valid;
		}
	}

	/// <summary>
	/// Tests whether this update is blocked by other objects in the game.
	/// </summary>
	public bool TestBlockage(bool ignoreJunk)
	{
		foreach (PartInfo pi in PartsToAdd)
		{
			if (TestBlockage(Ship, pi.Rect, ignoreJunk))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Calculates and returns the total cost of credits and resources of applying this update to the ship's physical state.
	/// </summary>
	/// <param name="billOfSale">If not null, individual expenses and refunds will be added to the specified bill of sale.</param>
	/// <param name="worldResourceRefundSpawnLocations">If not null, will be filled with the world-relative spawn locations of any resource refunds.</param>
	/// <param name="isBuild">If true, the calling method is building a part and going into debt is blocked.</param>
	/// <param name="refundStoredResources">If true, any resources in deleted storages will be added to the refund amount.</param>
	/// <param name="returnFinalCost">If true, the *final* cost to build (counting any resources that need purchasing) will be returned.</param>
	/// <param name="playerIndex">The index of the player who is paying, or null to use the local player. Must be specified by simulation code in order to be deterministic.</param>
	public ShipCost GetTotalPhysicalCost(MPValueType valueType, BillOfSale? billOfSale = null, Dictionary<ID<ResourceRules>, TempIntRouletteWheel<RotRect>>? worldResourceRefundSpawnLocations = null, bool returnFinalCost = true, bool isBuild = true, bool refundStoredResources = false, int? playerIndex = null)
	{
		ShipCost cost = ShipCost.Alloc();
		ShipCost itemCost = ((billOfSale != null) ? ShipCost.Alloc() : null);
		try
		{
			SimRoot sim = Ship.Sim;
			ConstructionMode conMode = sim.Mode.GetConstructionMode(Ship);
			using TempDictionary<ID<ResourceRules>, int> availableResources = (returnFinalCost ? TempDictionary<ID<ResourceRules>, int>.Alloc() : null);
			using TempDictionary<ID<ResourceRules>, CostedQuantities> buyableResources = (returnFinalCost ? TempDictionary<ID<ResourceRules>, CostedQuantities>.Alloc() : null);
			using TempDictionary<ID<ResourceRules>, CostedQuantities> refundableResources = (returnFinalCost ? TempDictionary<ID<ResourceRules>, CostedQuantities>.Alloc() : null);
			if (returnFinalCost)
			{
				Ship.Resources.GetUsableConstructionResources(availableResources, conMode == ConstructionMode.CrewResources, valueType);
				Ship.Resources.GetBuyableConstructionResources(buyableResources, valueType);
				Ship.Resources.GetRefundableConstructionResources(refundableResources, valueType);
			}
			foreach (DoorInfo di in DoorsToRemove)
			{
				Door door = di.GetDoor(Ship);
				switch (conMode)
				{
				case ConstructionMode.InstantCredits:
				{
					bool builtByPlayer = door?.IsBuiltByPlayer ?? Ship.IsHumanPlayerShip;
					int refund2 = sim.Mode.GetSaleRefund(di.Rules, builtByPlayer);
					cost.Credits -= refund2;
					_AddItemCreditCost(-refund2);
					break;
				}
				case ConstructionMode.InstantResources:
				case ConstructionMode.CrewResources:
				{
					if (door != null)
					{
						ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
						if (optionalConstructionManager == null || !optionalConstructionManager.IsConstructionQueued(door))
						{
							(ID<ResourceRules>, int)[] resources = di.Rules.Resources;
							for (int i = 0; i < resources.Length; i++)
							{
								(ID<ResourceRules>, int) tuple = resources[i];
								ID<ResourceRules> resourceType = tuple.Item1;
								int amount = tuple.Item2;
								int refund = sim.Nuggets.GetExpectedResourceDrop(resourceType, door);
								cost.Resources.AddCount(resourceType, -refund);
								_AddItemResourceCost(resourceType, -refund);
								_AddResourceRefundSpawnLoc(resourceType, amount, new Rect(di.Location.Center, in Vector2.Zero));
							}
							break;
						}
					}
					(ID<ResourceRules>, int)[] resources2 = di.Rules.Resources;
					for (int j = 0; j < resources2.Length; j++)
					{
						var (resourceType2, amount2) = resources2[j];
						cost.Resources.AddCount(resourceType2, -amount2);
						_AddItemResourceCost(resourceType2, -amount2);
						_AddResourceRefundSpawnLoc(resourceType2, amount2, new Rect(di.Location.Center, in Vector2.Zero));
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException();
				case ConstructionMode.InstantFree:
					break;
				}
				_FinishItemDeconstructionRefund(di.Rules.NameKey.Text);
			}
			foreach (PartInfo pi in PartsToRemove)
			{
				Part part = pi.GetPart(Ship);
				switch (conMode)
				{
				case ConstructionMode.InstantCredits:
					if (part == null)
					{
						int refund4 = sim.Mode.GetSaleRefund(pi.Rules, isPlayer: true) + sim.Mode.GetSpawnedResourceCost(pi, Ship, blueprintMode: false);
						cost.Credits -= refund4;
						_AddItemCreditCost(-refund4);
					}
					else
					{
						if ((part.Flags & PartFlags.SpawnedFromDestroyed) != 0)
						{
							break;
						}
						int refund4;
						if (part.IsUnderConstruction)
						{
							int totalCost = pi.Rules.Cost;
							int paidCost = totalCost - PartConstructionTracker.GetConstructionTracker(part).GetRemainingCreditCost();
							refund4 = (int)((totalCost > 0) ? ((long)sim.Mode.GetSaleRefund(pi.Rules, part.IsBuiltByPlayer) * (long)paidCost / totalCost) : 0);
							cost.Credits -= refund4;
							_AddItemCreditCost(-refund4);
							break;
						}
						refund4 = sim.Mode.GetSaleRefund(pi.Rules, part.IsBuiltByPlayer) + sim.Mode.GetSpawnedResourceCost(pi, Ship, blueprintMode: false);
						cost.Credits -= refund4 - part.CreditCostToRepair;
						_AddItemCreditCost(-refund4);
						if (billOfSale != null)
						{
							billOfSale.TotalRepairsCost.Credits += part.CreditCostToRepair;
						}
					}
					break;
				case ConstructionMode.InstantResources:
				case ConstructionMode.CrewResources:
				{
					if (part != null)
					{
						ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
						if (optionalConstructionManager2 == null || !optionalConstructionManager2.IsConstructionQueued(part))
						{
							(ID<ResourceRules>, int)[] resources3 = pi.Rules.Resources;
							for (int k = 0; k < resources3.Length; k++)
							{
								(ID<ResourceRules>, int) tuple3 = resources3[k];
								ID<ResourceRules> resourceType3 = tuple3.Item1;
								int amount3 = tuple3.Item2;
								int refund3 = ((part != null) ? sim.Nuggets.GetExpectedResourceDrop(resourceType3, part, includeUnderlying: true) : amount3);
								cost.Resources.AddCount(resourceType3, -refund3);
								_AddItemResourceCost(resourceType3, -refund3);
								_AddResourceRefundSpawnLoc(resourceType3, refund3, pi.Rect);
							}
							break;
						}
					}
					(ID<ResourceRules>, int)[] resources4 = pi.Rules.Resources;
					for (int l = 0; l < resources4.Length; l++)
					{
						var (resourceType4, amount4) = resources4[l];
						cost.Resources.AddCount(resourceType4, -amount4);
						_AddItemResourceCost(resourceType4, -amount4);
						_AddResourceRefundSpawnLoc(resourceType4, amount4, pi.Rect);
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException();
				case ConstructionMode.InstantFree:
					break;
				}
				_FinishItemDeconstructionRefund(pi.Rules.NameKey.Text);
				if (!refundStoredResources || part == null)
				{
					continue;
				}
				foreach (PartComponent pc in part.Components)
				{
					if (!(pc is TypedResourceGrid trg))
					{
						if (!(pc is FlexResourceGrid frg))
						{
							if (pc is ResourceStorage { HasResources: not false } brs && brs.ResourceTypeRules.ReturnToStorage)
							{
								cost.Resources.AddCount(brs.ResourceType, -brs.Resources);
								if (availableResources != null)
								{
									availableResources.AddCount(brs.ResourceType, -brs.Resources);
								}
								_AddResourceRefundSpawnLoc(brs.ResourceType, brs.Resources, part.Rect);
							}
							continue;
						}
						foreach (FlexResourceGrid.ResourceTile tile in frg)
						{
							if (tile.HasResources && tile.ResourceTypeRules.ReturnToStorage)
							{
								cost.Resources.AddCount(tile.ResourceType.Value, -tile.Resources);
								if (availableResources != null)
								{
									availableResources.AddCount(tile.ResourceType.Value, -tile.Resources);
								}
								_AddResourceRefundSpawnLoc(tile.ResourceType.Value, tile.Resources, tile.Rect);
							}
						}
					}
					else
					{
						if (!trg.HasResources || !trg.ResourceTypeRules.ReturnToStorage)
						{
							continue;
						}
						foreach (TypedResourceGrid.ResourceTile tile2 in trg)
						{
							if (tile2.HasResources)
							{
								cost.Resources.AddCount(trg.ResourceType, -tile2.Resources);
								if (availableResources != null)
								{
									availableResources.AddCount(trg.ResourceType, -tile2.Resources);
								}
								_AddResourceRefundSpawnLoc(trg.ResourceType, tile2.Resources, tile2.Rect);
							}
						}
					}
				}
			}
			foreach (PartInfo pi2 in PartsToAdd)
			{
				switch (conMode)
				{
				case ConstructionMode.InstantCredits:
				{
					int credits = pi2.Rules.Cost + sim.Mode.GetSpawnedResourceCost(pi2, Ship, blueprintMode: false);
					cost.Credits += credits;
					_AddItemCreditCost(credits);
					break;
				}
				case ConstructionMode.CrewResources:
				{
					ConstructionManager cm = Ship.OptionalConstructionManager;
					if (cm != null)
					{
						Part existing = Ship.Parts.GetExactPart(pi2);
						if (existing != null && cm.IsDeconstructionQueued(existing, includeUnderlying: true))
						{
							(ID<ResourceRules>, int)[] resources5 = pi2.Rules.Resources;
							for (int m = 0; m < resources5.Length; m++)
							{
								ID<ResourceRules> resourceType5 = resources5[m].Item1;
								int amount5 = sim.Nuggets.GetExpectedResourceDrop(resourceType5, existing, includeUnderlying: true);
								cost.Resources.AddCount(resourceType5, amount5);
								_AddItemResourceCost(resourceType5, amount5);
							}
							break;
						}
					}
					goto case ConstructionMode.InstantResources;
				}
				case ConstructionMode.InstantResources:
				{
					(ID<ResourceRules>, int)[] resources6 = pi2.Rules.Resources;
					for (int n = 0; n < resources6.Length; n++)
					{
						var (resourceType6, amount6) = resources6[n];
						cost.Resources.AddCount(resourceType6, amount6);
						_AddItemResourceCost(resourceType6, amount6);
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException();
				case ConstructionMode.InstantFree:
					break;
				}
				_FinishItemConstructionCost(pi2.Rules.NameKey.Text);
			}
			foreach (DoorInfo di2 in DoorsToAdd)
			{
				switch (conMode)
				{
				case ConstructionMode.InstantCredits:
				{
					int credits2 = di2.Rules.Cost;
					cost.Credits += credits2;
					_AddItemCreditCost(credits2);
					break;
				}
				case ConstructionMode.CrewResources:
				{
					ConstructionManager cm2 = Ship.OptionalConstructionManager;
					if (cm2 != null)
					{
						Door existing2 = Ship.Doors.GetExactDoor(di2);
						if (existing2 != null && cm2.IsDeconstructionQueued(existing2))
						{
							(ID<ResourceRules>, int)[] resources7 = di2.Rules.Resources;
							for (int num = 0; num < resources7.Length; num++)
							{
								ID<ResourceRules> resourceType7 = resources7[num].Item1;
								int amount7 = sim.Nuggets.GetExpectedResourceDrop(resourceType7, existing2);
								cost.Resources.AddCount(resourceType7, amount7);
								_AddItemResourceCost(resourceType7, amount7);
							}
							break;
						}
					}
					goto case ConstructionMode.InstantResources;
				}
				case ConstructionMode.InstantResources:
				{
					(ID<ResourceRules>, int)[] resources8 = di2.Rules.Resources;
					for (int num2 = 0; num2 < resources8.Length; num2++)
					{
						var (resourceType8, amount8) = resources8[num2];
						cost.Resources.AddCount(resourceType8, amount8);
						_AddItemResourceCost(resourceType8, amount8);
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException();
				case ConstructionMode.InstantFree:
					break;
				}
				_FinishItemConstructionCost(di2.Rules.NameKey.Text);
			}
			foreach (PartInfo item in PartsToRepair)
			{
				Part part2 = item.GetPart(Ship);
				if (part2 == null)
				{
					continue;
				}
				switch (conMode)
				{
				case ConstructionMode.InstantCredits:
				{
					int credits3 = (part2.IsUnderConstruction ? PartConstructionTracker.GetConstructionTracker(part2).GetRemainingCreditCost() : part2.CreditCostToRepair);
					cost.Credits += credits3;
					if (billOfSale != null)
					{
						billOfSale.TotalRepairsCost.Credits += credits3;
					}
					break;
				}
				case ConstructionMode.InstantResources:
				case ConstructionMode.CrewResources:
				{
					if (part2.IsUnderConstruction)
					{
						PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part2);
						(ID<ResourceRules>, int)[] resources9 = part2.Rules.Resources;
						for (int num3 = 0; num3 < resources9.Length; num3++)
						{
							ID<ResourceRules> resourceType9 = resources9[num3].Item1;
							int c = tracker.GetRemainingResourcesNeeded(resourceType9);
							cost.Resources.AddCount(resourceType9, c);
							BillOfSale? billOfSale2 = billOfSale;
							if (billOfSale2 != null)
							{
								billOfSale2.TotalRepairsCost.Resources.AddCount(resourceType9, c);
							}
						}
						break;
					}
					PartRepairTracker tracker2 = PartRepairTracker.GetRepairTracker(part2);
					if (tracker2 != null)
					{
						(ID<ResourceRules>, int)[] resources10 = part2.Rules.Resources;
						for (int num4 = 0; num4 < resources10.Length; num4++)
						{
							ID<ResourceRules> resourceType10 = resources10[num4].Item1;
							int c2 = tracker2.GetRemainingResourcesNeeded(resourceType10);
							cost.Resources.AddCount(resourceType10, c2);
							BillOfSale? billOfSale3 = billOfSale;
							if (billOfSale3 != null)
							{
								billOfSale3.TotalRepairsCost.Resources.AddCount(resourceType10, c2);
							}
						}
						break;
					}
					float damageFraction = part2.NonSalvageDamageFraction;
					bool builtByPlayer2 = (part2.Flags & PartFlags.BuiltByPlayer) != 0;
					(ID<ResourceRules>, int)[] resources11 = part2.Rules.Resources;
					for (int num5 = 0; num5 < resources11.Length; num5++)
					{
						(ID<ResourceRules>, int) tuple7 = resources11[num5];
						ID<ResourceRules> resourceType11 = tuple7.Item1;
						int amount9 = tuple7.Item2;
						int c3 = sim.Mode.GetRepairCost(resourceType11.GetResourceRules(), amount9, damageFraction, builtByPlayer2);
						cost.Resources.AddCount(resourceType11, c3);
						BillOfSale? billOfSale4 = billOfSale;
						if (billOfSale4 != null)
						{
							billOfSale4.TotalRepairsCost.Resources.AddCount(resourceType11, c3);
						}
					}
					break;
				}
				default:
					throw new ArgumentOutOfRangeException();
				case ConstructionMode.InstantFree:
					break;
				}
			}
			Ship.Sim.Mode.AllowRemoveCrew(Ship, automatic: true, out var refundCrew);
			if (((CrewToHireOrFire > 0) | refundCrew) && conMode != ConstructionMode.InstantFree)
			{
				cost.Credits += CrewToHireOrFire * GameApp.Rules.Crew.CostPerCrew;
				if (billOfSale != null)
				{
					billOfSale.CrewHired += CrewToHireOrFire;
				}
			}
			if (returnFinalCost)
			{
				ShipCost finalCost = ShipCost.GetItemFinalCost(sim, cost, availableResources, buyableResources, refundableResources, billOfSale, isBuild, addNeededResourceCosts: false, playerIndex);
				cost.Dispose();
				cost = finalCost;
				foreach (CostedQuantities list in buyableResources.Values)
				{
					list.Dispose();
				}
				foreach (CostedQuantities list2 in refundableResources.Values)
				{
					list2.Dispose();
				}
			}
			return cost;
		}
		finally
		{
			if (itemCost != null)
			{
				((IDisposable)itemCost).Dispose();
			}
		}
		void _AddItemCreditCost(int num6)
		{
			if (itemCost != null)
			{
				itemCost.Credits += num6;
			}
		}
		void _AddItemResourceCost(ID<ResourceRules> key, int toAdd)
		{
			ShipCost shipCost = itemCost;
			if (shipCost != null)
			{
				shipCost.Resources.AddCount(key, toAdd);
			}
		}
		void _AddResourceRefundSpawnLoc(ID<ResourceRules> key, int weight, Rect localRect)
		{
			if (worldResourceRefundSpawnLocations != null)
			{
				RotRect worldRect = Ship.DetTransformShapeToWorld((RotRect)localRect);
				if (!worldResourceRefundSpawnLocations.TryGetValue(key, out TempIntRouletteWheel<RotRect> rouletteWheel))
				{
					worldResourceRefundSpawnLocations.Add(key, rouletteWheel = TempIntRouletteWheel<RotRect>.Alloc());
				}
				rouletteWheel.Add(worldRect, weight);
			}
		}
		void _FinishItemConstructionCost(string itemName)
		{
			if (itemCost != null && billOfSale != null)
			{
				billOfSale.AddConstructionCost(itemName, itemCost);
				itemCost.Clear();
			}
		}
		void _FinishItemDeconstructionRefund(string itemName)
		{
			if (itemCost != null && billOfSale != null)
			{
				billOfSale.AddDeconstructionRefund(itemName, itemCost);
				itemCost.Clear();
			}
		}
	}

	/// <summary>
	/// Calculates and returns the total cost in credits and resources of applying this update to the ship's blueprints.
	/// </summary>
	public ShipCost GetTotalBlueprintCost()
	{
		ShipCost cost = ShipCost.Alloc();
		int crewDelta = 0;
		ConstructionMode conMode = Ship.Sim.Mode.GetConstructionMode(Ship);
		foreach (DoorInfo di in BlueprintDoorsToRemove)
		{
			switch (conMode)
			{
			case ConstructionMode.InstantCredits:
				cost.Credits -= Ship.Sim.Mode.GetSaleRefund(di.Rules, isPlayer: true);
				break;
			case ConstructionMode.InstantResources:
			case ConstructionMode.CrewResources:
			{
				(ID<ResourceRules>, int)[] resources = di.Rules.Resources;
				for (int i = 0; i < resources.Length; i++)
				{
					var (resourceType, amount) = resources[i];
					cost.Resources.AddCount(resourceType, -amount);
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			case ConstructionMode.InstantFree:
				break;
			}
		}
		foreach (PartInfo pi in BlueprintPartsToRemove)
		{
			switch (conMode)
			{
			case ConstructionMode.InstantCredits:
				cost.Credits -= Ship.Sim.Mode.GetSaleRefund(pi.Rules, isPlayer: true) + Ship.Sim.Mode.GetSpawnedResourceCost(pi, Ship, blueprintMode: true);
				break;
			case ConstructionMode.InstantResources:
			case ConstructionMode.CrewResources:
			{
				(ID<ResourceRules>, int)[] resources2 = pi.Rules.Resources;
				for (int j = 0; j < resources2.Length; j++)
				{
					var (resourceType2, amount2) = resources2[j];
					cost.Resources.AddCount(resourceType2, -amount2);
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			case ConstructionMode.InstantFree:
				break;
			}
			crewDelta -= pi.Rules.CrewCapacity;
		}
		foreach (PartInfo pi2 in BlueprintPartsToAdd)
		{
			switch (conMode)
			{
			case ConstructionMode.InstantCredits:
				cost.Credits += pi2.Rules.Cost + Ship.Sim.Mode.GetSpawnedResourceCost(pi2, Ship, blueprintMode: true);
				break;
			case ConstructionMode.InstantResources:
			case ConstructionMode.CrewResources:
			{
				(ID<ResourceRules>, int)[] resources3 = pi2.Rules.Resources;
				for (int k = 0; k < resources3.Length; k++)
				{
					var (resourceType3, amount3) = resources3[k];
					cost.Resources.AddCount(resourceType3, amount3);
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			case ConstructionMode.InstantFree:
				break;
			}
			crewDelta += pi2.Rules.CrewCapacity;
		}
		foreach (DoorInfo di2 in BlueprintDoorsToAdd)
		{
			switch (conMode)
			{
			case ConstructionMode.InstantCredits:
				cost.Credits += di2.Rules.Cost;
				break;
			case ConstructionMode.InstantResources:
			case ConstructionMode.CrewResources:
			{
				(ID<ResourceRules>, int)[] resources4 = di2.Rules.Resources;
				for (int l = 0; l < resources4.Length; l++)
				{
					var (resourceType4, amount4) = resources4[l];
					cost.Resources.AddCount(resourceType4, amount4);
				}
				break;
			}
			default:
				throw new ArgumentOutOfRangeException();
			case ConstructionMode.InstantFree:
				break;
			}
		}
		bool refundCrew = default;
		if (crewDelta > 0 && Ship.Sim.Mode.AllowAddCrew(Ship, automatic: true) && conMode != ConstructionMode.InstantFree)
		{
			cost.Credits += crewDelta * GameApp.Rules.Crew.CostPerCrew;
		}
		else if (((crewDelta < 0 && Ship.Sim.Mode.AllowRemoveCrew(Ship, automatic: true, out refundCrew)) & refundCrew) && conMode != ConstructionMode.InstantFree)
		{
			cost.Credits -= crewDelta * GameApp.Rules.Crew.CostPerCrew;
		}
		return cost;
	}

	/// <summary>
	/// Returns the net total change in physical part command points that will be caused by this ShipUpdateInfo.
	/// </summary>
	public int GetNetPhysicalCommandPointDelta()
	{
		int net = 0;
		foreach (PartInfo item in PartsToAdd)
		{
			net += item.Rules.CommandPointsDelta;
		}
		foreach (PartInfo item2 in PartsToRemove)
		{
			net -= item2.Rules.CommandPointsDelta;
		}
		return net;
	}

	/// <summary>
	/// Returns the net total change in blueprint part command points that will be caused by this ShipUpdateInfo.
	/// </summary>
	public int GetNetBlueprintCommandPointDelta()
	{
		int net = 0;
		foreach (PartInfo item in BlueprintPartsToAdd)
		{
			net += item.Rules.CommandPointsDelta;
		}
		foreach (PartInfo item2 in BlueprintPartsToRemove)
		{
			net -= item2.Rules.CommandPointsDelta;
		}
		return net;
	}

	/// <summary>
	/// Adds the necessary info to perform the construction steps outlined by the specified construction flags.
	/// </summary>
	public bool TryConstruct(ConstructionFlags flags = ConstructionFlags.Default, int maxCrewToHire = int.MaxValue, bool checkBlocked = true)
	{
		int originalRemainingCrewCapacity = Ship.Crew.RemainingCrewCapacityWithConstruction;
		int remainingCrewCapacity = originalRemainingCrewCapacity;
		if ((flags & ConstructionFlags.MatchBlueprints) != 0)
		{
			if (checkBlocked)
			{
				foreach (BlueprintPart part in Ship.BlueprintParts.UnmatchedParts)
				{
					if (TestBlockage(Ship, part.Rect, ignoreJunk: true))
					{
						return false;
					}
				}
			}
			foreach (Door door in Ship.Doors.UnmatchedDoors)
			{
				DoorsToRemove.Add(door);
			}
			foreach (Part part2 in Ship.Parts.UnmatchedParts)
			{
				PartsToRemove.Add(part2);
				remainingCrewCapacity -= part2.Rules.CrewCapacity;
			}
			ConstructionManager cm = Ship.OptionalConstructionManager;
			if (cm != null)
			{
				foreach (QueuedDoorConstruction qdc in cm.QueuedDoorConstructions)
				{
					if (Ship.BlueprintDoors.GetExactDoor(qdc.Door) == null)
					{
						DoorsToRemove.Add(qdc.Door);
					}
				}
				foreach (QueuedPartConstruction qpc in cm.QueuedPartConstructions)
				{
					if (!qpc.IsUnderlying && Ship.BlueprintParts.GetExactPart(qpc.Part) == null)
					{
						PartsToRemove.Add(qpc.Part);
					}
				}
			}
			foreach (BlueprintPart part3 in Ship.BlueprintParts.UnmatchedParts)
			{
				PartsToAdd.Add(part3);
				remainingCrewCapacity += part3.Rules.CrewCapacity;
			}
			foreach (BlueprintDoor door2 in Ship.BlueprintDoors.UnmatchedDoors)
			{
				DoorsToAdd.Add(door2);
			}
		}
		else if ((flags & ConstructionFlags.RebuildDestroyed) != 0)
		{
			if (checkBlocked)
			{
				foreach (DestroyedPart part4 in Ship.DestroyedParts)
				{
					if (TestBlockage(Ship, part4.Rect, ignoreJunk: true))
					{
						return false;
					}
				}
			}
			foreach (DestroyedPart destroyedPart in Ship.DestroyedParts)
			{
				PartsToAdd.Add(destroyedPart);
				remainingCrewCapacity += destroyedPart.Rules.CrewCapacity;
				foreach (PartInfo pi in GetExistingOrQueuedPartsInside(destroyedPart.Rect))
				{
					PartsToRemove.Add(pi);
					remainingCrewCapacity -= pi.Rules.CrewCapacity;
				}
			}
			foreach (DestroyedDoor destroyedDoor in Ship.DestroyedDoors)
			{
				DoorsToAdd.Add(destroyedDoor);
			}
		}
		if ((flags & ConstructionFlags.RepairExisting) != 0)
		{
			foreach (Part part5 in Ship.Parts.RepairableParts.DamagedRepairableParts)
			{
				if (!PartsToRemove.Contains(part5))
				{
					PartsToRepair.Add(part5);
				}
			}
			foreach (Part part6 in Ship.Parts.RepairableParts.SoftRepairableParts)
			{
				if (!PartsToRemove.Contains(part6))
				{
					PartsToRepair.Add(part6);
				}
			}
		}
		if ((flags & ConstructionFlags.HireCrew) != 0 && remainingCrewCapacity > 0)
		{
			CrewToHireOrFire = Mathx.Min(remainingCrewCapacity, maxCrewToHire);
		}
		else if ((flags & ConstructionFlags.FireCrew) != 0 && remainingCrewCapacity < 0 && remainingCrewCapacity < Ship.Crew.RemainingCrewCapacity)
		{
			int crewCapacityDelta = remainingCrewCapacity - Mathx.Min(originalRemainingCrewCapacity, 0);
			if (crewCapacityDelta < 0)
			{
				CrewToHireOrFire = crewCapacityDelta;
			}
		}
		return true;
	}

	/// <summary>
	/// Adds the necessary info to add the specified blueprint part to the specified ship.
	/// </summary>
	/// <param name="part"></param>
	/// <param name="loc"></param>
	/// <param name="rot"></param>
	/// <param name="flipX"></param>
	/// <param name="mirrorPhysical">If true, a corresponding physical part will be added as well.</param>
	/// <param name="allowOverwrite">If true, existing parts may be overwritten by the new part.</param>
	/// <param name="addDoors">If true, doors for this part will be automatically added.</param>
	/// <param name="hireCrew">If true, crew will be hired if the added part provides crew capacity. Crew will be fired if capacity is reduced regardless of this parameter.</param>
	/// <param name="reasons">The reasons, if any, why the parts couldn't be added.</param>
	/// <param name="force">If true, this will always succeed even if the specified part is currently illegal for addition.</param>
	/// <returns>False if the part cannot be added.</returns>
	public bool TryAddBlueprintPart(PartRules part, IntVector2 loc, int rot, bool flipX, bool mirrorPhysical, bool allowOverwrite, bool addDoors, bool hireCrew, out InvalidReasons reasons, bool force = false)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		using TempList<PartInfo> parts = TempList<PartInfo>.Alloc();
		parts.Add(new PartInfo(part, loc, rot, flipX));
		return TryAddBlueprintParts(parts, mirrorPhysical, allowOverwrite, addDoors, hireCrew, out reasons, null, force);
	}

	/// <summary>
	/// Adds the necessary info to add the specified blueprint parts to the specified ship.
	/// </summary>
	/// <param name="mirrorPhysical">If true, corresponding physical parts will be added as well.</param>
	/// <param name="allowOverwrite">If true, existing parts may be overwritten by the new parts.</param>
	/// <param name="addDoors">If true, doors for the new parts will be automatically added.</param>
	/// <param name="hireCrew">If true, crew will be hired if the added parts provides crew capacity. Crew will be fired if capacity is reduced regardless of this parameter.</param>
	/// <param name="reasons">The reasons, if any, why the parts couldn't be added.</param>
	/// <param name="tryAddSpecificDoors">If not null, an attempt will be made to add these doors to the ship. These doors will be added before the automatic doors.</param>
	/// <param name="force">If true, this will always succeed even if any of the specified parts are currently illegal for addition.</param>
	/// <returns>False if any of the parts cannot be added.</returns>
	public bool TryAddBlueprintParts(List<PartInfo> parts, bool mirrorPhysical, bool allowOverwrite, bool addDoors, bool hireCrew, out InvalidReasons reasons, List<DoorInfo>? tryAddSpecificDoors = null, bool force = false)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		if (!force)
		{
			if (!allowOverwrite)
			{
				foreach (PartInfo pi in parts)
				{
					if (Ship.BlueprintParts.HasPartAt(pi.Rect))
					{
						reasons = InvalidReasons.ExistingPart;
						return false;
					}
				}
			}
			if (mirrorPhysical)
			{
				using ShipUpdateInfo sui = Alloc(Ship);
				sui.TryAddBlueprintParts(parts, mirrorPhysical: false, allowOverwrite: true, addDoors: false, hireCrew: false, out var _, null, force: true);
				if (!sui.TestValidity(considerDestroyed: true, out reasons))
				{
					return false;
				}
				if (Ship.Sim != null)
				{
					foreach (PartInfo pi2 in parts)
					{
						if (TestBlockage(Ship, pi2.Rect, ignoreJunk: true))
						{
							reasons = InvalidReasons.Blocked;
							return false;
						}
					}
				}
			}
		}
		using TempList<PartInfo> partsToAdd = TempList<PartInfo>.Alloc();
		foreach (PartInfo pi3 in parts)
		{
			if (Ship.BlueprintParts.GetExactPart(pi3.Rules, pi3.Location, pi3.Rotation, pi3.FlipX) == null)
			{
				partsToAdd.Add(pi3);
			}
		}
		if (partsToAdd.Count == 0 && (tryAddSpecificDoors == null || tryAddSpecificDoors.Count == 0))
		{
			reasons = InvalidReasons.None;
			return true;
		}
		int totalProvidedCrewCapacity = 0;
		foreach (PartInfo pi4 in partsToAdd)
		{
			BlueprintPartsToAdd.Add(pi4);
			if (mirrorPhysical)
			{
				PartsToAdd.Add(pi4);
				totalProvidedCrewCapacity += pi4.Rules.CrewCapacity;
			}
		}
		int originalRemainingCrewCapacity = Ship.Crew.RemainingCrewCapacityWithConstruction;
		int remainingCrewCapacity = originalRemainingCrewCapacity + totalProvidedCrewCapacity;
		if (allowOverwrite)
		{
			using TempHashSet<IntVector2> cellsToRemove = TempHashSet<IntVector2>.Alloc();
			foreach (PartInfo item in partsToAdd)
			{
				foreach (IntVector2 cellToRemove in item.Rect)
				{
					cellsToRemove.Add(cellToRemove);
				}
			}
			foreach (IntVector2 cellToRemove2 in cellsToRemove)
			{
				BlueprintPart partToRemove = Ship.BlueprintParts[cellToRemove2];
				if (partToRemove == null || !BlueprintPartsToRemove.Add(partToRemove))
				{
					continue;
				}
				if (mirrorPhysical)
				{
					foreach (PartInfo pi5 in GetExistingOrQueuedPartsInside(partToRemove.Rect))
					{
						PartsToRemove.Add(pi5);
						remainingCrewCapacity -= pi5.Rules.CrewCapacity;
					}
				}
				foreach (IntVector2 cellToReAdd in partToRemove.PhysicalRect)
				{
					if (!cellsToRemove.Contains(cellToReAdd) && partToRemove.Rules.EditorReplacementPartID != default(ID<PartRules>))
					{
						PartInfo pi6 = new PartInfo(partToRemove.Rules.ShipRules.PartsByID[partToRemove.Rules.EditorReplacementPartID], cellToReAdd, 0, flipX: false);
						BlueprintPartsToAdd.Add(pi6);
						if (mirrorPhysical)
						{
							PartsToAdd.Add(pi6);
							remainingCrewCapacity += pi6.Rules.CrewCapacity;
						}
					}
				}
				foreach (BlueprintDoor doorToRemove in partToRemove.GetBlueprintDoors())
				{
					PartInfo? adjPart1 = GetCurrentBlueprintPartAtCell(doorToRemove.Location.Cell, PartRectType.Normal, mirrorPhysical);
					PartInfo? adjPart2 = GetCurrentBlueprintPartAtCell(doorToRemove.Location.OppositeCell, PartRectType.Normal, mirrorPhysical);
					if (!PartRules.AllowsDoorBetween(doorToRemove.Location, adjPart1?.Rules, adjPart1?.Location ?? IntVector2.Zero, adjPart1?.Rotation ?? 0, adjPart1?.FlipX ?? false, adjPart2?.Rules, adjPart2?.Location ?? IntVector2.Zero, adjPart2?.Rotation ?? 0, adjPart2?.FlipX ?? false))
					{
						BlueprintDoorsToRemove.Add(doorToRemove);
						if (mirrorPhysical && HasExistingOrQueuedDoor(doorToRemove))
						{
							DoorsToRemove.Add(doorToRemove);
						}
					}
				}
			}
		}
		foreach (PartInfo pi7 in partsToAdd)
		{
			if (pi7.Rules.MaxDoors >= int.MaxValue)
			{
				continue;
			}
			int count = 0;
			foreach (DoorInfo di in GetBlueprintDoors(pi7))
			{
				count++;
				if (count > pi7.Rules.MaxDoors)
				{
					BlueprintDoorsToRemove.Add(di);
					if (mirrorPhysical && HasExistingOrQueuedDoor(di))
					{
						DoorsToRemove.Add(di);
					}
				}
			}
		}
		TempDictionary<PartInfo, int> partDoorCounts;
		if (tryAddSpecificDoors != null)
		{
			partDoorCounts = TempDictionary<PartInfo, int>.Alloc();
			try
			{
				foreach (DoorInfo tryAddSpecificDoor in tryAddSpecificDoors)
				{
					DoorInfo di2 = tryAddSpecificDoor;
					PartInfo? pi8 = GetCurrentBlueprintPartAtCell(di2.Location.Cell, PartRectType.Normal, mirrorPhysical);
					PartInfo? pi9 = GetCurrentBlueprintPartAtCell(di2.Location.OppositeCell, PartRectType.Normal, mirrorPhysical);
					if (!_CheckAllowed() || !_CheckDoorCount(pi8) || !_CheckDoorCount(pi9))
					{
						continue;
					}
					_AddDoorCount(pi8);
					_AddDoorCount(pi9);
					if (BlueprintDoorsToRemove.Contains(di2))
					{
						BlueprintDoorsToRemove.Remove(di2);
						if (mirrorPhysical)
						{
							DoorsToRemove.Remove(di2);
						}
						continue;
					}
					BlueprintDoor existingDoor = Ship.BlueprintDoors[di2.Location];
					if (existingDoor == null)
					{
						BlueprintDoorsToAdd.Add(di2);
						if (mirrorPhysical)
						{
							DoorsToAdd.Add(di2);
						}
					}
					else if (di2 != existingDoor)
					{
						BlueprintDoorsToRemove.Add(existingDoor);
						BlueprintDoorsToAdd.Add(di2);
						if (mirrorPhysical)
						{
							DoorsToRemove.Add(existingDoor);
							DoorsToAdd.Add(di2);
						}
					}
					bool _CheckAllowed()
					{
						return PartRules.AllowsDoorBetween(di2.Location, pi8?.Rules, pi8?.Location ?? IntVector2.Zero, pi8?.Rotation ?? 0, pi8?.FlipX ?? false, pi9?.Rules, pi9?.Location ?? IntVector2.Zero, pi9?.Rotation ?? 0, pi9?.FlipX ?? false);
					}
				}
			}
			finally
			{
				if (partDoorCounts != null)
				{
					((IDisposable)partDoorCounts).Dispose();
				}
			}
		}
		if (addDoors)
		{
			foreach (PartInfo pi10 in partsToAdd)
			{
				IntRect physicalRect = pi10.Rules.GetPhysicalRect(pi10.Location, pi10.Rotation, pi10.FlipX);
				if (!Ship.BlueprintParts.HasPartAdjacentTo(physicalRect, PartRectType.Physical))
				{
					continue;
				}
				foreach (DoorLocation doorLoc in GetAutomaticBlueprintDoorLocations(pi10.Rules, pi10.Location, pi10.Rotation, pi10.FlipX, mirrorPhysical, (DoorLocation dl) => !parts.Any((PartInfo partInfo) => partInfo.Rect.Contains(in dl.Cell)) || !parts.Any((PartInfo partInfo) => partInfo.Rect.Contains(dl.OppositeCell))))
				{
					BlueprintDoor existingDoor2 = Ship.BlueprintDoors[doorLoc];
					if (existingDoor2 != null && BlueprintDoorsToRemove.Contains(existingDoor2))
					{
						BlueprintDoorsToRemove.Remove(existingDoor2);
						if (mirrorPhysical && HasExistingOrQueuedDoor(existingDoor2))
						{
							DoorsToRemove.Remove(existingDoor2);
						}
					}
					else if (!Ship.BlueprintDoors.HasDoorAt(doorLoc) && Ship.Rules.DefaultDoor != null)
					{
						DoorInfo di3 = new DoorInfo(Ship.Rules.DefaultDoor, doorLoc);
						BlueprintDoorsToAdd.Add(di3);
						if (mirrorPhysical)
						{
							DoorsToAdd.Add(di3);
						}
					}
				}
			}
		}
		if (mirrorPhysical)
		{
			if (remainingCrewCapacity < 0 && remainingCrewCapacity < Ship.Crew.RemainingCrewCapacity)
			{
				int crewCapacityDelta = remainingCrewCapacity - originalRemainingCrewCapacity;
				if (crewCapacityDelta < 0)
				{
					CrewToHireOrFire = crewCapacityDelta;
				}
			}
			else if (((remainingCrewCapacity > 0) & hireCrew) && totalProvidedCrewCapacity > 0)
			{
				using ShipCost cost = GetTotalPhysicalCost(MPValueType.Confirmed);
				int remainingMoney = Ship.Game.LocalPlayerSpendableMoney - cost.Credits;
				int crewCanAfford = ((Ship.Sim.Mode.GetConstructionMode(Ship) == ConstructionMode.InstantFree) ? int.MaxValue : (remainingMoney / GameApp.Rules.Crew.CostPerCrew));
				int crewToHire = Mathx.Min(crewCanAfford, Mathx.Min(remainingCrewCapacity, totalProvidedCrewCapacity));
				CrewToHireOrFire = crewToHire;
			}
		}
		reasons = InvalidReasons.None;
		return true;
		void _AddDoorCount(PartInfo? partInfo)
		{
			if (partInfo.HasValue)
			{
				if (!partDoorCounts.TryGetValue(partInfo.Value, out var count2))
				{
					count2 = CountBlueprintDoors(partInfo.Value);
				}
				partDoorCounts[partInfo.Value] = count2 + 1;
			}
		}
		bool _CheckDoorCount(PartInfo? partInfo)
		{
			if (!partInfo.HasValue)
			{
				return true;
			}
			if (!partDoorCounts.TryGetValue(partInfo.Value, out var count2))
			{
				count2 = CountBlueprintDoors(partInfo.Value);
			}
			return count2 < partInfo.Value.Rules.MaxDoors;
		}
	}

	/// <summary>
	/// Adds the necessary info to add the specified blueprint door to the specified ship.
	/// </summary>
	/// <param name="mirrorPhysical">If true, a corresponding physical door will be added as well.</param>
	/// <param name="allowOverwrite">If true, existing doors may be overwritten by the new door.</param>
	/// <param name="force">If true, this will always succeed even if the specified door is currently illegal for addition.</param>
	/// <returns>False if the door cannot be added.</returns>
	public bool TryAddBlueprintDoor(DoorRules door, DoorLocation loc, bool mirrorPhysical, bool allowOverwrite, bool force = false)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		using TempList<DoorInfo> doors = TempList<DoorInfo>.Alloc();
		doors.Add(new DoorInfo(door, loc));
		return TryAddBlueprintDoors(doors, mirrorPhysical, allowOverwrite, force);
	}

	/// <summary>
	/// Adds the necessary info to add the specified blueprint doors to the specified ship.
	/// </summary>
	/// <param name="mirrorPhysical">If true, a corresponding physical door will be added as well.</param>
	/// <param name="allowOverwrite">If true, existing doors may be overwritten by the new door.</param>
	/// <param name="force">If true, this will always succeed even if the specified door is currently illegal for addition.</param>
	/// <returns>False if the door cannot be added.</returns>
	public bool TryAddBlueprintDoors(List<DoorInfo> doors, bool mirrorPhysical, bool allowOverwrite, bool force = false)
	{
		if (doors == null)
		{
			throw new ArgumentNullException("doors");
		}
		TempDictionary<BlueprintPart, int> partDoorCounts;
		if (!force)
		{
			partDoorCounts = TempDictionary<BlueprintPart, int>.Alloc();
			try
			{
				foreach (DoorInfo di in doors)
				{
					if (!Ship.BlueprintDoors.CanAddDoorAt(di.Location, allowOverwrite, checkMaxDoors: false, mirrorPhysical))
					{
						return false;
					}
					BlueprintPart part1 = Ship.BlueprintParts[di.Location.Cell];
					if (part1 != null)
					{
						_AddDoorCount(part1);
					}
					BlueprintPart part2 = Ship.BlueprintParts[di.Location.OppositeCell];
					if (part2 != null)
					{
						_AddDoorCount(part2);
					}
				}
				foreach (var (part3, count) in partDoorCounts)
				{
					if (count <= part3.Rules.MaxDoors)
					{
						continue;
					}
					int existingCount = Ship.BlueprintDoors.CountBordering(part3);
					if (count - existingCount > part3.Rules.MaxDoors)
					{
						return false;
					}
					int toRemove = count - part3.Rules.MaxDoors;
					if (toRemove > 0)
					{
						foreach (BlueprintDoor bd in part3.GetBlueprintDoors())
						{
							if (!doors.Contains(bd))
							{
								BlueprintDoorsToRemove.Add(bd);
								if (mirrorPhysical && HasExistingOrQueuedDoor(bd))
								{
									DoorsToRemove.Add(bd);
								}
							}
							toRemove--;
							if (toRemove <= 0)
							{
								break;
							}
						}
					}
					if (toRemove > 0)
					{
						return false;
					}
				}
			}
			finally
			{
				if (partDoorCounts != null)
				{
					((IDisposable)partDoorCounts).Dispose();
				}
			}
		}
		foreach (DoorInfo di2 in doors)
		{
			DoorInfo offsetDi = new DoorInfo(di2.Rules, di2.Location);
			if (Ship.BlueprintDoors.GetExactDoor(offsetDi.Rules, offsetDi.Location) != null)
			{
				return true;
			}
			if (allowOverwrite && Ship.BlueprintDoors.HasDoorAt(offsetDi.Location))
			{
				BlueprintDoor existingDoor = Ship.BlueprintDoors[offsetDi.Location];
				if (existingDoor != null)
				{
					BlueprintDoorsToRemove.Add(existingDoor);
					if (mirrorPhysical && HasExistingOrQueuedDoor(existingDoor))
					{
						DoorsToRemove.Add(existingDoor);
					}
				}
			}
			BlueprintDoorsToAdd.Add(offsetDi);
			if (mirrorPhysical)
			{
				DoorsToAdd.Add(offsetDi);
			}
		}
		return true;
		void _AddDoorCount(BlueprintPart blueprintPart2)
		{
			if (partDoorCounts.TryGetValue(blueprintPart2, out var count2))
			{
				partDoorCounts[blueprintPart2] = count2 + 1;
			}
			else
			{
				partDoorCounts.Add(blueprintPart2, Ship.BlueprintDoors.CountBordering(blueprintPart2) + 1);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to remove the specified blueprint part.
	/// </summary>
	/// <param name="mirrorPhysical">If true, the corresponding physical part will be removed as well.</param>
	/// <param name="reasons">The reasons, if any, why the parts can't be removed.</param>
	/// <param name="force">If true, this will always succeed even if the specified part is currently illegal for removal.</param>
	/// <param name="grabbed">If true, corridor tiles may be left in the removed part's place.</param>
	/// <returns>False if the part cannot be removed.</returns>
	public bool TryRemoveBlueprintPart(BlueprintPart part, bool mirrorPhysical, out InvalidReasons reasons, bool force = false, bool grabbed = false)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		using TempList<BlueprintPart> parts = TempList<BlueprintPart>.Alloc();
		parts.Add(part);
		return TryRemoveBlueprintParts(parts, mirrorPhysical, out reasons, force, grabbed);
	}

	/// <summary>
	/// Adds the necessary info to remove the specified blueprint parts.
	/// </summary>
	/// <param name="mirrorPhysical">If true, the corresponding physical parts will be removed as well.</param>
	/// <param name="reasons">The reasons, if any, why the parts can't be removed.</param>
	/// <param name="force">If true, this will always succeed even if the specified parts are currently illegal for removal.</param>
	/// <param name="grabbed">If true, corridor tiles may be left in the removed part's place.</param>
	/// <returns>False if the parts cannot be removed.</returns>
	public bool TryRemoveBlueprintParts(List<BlueprintPart> parts, bool mirrorPhysical, out InvalidReasons reasons, bool force = false, bool grabbed = false)
	{
		if (parts == null)
		{
			throw new ArgumentNullException("parts");
		}
		InvalidReasons reasons2;
		if (!force & mirrorPhysical)
		{
			if (Ship.BlueprintParts.Count <= parts.Count && !Ship.Sim.Mode.AllowLastPartDeletion)
			{
				reasons = InvalidReasons.CantRemoveLastPart;
				return false;
			}
			if (!grabbed || parts.All((BlueprintPart bp) => bp.Rules.CreatePartPerTileWhenGrabbed == default(ID<PartRules>)))
			{
				using ShipUpdateInfo sui = Alloc(Ship);
				sui.TryRemoveBlueprintParts(parts, mirrorPhysical: false, out reasons2, force: true);
				if (!sui.TestValidity(considerDestroyed: true, out reasons))
				{
					return false;
				}
			}
		}
		int totalCapacityRemoved = 0;
		foreach (BlueprintPart part in parts)
		{
			BlueprintPartsToRemove.Add(part);
			if (mirrorPhysical)
			{
				foreach (PartInfo pi in GetExistingOrQueuedPartsInside(part.Rect))
				{
					PartsToRemove.Add(pi);
					totalCapacityRemoved += pi.Rules.CrewCapacity;
				}
			}
			if (grabbed && part.Rules.CreatePartPerTileWhenGrabbed != default(ID<PartRules>))
			{
				if (!part.Rules.ShipRules.PartsByID.TryGetValue(part.Rules.CreatePartPerTileWhenGrabbed, out PartRules corridorRules))
				{
					throw new InvalidOperationException($"Part '{part.Rules.ID}' has CreatePartPerTileWhenGrabbed '{part.Rules.CreatePartPerTileWhenGrabbed}' which does not exist.");
				}
				foreach (IntVector2 cell in part.PhysicalRect)
				{
					TryAddBlueprintPart(corridorRules, cell, 0, flipX: false, mirrorPhysical, allowOverwrite: false, addDoors: false, hireCrew: false, out reasons2, force: true);
				}
			}
			foreach (BlueprintDoor door in part.GetBlueprintDoors())
			{
				PartInfo? doorPart1 = GetCurrentBlueprintPartAtCell(door.Location.Cell);
				PartInfo? doorPart2 = GetCurrentBlueprintPartAtCell(door.Location.OppositeCell);
				if (!grabbed || !PartRules.AllowsDoorBetween(door.Location, doorPart1?.Rules, doorPart1?.Location ?? IntVector2.Zero, doorPart1?.Rotation ?? 0, doorPart1?.FlipX ?? false, doorPart2?.Rules, doorPart2?.Location ?? IntVector2.Zero, doorPart2?.Rotation ?? 0, doorPart2?.FlipX ?? false))
				{
					BlueprintDoorsToRemove.Add(door);
					if (mirrorPhysical && HasExistingOrQueuedDoor(door))
					{
						DoorsToRemove.Add(door);
					}
				}
			}
		}
		if (mirrorPhysical && totalCapacityRemoved > 0)
		{
			int remainingCrewCapacity = Ship.Crew.RemainingCrewCapacityWithConstruction - totalCapacityRemoved;
			if (remainingCrewCapacity < 0 && remainingCrewCapacity < Ship.Crew.RemainingCrewCapacity)
			{
				CrewToHireOrFire = remainingCrewCapacity;
			}
		}
		reasons = InvalidReasons.None;
		return true;
	}

	/// <summary>
	/// Adds the necessary info to remove the specified blueprint door.
	/// </summary>
	/// <param name="mirrorPhysical">If true, the corresponding physical door will be removed as well.</param>
	public void RemoveBlueprintDoor(BlueprintDoor door, bool mirrorPhysical)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		using TempList<BlueprintDoor> doors = TempList<BlueprintDoor>.Alloc();
		doors.Add(door);
		RemoveBlueprintDoors(doors, mirrorPhysical);
	}

	/// <summary>
	/// Adds the necessary info to remove the specified blueprint doors.
	/// </summary>
	/// <param name="mirrorPhysical">If true, the corresponding physical doors will be removed as well.</param>
	public void RemoveBlueprintDoors(List<BlueprintDoor> doors, bool mirrorPhysical)
	{
		if (doors == null)
		{
			throw new ArgumentNullException("doors");
		}
		foreach (BlueprintDoor door in doors)
		{
			BlueprintDoorsToRemove.Add(door);
			if (mirrorPhysical && HasExistingOrQueuedDoor(door))
			{
				DoorsToRemove.Add(door);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to repair the specified part.
	/// </summary>
	public void RepairPart(Part part)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (part.NeedsRepair)
		{
			PartsToRepair.Add(part);
		}
	}

	/// <summary>
	/// Adds the necessary info to rebuild the specified destroyed part.
	/// </summary>
	/// <param name="rebuildDoors">If true, destroyed doors adjacent to the destroyed part will also be rebuilt.</param>
	/// <param name="hireCrew">If true, any killed crew will be re-hired, up to the crew capacity provided by the rebuilt part.</param>
	/// <param name="force">If true, this will always succeed even if the specified part is currently illegal for rebuilding.</param>
	/// <returns>False if the part cannot be rebuilt.</returns>
	public bool TryRebuildPart(DestroyedPart destroyedPart, bool rebuildDoors, bool hireCrew, out InvalidReasons reasons, bool force = false)
	{
		if (destroyedPart == null)
		{
			throw new ArgumentNullException("destroyedPart");
		}
		if (!force)
		{
			if (!_HasAdjacentPart(destroyedPart))
			{
				reasons = InvalidReasons.NotContiguous;
				return false;
			}
			if (Ship.Sim != null && TestBlockage(Ship, destroyedPart.Rect, ignoreJunk: true))
			{
				reasons = InvalidReasons.Blocked;
				return false;
			}
		}
		Ship ship = destroyedPart.Ship;
		int crewCapacity = ship.Crew.RemainingCrewCapacityWithConstruction;
		foreach (PartInfo pi in GetExistingOrQueuedPartsInside(destroyedPart.Rect))
		{
			PartsToRemove.Add(pi);
			crewCapacity -= pi.Rules.CrewCapacity;
		}
		PartsToAdd.Add(destroyedPart);
		crewCapacity += destroyedPart.Rules.CrewCapacity;
		if (rebuildDoors)
		{
			foreach (DestroyedDoor dd in destroyedPart.GetDestroyedDoors())
			{
				PartInfo? existingOrQueuedOrAddedPart = GetExistingOrQueuedOrAddedPart(dd.Location.Cell, checkRemoving: true);
				if (existingOrQueuedOrAddedPart.HasValue && existingOrQueuedOrAddedPart.GetValueOrDefault().GetBlueprintPart(Ship) != null)
				{
					existingOrQueuedOrAddedPart = GetExistingOrQueuedOrAddedPart(dd.Location.OppositeCell, checkRemoving: true);
					if (existingOrQueuedOrAddedPart.HasValue && existingOrQueuedOrAddedPart.GetValueOrDefault().GetBlueprintPart(Ship) != null)
					{
						DoorsToAdd.Add(dd);
					}
				}
			}
		}
		if (hireCrew)
		{
			int crewToHire = Mathx.Min(destroyedPart.Rules.CrewCapacity, ship.Crew.KilledCrew);
			crewToHire = Mathx.Min(crewToHire, crewCapacity);
			if (crewToHire > 0)
			{
				CrewToHireOrFire = crewToHire;
			}
		}
		reasons = InvalidReasons.None;
		return true;
		bool _HasAdjacentPart(PartInfo partInfo)
		{
			AdjacencyFlags allowedAdj = partInfo.Rules.GetAllowedContiguity(partInfo.Rotation, partInfo.FlipX);
			foreach (var item in partInfo.PhysicalRect.GetAdjacentCellsWithAdjacency(allowedAdj))
			{
				IntVector2 cell = item.Cell;
				AdjacencyFlags adj = item.Adjacency;
				PartInfo? existingOrQueuedOrAddedPart2 = GetExistingOrQueuedOrAddedPart(cell);
				if (existingOrQueuedOrAddedPart2.HasValue)
				{
					PartInfo adjPart = existingOrQueuedOrAddedPart2.GetValueOrDefault();
					if (adjPart.PhysicalRect.Contains(in cell))
					{
						AdjacencyFlags oppositeAdj = adjPart.Rules.GetAllowedContiguity(Mathx.Wrap(adjPart.Rotation + 2, 4), adjPart.FlipX);
						if ((adj & oppositeAdj) != 0)
						{
							return true;
						}
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Adds the necessary info to rebuild the specified destroyed door.
	/// </summary>
	/// <param name="force">If true, this will always succeed even if the specified door is currently illegal for rebuilding.</param>
	/// <returns>False if the door cannot be rebuilt.</returns>
	public bool TryRebuildDoor(DestroyedDoor destroyedDoor, out InvalidReasons reasons, bool force = false)
	{
		if (destroyedDoor == null)
		{
			throw new ArgumentNullException("destroyedDoor");
		}
		if (!force && !_CanAddDoorAt(destroyedDoor.Location))
		{
			reasons = InvalidReasons.NotAllowed;
			return false;
		}
		DoorsToAdd.Add(destroyedDoor);
		reasons = InvalidReasons.None;
		return true;
		bool _CanAddDoorAt(DoorLocation doorLoc, bool allowOverwrite = false)
		{
			if (!allowOverwrite && HasExistingOrQueuedDoorAt(doorLoc))
			{
				return false;
			}
			PartInfo? part1 = GetExistingOrQueuedOrAddedPart(doorLoc.Cell);
			PartInfo? part2 = GetExistingOrQueuedOrAddedPart(doorLoc.OppositeCell);
			return PartRules.AllowsDoorBetween(doorLoc, part1?.Rules, part1?.Location ?? IntVector2.Zero, part1?.Rotation ?? 0, part1?.FlipX ?? false, part2?.Rules, part2?.Location ?? IntVector2.Zero, part2?.Rotation ?? 0, part2?.FlipX ?? false);
		}
	}

	/// <summary>
	/// Adds the necessary info to remove all of the blueprint parts and doors from the ship.
	/// </summary>
	public void ClearBlueprints()
	{
		foreach (BlueprintDoor door in Ship.BlueprintDoors)
		{
			BlueprintDoorsToRemove.Add(door);
		}
		foreach (BlueprintPart part in Ship.BlueprintParts)
		{
			BlueprintPartsToRemove.Add(part);
		}
	}

	/// <summary>
	/// Moves the ship's blueprints to the center of its build grid.
	/// </summary>
	public void RecenterBlueprints(Dictionary<PartSaveData, PartMetadata> partMetadata)
	{
		if (partMetadata == null)
		{
			throw new ArgumentNullException("partMetadata");
		}
		if (!Ship.BlueprintParts.HasParts)
		{
			return;
		}
		IntVector2 offset = Ship.Rules.MaxBorders.IntCenter - Ship.BlueprintParts.BoundingRect.Value.IntCenter;
		if (offset == IntVector2.Zero)
		{
			return;
		}
		foreach (BlueprintPart part in Ship.BlueprintParts)
		{
			PartInfo pi = part;
			BlueprintPartsToRemove.Add(pi);
			pi.Location += offset;
			BlueprintPartsToAdd.Add(pi);
			partMetadata.Add(new PartSaveData(pi), new PartMetadata(Ship, part, (BlueprintPart _) => true, isBlueprintMode: true));
		}
		foreach (BlueprintDoor door in Ship.BlueprintDoors)
		{
			DoorInfo di = door;
			BlueprintDoorsToRemove.Add(di);
			di.Location.Cell += offset;
			BlueprintDoorsToAdd.Add(di);
		}
	}

	/// <summary>
	/// Removes any invalid parts and doors from the ship's blueprints.
	/// </summary>
	public void RemoveInvalidBlueprints()
	{
		if (Ship.UpdateBlueprintValidity())
		{
			return;
		}
		foreach (BlueprintPart part in Ship.BlueprintParts)
		{
			if (part.IsValid)
			{
				continue;
			}
			BlueprintPartsToRemove.Add(part);
			foreach (BlueprintDoor door in part.GetBlueprintDoors())
			{
				BlueprintDoorsToRemove.Add(door);
			}
		}
		foreach (BlueprintDoor door2 in Ship.BlueprintDoors)
		{
			if (!door2.IsValid)
			{
				BlueprintDoorsToRemove.Add(door2);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to make the ship's physical state match its blueprints.
	/// </summary>
	public void MatchPhysicalToBlueprints()
	{
		foreach (Part part in Ship.Parts.UnmatchedParts)
		{
			PartsToRemove.Add(part);
		}
		foreach (BlueprintPart blueprintPart in Ship.BlueprintParts.UnmatchedParts)
		{
			PartsToAdd.Add(blueprintPart);
		}
		foreach (Door door in Ship.Doors.UnmatchedDoors)
		{
			DoorsToRemove.Add(door);
		}
		foreach (BlueprintDoor blueprintDoor in Ship.BlueprintDoors.UnmatchedDoors)
		{
			DoorsToAdd.Add(blueprintDoor);
		}
		ConstructionManager cm = Ship.OptionalConstructionManager;
		if (cm == null)
		{
			return;
		}
		foreach (QueuedPartConstruction qpc in cm.QueuedPartConstructions)
		{
			if (!qpc.IsUnderlying && Ship.BlueprintParts.GetExactPart(qpc.Part) == null)
			{
				PartsToRemove.Add(qpc.Part);
			}
		}
		foreach (QueuedDoorConstruction qdc in cm.QueuedDoorConstructions)
		{
			if (Ship.BlueprintDoors.GetExactDoor(qdc.Door) == null)
			{
				DoorsToRemove.Add(qdc.Door);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to make the ship's blueprints match is current physical sate.
	/// </summary>
	/// <param name="matchDestroyed">If true, the blueprints won't just match the current physical state of the ship, but any destroyed parts and doors as well.</param>
	public void MatchBlueprintsToPhysical(bool matchDestroyed)
	{
		foreach (BlueprintPart blueprintPart in Ship.BlueprintParts.UnmatchedParts)
		{
			if (!matchDestroyed || Ship.DestroyedParts[blueprintPart.Location]?.Rules != blueprintPart.Rules)
			{
				BlueprintPartsToRemove.Add(blueprintPart);
			}
		}
		foreach (Part part in Ship.Parts.UnmatchedParts)
		{
			if (!matchDestroyed || !Ship.DestroyedParts.HasPartAt(part.Rect))
			{
				BlueprintPartsToAdd.Add(part);
			}
		}
		if (matchDestroyed)
		{
			foreach (DestroyedPart dp in Ship.DestroyedParts)
			{
				foreach (IntVector2 cell in dp.Rect)
				{
					BlueprintPart part2 = Ship.BlueprintParts[cell];
					if (part2 != null)
					{
						BlueprintPartsToRemove.Add(part2);
					}
				}
				BlueprintPartsToAdd.Add(dp);
			}
		}
		foreach (BlueprintDoor blueprintDoor in Ship.BlueprintDoors.UnmatchedDoors)
		{
			if (!matchDestroyed || Ship.DestroyedDoors[blueprintDoor.Location]?.Rules != blueprintDoor.Rules)
			{
				BlueprintDoorsToRemove.Add(blueprintDoor);
			}
		}
		foreach (Door door in Ship.Doors.UnmatchedDoors)
		{
			BlueprintDoorsToAdd.Add(door);
		}
		if (matchDestroyed)
		{
			foreach (DestroyedDoor dd in Ship.DestroyedDoors)
			{
				if (!Ship.BlueprintDoors.HasDoorAt(dd.Location))
				{
					BlueprintDoorsToAdd.Add(dd);
				}
			}
		}
		ConstructionManager cm = Ship.OptionalConstructionManager;
		if (cm == null)
		{
			return;
		}
		foreach (QueuedPartConstruction qpc in cm.QueuedPartConstructions)
		{
			if (!qpc.IsUnderlying && Ship.BlueprintParts.GetExactPart(qpc.Part) == null)
			{
				BlueprintPartsToAdd.Add(qpc.Part);
			}
		}
		foreach (QueuedDoorConstruction qdc in cm.QueuedDoorConstructions)
		{
			if (Ship.BlueprintDoors.GetExactDoor(qdc.Door) == null)
			{
				BlueprintDoorsToAdd.Add(qdc.Door);
			}
		}
	}

	/// <summary>
	/// Adds the necessary info to create blueprint parts and doors from the specified part and door save data.
	/// The existing blueprints will be cleared first.
	/// </summary>
	public void LoadBlueprintSaveData(PartSaveData[]? parts, DoorSaveData[]? doors, IntVector2 offset = default(IntVector2))
	{
		ClearBlueprints();
		if (parts != null)
		{
			for (int i = 0; i < parts.Length; i++)
			{
				PartSaveData psd = parts[i];
				if (Ship.Rules.PartsByID.TryGetValue(psd.ID, out PartRules rules))
				{
					int rot = (rules.IsRotateable ? psd.Rotation : 0);
					bool flipX = rules.IsFlippable && psd.FlipX;
					IntVector2 loc = psd.Location + offset - rules.GetSaveLocationOffset(rot, flipX);
					BlueprintPartsToAdd.Add(new PartInfo(rules, loc, rot, flipX));
				}
			}
		}
		if (doors == null)
		{
			return;
		}
		for (int j = 0; j < doors.Length; j++)
		{
			DoorSaveData dsd = doors[j];
			DoorLocation offsetLoc = new DoorLocation(dsd.Location.Cell + offset, dsd.Location.Orientation);
			DoorRules doorRules = (dsd.ID.HasValue ? Ship.Rules.DoorsByID[dsd.ID.Value] : Ship.Rules.DefaultDoor);
			if (doorRules == null)
			{
				throw new InvalidOperationException("DoorSaveData did not contain a door type ID and the ship class does not have a default door.");
			}
			BlueprintDoorsToAdd.Add(new DoorInfo(doorRules, offsetLoc));
		}
	}

	/// <summary>
	/// Copies all of the blueprints of 'fromShip' to the current ship.
	/// The existing blueprints will be cleared first.
	/// </summary>
	public void CopyBlueprintsFromShip(Ship fromShip)
	{
		if (fromShip == null)
		{
			throw new ArgumentNullException("fromShip");
		}
		ClearBlueprints();
		foreach (BlueprintPart bp in fromShip.BlueprintParts)
		{
			BlueprintPartsToAdd.Add(new PartInfo(bp.Rules, bp.Location, bp.Rotation, bp.FlipX));
		}
		foreach (BlueprintDoor bd in fromShip.BlueprintDoors)
		{
			BlueprintDoorsToAdd.Add(new DoorInfo(bd.Rules, bd.Location));
		}
	}

	/// <summary>
	/// Copies the basic shape of the ship from the specified TextureData.
	/// </summary>
	/// <param name="partType">The type of part that will be added to the blueprints for every pixel that passes the check.</param>
	/// <param name="pixelCheck">A function that returns true if a part should be created for the specified pixel.</param>
	public void CopyShapeFromTextureData(TextureData data, PartRules partType, Predicate<IntColor> pixelCheck)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (partType == null)
		{
			throw new ArgumentNullException("partType");
		}
		if (pixelCheck == null)
		{
			throw new ArgumentNullException("pixelCheck");
		}
		IntVector2 locOffset = Ship.Rules.MaxBorders.TopLeft + (Ship.Rules.MaxBorders.Size - data.PixelSize) / 2;
		ClearBlueprints();
		for (int y = 0; y < data.PixelSize.Y; y++)
		{
			for (int x = 0; x < data.PixelSize.X; x++)
			{
				IntColor c = data[x, y];
				if (pixelCheck(c))
				{
					IntVector2 loc = new IntVector2(x, y) + locOffset;
					if (Ship.Rules.MaxBorders.Contains(in loc))
					{
						BlueprintPartsToAdd.Add(new PartInfo(partType, loc, 0, flipX: false));
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns the locations at which blueprint doors should be automatically added.
	/// </summary>
	public IEnumerable<DoorLocation> GetAutomaticBlueprintDoorLocations(PartRules part, IntVector2 partLoc, int partRot, bool partFlipX, bool considerDestroyed = false, Predicate<DoorLocation>? condition = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		Range<int> centerlineX = Ship.Metadata.GetBuildCenterlineX();
		Range<int> centerlineY = Ship.Metadata.GetBuildCenterlineY();
		Vector2 shipCenter = new Vector2((float)(centerlineX.Min + centerlineX.Max) / 2f, (float)(centerlineY.Min + centerlineY.Max) / 2f);
		IntRect rect = part.GetRect(partLoc, partRot);
		HashSet<DoorLocation> doorLocationsToCheck = new HashSet<DoorLocation>(GetHypotheticalBlueprintDoorLocations(part, partLoc, partRot, partFlipX, valid: true, autoOnly: true, considerDestroyed, condition));
		if (doorLocationsToCheck.Count == 0)
		{
			yield break;
		}
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(rect))
		{
			if (doorLocationsToCheck.Contains(doorLoc) && GetCurrentBlueprintDoorAtLocation(doorLoc).HasValue)
			{
				_RemoveContiguousDoorLocationsFromDoorLoc(rect, doorLoc, doorLocationsToCheck, part.AutoDoorMaxPathLength);
			}
		}
		_RemoveContiguousDoorLocationsFromRect(rect, rect, doorLocationsToCheck, part.AutoDoorMaxPathLength);
		int count = CountBlueprintDoors(new PartInfo(part, partLoc, partRot, partFlipX));
		while (doorLocationsToCheck.Count > 0 && count < part.MaxDoors)
		{
			DoorLocation doorLoc2 = _GetNextBestDoorLocation(rect, doorLocationsToCheck);
			yield return doorLoc2;
			_RemoveContiguousDoorLocationsFromDoorLoc(rect, doorLoc2, doorLocationsToCheck, part.AutoDoorMaxPathLength);
			count++;
		}
		bool _AreCellsPassable(IntVector2 cell, IntVector2 adjCell)
		{
			PartInfo? adjPart = GetCurrentBlueprintPartAtCell(adjCell);
			if (!adjPart.HasValue)
			{
				return false;
			}
			PartInfo p = GetCurrentBlueprintPartAtCell(cell).Value;
			ref IntVector2 location = ref p.Location;
			PartInfo value = adjPart.Value;
			if (location == value.Location)
			{
				return true;
			}
			if (!p.Rules.IsWalledAgainst(adjPart.Value.Rules))
			{
				return true;
			}
			IntRect rect2 = p.Rules.GetRect(p.Location, p.Rotation);
			DoorLocation doorLoc3 = DoorLocation.BetweenRectAndCell(rect2, adjCell);
			return GetCurrentBlueprintDoorAtLocation(doorLoc3).HasValue;
		}
		IEnumerable<IntVector2> _GetAdjacentPassableCells(IntVector2 cell)
		{
			IntVector2 left = new IntVector2(cell.X - 1, cell.Y);
			if (_AreCellsPassable(cell, left))
			{
				yield return left;
			}
			IntVector2 right = new IntVector2(cell.X + 1, cell.Y);
			if (_AreCellsPassable(cell, right))
			{
				yield return right;
			}
			IntVector2 up = new IntVector2(cell.X, cell.Y - 1);
			if (_AreCellsPassable(cell, up))
			{
				yield return up;
			}
			IntVector2 down = new IntVector2(cell.X, cell.Y + 1);
			if (_AreCellsPassable(cell, down))
			{
				yield return down;
			}
		}
		DoorLocation _GetNextBestDoorLocation(IntRect addedPartRect, HashSet<DoorLocation> doorLocations)
		{
			DoorLocation best = default;
			float bestSpeed = float.MinValue;
			float bestXDist = float.MaxValue;
			float bestY = float.MaxValue;
			foreach (DoorLocation dl in doorLocations)
			{
				IntVector2 outsideCell = dl.IdentifyOutsideCell(addedPartRect);
				PartInfo outsidePart = GetCurrentBlueprintPartAtCell(outsideCell).Value;
				float speed = ((dl.Orientation == DoorOrientation.Horizontal) ? (outsidePart.Rules.CrewSpeedFactor.Up + outsidePart.Rules.CrewSpeedFactor.Down) : (outsidePart.Rules.CrewSpeedFactor.Left + outsidePart.Rules.CrewSpeedFactor.Right));
				Vector2 doorCenter = dl.Center;
				float xDist = Mathx.Abs(doorCenter.X - shipCenter.X);
				if (speed > bestSpeed || (speed.Equals(bestSpeed) && (xDist < bestXDist || (xDist.Equals(bestXDist) && doorCenter.Y < bestY))))
				{
					best = dl;
					bestSpeed = speed;
					bestXDist = xDist;
					bestY = doorCenter.Y;
				}
			}
			return best;
		}
		void _RemoveContiguousDoorLocationsFromDoorLoc(IntRect addedPartRect, DoorLocation searchOrigin, HashSet<DoorLocation> doorLocationsToCheck2, int autoDoorPathLength)
		{
			IntRect searchRect = new IntRect(searchOrigin.IdentifyOutsideCell(addedPartRect), in IntVector2.One);
			_RemoveContiguousDoorLocationsFromRect(addedPartRect, searchRect, doorLocationsToCheck2, autoDoorPathLength);
		}
		void _RemoveContiguousDoorLocationsFromRect(IntRect addedPartRect, IntRect searchOrigin, HashSet<DoorLocation> hashSet, int autoDoorPathLength)
		{
			using TempHashSet<IntVector2> foundCells = TempHashSet<IntVector2>.Alloc();
			using TempQueue<IntVector2> q1 = TempQueue<IntVector2>.Alloc();
			using TempQueue<IntVector2> q2 = TempQueue<IntVector2>.Alloc();
			TempQueue<IntVector2> cellsToProcess = q1;
			TempQueue<IntVector2> newCellsToProcess = q2;
			foreach (IntVector2 originCell in searchOrigin)
			{
				cellsToProcess.Enqueue(originCell);
				foundCells.Add(originCell);
			}
			for (int i = 0; i <= autoDoorPathLength; i++)
			{
				if (cellsToProcess.Count <= 0)
				{
					break;
				}
				while (cellsToProcess.Count > 0)
				{
					IntVector2 cell = cellsToProcess.Dequeue();
					if (!addedPartRect.Contains(in cell))
					{
						hashSet.Remove(DoorLocation.BetweenRectAndCell(addedPartRect, cell));
					}
					foreach (IntVector2 adjCell in _GetAdjacentPassableCells(cell))
					{
						if (foundCells.Add(adjCell))
						{
							newCellsToProcess.Enqueue(adjCell);
						}
					}
				}
				Util.Swap(ref cellsToProcess, ref newCellsToProcess);
			}
		}
	}

	/// <summary>
	/// Returns all of the door locations for a hypothetical part at the specified location and rotation.
	/// </summary>
	/// <param name="valid">If true, only those door locations on the hypothetical part that are *valid* will be returned. If false, only those *invalid* will be returned.</param>
	public IEnumerable<DoorLocation> GetHypotheticalBlueprintDoorLocations(PartRules part, IntVector2 partLoc, int partRot, bool partFlipX, bool valid = true, bool autoOnly = false, bool considerDestroyed = false, Predicate<DoorLocation>? condition = null)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (autoOnly && part.NoAutoDoors)
		{
			yield break;
		}
		TempDictionary<PartInfo, int> partDoorCounts = TempDictionary<PartInfo, int>.Alloc();
		try
		{
			foreach (DoorLocation allowedDoorLocation in part.GetAllowedDoorLocations(partLoc, partRot, partFlipX))
			{
				DoorLocation doorLoc = allowedDoorLocation;
				if (condition != null && !condition(doorLoc))
				{
					continue;
				}
				IntVector2 outsideCell = doorLoc.IdentifyOutsideCell(part.GetRect(partLoc, partRot));
				PartInfo? adjPart = GetCurrentBlueprintPartAtCell(outsideCell, PartRectType.Normal, considerDestroyed);
				if (autoOnly && (!adjPart.HasValue || adjPart.Value.Rules.NoAutoDoors))
				{
					continue;
				}
				bool allowed = _CheckAllowed() && _CheckMaxDoors();
				if (allowed != valid)
				{
					continue;
				}
				if (adjPart.HasValue)
				{
					if (!partDoorCounts.TryGetValue(adjPart.Value, out var count))
					{
						partDoorCounts.Add(adjPart.Value, count = CountBlueprintDoors(adjPart.Value));
					}
					partDoorCounts[adjPart.Value] = count + 1;
				}
				yield return doorLoc;
				bool _CheckAllowed()
				{
					return PartRules.AllowsDoorBetween(doorLoc, part, partLoc, partRot, partFlipX, adjPart?.Rules, adjPart?.Location ?? IntVector2.Zero, adjPart?.Rotation ?? 0, adjPart?.FlipX ?? false);
				}
				bool _CheckMaxDoors()
				{
					if (!adjPart.HasValue)
					{
						return true;
					}
					if (!partDoorCounts.TryGetValue(adjPart.Value, out var count2))
					{
						partDoorCounts.Add(adjPart.Value, count2 = CountBlueprintDoors(adjPart.Value));
					}
					return count2 < adjPart.Value.Rules.MaxDoors;
				}
			}
		}
		finally
		{
			if (partDoorCounts != null)
			{
				((IDisposable)partDoorCounts).Dispose();
			}
		}
	}

	/// <summary>
	/// Returns the PartInfo, if any, for the existing or construction-queued part at the specified cell.
	/// </summary>
	public PartInfo? GetExistingOrQueuedPart(IntVector2 cell, bool checkRemoving = false)
	{
		Part existing = Ship.Parts[cell];
		if (existing != null && (!checkRemoving || !PartsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existing, includeUnderlying: true))
			{
				return existing;
			}
		}
		return (Ship.OptionalConstructionManager?.GetQueuedConstruction(cell, includeUnderlying: false))?.Part;
	}

	/// <summary>
	/// Returns the PartInfo, if any, for the existing or construction-queued part at the specified cell.
	/// </summary>
	public PartInfo? GetExistingOrQueuedOrAddedPart(IntVector2 cell, bool checkRemoving = false)
	{
		Part existing = Ship.Parts[cell];
		if (existing != null && (!checkRemoving || !PartsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existing, includeUnderlying: true))
			{
				return existing;
			}
		}
		QueuedPartConstruction qpc = Ship.OptionalConstructionManager?.GetQueuedConstruction(cell, includeUnderlying: false);
		if (qpc != null)
		{
			return qpc.Part;
		}
		foreach (PartInfo pi in PartsToAdd)
		{
			if (pi.Rect.Contains(in cell))
			{
				return pi;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the DoorInfo, if any, for the existing or construction-queued door at the specified cell.
	/// </summary>
	public DoorInfo? GetExistingOrQueuedDoor(DoorLocation doorLoc, bool checkRemoving = false)
	{
		Door existing = Ship.Doors[doorLoc];
		if (existing != null && (!checkRemoving || !DoorsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager != null)
			{
				optionalConstructionManager.IsDeconstructionQueued(existing);
				if (0 == 0)
				{
					goto IL_004e;
				}
			}
			return existing;
		}
		goto IL_004e;
		IL_004e:
		return (Ship.OptionalConstructionManager?.GetQueuedConstruction(doorLoc))?.Door;
	}

	/// <summary>
	/// Returns all of the PartInfo objects for the existing or construction-queued parts at least partially inside the specified rect.
	/// </summary>
	public IEnumerable<PartInfo> GetExistingOrQueuedPartsInside(IntRect rect, bool checkRemoving = false)
	{
		using TempHashSet<PartInfo> returned = TempHashSet<PartInfo>.Alloc();
		for (int y = rect.Top; y < rect.Bottom; y++)
		{
			for (int x = rect.Left; x < rect.Right; x++)
			{
				PartInfo? existingOrQueuedPart = GetExistingOrQueuedPart(new IntVector2(x, y), checkRemoving);
				if (existingOrQueuedPart.HasValue)
				{
					PartInfo pi = existingOrQueuedPart.GetValueOrDefault();
					if (returned.Add(pi))
					{
						yield return pi;
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns whether there is an existing or construction-queued part that matches the specified PartInfo.
	/// </summary>
	public bool HasExistingOrQueuedPart(PartInfo pi, bool checkRemoving = false)
	{
		Part existing = Ship.Parts.GetExactPart(pi);
		if (existing != null && (!checkRemoving || !PartsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existing, includeUnderlying: true))
			{
				return true;
			}
		}
		ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
		if (optionalConstructionManager2 != null && optionalConstructionManager2.IsConstructionQueued(pi))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is an existing or construction-queued part that matches the specified PartInfo.
	/// </summary>
	public bool HasExistingOrQueuedPartAt(IntVector2 cell, bool checkRemoving = false)
	{
		Part existing = Ship.Parts[cell];
		if (existing != null && (!checkRemoving || !PartsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existing, includeUnderlying: true))
			{
				return true;
			}
		}
		ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
		if (optionalConstructionManager2 != null && optionalConstructionManager2.IsConstructionQueued(cell))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is an existing or construction-queued door that matches the specified DoorInfo.
	/// </summary>
	public bool HasExistingOrQueuedDoor(DoorInfo di, bool checkRemoving = false)
	{
		Door existing = Ship.Doors.GetExactDoor(di);
		if (existing != null && (!checkRemoving || !DoorsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existing))
			{
				return true;
			}
		}
		ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
		if (optionalConstructionManager2 != null && optionalConstructionManager2.IsConstructionQueued(di))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is an existing or construction-queued door at the specified location.
	/// </summary>
	public bool HasExistingOrQueuedDoorAt(DoorLocation doorLoc, bool checkRemoving = false)
	{
		Door existing = Ship.Doors[doorLoc];
		if (existing != null && (!checkRemoving || !DoorsToRemove.Contains(existing)))
		{
			ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(existing))
			{
				return true;
			}
		}
		ConstructionManager? optionalConstructionManager2 = Ship.OptionalConstructionManager;
		if (optionalConstructionManager2 != null && optionalConstructionManager2.IsConstructionQueued(doorLoc))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns an unused ShipUpdateInfo, taking one from the unused list or returning a brand new one if there are no unused.
	/// </summary>
	public static ShipUpdateInfo Alloc(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		ShipUpdateInfo ret = ObjectPool<ShipUpdateInfo>.Alloc();
		ret.p_ship = ship;
		return ret;
	}

	/// <summary>
	/// Reads a ShipUpdateInfo from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public static ShipUpdateInfo ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		ShipUpdateInfo ret = ObjectPool<ShipUpdateInfo>.Alloc();
		reader.ReadContent(ret);
		return ret;
	}

	/// <summary>
	/// Returns the PartInfo for the BlueprintPart at the specified location, if any, taking into consideration the current blueprints and any added or removed parts.
	/// </summary>
	public PartInfo? GetCurrentBlueprintPartAtCell(IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal, bool nullIfDestroyed = false)
	{
		BlueprintPart existingPart = Ship.BlueprintParts[cell, rectToCheck];
		if (existingPart != null)
		{
			PartInfo pi = existingPart;
			if (nullIfDestroyed && Ship.DestroyedParts.GetExactPart(pi.Rules, pi.Location, pi.Rotation, pi.FlipX) != null)
			{
				return null;
			}
			if (!BlueprintPartsToRemove.Contains(pi))
			{
				return pi;
			}
		}
		foreach (PartInfo pi2 in BlueprintPartsToAdd)
		{
			if ((rectToCheck switch
			{
				PartRectType.Normal => pi2.Rules.GetRect(pi2.Location, pi2.Rotation), 
				PartRectType.Physical => pi2.Rules.GetPhysicalRect(pi2.Location, pi2.Rotation, pi2.FlipX), 
				_ => throw new ArgumentOutOfRangeException("rectToCheck", rectToCheck, null), 
			}).Contains(in cell))
			{
				return pi2;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the PartInfo for the physical Part at the specified location, if any, taking into consideration the current physical parts and any added or removed parts.
	/// </summary>
	public PartInfo? GetCurrentPhysicalPartAtCell(IntVector2 cell, PartRectType rectToCheck = PartRectType.Normal)
	{
		Part existingPart = Ship.Parts[cell, rectToCheck];
		if (existingPart != null)
		{
			PartInfo pi = existingPart;
			if (!PartsToRemove.Contains(pi))
			{
				return pi;
			}
		}
		foreach (PartInfo pi2 in PartsToAdd)
		{
			if ((rectToCheck switch
			{
				PartRectType.Normal => pi2.Rules.GetRect(pi2.Location, pi2.Rotation), 
				PartRectType.Physical => pi2.Rules.GetPhysicalRect(pi2.Location, pi2.Rotation, pi2.FlipX), 
				_ => throw new ArgumentOutOfRangeException("rectToCheck", rectToCheck, null), 
			}).Contains(in cell))
			{
				return pi2;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the PartInfo for the physical or construction-queued Part at the specified location, if any, taking into consideration the current physical/queued parts and any added or removed parts.
	/// </summary>
	public PartInfo? GetCurrentPhysicalOrQueuedPartAtCell(IntVector2 cell)
	{
		PartInfo? existingPI = GetExistingOrQueuedPart(cell);
		if (existingPI.HasValue)
		{
			PartInfo pi = existingPI.GetValueOrDefault();
			if (!PartsToRemove.Contains(pi))
			{
				return existingPI;
			}
		}
		foreach (PartInfo pi2 in PartsToAdd)
		{
			if (pi2.Rect.Contains(in cell))
			{
				return pi2;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the DoorInfo for the BlueprintDoor at the specified location, if any, taking into consideration the current blueprints and any added or removed doors.
	/// </summary>
	public DoorInfo? GetCurrentBlueprintDoorAtLocation(DoorLocation doorLoc)
	{
		BlueprintDoor existingDoor = Ship.BlueprintDoors[doorLoc];
		if (existingDoor != null)
		{
			DoorInfo di = existingDoor;
			if (!BlueprintDoorsToRemove.Contains(di))
			{
				return di;
			}
		}
		foreach (DoorInfo di2 in BlueprintDoorsToAdd)
		{
			if (di2.Location == doorLoc)
			{
				return di2;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns the DoorInfo for the physical Door at the specified location, if any, taking into consideration any added or removed doors.
	/// </summary>
	public DoorInfo? GetCurrentPhysicalDoorAtLocation(DoorLocation doorLoc)
	{
		Door existingDoor = Ship.Doors[doorLoc];
		if (existingDoor != null)
		{
			DoorInfo di = existingDoor;
			if (!DoorsToRemove.Contains(di))
			{
				return di;
			}
		}
		foreach (DoorInfo di2 in DoorsToAdd)
		{
			if (di2.Location == doorLoc)
			{
				return di2;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns true if the specified local rect is blocked by another ship.
	/// </summary>
	public static bool TestBlockage(Ship ship, IntRect localRect, bool ignoreJunk)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		RotRect rr = localRect;
		rr = ship.DetTransformShapeToWorld(rr);
		using TempList<Ship> blocking = TempList<Cosmoteer.Ships.Ship>.Alloc();
		if (ignoreJunk)
		{
			ship.Sim.Ships.DetFindIntersectingWith(rr, blocking, approximate: false, false, (Ship s) => s != ship && !s.IsJunk);
		}
		else
		{
			ship.Sim.Ships.DetFindIntersectingWith(rr, blocking, approximate: false, null, (Ship s) => s != ship);
		}
		if (blocking.Count > 0)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Will be called when this object's reference count becomes zero.
	/// </summary>
	protected override void Destroy()
	{
		Clear();
		p_ship = null;
		ObjectPool<ShipUpdateInfo>.Recycle(this);
	}

	/// <summary>
	/// Counts the number of blueprint doors bordering the specified blueprint part, taking into account pending parts and doors.
	/// </summary>
	private int CountBlueprintDoors(PartInfo part)
	{
		int count = 0;
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(part.Rect))
		{
			if (GetCurrentBlueprintDoorAtLocation(doorLoc).HasValue)
			{
				count++;
			}
		}
		return count;
	}

	/// <summary>
	/// Returns all of the blueprint doors bordering the specified blueprint part, taking into account pending parts and doors.
	/// </summary>
	private IEnumerable<DoorInfo> GetBlueprintDoors(PartInfo part)
	{
		foreach (DoorLocation doorLoc in DoorsManager.GetAllDoorLocationsFor(part.Rect))
		{
			DoorInfo? currentBlueprintDoorAtLocation = GetCurrentBlueprintDoorAtLocation(doorLoc);
			if (currentBlueprintDoorAtLocation.HasValue)
			{
				yield return currentBlueprintDoorAtLocation.GetValueOrDefault();
			}
		}
	}
}
