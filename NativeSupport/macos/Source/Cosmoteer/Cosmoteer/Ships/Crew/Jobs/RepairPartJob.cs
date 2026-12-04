using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// A job to repair a par ton a ship.
/// </summary>
internal class RepairPartJob : Job, IGenericSerializable, IGenericContentDeserializable
{
	public static readonly ID<PartComponentRules> FakeComponentID = new ID<PartComponentRules>("RepairPartJob");

	private readonly Dictionary<CrewSoul, IntVector2> _crewRepairDests = new Dictionary<CrewSoul, IntVector2>();

	/// <summary>
	/// Gets the part to be repaired.
	/// </summary>
	public Part PartToRepair { get; }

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
			if (PartToRepair.ExistsInSim(Sim) && PartToRepair.NeedsRepair)
			{
				Circle? circle = PartToRepair.Ship?.DetWorldBoundingCircle;
				if (circle.HasValue)
				{
					Circle shipCircle = circle.GetValueOrDefault();
					SimRoot? sim = Sim;
					if (sim != null && sim.Doodads.ShouldAvoidLocation(shipCircle, GameApp.Rules.Crew.AvoidableDoodadTags))
					{
						return 0;
					}
				}
				PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(PartToRepair);
				if (!tracker.NeedsRepairWork)
				{
					return 0;
				}
				return tracker.GetRequestedCrewCountOverride() ?? GetRepairGridRect().Area;
			}
			return 0;
		}
	}

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public override NonContiguousCrewSearchMode AllowNonContiguousCrewSearch => NonContiguousCrewSearchMode.EnabledWithoutAirlock;

	/// <summary>
	/// Creates a new RepairPartJob that repairs the specified part.
	/// </summary>
	public RepairPartJob(Part partToRepair)
	{
		if (partToRepair == null)
		{
			throw new ArgumentNullException("partToRepair");
		}
		PartToRepair = partToRepair;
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
			if (PartToRepair.DetWorldCenter.DistanceTo(homeShip.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)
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
		Vector2 loc = GetLocalRepairDest(_crewRepairDests[crew]);
		Ship? ship = Ship;
		float constructDistance = crew.Rules.ConstructDistance;
		return new Destination(ship, loc, null, constructDistance);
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
		Vector2 loc = ((Rect)PartToRepair.Rect).Center;
		origin = new Destination(Ship, loc);
		distanceToOrigin = 0f;
		Job.GetNearbyConstructionHelperShips(Ship, additionalSearchShips);
		return true;
	}

	/// <summary>
	/// Should be called when the specified crew assigned to this job has arrived at its destination.
	/// </summary>
	public override void OnCrewArrived(CrewSoul crew, Time dt, out Destination newDest)
	{
		using (Sim.PushCurrentActionSourcePlayer(crew.PlayerIndex, null, isForgivable: true))
		{
			if (PartToRepair.ExistsInSim(Sim) && PartToRepair.NeedsRepair)
			{
				PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(PartToRepair);
				tracker.DoRepair(dt, crew.Rules.WorkPerSecond);
				newDest = ((tracker.Ship != null) ? GetDestination(crew) : default(Destination));
				crew.SpaceCrew?.RenewConstructionBeams(PartToRepair);
			}
			else
			{
				newDest = default;
			}
		}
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
		if (Ship.Rules.AssociateRepairJobWithPart.HasValue)
		{
			PriorityKey key = new PriorityKey(Ship.Rules.AssociateRepairJobWithPart.Value, FakeComponentID);
			if (role == null || !role.Priorities.TryGetValue(key, out p))
			{
				p = Ship.Rules.DefaultRepairPriority;
			}
		}
		else
		{
			p = Ship.Rules.DefaultRepairPriority;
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
		return Strings.FormatText("Jobs/RepairFmt", StringTools.EscapeForXml(PartToRepair.Rules.NameKey.Text));
	}

	/// <summary>
	/// Called when a crew is assigned to this job.
	/// </summary>
	protected override void OnCrewAssigned(CrewSoul crew)
	{
		if (_crewRepairDests.ContainsKey(crew))
		{
			return;
		}
		using TempList<IntVector2> availableTiles = TempList<IntVector2>.Alloc();
		IntRect r = GetRepairGridRect();
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				IntVector2 tile = new IntVector2(x, y);
				if (!_crewRepairDests.ContainsValue(tile))
				{
					availableTiles.Add(tile);
				}
			}
		}
		IntVector2 destTile = Ship.Rand.SelectElement(availableTiles);
		_crewRepairDests.Add(crew, destTile);
	}

	/// <summary>
	/// Called when a crew is unassigned from this job.
	/// </summary>
	protected sealed override void OnCrewUnassigned(CrewSoul crew)
	{
		_crewRepairDests.Remove(crew);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 9541786;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("CrewRepairDests", _crewRepairDests);
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.TryReadContentFromPath("CrewRepairDests", _crewRepairDests);
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Returns the number of crew that can fit over each part cell.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private int GetRepairGridFactor()
	{
		return Mathx.Max((int)Mathx.Floor(PartToRepair.Rules.ShipRules.ShipScale), 1);
	}

	/// <summary>
	/// Returns the repair grid rect, whose cells the constructing crew will be assigned to.
	/// </summary>
	private IntRect GetRepairGridRect()
	{
		IntRect r = PartToRepair.PhysicalRect;
		int f = GetRepairGridFactor();
		r.X *= f;
		r.Y *= f;
		r.Width *= f;
		r.Height *= f;
		return r;
	}

	/// <summary>
	/// Returns the target-ship-relative location at which a crew should travel to get to the specified destination on the repair grid.
	/// </summary>
	private Vector2 GetLocalRepairDest(IntVector2 gridDest)
	{
		return ((Vector2)gridDest + Vector2.Half) / GetRepairGridFactor();
	}

	/// <summary>
	/// Returns whether this job should be able to take crew that are otherwise exclusively assigned to other parts.
	/// </summary>
	protected override bool OverrideExclusiveAssignment()
	{
		return true;
	}
}
