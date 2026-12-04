using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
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
/// A job to construct a part on a ship.
/// </summary>
internal class ConstructPartJob : Job, IGenericSerializable, IGenericContentDeserializable
{
	public static readonly ID<PartComponentRules> FakeComponentID = new ID<PartComponentRules>("ConstructPartJob");

	private readonly Dictionary<CrewSoul, IntVector2> _crewConstructionDests = new Dictionary<CrewSoul, IntVector2>();

	/// <summary>
	/// Gets the info for the part to be constructed.
	/// </summary>
	public PartInfo PartToConstruct { get; }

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
			Part part = Ship.Parts.GetExactPart(PartToConstruct);
			if (part != null)
			{
				Circle? circle = part.Ship?.DetWorldBoundingCircle;
				if (circle.HasValue)
				{
					Circle shipCircle = circle.GetValueOrDefault();
					SimRoot? sim = Sim;
					if (sim != null && sim.Doodads.ShouldAvoidLocation(shipCircle, GameApp.Rules.Crew.AvoidableDoodadTags))
					{
						return 0;
					}
				}
				PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part);
				float remainingProgress = tracker.MaxProgress - tracker.Progress;
				if (remainingProgress > 0f)
				{
					int tiles = GetConstructionGridRect().Area;
					return (int)Mathx.Ceiling(remainingProgress * (float)tiles);
				}
				return 0;
			}
			return 0;
		}
	}

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public override NonContiguousCrewSearchMode AllowNonContiguousCrewSearch => NonContiguousCrewSearchMode.EnabledWithoutAirlock;

	/// <summary>
	/// Creates a new ConstructPartJob that constructs the specified part.
	/// </summary>
	public ConstructPartJob(PartInfo partToConstruct)
	{
		PartToConstruct = partToConstruct;
	}

	/// <summary>
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		if (crew.HomeShip != Ship && (crew.HomeShip == null || Ship == null || !Sim.Mode.CanShipHelpWithConstruction(crew.HomeShip, Ship)))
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
			if (Ship.DetTransformPointToWorld(PartToConstruct.LocalCenter).DistanceTo(homeShip.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)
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
		Vector2 loc = GetLocalConstructionDest(_crewConstructionDests[crew]);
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
		Vector2 loc = ((Rect)PartToConstruct.Rect).Center;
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
			Part part = GetOrCreatePart();
			if (part == null)
			{
				newDest = default;
				return;
			}
			PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part);
			tracker.DoConstruction(dt, crew.Rules.WorkPerSecond, crew.SpaceCrew.WorldLocation, this);
			newDest = ((tracker.Progress >= 1f) ? default(Destination) : GetDestination(crew));
			crew.SpaceCrew?.RenewConstructionBeams(part);
		}
	}

	/// <summary>
	/// Returns the part that should be constructed by this job, creating it if necessary.
	/// </summary>
	public Part? GetOrCreatePart()
	{
		Ship ship = Ship;
		Part part = ship.Parts.GetExactPart(PartToConstruct);
		if (part == null)
		{
			if (ShipUpdateInfo.TestBlockage(ship, PartToConstruct.Rect, ignoreJunk: false))
			{
				return null;
			}
			ship.ConstructionManager.BeginBatchUpdate();
			float totalUnderlyingDamageFraction = 0f;
			int totalUnderlyingCost = 0;
			using TempDictionary<ID<ResourceRules>, int> tempConstructionTileResources = TempDictionary<ID<ResourceRules>, int>.Alloc();
			bool removedTempConstructionTiles = false;
			foreach (IntVector2 cell in PartToConstruct.PhysicalRect)
			{
				Part existing = ship.Parts[cell];
				if (existing == null)
				{
					continue;
				}
				if (existing.Rules.ID == PartToConstruct.Rules.TempConstructionPartPerTile)
				{
					removedTempConstructionTiles = true;
					(ID<ResourceRules>, int)[] resources = existing.Rules.Resources;
					for (int i = 0; i < resources.Length; i++)
					{
						ID<ResourceRules> resourceType = resources[i].Item1;
						int expected = ship.Sim.Nuggets.GetExpectedResourceDrop(resourceType, existing, includeUnderlying: true);
						tempConstructionTileResources.AddCount(resourceType, expected);
					}
				}
				else
				{
					totalUnderlyingDamageFraction += existing.DamageFraction * (float)existing.Rules.Cost;
					totalUnderlyingCost += existing.Rules.Cost;
				}
				ship.Parts.RemovePart(existing, PartsManager.CrewAction.Eject, destroyed: false, removeDoors: true, new PartReplacementInfo?(new PartReplacementInfo(PartToConstruct, replacePerTile: false)));
			}
			part = ship.Parts.CreatePart(PartToConstruct.Rules, PartToConstruct.Location, PartToConstruct.Rotation, PartToConstruct.FlipX, spawnedFromDestroyed: false, ship.IsHumanPlayerShip, defaultToMinHealth: true, underConstruction: true);
			if (totalUnderlyingCost > 0)
			{
				float avgUnderlyingHealthFraction = 1f - totalUnderlyingDamageFraction / (float)totalUnderlyingCost;
				float initHealthFraction = avgUnderlyingHealthFraction * (1f - (float)part.Rules.CostMinusUnderlying / (float)part.Rules.Cost);
				part.Health = Mathx.Max((int)Mathx.Ceiling(initHealthFraction * (float)part.Rules.MaxHealth), 1);
			}
			if (tempConstructionTileResources.Count > 0)
			{
				PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part);
				foreach (var (resourceType2, amount) in tempConstructionTileResources)
				{
					int received = tracker.ReceiveResources(resourceType2, amount, playSound: false, this);
					int remaining = amount - received;
					if (remaining <= 0)
					{
						continue;
					}
					RotRect worldRect = ship.DetTransformShapeToWorld((RotRect)part.PhysicalRect).Inflate(-0.25f, -0.25f);
					using TempList<Nugget> droppedNuggets = TempList<Nugget>.Alloc();
					SimNuggetManager nuggets = ship.Sim.Nuggets;
					bool isHumanPlayerShip = ship.IsHumanPlayerShip;
					List<Nugget> droppedNuggets2 = droppedNuggets;
					nuggets.DropNuggets(resourceType2, remaining, worldRect, default, randomVelocity: false, isHumanPlayerShip, droppedNuggets2);
					for (int j = 0; j < droppedNuggets.Count; j++)
					{
						ship.ConstructionManager.RegisterDeconstructionNugget(droppedNuggets[j]);
					}
				}
			}
			ship.ConstructionManager.EndBatchUpdate(part.Rect, part.GetProhibitedCells(), part.Rules.ProhibitedBy, removedTempConstructionTiles || part.Rules.IsUnderlying);
		}
		else if (!part.IsUnderConstruction)
		{
			return null;
		}
		return part;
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
		if (Ship.Rules.AssociateConstructJobWithPart.HasValue)
		{
			PriorityKey key = new PriorityKey(Ship.Rules.AssociateConstructJobWithPart.Value, FakeComponentID);
			if (role == null || !role.Priorities.TryGetValue(key, out p))
			{
				p = Ship.Rules.DefaultConstructPriority;
			}
		}
		else
		{
			p = Ship.Rules.DefaultConstructPriority;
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
		return Strings.FormatText("Jobs/ConstructFmt", StringTools.EscapeForXml(PartToConstruct.Rules.NameKey.Text));
	}

	/// <summary>
	/// Called when a crew is assigned to this job.
	/// </summary>
	protected override void OnCrewAssigned(CrewSoul crew)
	{
		if (_crewConstructionDests.ContainsKey(crew))
		{
			return;
		}
		using TempList<IntVector2> availableTiles = TempList<IntVector2>.Alloc();
		IntRect r = GetConstructionGridRect();
		for (int y = r.Top; y < r.Bottom; y++)
		{
			for (int x = r.Left; x < r.Right; x++)
			{
				IntVector2 tile = new IntVector2(x, y);
				if (!_crewConstructionDests.ContainsValue(tile))
				{
					availableTiles.Add(tile);
				}
			}
		}
		IntVector2 destTile = Ship.Rand.SelectElement(availableTiles);
		_crewConstructionDests.Add(crew, destTile);
	}

	/// <summary>
	/// Called when a crew is unassigned from this job.
	/// </summary>
	protected sealed override void OnCrewUnassigned(CrewSoul crew)
	{
		_crewConstructionDests.Remove(crew);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 3684152;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("CrewConstructionDests", _crewConstructionDests);
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.TryReadContentFromPath("CrewConstructionDests", _crewConstructionDests);
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Returns the number of crew that can fit over each part cell.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private int GetConstructionGridFactor()
	{
		return Mathx.Max((int)Mathx.Floor(PartToConstruct.Rules.ShipRules.ShipScale), 1);
	}

	/// <summary>
	/// Returns the construction grid rect, whose cells the constructing crew will be assigned to.
	/// </summary>
	private IntRect GetConstructionGridRect()
	{
		IntRect r = PartToConstruct.PhysicalRect;
		int f = GetConstructionGridFactor();
		r.X *= f;
		r.Y *= f;
		r.Width *= f;
		r.Height *= f;
		return r;
	}

	/// <summary>
	/// Returns the target-ship-relative location at which a crew should travel to get to the specified destination on the construction grid.
	/// </summary>
	private Vector2 GetLocalConstructionDest(IntVector2 gridDest)
	{
		return ((Vector2)gridDest + Vector2.Half) / GetConstructionGridFactor();
	}

	/// <summary>
	/// Returns whether this job should be able to take crew that are otherwise exclusively assigned to other parts.
	/// </summary>
	protected override bool OverrideExclusiveAssignment()
	{
		return true;
	}
}
