using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Roles;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.Pooling;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// A job that sends crews to idle at their home quarters.
/// If they don't have a home quarters, then the crew will wander randomly.
/// </summary>
internal class IdleJob : Job
{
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
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		if (crew.Job == this && crew.CarriedResource.Quantity > 0)
		{
			return true;
		}
		return base.IsValidFor(crew);
	}

	/// <summary>
	/// Returns the Destination for the specified crew.
	/// This method is called upon first assignment, when the crew arrives at
	/// his destination, or when his destination becomes null and he needs a
	/// new destination.
	/// </summary>
	public override Destination GetDestination(CrewSoul crew)
	{
		if (crew.CarriedResource.Quantity > 0)
		{
			return default;
		}
		CrewSource source = crew.CrewSource;
		Part curPart = crew.ShipCrew?.CurrentPart;
		if (source != null && _IsReachable(source.Part))
		{
			Vector2 idleLoc = source.GetIdleLocation();
			Vector2 v = idleLoc;
			Vector2? vector = crew.ShipCrew?.Location;
			if (!vector.HasValue || v != vector.GetValueOrDefault())
			{
				return new Destination(source.Part, idleLoc);
			}
			return default;
		}
		using (TempList<Part> parts = TempList<Cosmoteer.Ships.Parts.Part>.Alloc())
		{
			if (curPart?.Ship == Ship || (curPart != null && !Airlock.HasContiguousWith(curPart, crew.ShipCrew.CurrentCell)))
			{
				parts.AddRange(from t in Ship.PathContiguity.SearchPartsFrom(curPart)
					select t.Part);
			}
			else if (curPart == null)
			{
				parts.AddRange(from a in Airlock.GetAllOnShip(Ship)
					select a.Part);
			}
			if (parts.Count > 0)
			{
				return new Destination(Rand.SelectElement(parts));
			}
			Vector2 worldPoint = new Circle(Ship.DetWorldCenter, Ship.WorldBoundingRadius + crew.Rules.FollowShipDistance).ClampPoint(crew.Form.DetWorldLocation);
			return new Destination(worldPoint);
		}
		bool _IsReachable(Part part)
		{
			if (curPart == null)
			{
				return Airlock.HasContiguousWith(part);
			}
			return curPart.HasPathTo(crew.ShipCrew.CurrentCell, part, allowAirlockTraversal: true);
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
	public sealed override int? GetBaseRolePriority(Role? role)
	{
		return int.MinValue;
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		if (c.CarriedResource.Quantity > 0)
		{
			ResourceRules rr = c.CarriedResource.TypeRules;
			ITextProvider resourceName = ((c.CarriedResource.Quantity > 1) ? (rr.PluralNameKey ?? rr.NameKey) : rr.NameKey);
			return Strings.FormatText("Jobs/IdleStuckFmt", resourceName);
		}
		if (c.CrewSource != null && c.ShipCrew?.CurrentPart == c.CrewSource.Part)
		{
			return Strings.GetText("Jobs/Idle");
		}
		if (c.CrewSource != null && c.Destination.Part == c.CrewSource.Part)
		{
			return Strings.GetText("Jobs/IdleReturning");
		}
		return Strings.GetText("Jobs/Idle");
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
	/// Gets whether this job can assist with the manipulator beam
	/// </summary>
	public override bool CanAssistWithManipulator(SpaceCrew sc)
	{
		return sc.Soul.Destination.Part?.Ship == Ship;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 243954;
	}
}
