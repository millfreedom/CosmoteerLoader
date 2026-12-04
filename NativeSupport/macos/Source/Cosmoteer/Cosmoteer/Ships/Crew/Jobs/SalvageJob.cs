using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Crew.Jobs;

/// <summary>
/// A job to salvage/mine a part on a ship.
/// </summary>
[TrackMultipleReferences]
internal class SalvageJob : Job, IGenericSerializable, IGenericContentDeserializable, ITarget
{
	public static readonly ID<PartComponentRules> FakeSalvageComponentID = new ID<PartComponentRules>("SalvageJob");

	public static readonly ID<PartComponentRules> FakeDeconstructComponentID = new ID<PartComponentRules>("DeconstructJob");

	private static readonly ConditionalWeakTable<Part, List<SalvageJob>> s_jobsByPart = new ConditionalWeakTable<Part, List<SalvageJob>>();

	private readonly Dictionary<CrewSoul, IntVector2> _crewSalvageDests = new Dictionary<CrewSoul, IntVector2>();

	private readonly HashSet<ID<ResourceRules>>? _autoCollectResourceTypes;

	private Time _salvageHitEffectsCooldownRemaining;

	/// <summary>
	/// Gets the part being salvaged.
	/// </summary>
	public Part SalvagePart { get; }

	/// <summary>
	/// Gets or sets the displayed and confirmed enabled/disabled status of this job.
	/// </summary>
	public MPValue<bool> Enabled
	{
		get;
		set
		{
			bool wasEnabled = field.Confirmed;
			field = value;
			if (!wasEnabled && value.Confirmed)
			{
				Ship?.Jobs.OnJobActivated(this);
			}
		}
	}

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
			if (!SalvagePart.ExistsInSim(Sim))
			{
				return 0;
			}
			Circle? circle = SalvagePart.Ship?.DetWorldBoundingCircle;
			if (circle.HasValue)
			{
				Circle shipCircle = circle.GetValueOrDefault();
				SimRoot? sim = Sim;
				if (sim != null && sim.Doodads.ShouldAvoidLocation(shipCircle, GameApp.Rules.Crew.AvoidableDoodadTags))
				{
					return 0;
				}
			}
			return Mathx.Max(GetSalvageGridRect(SalvagePart.PhysicalRect).Area - _GetOtherJobsAssignedCount(), 0);
			int _GetOtherJobsAssignedCount()
			{
				int total = 0;
				if (s_jobsByPart.TryGetValue(SalvagePart, out List<SalvageJob> list))
				{
					for (int i = 0; i < list.Count; i++)
					{
						SalvageJob other = list[i];
						if (other != this && other.Enabled.Confirmed)
						{
							total += other.AssignedCrew.Count;
						}
					}
				}
				return total;
			}
		}
	}

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public override NonContiguousCrewSearchMode AllowNonContiguousCrewSearch => NonContiguousCrewSearchMode.EnabledWithoutAirlock;

	/// <summary>
	/// Gets the player-relative time at which the transfer was issued.
	/// </summary>
	public Time PlayerTimeIssued { get; set; } = Time.MinValue;

	/// <summary>
	/// Gets or sets whether this salvage job should be automatically canceled when its ship is given a new order.
	/// </summary>
	public MPValue<bool> AutoCancel { get; set; }

	/// <summary>
	/// Gets whether this SalvageJob is for ship deconstruction, which can affect its behavior.
	/// </summary>
	public bool IsDeconstruction { get; }

	/// <summary>
	/// Gets whether this job is "non-active". Non-active jobs won't search for any crew and won't affect the integrity hash.
	/// </summary>
	public override bool IsNonActive => !Enabled.Confirmed;

	/// <summary>
	/// Gets whether this job should be considered low priority and thus not block high-priority jobs from running.
	/// </summary>
	public override bool IsLowPriority => true;

	Ship? ITarget.Ship => ((ITarget)SalvagePart).Ship;

	Vector2 ITarget.DetWorldCenter => ((ITarget)SalvagePart).DetWorldCenter;

	Vector2 ITarget.WorldCenter => ((ITarget)SalvagePart).WorldCenter;

	Direction ITarget.DetWorldRotation => ((ITarget)SalvagePart).DetWorldRotation;

	Direction ITarget.WorldRotation => ((ITarget)SalvagePart).WorldRotation;

	Vector2 ITarget.WorldVelocity => ((ITarget)SalvagePart).WorldVelocity;

	Angle ITarget.AngularVelocity => ((ITarget)SalvagePart).AngularVelocity;

	Vector2 ITarget.WorldAcceleration => ((ITarget)SalvagePart).WorldAcceleration;

	Angle ITarget.AngularAcceleration => ((ITarget)SalvagePart).AngularAcceleration;

	Vector2 ITarget.WorldCenterOfMass => ((ITarget)SalvagePart).WorldCenterOfMass;

	ILinearDragSolver? ITarget.LinearDragSolver => ((ITarget)SalvagePart).LinearDragSolver;

	IAngularDragSolver? ITarget.AngularDragSolver => ((ITarget)SalvagePart).AngularDragSolver;

	int? ITarget.IsHiddenToSight => ((ITarget)SalvagePart).IsHiddenToSight;

	/// <summary>
	/// Gets whether this target's ship should always be treated as the explicit target ship.
	/// </summary>
	bool ITarget.AlwaysTreatAsExplicitTarget => true;

	/// <summary>
	/// Creates a new SalvageJob to salvage the specified part.
	/// </summary>
	public SalvageJob(Part salvagePart, HashSet<ID<ResourceRules>>? autoCollectResourceTypes, bool autoCancel, bool isDeconstruction, MPValue<bool> enabled)
	{
		if (salvagePart == null)
		{
			throw new ArgumentNullException("salvagePart");
		}
		SalvagePart = salvagePart;
		_autoCollectResourceTypes = autoCollectResourceTypes;
		AutoCancel = new MPValue<bool>(autoCancel);
		IsDeconstruction = isDeconstruction;
		Enabled = enabled;
	}

	/// <summary>
	/// Reads a SalvageJob from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected SalvageJob(GenericSerialReader reader)
		: this(reader.ReadFromPath<Part>("SalvagePart"), reader.ReadOptionalFromPath<HashSet<ID<ResourceRules>>>("AutoCollectResourceTypes", null), reader.ReadOptionalFromPath("AutoCancel", defaultValue: false), reader.ReadOptionalFromPath("IsDeconstruction", defaultValue: false), new MPValue<bool>(value: true))
	{
		((IGenericContentDeserializable)this).ReadContentFrom(reader, (ProgressTracker?)null, (MemberInfo?)null);
	}

	/// <summary>
	/// Generates the integrity hash for this job.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Gets whether this salvage job is finished and should be removed from the ship.
	/// </summary>
	public bool GetFinished(bool checkSightAndDist)
	{
		if (!Enabled.Confirmed && !Enabled.Displayed)
		{
			return true;
		}
		if (!SalvagePart.ExistsInSim(Sim))
		{
			return true;
		}
		if (checkSightAndDist)
		{
			if (!SalvagePart.IsWithinSightOfTeam(Ship.Metadata.Team))
			{
				return true;
			}
			if (SalvagePart.DetWorldCenter.DistanceTo(Ship.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this job is currently valid for the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		if (Sim == null)
		{
			return false;
		}
		if (crew.HomeShip != Ship)
		{
			if (!IsDeconstruction)
			{
				return false;
			}
			if (crew.HomeShip == null || !Sim.Mode.CanShipHelpWithConstruction(crew.HomeShip, Ship))
			{
				return false;
			}
		}
		if (crew.CarriedResource.Quantity > 0)
		{
			return false;
		}
		if (!SalvagePart.ExistsInSim(Sim) || !SalvagePart.Rules.IsCrewSalvageable)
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
			if (SalvagePart.DetWorldCenter.DistanceTo(homeShip.DetWorldBoundingCircle) > GameApp.Rules.Crew.LoseHomeShipWarningDistance)
			{
				return false;
			}
		}
		if (crew.Job == this && !_crewSalvageDests.ContainsKey(crew))
		{
			return false;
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
		Vector2 loc = GetLocalSalvageDest(_crewSalvageDests[crew]);
		Ship? ship = SalvagePart.Ship;
		float salvageDistance = crew.Rules.SalvageDistance;
		return new Destination(ship, loc, null, salvageDistance);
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
		if (!SalvagePart.ExistsInSim(Sim))
		{
			origin = null;
			distanceToOrigin = 0f;
			return false;
		}
		origin = new Destination(SalvagePart.DetWorldPhysicalCenter);
		distanceToOrigin = 0f;
		if (IsDeconstruction)
		{
			Job.GetNearbyConstructionHelperShips(Ship, additionalSearchShips);
		}
		return true;
	}

	/// <summary>
	/// Should be called when the specified crew assigned to this job has arrived at its destination.
	/// </summary>
	public override void OnCrewArrived(CrewSoul crew, Time dt, out Destination newDest)
	{
		if (!SalvagePart.Rules.IsCrewSalvageable || !SalvagePart.ExistsInSim(Sim))
		{
			newDest = default;
			return;
		}
		bool dontKillFlag = false;
		if (IsDeconstruction)
		{
			ConstructionManager? optionalConstructionManager = SalvagePart.Ship.OptionalConstructionManager;
			if (optionalConstructionManager == null || !optionalConstructionManager.AllowFullDeconstruction(SalvagePart))
			{
				SalvagePart.Flags |= PartFlags.DontKill;
				dontKillFlag = true;
			}
		}
		_salvageHitEffectsCooldownRemaining -= dt;
		if (_salvageHitEffectsCooldownRemaining <= Time.Zero)
		{
			Vector2 worldLoc = SalvagePart.Ship.DetTransformPointToWorld(GetLocalSalvageDest(_crewSalvageDests[crew]));
			using HitEffectParams p = HitEffectParams.Alloc(Sim, worldLoc);
			p.HitPart = SalvagePart;
			p.HitShip = SalvagePart.Ship;
			p.CurrentActionSourcePlayer = new ActionSourcePlayer(crew.PlayerIndex, Sim.LogicalTime);
			p.SourceShip = crew.HomeShip;
			p.SourcePlayerIndex = crew.PlayerIndex;
			p.TargetShip = SalvagePart.Ship;
			if (IsDeconstruction)
			{
				p.Flags |= HitEffectFlags.IsDeconstruction;
			}
			else
			{
				p.Flags |= HitEffectFlags.DontSpawnUnderlying;
			}
			crew.Rules.SalvageHitEffects.DoEffect(p);
			_salvageHitEffectsCooldownRemaining += crew.Rules.SalvageHitEffectsInterval;
		}
		if (dontKillFlag)
		{
			SalvagePart.Flags &= ~PartFlags.DontKill;
		}
		crew.SpaceCrew.RenewSalvageBeams(SalvagePart);
		if (crew.Job != this)
		{
			newDest = crew.Job?.GetDestination(crew) ?? default(Destination);
		}
		else if (SalvagePart.IsDestroyed)
		{
			newDest = default;
		}
		else
		{
			newDest = GetDestination(crew);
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
		if (IsDeconstruction)
		{
			if (Ship.Rules.AssociateDeconstructJobWithPart.HasValue)
			{
				PriorityKey key = new PriorityKey(Ship.Rules.AssociateDeconstructJobWithPart.Value, FakeDeconstructComponentID);
				if (role == null || !role.Priorities.TryGetValue(key, out p))
				{
					p = Ship.Rules.DefaultDeconstructPriority;
				}
			}
			else
			{
				p = Ship.Rules.DefaultDeconstructPriority;
			}
		}
		else if (Ship.Rules.AssociateSalvageJobWithPart.HasValue)
		{
			PriorityKey key2 = new PriorityKey(Ship.Rules.AssociateSalvageJobWithPart.Value, FakeSalvageComponentID);
			if (role == null || !role.Priorities.TryGetValue(key2, out p))
			{
				p = Ship.Rules.DefaultSalvagePriority;
			}
		}
		else
		{
			p = Ship.Rules.DefaultSalvagePriority;
		}
		if (p <= 0)
		{
			return null;
		}
		return p;
	}

	/// <summary>
	/// Gets whether this job can assist with the manipulator beam
	/// </summary>
	public override bool CanAssistWithManipulator(SpaceCrew sc)
	{
		Ship? ship = SalvagePart.Ship;
		if (ship != null && ship.Rules.IsAsteroid && sc.DetNextDestination.HasValue && !(sc.DetNextDestination.Value.DistanceSquaredTo(sc.DetWorldLocation) > GameApp.Rules.Crew.ManipulatorBeamDistToAsteroid.Squared()))
		{
			return sc.Physics.LinearVelocity.LengthSquared > GameApp.Rules.Crew.ManipulatorBeamVelocityToAsteroid.Squared();
		}
		return true;
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		if (IsDeconstruction)
		{
			return Strings.FormatText("Jobs/DeconstructFmt", StringTools.EscapeForXml(SalvagePart.Rules.NameKey.Text));
		}
		return Strings.FormatText("Jobs/SalvageFmt", StringTools.EscapeForXml(SalvagePart.Rules.NameKey.Text));
	}

	/// <summary>
	/// Cancels this salvage job.
	/// </summary>
	public void Cancel(bool confirmed)
	{
		if (confirmed)
		{
			while (AssignedCrew.Count > 0)
			{
				IReadOnlyList<CrewSoul> assignedCrew = AssignedCrew;
				UnassignCrew(assignedCrew[assignedCrew.Count - 1]);
			}
			Enabled = new MPValue<bool>(value: false);
		}
		else
		{
			Enabled = new MPValue<bool>(displayed: false, Enabled.Confirmed);
		}
		PlayerTimeIssued = Time.MinValue;
	}

	/// <summary>
	/// Returns whether there is at least one SalvageJob (possibly satisfying an optional condition) existing for the specified part.
	/// </summary>
	public static bool HasSalvageJob(Part part, Predicate<SalvageJob>? condition = null, bool activeOnly = true)
	{
		if (s_jobsByPart.TryGetValue(part, out List<SalvageJob> list))
		{
			if (!((condition != null) | activeOnly))
			{
				return list.Count > 0;
			}
			for (int i = 0; i < list.Count; i++)
			{
				if ((!activeOnly || !list[i].IsNonActive) && (condition == null || condition(list[i])))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the salvage jobs for the specified part.
	/// </summary>
	public static IEnumerable<SalvageJob> GetSalvageJobs(Part part, bool activeOnly = true)
	{
		if (s_jobsByPart.TryGetValue(part, out List<SalvageJob> list))
		{
			if (activeOnly)
			{
				return list.Where((SalvageJob sj) => !sj.IsNonActive);
			}
			return list;
		}
		return Enumerable.Empty<SalvageJob>();
	}

	/// <summary>
	/// Automatically creates jobs to collect any newly-spawned resource nuggets.
	/// </summary>
	public static void OnPartSalvaged(SimRoot sim, Part salvagedPart, Ship? salvagedShip, int oldNuggets)
	{
		s_jobsByPart.TryGetValue(salvagedPart, out List<SalvageJob> list);
		using (TempList<SalvageJob> jobs = ((list != null) ? TempList<SalvageJob>.Alloc(list.Where((SalvageJob sj) => !sj.IsNonActive)) : null))
		{
			List<SalvageCommand> salvageCommands = new List<SalvageCommand>();
			if (salvagedShip != null)
			{
				SalvageCommand.GetSalvageCommandsForShip(salvagedShip, salvageCommands);
			}
			for (int i = oldNuggets; i < sim.Nuggets.Count; i++)
			{
				Nugget n = sim.Nuggets[i];
				if (jobs != null)
				{
					sim.Rand.RandomizeOrder(jobs);
					foreach (SalvageJob job in jobs)
					{
						if (job._autoCollectResourceTypes != null && job._autoCollectResourceTypes.Contains(n.ResourceType))
						{
							Ship ship = job.Ship;
							_CollectNugget(n, ship, job.AutoCancel.Confirmed);
						}
						if (job.IsDeconstruction)
						{
							job.Ship.ConstructionManager.RegisterDeconstructionNugget(n);
						}
					}
				}
				sim.Rand.RandomizeOrder(salvageCommands);
				foreach (SalvageCommand cmd in salvageCommands)
				{
					if (cmd.AutoCollectResourceTypes != null && cmd.AutoCollectResourceTypes.Contains(n.ResourceType))
					{
						_CollectNugget(n, cmd.Ship, autoCancel: true);
					}
				}
			}
		}
		void _CollectNugget(Nugget nugget, Ship ship2, bool autoCancel)
		{
			if (ship2 == salvagedShip)
			{
				ship2.PathContiguity.UpdateContiguity();
			}
			int remainingQuantity = nugget.Quantity - ship2.Resources.GetAnticipatedPickUp(nugget, MPValueType.Confirmed);
			int remainingTotalCapacity = ship2.Resources.GetRemainingCapacity(nugget.ResourceType, includeUntypedStorages: true, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true);
			while (remainingQuantity > 0 && remainingTotalCapacity > 0)
			{
				IResourceSink sink = ship2.Resources.GetBestReceivingSink(nugget, remainingQuantity, MPValueType.Confirmed, out var capacity);
				if (sink == null)
				{
					break;
				}
				capacity = Mathx.Min(capacity, remainingTotalCapacity);
				int quantity = Mathx.Min(remainingQuantity, capacity);
				ResourceTransferJob transferJob = ship2.Resources.ManualResourceTransfer(nugget, sink, quantity, sticky: false, TradeType.None, 0, autoCancel, confirmed: true, ship2.Jobs.AllocGlobalJobID());
				transferJob.PlayerTimeIssued = App.Clock.Time;
				remainingQuantity -= quantity;
				remainingTotalCapacity -= quantity;
			}
		}
	}

	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		return ((ITarget)SalvagePart).CanBeAttackedBy(ship, allowSelfTarget);
	}

	bool ITarget.IsEnemiesWith(Ship ship)
	{
		return ((ITarget)SalvagePart).IsEnemiesWith(ship);
	}

	bool ITarget.IsWithinSightOfTeam(int team)
	{
		return SalvagePart.IsWithinSightOfTeam(team);
	}

	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return ((ITarget)SalvagePart).IsWithinRadarOfTeam(team);
	}

	bool ITarget.ExistsInSim(SimRoot? sim, bool allowNullSim)
	{
		if (ExistsInSim(sim, allowNullSim))
		{
			return ((ITarget)SalvagePart).ExistsInSim(sim, allowNullSim);
		}
		return false;
	}

	/// <summary>
	/// Called when a crew is assigned to this job.
	/// </summary>
	protected sealed override void OnCrewAssigned(CrewSoul crew)
	{
		if (_crewSalvageDests.ContainsKey(crew) || Ship == null)
		{
			return;
		}
		s_jobsByPart.TryGetValue(SalvagePart, out List<SalvageJob> allJobs);
		using (TempList<IntVector2> availableTiles = TempList<IntVector2>.Alloc())
		{
			IntRect r = GetSalvageGridRect(SalvagePart.PhysicalRect);
			for (int y = r.Top; y < r.Bottom; y++)
			{
				for (int x = r.Left; x < r.Right; x++)
				{
					IntVector2 tile = new IntVector2(x, y);
					if (!_IsTileAssigned(tile))
					{
						availableTiles.Add(tile);
					}
				}
			}
			if (availableTiles.Count > 0)
			{
				IntVector2 destTile = Ship.Rand.SelectElement(availableTiles);
				_crewSalvageDests.Add(crew, destTile);
			}
		}
		bool _IsTileAssigned(IntVector2 value)
		{
			if (allJobs != null)
			{
				for (int i = 0; i < allJobs.Count; i++)
				{
					SalvageJob sj = allJobs[i];
					if (sj.Enabled.Confirmed && sj._crewSalvageDests.ContainsValue(value))
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Called when a crew is unassigned from this job.
	/// </summary>
	protected sealed override void OnCrewUnassigned(CrewSoul crew)
	{
		_crewSalvageDests.Remove(crew);
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 3409572;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("SalvagePart", SalvagePart);
		if (_autoCollectResourceTypes != null)
		{
			writer.WriteToPath("AutoCollectResourceTypes", _autoCollectResourceTypes);
		}
		writer.WriteToPath("AutoCancel", AutoCancel);
		writer.WriteToPath("IsDeconstruction", IsDeconstruction);
		writer.WriteToPath("CrewSalvageDests", _crewSalvageDests);
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Reads this object's content from the specified ObjectText node.
	/// </summary>
	void IGenericContentDeserializable.ReadContentFrom(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
	{
		reader.TryReadContentFromPath("CrewSalvageDests", _crewSalvageDests);
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Called when this job is added to a ship.
	/// </summary>
	protected override void OnAddedToShip()
	{
		List<SalvageJob> jobs = s_jobsByPart.GetValue(SalvagePart, (Part _) => new List<SalvageJob>());
		jobs.Add(this);
	}

	/// <summary>
	/// Called when this job is about to be removed from a ship.
	/// </summary>
	protected override void OnRemovingFromShip()
	{
		if (s_jobsByPart.TryGetValue(SalvagePart, out List<SalvageJob> jobs))
		{
			jobs.Remove(this);
		}
	}

	/// <summary>
	/// Returns the size of the salvage grid relative to the ship grid.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private int GetSalvageGridFactor()
	{
		return Mathx.Max((int)Mathx.Floor(SalvagePart.Ship.Rules.ShipScale), 1);
	}

	/// <summary>
	/// Returns the target-ship-relative location at which a crew should travel to get to the specified destination on the salvage grid.
	/// </summary>
	private Vector2 GetLocalSalvageDest(IntVector2 gridDest)
	{
		return ((Vector2)gridDest + Vector2.Half) / GetSalvageGridFactor();
	}

	/// <summary>
	/// Returns the rect on the salvage grid that corresponds to the specified part rect.
	/// </summary>
	private IntRect GetSalvageGridRect(IntRect partRect)
	{
		int f = GetSalvageGridFactor();
		partRect.X *= f;
		partRect.Y *= f;
		partRect.Width *= f;
		partRect.Height *= f;
		return partRect;
	}

	/// <summary>
	/// Returns whether this job should be able to take crew that are otherwise exclusively assigned to other parts.
	/// </summary>
	protected override bool OverrideExclusiveAssignment()
	{
		return true;
	}
}
