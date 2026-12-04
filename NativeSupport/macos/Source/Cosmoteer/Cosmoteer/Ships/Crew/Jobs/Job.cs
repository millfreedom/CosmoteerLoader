using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Random;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// The base class for a job that may be worked by some number of people.
/// </summary>
internal abstract class Job : JobManager.IJobMembers
{
	/// <summary>
	/// Contains methods of crew that should only be called by Job.
	/// </summary>
	public interface ICrewSoulMembers
	{
		/// <summary>
		/// Should be called ONLY BY A JOB when this crew is assigned to that Job.
		/// </summary>
		void OnAssignedToJob(Job job);

		/// <summary>
		/// Should be called ONLY BY A JOB when this crew is unassigned from its Job.
		/// </summary>
		void OnUnassignedFromJob();
	}

	public const int TARGETED_PRIORITY_BONUS = 100;

	private readonly List<CrewSoul> _assignedCrew = new List<CrewSoul>();

	/// <summary>
	/// Gets the ship that contains this job.
	/// </summary>
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the part that owns this job, or null if it is not owned by a part.
	/// </summary>
	public abstract Part? Part { get; }

	/// <summary>
	/// Gets the SimRoot that contains this job.
	/// </summary>
	public SimRoot? Sim => Ship?.Sim;

	/// <summary>
	/// Gets the GameRoot that contains this job.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the random number generator for this job's current ship.
	/// </summary>
	public Rand Rand => Ship.Rand;

	/// <summary>
	/// Gets the crew that have been assigned to this job.
	/// </summary>
	public IReadOnlyList<CrewSoul> AssignedCrew => _assignedCrew;

	/// <summary>
	/// Gets the number of crew that are desired by this job.
	/// </summary>
	public abstract int DesiredCrew { get; }

	/// <summary>
	/// Gets whether the crew of this job should NOT be updated.
	/// </summary>
	public virtual bool StaticCrewAssignments => false;

	/// <summary>
	/// Gets the minimum number of crew that should be assigned to this job.
	/// If less than this number are available, none should be assigned.
	/// </summary>
	public virtual int MinAssignedCrew => 0;

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public virtual NonContiguousCrewSearchMode AllowNonContiguousCrewSearch => NonContiguousCrewSearchMode.Disabled;

	/// <summary>
	/// Gets whether this job is "non-active". Non-active jobs won't search for any crew and won't affect the integrity hash.
	/// </summary>
	public virtual bool IsNonActive => false;

	/// <summary>
	/// Gets whether this job should be considered low priority and thus not block high-priority jobs from running.
	/// </summary>
	public virtual bool IsLowPriority => false;

	/// <summary>
	/// Gets or sets the index in the job queue where this job likely resides.
	/// Not guaranteed to be the actual index.
	/// </summary>
	int JobManager.IJobMembers.LikelyQueueIndex
	{
		get;
		set
		{
			field = value;
		}
	}

	/// <summary>
	/// Generates the integrity hash for this job.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
		GetTypeIntegrityHash().GetIntegrityHash(iHash);
		if (Part != null)
		{
			Part.Location.GetIntegrityHash(iHash);
		}
		else
		{
			int.MinValue.GetIntegrityHash(iHash);
		}
		_assignedCrew.Count.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called after this job's crew has been updated.
	/// </summary>
	public virtual void OnUpdatedCrew()
	{
	}

	/// <summary>
	/// Returns whether this Job exists on a ship in the specified SimRoot.
	/// </summary>
	public virtual bool ExistsInSim(SimRoot? sim, bool allowNullSim = false)
	{
		return Ship?.ExistsInSim(sim, allowNullSim) ?? false;
	}

	/// <summary>
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public virtual bool IsValidFor(CrewSoul crew)
	{
		if (Ship != crew.HomeShip)
		{
			return false;
		}
		if (crew.CarriedResource.Quantity > 0)
		{
			if (crew.CarriedResource.Type != GetDesiredResourceType())
			{
				return false;
			}
			if (crew.Job is ResourceTransferJob { IsManual: not false })
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified crew should stick around at this job even if better crew have been found.
	/// </summary>
	public virtual bool IsCrewSticky(CrewSoul crew)
	{
		return false;
	}

	/// <summary>
	/// Returns the Destination for the specified crew.
	/// This method is called upon first assignment, when the crew arrives at
	/// his destination, or when his destination becomes null and he needs a
	/// new destination.
	/// </summary>
	public abstract Destination GetDestination(CrewSoul crew);

	/// <summary>
	/// Is called every frame for every assigned crew to update his current destination.
	/// </summary>
	public virtual void UpdateDestinationOf(CrewSoul crew, ref Destination destination)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
	}

	/// <summary>
	/// Should be called when the specified crew assigned to this job has arrived at its destination.
	/// </summary>
	public virtual void OnCrewArrived(CrewSoul crew, Time dt, out Destination newDest)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		newDest = GetDestination(crew);
	}

	/// <summary>
	/// Outputs the origin location from which searches for crew to work this job should start.
	/// If null, the crew will be searched in arbitrary order.
	/// </summary>
	/// <param name="distanceToOrigin">The distance from the returned origin to where the crew will have to travel.</param>
	/// <param name="additionalSearchShips">Any additional ships to search for available crew.</param>
	/// <returns>False if no search for additional/replacement crew should be performed.</returns>
	public abstract bool GetSearchOrigin(out Destination? origin, out float distanceToOrigin, List<Ship> additionalSearchShips);

	/// <summary>
	/// Returns the priority for the specified role.
	/// </summary>
	public int? GetPriority(Role role)
	{
		int? baseRolePriority = GetBaseRolePriority(role);
		if (baseRolePriority.HasValue)
		{
			int p = baseRolePriority.GetValueOrDefault();
			if (Part != null && CrewSource.IsPartTargeted(Part))
			{
				return p + 100;
			}
			return p;
		}
		return null;
	}

	/// <summary>
	/// Returns the current maximum priority bonus for this part.
	/// </summary>
	public virtual int GetMaxPriorityBonus()
	{
		if (Part != null && CrewSource.IsPartTargeted(Part))
		{
			return 100;
		}
		return 0;
	}

	/// <summary>
	/// Returns the priority for the specified crew.
	/// </summary>
	public virtual int? GetPriority(CrewSoul c, bool maybeBeingReplaced = false)
	{
		int? baseRolePriority = GetBaseRolePriority(c.Role);
		if (baseRolePriority.HasValue)
		{
			int p = baseRolePriority.GetValueOrDefault();
			CrewSource source = c.CrewSource;
			if (source?.TargetedParts != null)
			{
				if (source.IsTargetingPart(Part))
				{
					return p + 100;
				}
				if (OverrideExclusiveAssignment())
				{
					return p;
				}
				return null;
			}
			return p;
		}
		return null;
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should work this job,
	/// or null if they should not work this job.
	/// </summary>
	public abstract int? GetBaseRolePriority(Role? role);

	/// <summary>
	/// Returns the total remaining distance that the specified crew doing this job has to travel.
	/// </summary>
	public virtual float GetRemainingDistance(CrewSoul crew)
	{
		Destination dest = crew.Destination;
		Ship destShip = dest.Ship;
		if (destShip != null)
		{
			ShipCrew sc = crew.ShipCrew;
			if (sc != null)
			{
				if (sc.Ship == destShip)
				{
					return sc.RemainingPathLength;
				}
				return float.PositiveInfinity;
			}
			return float.MaxValue;
		}
		Vector2? spacePoint = dest.SpacePoint;
		if (spacePoint.HasValue)
		{
			Vector2 spacePoint2 = spacePoint.GetValueOrDefault();
			if (crew.IsOnShip)
			{
				return float.PositiveInfinity;
			}
			return crew.Form.DetWorldLocation.DistanceTo(in spacePoint2);
		}
		return 0f;
	}

	/// <summary>
	/// Assigns the specified crew to work this job.
	/// </summary>
	public virtual void AssignCrew(CrewSoul crew)
	{
		_assignedCrew.Add(crew);
		((ICrewSoulMembers)crew).OnAssignedToJob(this);
		OnCrewAssigned(crew);
	}

	/// <summary>
	/// Unassigns the specified crew from working this job.
	/// </summary>
	public virtual void UnassignCrew(CrewSoul crew)
	{
		bool removed = _assignedCrew.Remove(crew);
		OnCrewUnassigned(crew);
		((ICrewSoulMembers)crew).OnUnassignedFromJob();
	}

	/// <summary>
	/// Returns the debug text for the specified crew.
	/// </summary>
	public virtual string GetDebugText(CrewSoul crew)
	{
		return GetType().Name + "\nPriority: " + (GetPriority(crew)?.ToString() ?? "NULL");
	}

	/// <summary>
	/// Returns the string representation of this Job.
	/// </summary>
	public override string ToString()
	{
		return $"{GetType().Name}: {AssignedCrew.Count} crew assigned";
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public abstract string GetJobName(CrewSoul c);

	/// <summary>
	/// Gets whether this job can assist with the manipulator beam
	/// </summary>
	public virtual bool CanAssistWithManipulator(SpaceCrew sc)
	{
		return true;
	}

	/// <summary>
	/// Should be called ONLY BY THE JOB MANAGER when this job is added to a ship.
	/// </summary>
	void JobManager.IJobMembers.OnAddedToShip(Ship ship)
	{
		Ship = ship;
		OnAddedToShip();
	}

	/// <summary>
	/// Should be called ONLY BY THE JOB MANAGER when this job is removed from its ship.
	/// </summary>
	void JobManager.IJobMembers.OnRemovingFromShip()
	{
		OnRemovingFromShip();
		Ship = null;
	}

	/// <summary>
	/// Should be called ONLY BY THE JOB MANAGER when this job is added to a SimRoot.
	/// </summary>
	void JobManager.IJobMembers.OnAddedToSim(SimRoot sim)
	{
		OnAddedToSim(sim);
	}

	/// <summary>
	/// Should be called ONLY BY THE JOB MANAGER when this job is removed from its SimRoot.
	/// </summary>
	void JobManager.IJobMembers.OnRemovingFromSim()
	{
		OnRemovingFromSim();
	}

	/// <summary>
	/// Writes the crew assigned to this Job to the specified GenericSerialWriter.
	/// </summary>
	protected void WriteAssignedCrew(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.WriteToPath("AssignedCrew", _assignedCrew);
	}

	/// <summary>
	/// Reads the crew assigned to this Job from the specified GenericSerialReader.
	/// </summary>
	protected void ReadAssignedCrew(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (reader.TryReadFromPath<CrewSoul[]>("AssignedCrew", out var assignedCrew))
		{
			for (int i = 0; i < assignedCrew.Length; i++)
			{
				AssignCrew(assignedCrew[i]);
			}
		}
	}

	/// <summary>
	/// Returns the type of resource, if any, that is desired by this job and thus makes it okay for this job to use crew carrying that resource.
	/// </summary>
	protected virtual ID<ResourceRules> GetDesiredResourceType()
	{
		return default;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected abstract int GetTypeIntegrityHash();

	/// <summary>
	/// Returns whether this job should be able to take crew that are otherwise exclusively assigned to other parts.
	/// </summary>
	protected virtual bool OverrideExclusiveAssignment()
	{
		return false;
	}

	/// <summary>
	/// Called when this job is added to a ship.
	/// </summary>
	protected virtual void OnAddedToShip()
	{
	}

	/// <summary>
	/// Called when this job is about to be removed from a ship.
	/// </summary>
	protected virtual void OnRemovingFromShip()
	{
	}

	/// <summary>
	/// Called when this job's ship is added to a game simulation.
	/// </summary>
	protected virtual void OnAddedToSim(SimRoot sim)
	{
	}

	/// <summary>
	/// Called when this job is about to be removed from a game simulation.
	/// </summary>
	protected virtual void OnRemovingFromSim()
	{
	}

	/// <summary>
	/// Called when a crew is assigned to this job.
	/// </summary>
	protected virtual void OnCrewAssigned(CrewSoul crew)
	{
	}

	/// <summary>
	/// Called when a crew is unassigned from this job.
	/// </summary>
	protected virtual void OnCrewUnassigned(CrewSoul crew)
	{
	}

	/// <summary>
	/// Fills the specified list with all of the ships near the specified ship that can help out with construction.
	/// </summary>
	protected static void GetNearbyConstructionHelperShips(Ship nearShip, List<Ship> found)
	{
		Circle c = nearShip.DetWorldBoundingCircle.Inflate(nearShip.Crew.Rules.LoseHomeShipWarningDistance);
		SimRoot sim = nearShip.Sim;
		sim.Ships.DetFindIntersectingWith(c, found, approximate: true, false, (Ship s) => s != nearShip && sim.Mode.CanShipHelpWithConstruction(s, nearShip) && s.AllowAutoCrewExit);
	}
}
