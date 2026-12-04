using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Repairs;
using Halfling.Pooling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that cause the ship to repair itself when damaged.
/// The ship will hold position while repairing.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AISelfRepairModule : AIStrategyModule
{
	/// <summary>
	/// Gets the rules for this AISelfRepairModule.
	/// </summary>
	public AISelfRepairModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AISelfRepairModule with the specified rules.
	/// </summary>
	public AISelfRepairModule(AISelfRepairModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		if (ship.Sim.ShouldAIAvoidLocation(ship.DetWorldCenter, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
		{
			return false;
		}
		if (ship.NeedsPhysicalRepairs)
		{
			using TempList<object> objs = TempList<object>.Alloc();
			GetAllRepairableObjects(ship, objs);
			for (int i = 0; i < Rules.RepairChecksPerTick; i++)
			{
				if (objs.Count <= 0)
				{
					break;
				}
				object obj = ship.Rand.RemoveElement(objs);
				TryRepairObject(ship, obj);
			}
		}
		ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
		if (optionalConstructionManager != null && optionalConstructionManager.HasAnyQueued)
		{
			if (ship.Commands.CurConfirmedCommand != null)
			{
				ship.Commands.Clear();
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AISelfRepairModule(Rules);
	}

	/// <summary>
	/// Fills the specified list with all repairable ship parts and doors.
	/// </summary>
	private void GetAllRepairableObjects(Ship ship, List<object> objs)
	{
		if (Rules.RebuildDestroyed)
		{
			foreach (DestroyedPart dp in ship.DestroyedParts)
			{
				objs.Add(dp);
			}
			foreach (DestroyedDoor dd in ship.DestroyedDoors)
			{
				objs.Add(dd);
			}
		}
		if (!Rules.RepairDamaged)
		{
			return;
		}
		foreach (Part p in ship.Parts.RepairableParts.DamagedRepairableParts)
		{
			objs.Add(p);
		}
	}

	/// <summary>
	/// Attempts to repair the specified ship object.
	/// </summary>
	private void TryRepairObject(Ship ship, object obj)
	{
		using ShipUpdateInfo sui = ShipUpdateInfo.Alloc(ship);
		bool allowPartial;
		InvalidReasons reasons;
		if (!(obj is DestroyedPart dp))
		{
			if (!(obj is DestroyedDoor dd))
			{
				if (!(obj is Part p))
				{
					throw new Exception($"Unexpected ShipComponent type '{obj.GetType()}'.");
				}
				sui.RepairPart(p);
				allowPartial = Rules.AllowPartialRepair;
			}
			else
			{
				if (!sui.TryRebuildDoor(dd, out reasons))
				{
					return;
				}
				allowPartial = Rules.AllowPartialRebuild;
			}
		}
		else
		{
			if (!sui.TryRebuildPart(dp, rebuildDoors: false, hireCrew: false, out reasons))
			{
				return;
			}
			allowPartial = Rules.AllowPartialRebuild;
		}
		using ShipCost cost = sui.GetTotalPhysicalCost(MPValueType.Confirmed, null, null, returnFinalCost: true, isBuild: false, refundStoredResources: false, ship.Metadata.PlayerIndex);
		ConstructionMode mode = ship.Sim.Mode.GetConstructionMode(ship);
		ID<ResourceRules> key;
		int value;
		if (!cost.CanPlayerAfford(ship.Metadata.PlayerIndex, ship, MPValueType.Confirmed))
		{
			if (!allowPartial || mode != ConstructionMode.CrewResources)
			{
				return;
			}
			bool hasResource = false;
			foreach (KeyValuePair<ID<ResourceRules>, int> resource in cost.Resources)
			{
				resource.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType = key;
				int amount = value;
				if (amount > 0 && ship.Resources.GetUsableConstructionResourceTotal(resourceType, includeAnticipated: true) > 0)
				{
					hasResource = true;
					break;
				}
			}
			if (!hasResource)
			{
				return;
			}
		}
		if (mode == ConstructionMode.CrewResources)
		{
			if (sui.CanQueuePhysical())
			{
				sui.QueuePhysical(updateDestroyed: true, isRepair: true, allowPartial);
			}
		}
		else
		{
			if (!sui.CanApplyPhysical())
			{
				return;
			}
			foreach (KeyValuePair<ID<ResourceRules>, int> resource2 in cost.Resources)
			{
				resource2.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType2 = key;
				int amount2 = value;
				if (amount2 > 0)
				{
					sui.Ship.Resources.SpendConstructionResources(resourceType2, amount2);
				}
			}
			sui.ApplyPhysical(destroyBlocking: false, ship.IsHumanPlayerShip, updateDestroyed: true);
		}
	}
}
