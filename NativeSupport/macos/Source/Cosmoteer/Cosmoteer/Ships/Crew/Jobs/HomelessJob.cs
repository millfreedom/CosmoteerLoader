using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// The job given to crew who become homeless.
/// Crew with this job will randomly wander in search of a new home.
/// </summary>
internal class HomelessJob : Job
{
	private readonly SimRoot _sim;

	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly Dictionary<CrewSoul, Vector2> _wanderOrigins = new Dictionary<CrewSoul, Vector2>();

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
	/// Gets whether this job should be considered low priority and thus not block high-priority jobs from running.
	/// </summary>
	public override bool IsLowPriority => true;

	/// <summary>
	/// Creates the HomelessJob for the specified simulation.
	/// </summary>
	public HomelessJob(SimRoot sim)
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
		return crew.HomeShip == null;
	}

	/// <summary>
	/// Returns the Destination for the specified crew.
	/// This method is called upon first assignment, when the crew arrives at
	/// his destination, or when his destination becomes null and he needs a
	/// new destination.
	/// </summary>
	public override Destination GetDestination(CrewSoul crew)
	{
		Part curPart = crew.ShipCrew?.CurrentPart;
		if (curPart != null && !Airlock.HasContiguousWith(curPart, crew.ShipCrew.CurrentCell))
		{
			if (!crew.Sim.Mode.AllowCullHomelessCrew(crew))
			{
				using TempList<Part> parts = TempList<Cosmoteer.Ships.Parts.Part>.Alloc(from t in curPart.Ship.PathContiguity.SearchPartsFrom(curPart)
					select t.Part);
				return new Destination(_sim.Rand.SelectElement(parts));
			}
			crew.Sim.EnqueueDeterministic(crew.UniqueID, () =>
			{
				crew.Delete(killed: true);
			});
		}
		if (!_wanderOrigins.TryGetValue(crew, out var origin))
		{
			_wanderOrigins.Add(crew, origin = crew.Form.DetWorldLocation);
		}
		Circle c = new Circle(in origin, GameApp.Rules.Crew.HomelessWanderDistance);
		return new Destination(_sim.Rand.PointInside(c));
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
	public sealed override int? GetBaseRolePriority(Role? role)
	{
		return int.MinValue;
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Writes the current state of this Job to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		writer.ReflectiveWrite(this);
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Reads the current state of this Job from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Assigns the specified crew to work this job.
	/// </summary>
	public override void AssignCrew(CrewSoul crew)
	{
		lock (this)
		{
			base.AssignCrew(crew);
		}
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
	/// Gets whether this job can assist with the manipulator beam
	/// </summary>
	public override bool CanAssistWithManipulator(SpaceCrew sc)
	{
		return false;
	}

	/// <summary>
	/// Called when a crew is unassigned from this job.
	/// </summary>
	protected sealed override void OnCrewUnassigned(CrewSoul crew)
	{
		_wanderOrigins.Remove(crew);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 68768741;
	}
}
