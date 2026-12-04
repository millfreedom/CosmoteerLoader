using System;
using System.Collections.Generic;
using Cosmoteer.Crew;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// The job given to crew who are low on O2.
/// </summary>
internal class RefillO2Job : Job
{
	private readonly SimRoot _sim;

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
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Creates the RefillO2Job for the specified simulation.
	/// </summary>
	public RefillO2Job(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		_sim = sim;
	}

	/// <summary>
	/// Returns whether this Job exists on a ship in the specified SimRoot.
	/// </summary>
	public override bool ExistsInSim(SimRoot? sim, bool allowNullSim = false)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		return sim == _sim;
	}

	/// <summary>
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		SpaceCrew sc = crew.SpaceCrew;
		if (sc != null && sc.Oxygen <= crew.Rules.OxygenWarningLevel)
		{
			return _HasAirlock();
		}
		return false;
		bool _HasAirlock()
		{
			Ship homeShip = crew.HomeShip;
			if (homeShip != null && Airlock.HasOnShip(homeShip))
			{
				return true;
			}
			using TempList<Ship> friendlyShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			Vector2 crewLoc = crew.SpaceCrew.DetWorldLocation;
			crew.Sim.Ships.DetFindIntersectingWith(new Circle(in crewLoc, crew.Rules.LoseHomeShipWarningDistance), friendlyShips, approximate: true, false, (Ship s) => s.Sim.Mode.AllowO2Refill(s, crew));
			foreach (Ship ship in friendlyShips)
			{
				if (ship != homeShip && Airlock.HasOnShip(ship))
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns the Destination for the specified crew.
	/// This method is called upon first assignment, when the crew arrives at
	/// his destination, or when his destination becomes null and he needs a
	/// new destination.
	/// </summary>
	public override Destination GetDestination(CrewSoul crew)
	{
		if (crew.SpaceCrew == null)
		{
			return default;
		}
		Vector2 crewLoc = crew.SpaceCrew.DetWorldLocation;
		Ship homeShip = crew.HomeShip;
		if (homeShip != null)
		{
			Airlock a = Airlock.GetNearestOnShip(homeShip, crewLoc);
			if (a != null)
			{
				return new Destination(a.Part);
			}
		}
		Airlock friendlyAirlock = _GetNearestFriendlyAirlock();
		if (friendlyAirlock != null)
		{
			return new Destination(friendlyAirlock.Part);
		}
		if (homeShip == null)
		{
			return default;
		}
		Vector2 worldPoint = new Circle(homeShip.DetWorldCenter, homeShip.WorldBoundingRadius + crew.Rules.FollowShipDistance).ClampPoint(crew.Form.DetWorldLocation);
		return new Destination(worldPoint);
		Airlock? _GetNearestFriendlyAirlock()
		{
			using TempList<Ship> friendlyShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			crew.Sim.Ships.DetFindIntersectingWith(new Circle(in crewLoc, crew.Rules.LoseHomeShipWarningDistance), friendlyShips, approximate: true, false, (Ship s) => !s.IsEnemiesWith(crew.PlayerIndex));
			float bestSqrDist = float.PositiveInfinity;
			Airlock best = null;
			foreach (Ship ship in friendlyShips)
			{
				if (ship != homeShip && ship.AllowAutoCrewExit)
				{
					Airlock a2 = Airlock.GetNearestOnShip(ship, crewLoc);
					if (a2 != null)
					{
						float sqrDist = a2.DetWorldEnterExitPoint.DistanceSquaredTo(in crewLoc);
						if (sqrDist < bestSqrDist)
						{
							best = a2;
							bestSqrDist = sqrDist;
						}
					}
				}
			}
			return best;
		}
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
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the priority for the specified crew.
	/// </summary>
	public override int? GetPriority(CrewSoul c, bool maybeBeingReplaced = false)
	{
		return GetBaseRolePriority(null);
	}

	/// <summary>
	/// Gets the priority with which crews of the specified role should work this job,
	/// or null if they should not work this job.
	/// </summary>
	public override int? GetBaseRolePriority(Role? role)
	{
		return int.MaxValue;
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		return Strings.GetText("Jobs/RefillO2");
	}

	/// <summary>
	/// Writes the current state of this Job to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Reads the current state of this Job from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Assigns the specified crew to work this job.
	/// </summary>
	public override void AssignCrew(CrewSoul crew)
	{
		base.AssignCrew(crew);
	}

	/// <summary>
	/// Unassigns the specified crew from working this job.
	/// </summary>
	public override void UnassignCrew(CrewSoul crew)
	{
		lock (this)
		{
			base.UnassignCrew(crew);
		}
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 63435;
	}
}
