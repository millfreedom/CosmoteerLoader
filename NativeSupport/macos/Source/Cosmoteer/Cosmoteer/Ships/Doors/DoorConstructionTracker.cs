using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Halfling;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Doors;

/// <summary>
/// Tracks the construction progress of a door.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class DoorConstructionTracker
{
	private static readonly ConditionalWeakTable<Door, DoorConstructionTracker> s_trackers = new ConditionalWeakTable<Door, DoorConstructionTracker>();

	[Serialize(Optional = true, ReadContentOnly = true, Alias = "StoredResources")]
	private readonly Dictionary<ID<ResourceRules>, int> _storedResources = new Dictionary<ID<ResourceRules>, int>();

	/// <summary>
	/// Gets the door being constructed.
	/// </summary>
	public Door Door { get; }

	/// <summary>
	/// Creates a DoorConstructionTracker for the specified door.
	/// </summary>
	private DoorConstructionTracker(Door door, bool fillResources)
	{
		Door = door;
		if (fillResources)
		{
			(ID<ResourceRules>, int)[] resources = Door.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				var (type, amount) = resources[i];
				_storedResources.Add(type, amount);
			}
		}
	}

	/// <summary>
	/// Creates and attaches a DoorConstructionTracker to the specified door.
	/// It can be retrieved later by calling GetConstructionTracker().
	/// </summary>
	public static DoorConstructionTracker AttachConstructionTracker(Door door, bool fillResources = false)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		DoorConstructionTracker tracker = new DoorConstructionTracker(door, fillResources);
		s_trackers.Add(door, tracker);
		return tracker;
	}

	/// <summary>
	/// Returns the number of resources currently stored in this tracker.
	/// </summary>
	public int GetStoredResources(ID<ResourceRules> resourceType)
	{
		return _storedResources.GetCount(resourceType);
	}

	/// <summary>
	/// Returns the number of resources of the specified type that still need to be delivered to the door.
	/// </summary>
	public int GetRemainingResourcesNeeded(ID<ResourceRules> resourceType)
	{
		(ID<ResourceRules>, int)[] resources = Door.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			var (type, total) = resources[i];
			if (type == resourceType)
			{
				int current = _storedResources.GetCount(resourceType);
				return total - current;
			}
		}
		return 0;
	}

	/// <summary>
	/// Receives the specified amount of resources to be used to construct the door.
	/// </summary>
	/// <returns>The amount of resources received from the crew.</returns>
	public int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool playSound)
	{
		int needed = GetRemainingResourcesNeeded(resourceType);
		amount = Mathx.Min(amount, needed);
		if (amount > 0)
		{
			_storedResources.AddCount(resourceType, amount);
			if (playSound)
			{
				Door.PlayOneShotMediaEffects(resourceType.GetResourceRules().StackReceiveMediaEffects);
			}
			CheckCompleted();
		}
		return amount;
	}

	/// <summary>
	/// Takes a load of resources from the door and gives them to the specified crew.
	/// The door will automatically be removed once all resources are taken.
	/// </summary>
	public void TakeResources(CrewSoul crew, bool playSound)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		(ID<ResourceRules>, int)[] resources = Door.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			ID<ResourceRules> type = resources[i].Item1;
			int stored = _storedResources.GetCount(type);
			if (stored > 0)
			{
				int toTake = Mathx.Min(stored, type.GetResourceRules().MaxPerNugget);
				crew.CarriedResource = new CarriedResource(toTake, type);
				_storedResources.AddCount(type, -toTake);
				if (playSound)
				{
					Door.PlayOneShotMediaEffects(type.GetResourceRules().StackPickupMediaEffects);
				}
				break;
			}
		}
		CheckDeconstructed();
	}

	/// <summary>
	/// Returns the number of remaining resource picks that must be completed to fully deconstruct the door.
	/// </summary>
	public int GetRemainingDeconstructionPickups()
	{
		int total = 0;
		foreach (var (type, stored) in _storedResources)
		{
			if (stored > 0)
			{
				ResourceRules rr = type.GetResourceRules();
				int pickups = (stored + rr.MaxPerNugget - 1) / rr.MaxPerNugget;
				total += pickups;
			}
		}
		return total;
	}

	/// <summary>
	/// Initializes this DoorConstructionTracker with full resources for deconstruction.
	/// </summary>
	public void InitForDeconstruction()
	{
		_storedResources.Clear();
		(ID<ResourceRules>, int)[] resources = Door.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			var (type, amount) = resources[i];
			_storedResources[type] = amount;
		}
	}

	/// <summary>
	/// Returns the DoorConstructionTracker for the specified under-construction door.
	/// Will throw an exception if the door doesn't have a construction tracker (because it's not under construction).
	/// </summary>
	public static DoorConstructionTracker GetConstructionTracker(Door door)
	{
		if (s_trackers.TryGetValue(door, out DoorConstructionTracker tracker))
		{
			return tracker;
		}
		throw new InvalidOperationException("Specified door does not have a DoorConstructionTracker.");
	}

	/// <summary>
	/// Checks to see if construction has completed and, if so, creates the fully-constructed door.
	/// </summary>
	private void CheckCompleted()
	{
		(ID<ResourceRules>, int)[] resources = Door.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			(ID<ResourceRules>, int) tuple = resources[i];
			ID<ResourceRules> resourceType = tuple.Item1;
			int needed = tuple.Item2;
			int current = _storedResources.GetCount(resourceType);
			if (current < needed)
			{
				return;
			}
		}
		Door.PlayOneShotMediaEffects(Door.Rules.ConstructionFinishedMediaEffects);
		Ship ship = Door.Ship;
		ship.Doors.RemoveDoor(Door, destroyed: false);
		ship.Doors.CreateDoor(Door.Rules, Door.Location, (Door.Flags & DoorFlags.BuiltByPlayer) != 0);
	}

	/// <summary>
	/// Checks to see if deconstruction has finished and, if so, removes the door.
	/// </summary>
	private void CheckDeconstructed()
	{
		foreach (int amount in _storedResources.Values)
		{
			if (amount > 0)
			{
				return;
			}
		}
		Door.PlayOneShotMediaEffects(Door.Rules.DeconstructionFinishedMediaEffects);
		Door.Ship.Doors.RemoveDoor(Door, destroyed: false);
	}
}
