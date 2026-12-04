using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// A job to deconstruct a door on a ship.
/// </summary>
internal class DeconstructDoorJob : Job, IGenericSerializable, IGenericContentDeserializable
{
	private bool _doorSideToggle;

	/// <summary>
	/// Gets the door to be deconstructed.
	/// </summary>
	public Door Door { get; private set; }

	/// <summary>
	/// Gets the part that owns this job, or null if it is not owned by a part.
	/// </summary>
	public override Part? Part => null;

	/// <summary>
	/// Gets the number of crew that are desired by this job.
	/// </summary>
	public override int DesiredCrew
	{
		get
		{
			Circle? circle = Door.Ship?.DetWorldBoundingCircle;
			if (circle.HasValue)
			{
				Circle shipCircle = circle.GetValueOrDefault();
				SimRoot? sim = Sim;
				if (sim != null && sim.Doodads.ShouldAvoidLocation(shipCircle, GameApp.Rules.Crew.AvoidableDoodadTags))
				{
					return 0;
				}
			}
			if (Door.IsUnderConstruction)
			{
				DoorConstructionTracker tracker = DoorConstructionTracker.GetConstructionTracker(Door);
				return tracker.GetRemainingDeconstructionPickups();
			}
			int total = 0;
			(ID<ResourceRules>, int)[] resources = Door.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				var (type, stored) = resources[i];
				if (stored > 0)
				{
					ResourceRules rr = type.GetResourceRules();
					int pickups = (stored + rr.MaxPerNugget - 1) / rr.MaxPerNugget;
					total += pickups;
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public override NonContiguousCrewSearchMode AllowNonContiguousCrewSearch => NonContiguousCrewSearchMode.EnabledWithoutAirlock;

	/// <summary>
	/// Invoked when resources are removed from the door by this job.
	/// </summary>
	public event Action<ID<ResourceRules>, int>? ResourcesRemoved;

	/// <summary>
	/// Creates a new DeconstructDoorJob that deconstructs the specified door.
	/// </summary>
	public DeconstructDoorJob(Door door)
	{
		if (door == null)
		{
			throw new ArgumentNullException("door");
		}
		Door = door;
	}

	/// <summary>
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		if (crew.HomeShip != Ship && (crew.HomeShip == null || !Sim.Mode.CanShipHelpWithConstruction(crew.HomeShip, Ship)))
		{
			return false;
		}
		if (crew.CarriedResource.Quantity > 0)
		{
			return false;
		}
		Ship homeShip = crew.HomeShip;
		if (homeShip != null)
		{
			if (homeShip.Ftl.IsPreparingToJump)
			{
				return false;
			}
			if (Door.DetWorldCenter.DistanceTo(homeShip.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)
			{
				return false;
			}
		}
		ShipCrew sc = crew.ShipCrew;
		if (sc != null)
		{
			SimRoot? sim = Sim;
			if (sim != null && sim.Doodads.ShouldAvoidLocation(sc.Ship.DetWorldBoundingCircle, GameApp.Rules.Crew.AvoidableDoodadTags))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the Destination for the specified crew.
	/// This method is called upon first assignment, when the crew arrives at
	/// his destination, or when his destination becomes null and he needs a
	/// new destination.
	/// </summary>
	public override Destination GetDestination(CrewSoul crew)
	{
		return new Destination(Door.Ship, Door.LocalCenter);
	}

	/// <summary>
	/// Outputs the origin location from which searches for crew to work this job should start.
	/// If null, the crew will be searched in arbitrary order.
	/// </summary>
	/// <param name="distanceToOrigin">The distance from the returned origin to where the crew will have to travel.</param>
	/// <param name="additionalSearchShips">Any additional ships to search for available crew.</param>
	/// <returns>False if no search for additional/replacement crew should be performed.</returns>
	public override bool GetSearchOrigin(out Destination? origin, out float distanceToOrigin, List<Ship> additionalSearchShips)
	{
		IntVector2 c = (_doorSideToggle ? Door.Location.Cell : Door.Location.OppositeCell);
		_doorSideToggle = !_doorSideToggle;
		Part p = Ship.Parts[c] ?? throw new Exception("Trying to deconstruct door next to empty tile.");
		origin = new Destination(p, (Vector2)c + Vector2.Half);
		distanceToOrigin = 0f;
		Job.GetNearbyConstructionHelperShips(Ship, additionalSearchShips);
		return true;
	}

	/// <summary>
	/// Should be called when the specified crew assigned to this job has arrived at its destination.
	/// </summary>
	public override void OnCrewArrived(CrewSoul crew, Time dt, out Destination newDest)
	{
		bool needInit = false;
		if (!Door.IsUnderConstruction)
		{
			Ship ship = Door.Ship;
			Door.Flags |= DoorFlags.ConvertingToUnderConstruction;
			ship.Doors.RemoveDoor(Door, destroyed: false);
			Door = ship.Doors.CreateDoor(Door.Rules, Door.Location, (Door.Flags & DoorFlags.BuiltByPlayer) != 0, underConstruction: true);
			needInit = true;
		}
		DoorConstructionTracker tracker = DoorConstructionTracker.GetConstructionTracker(Door);
		if (needInit)
		{
			tracker.InitForDeconstruction();
		}
		tracker.TakeResources(crew, playSound: true);
		ResourcesRemoved?.Invoke(crew.CarriedResource.Type, crew.CarriedResource.Quantity);
		UnassignCrew(crew);
		newDest = default;
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should work this job,
	/// or null if they should not work this job.
	/// </summary>
	public override int? GetBaseRolePriority(Role? role)
	{
		if (Ship == null)
		{
			return null;
		}
		int p;
		if (Ship.Rules.AssociateDeconstructJobWithPart.HasValue)
		{
			PriorityKey key = new PriorityKey(Ship.Rules.AssociateDeconstructJobWithPart.Value, SalvageJob.FakeDeconstructComponentID);
			if (role == null || !role.Priorities.TryGetValue(key, out p))
			{
				p = Ship.Rules.DefaultDeconstructPriority;
			}
		}
		else
		{
			p = Ship.Rules.DefaultDeconstructPriority;
		}
		if (p <= 0)
		{
			return null;
		}
		return p;
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		return Strings.FormatText("Jobs/SalvageFmt", StringTools.EscapeForXml(Door.Rules.NameKey.Text));
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 6548351;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Returns whether this job should be able to take crew that are otherwise exclusively assigned to other parts.
	/// </summary>
	protected override bool OverrideExclusiveAssignment()
	{
		return true;
	}
}
