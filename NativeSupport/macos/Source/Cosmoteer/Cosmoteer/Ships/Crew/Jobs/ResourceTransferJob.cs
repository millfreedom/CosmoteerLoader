using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Resources;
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
/// A job to transfer a resource from a source to a sink.
/// </summary>
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[SerialDerivedType]
internal class ResourceTransferJob : Job, IGenericSerializable, ResourceManager.IResourceTransferJobMembers
{
	/// <summary>
	/// Contains members of ResourceManager that should only be called by ResourceTransferJob.
	/// </summary>
	public interface IResourceManagerMembers
	{
		/// <summary>
		/// Adds or subtracts the specified delta from the current anticipated delivery amount for the specified sink.
		/// </summary>
		void UpdateAnticipatedDelivery(IResourceSink sink, ID<ResourceRules> resourceType, int delta, bool isManual, Ship? sinkShip);

		/// <summary>
		/// Adds or subtracts the specified delta from the current requested delivery amount for the specified sink.
		/// </summary>
		void UpdateRequestedDelivery(IResourceSink sink, ID<ResourceRules> resourceType, MPValue<int> delta, bool isManual, Ship? sinkShip);

		/// <summary>
		/// Adds or subtracts the specified delta from the current anticipated pick-up amount for the specified source.
		/// </summary>
		void UpdateAnticipatedPickUp(IResourceSource source, ID<ResourceRules> resourceType, int delta, bool isManual, Ship? sourceShip);

		/// <summary>
		/// Adds or subtracts the specified delta from the current requested pick-up amount for the specified source.
		/// </summary>
		void UpdateRequestedPickUp(IResourceSource source, ID<ResourceRules> resourceType, MPValue<int> delta, bool isManual, Ship? sourceShip);

		/// <summary>
		/// Adds the specified crew to the list of waiting crew for the specified source, or updates the priority of that crew in the list.
		/// </summary>
		void AddOrUpdateWaitingCrew(IResourceSource source, CrewSoul c, int priority);

		/// <summary>
		/// Removes the specified crew from the list of waiting crew for the specified source.
		/// </summary>
		void RemoveWaitingCrew(IResourceSource source, CrewSoul c);

		/// <summary>
		/// Returns whether a full stack of resources can be given to a crew with the specified priority by the specified source.
		/// </summary>
		bool CanGiveResourcesToWaitingCrew(IResourceSource source, int priority, int maxPickUp);
	}

	public static readonly ID<PartComponentRules> FakeCollectJobComponentID = new ID<PartComponentRules>("ResourceTransferJob.Collect");

	public static readonly ID<PartComponentRules> FakeEjectJobComponentID = new ID<PartComponentRules>("ResourceTransferJob.Eject");

	private static readonly ConditionalWeakTable<Ship, List<ResourceTransferJob>> s_shipTransferJobs = new ConditionalWeakTable<Ship, List<ResourceTransferJob>>();

	private static readonly ConditionalWeakTable<IResourceSource, List<ResourceTransferJob>> s_sourceTransferJobs = new ConditionalWeakTable<IResourceSource, List<ResourceTransferJob>>();

	private static readonly ConditionalWeakTable<IResourceSink, List<ResourceTransferJob>> s_sinkTransferJobs = new ConditionalWeakTable<IResourceSink, List<ResourceTransferJob>>();

	private readonly HashSet<Ship> _associatedShips = new HashSet<Ship>();

	private readonly HashSet<CrewSoul> _headedToSink = new HashSet<CrewSoul>();

	private readonly HashSet<CrewSoul> _waitingAtSource = new HashSet<CrewSoul>();

	private Ship? _sourceShip;

	private Ship? _sinkShip;

	/// <summary>
	/// Gets the ID unique within the game of this manual transfer job, or null if this job isn't manual.
	/// </summary>
	public CommandID? ManualID { get; private set; }

	/// <summary>
	/// Gets or sets the ID unique within the game of this manual transfer job, or null if this job isn't manual.
	/// </summary>
	CommandID? ResourceManager.IResourceTransferJobMembers.ManualID
	{
		get
		{
			return ManualID;
		}
		set
		{
			ManualID = value;
		}
	}

	/// <summary>
	/// Gets the source from which the resources will be picked up.
	/// </summary>
	public IResourceSource? Source { get; }

	/// <summary>
	/// Gets the sink to which the resources will be delivered.
	/// </summary>
	public IResourceSink Sink { get; }

	/// <summary>
	/// Gets the part that owns this job, or null if it is not owned by a part.
	/// </summary>
	public override Part? Part => Sink.Part;

	/// <summary>
	/// Gets or sets the number of resources remaining to be transferred.
	/// </summary>
	public MPValue<int> ResourcesRequested
	{
		get;
		set
		{
			value.Displayed = Mathx.Max(value.Displayed, 0);
			value.Confirmed = Mathx.Max(value.Confirmed, 0);
			MPValue<int> delta = new MPValue<int>(value.Displayed - field.Displayed, value.Confirmed - field.Confirmed);
			if (!(delta != default(MPValue<int>)))
			{
				return;
			}
			MPValue<int> prevRequested = field;
			field = value;
			if (Sim != null)
			{
				((IResourceManagerMembers)(Ship?.Resources))?.UpdateRequestedDelivery(Sink, ResourceType, delta, IsManual, _sinkShip);
				if (Source != null)
				{
					MPValue<int> pickupBefore = CalculatePickUp(prevRequested, ResourcesInHand);
					MPValue<int> pickupAfter = CalculatePickUp(field, ResourcesInHand);
					MPValue<int> pickupDelta = new MPValue<int>(pickupAfter.Displayed - pickupBefore.Displayed, pickupAfter.Confirmed - pickupBefore.Confirmed);
					((IResourceManagerMembers)(Ship?.Resources))?.UpdateRequestedPickUp(Source, ResourceType, pickupDelta, IsManual, _sourceShip);
				}
			}
			if (delta.Confirmed == 0)
			{
				return;
			}
			RefreshAnticipated();
			if (Game != null)
			{
				switch (TradeType)
				{
				case TradeType.Buy:
				{
					PlayerState ps = Game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true);
					ps.AddMoney(-delta.Confirmed * PricePerResource);
					break;
				}
				case TradeType.Sell:
					Game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AnticipatedMoneyDelta += delta.Confirmed * PricePerResource;
					break;
				case TradeType.SellBack:
					Game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AnticipatedMoneyDelta += delta.Confirmed * PricePerResource;
					break;
				}
			}
			if (prevRequested.Confirmed <= 0 && value.Confirmed >= 0)
			{
				Ship?.Jobs.OnJobActivated(this);
			}
		}
	}

	/// <summary>
	/// Gets the number of resources actively being carried by crew with this job that will eventually be delivered to the sink.
	/// </summary>
	public int ResourcesInHand
	{
		get;
		private set
		{
			if (value == field)
			{
				return;
			}
			int prev = field;
			field = value;
			if (Source != null)
			{
				MPValue<int> pickupBefore = CalculatePickUp(ResourcesRequested, prev);
				MPValue<int> pickupAfter = CalculatePickUp(ResourcesRequested, value);
				MPValue<int> pickupDelta = new MPValue<int>(pickupAfter.Displayed - pickupBefore.Displayed, pickupAfter.Confirmed - pickupBefore.Confirmed);
				if (Sim != null)
				{
					((IResourceManagerMembers)(Ship?.Resources))?.UpdateRequestedPickUp(Source, ResourceType, pickupDelta, IsManual, _sourceShip);
				}
			}
		}
	}

	/// <summary>
	/// Gets the number of resources actively being carried by crew with this job and actively in route to the sink.
	/// </summary>
	public int ResourcesInRoute
	{
		get;
		private set
		{
			field = value;
		}
	}

	/// <summary>
	/// Gets the number of crew that are desired by this job.
	/// </summary>
	public override int DesiredCrew
	{
		get
		{
			if (!Sink.CanReceive)
			{
				return 0;
			}
			Vector2? spacePoint = Sink.GetDeliveryDestination(null, null).SpacePoint;
			if (spacePoint.HasValue)
			{
				Vector2 deliveryLoc = spacePoint.GetValueOrDefault();
				SimRoot? sim = Sim;
				if (sim != null && sim.Doodads.ShouldAvoidLocation(deliveryLoc, GameApp.Rules.Crew.AvoidableDoodadTags))
				{
					return 0;
				}
			}
			if (IsSourceValid())
			{
				spacePoint = Source.GetPickUpDestination().SpacePoint;
				if (spacePoint.HasValue)
				{
					Vector2 pickupLoc = spacePoint.GetValueOrDefault();
					SimRoot? sim2 = Sim;
					if (sim2 != null && sim2.Doodads.ShouldAvoidLocation(pickupLoc, GameApp.Rules.Crew.AvoidableDoodadTags))
					{
						return _headedToSink.Count;
					}
				}
				int remaining = Mathx.MultipleCeiling(ResourcesRequested.Confirmed - ResourcesInRoute, Source.MinPickUp) - (ResourcesInHand - ResourcesInRoute);
				IResourceSource source = Source;
				if (source != null && !source.IsGeneratingResources)
				{
					if (Source.Resources < Source.MinPickUp)
					{
						return _headedToSink.Count + _waitingAtSource.Count;
					}
					int additionalAvailable = Mathx.MultipleFloor(Source.Resources - Ship.Resources.GetAnticipatedPickUp(Source, MPValueType.Confirmed) + AnticipatedPickUp, Source.MinPickUp);
					if (IsManual)
					{
						additionalAvailable += ResourcesRequested.Confirmed;
						additionalAvailable -= AnticipatedPickUp;
					}
					remaining = Mathx.Min(remaining, additionalAvailable);
				}
				int maxPickUp = Source?.MaxPickUp ?? 0;
				int additionalCrew = Mathx.Max((remaining + maxPickUp - 1) / maxPickUp, 0);
				return _headedToSink.Count + additionalCrew;
			}
			return _headedToSink.Count;
		}
	}

	/// <summary>
	/// Gets whether the crew of this job should NOT be updated.
	/// </summary>
	public override bool StaticCrewAssignments => Source is CrewSoul;

	/// <summary>
	/// Gets whether this job was manually created by the player.
	/// </summary>
	[MemberNotNullWhen(true, "ManualID")]
	public bool IsManual
	{
		[MemberNotNullWhen(true, "ManualID")]
		get
		{
			return ManualID.HasValue;
		}
	}

	/// <summary>
	/// Gets or sets the resources should be "sticky" once added to the sink, meaning they won't be moved out to other preferred-priority tiles.
	/// </summary>
	public bool IsSticky { get; set; }

	/// <summary>
	/// Gets whether and what type of trade this job is performing.
	/// </summary>
	public TradeType TradeType { get; }

	/// <summary>
	/// Gets the agreed-upon price per resource for the trade.
	/// </summary>
	public int PricePerResource { get; }

	/// <summary>
	/// Gets or sets whether this job should be automatically canceled when its ship is given a new order.
	/// </summary>
	public MPValue<bool> AutoCancel { get; set; }

	/// <summary>
	/// Gets the type of resource to be fetched.
	/// </summary>
	public ID<ResourceRules> ResourceType { get; }

	/// <summary>
	/// Gets the rules for the type of resource to be fetched.
	/// </summary>
	public ResourceRules ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Gets the number of resources currently anticipated to be delivered to the sink.
	/// </summary>
	public int AnticipatedDelivery
	{
		get;
		private set
		{
			int delta = value - field;
			field = value;
			if (delta != 0 && Sim != null)
			{
				((IResourceManagerMembers)(Ship?.Resources))?.UpdateAnticipatedDelivery(Sink, ResourceType, delta, IsManual, _sinkShip);
			}
		}
	}

	/// <summary>
	/// Gets the number of resources currently anticipated to be picked up from the source.
	/// </summary>
	public int AnticipatedPickUp
	{
		get;
		private set
		{
			int delta = value - field;
			field = value;
			if (delta != 0 && Source != null && Sim != null)
			{
				((IResourceManagerMembers)(Ship?.Resources))?.UpdateAnticipatedPickUp(Source, ResourceType, delta, IsManual, _sourceShip);
			}
		}
	}

	/// <summary>
	/// Gets whether this job is allowed to search for crew in areas of the ship that are only accessible via airlock.
	/// </summary>
	public override NonContiguousCrewSearchMode AllowNonContiguousCrewSearch
	{
		get
		{
			if (Source == null)
			{
				return NonContiguousCrewSearchMode.Disabled;
			}
			if (!IsManual)
			{
				Ship? ship = Source.Ship;
				if (ship != null && !ship.AllowAutoCrewExit)
				{
					return NonContiguousCrewSearchMode.Disabled;
				}
			}
			if (IsManual || Sink.AllowNonContiguousCrewSearch)
			{
				return _GetModeFromSource();
			}
			Part sourcePart = Source.Part;
			if (sourcePart != null)
			{
				if (CrewSource.GetPartTargeters(sourcePart).Any((CrewSource cs) => !cs.Part.HasPathTo(sourcePart)))
				{
					return _GetModeFromSource();
				}
				Part sinkPart = Sink.Part;
				if (sinkPart != null && CrewSource.GetPartTargeters(sinkPart).Any((CrewSource cs) => !cs.Part.HasPathTo(sourcePart)))
				{
					return _GetModeFromSource();
				}
			}
			return NonContiguousCrewSearchMode.Disabled;
			NonContiguousCrewSearchMode _GetModeFromSource()
			{
				if (!Source.AllowExternalPickup || (!Sink.AllowExternalDelivery && Source.IsSinkReachable(Sink, allowDifferentShips: false, allowAirlockTraversal: false)))
				{
					return NonContiguousCrewSearchMode.EnabledRequireAirlock;
				}
				return NonContiguousCrewSearchMode.EnabledWithoutAirlock;
			}
		}
	}

	/// <summary>
	/// Gets whether this job is "non-active". Non-active jobs won't search for any crew and won't affect the integrity hash.
	/// </summary>
	public override bool IsNonActive => ResourcesRequested.Confirmed <= 0;

	/// <summary>
	/// Gets whether this job should be considered low priority and thus not block high-priority jobs from running.
	/// </summary>
	public override bool IsLowPriority
	{
		get
		{
			if (IsManual)
			{
				return Source is Nugget;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the player-relative time at which the transfer was issued.
	/// </summary>
	public Time PlayerTimeIssued { get; set; } = Time.MinValue;

	/// <summary>
	/// Gets or sets the estimate distance from the source to the sink.
	/// </summary>
	public float Distance { get; set; }

	/// <summary>
	/// Creates a new ResourceTransferJob to transfer resources from the specified source to the specified sink.
	/// </summary>
	public ResourceTransferJob(IResourceSource? source, IResourceSink sink, ID<ResourceRules> resourceType, MPValue<int> resourcesRequested, float dist, CommandID? manualID = null, bool isSticky = false, TradeType tradeType = TradeType.None, int pricePerResource = 0, bool autoCancel = false)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		_ = manualID.HasValue;
		_sinkShip = sink.Ship;
		_sourceShip = source?.Ship;
		ManualID = manualID;
		Source = source;
		Sink = sink;
		ResourceType = resourceType;
		ResourcesRequested = resourcesRequested;
		Distance = dist;
		IsSticky = isSticky;
		TradeType = tradeType;
		PricePerResource = pricePerResource;
		AutoCancel = new MPValue<bool>(autoCancel);
		if (source?.Ship != null)
		{
			_associatedShips.Add(source.Ship);
		}
		if (sink.Ship != null)
		{
			_associatedShips.Add(sink.Ship);
		}
	}

	/// <summary>
	/// Reads a ResourceTransferJob from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected ResourceTransferJob(GenericSerialReader reader)
		: this(reader.ReadFromPath<IResourceSource>("Source"), reader.ReadFromPath<IResourceSink>("Sink") ?? new VoidResourceSink(reader.ReadFromPath<ID<ResourceRules>>("ResourceType")), reader.ReadFromPath<ID<ResourceRules>>("ResourceType"), new MPValue<int>(reader.ReadFromPath<int>("ResourcesRequested")), reader.ReadFromPath<float>("Distance"), reader.ReadFromPath<CommandID?>("ManualID"), reader.ReadOptionalFromPath("IsSticky", defaultValue: false), reader.ReadOptionalFromPath("TradeType", TradeType.None), reader.ReadOptionalFromPath("PricePerResource", 0), reader.ReadOptionalFromPath("AutoCancel", defaultValue: false))
	{
		ReadAssignedCrew(reader);
	}

	/// <summary>
	/// Generates the integrity hash for this job.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		ManualID.GetValueOrDefault().GetIntegrityHash(iHash);
		base.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called after this job's crew has been updated.
	/// </summary>
	public override void OnUpdatedCrew()
	{
		Ship newSinkShip = Sink.Ship;
		Ship newSourceShip = Source?.Ship;
		if (newSinkShip != _sinkShip || newSourceShip != _sourceShip)
		{
			UpdateDeltas(-1);
			_sinkShip = newSinkShip;
			_sourceShip = newSourceShip;
			UpdateDeltas(1);
		}
	}

	/// <summary>
	/// Returns whether this job is valid to be assigned to the specified crew.
	/// </summary>
	public override bool IsValidFor(CrewSoul crew)
	{
		if (crew.Sim != Sim)
		{
			return false;
		}
		if (IsManual)
		{
			if (Ship == null)
			{
				return false;
			}
			if (crew.HomeShip == null && crew.CarriedResource.Quantity == 0)
			{
				return false;
			}
			if (crew.CarriedResource.Quantity > 0 && crew.Job != this)
			{
				return false;
			}
			Ship homeShip = crew.HomeShip;
			if (homeShip != null)
			{
				if (homeShip != Ship && !Ship.IsAlliesWith(crew.PlayerIndex))
				{
					if (homeShip != Sink.Ship && !Sink.AllowExternalDelivery)
					{
						return false;
					}
					if (Source != null && homeShip != Source.Ship && !Source.AllowExternalPickup)
					{
						return false;
					}
				}
				if (homeShip.Ftl.IsPreparingToJump)
				{
					if (Sink.IsConstructionSink)
					{
						return false;
					}
					if (Source is Nugget)
					{
						return false;
					}
				}
			}
			ShipCrew sc = crew.ShipCrew;
			if (sc != null)
			{
				if (Sink.InternalDeliveryShip != sc.Ship && !Airlock.HasContiguousWith(sc.CurrentPart, sc.CurrentCell))
				{
					return false;
				}
				SimRoot? sim = Sim;
				if (sim != null && sim.Doodads.ShouldAvoidLocation(sc.Ship.DetWorldBoundingCircle, GameApp.Rules.Crew.AvoidableDoodadTags))
				{
					return false;
				}
				Vector2? spacePoint = GetDestination(crew).SpacePoint;
				if (spacePoint.HasValue)
				{
					Vector2 pickupLoc = spacePoint.GetValueOrDefault();
					SimRoot? sim2 = Sim;
					if (sim2 != null && sim2.Doodads.ShouldAvoidLocation(pickupLoc, GameApp.Rules.Crew.AvoidableDoodadTags))
					{
						return false;
					}
				}
			}
		}
		else
		{
			if (!base.IsValidFor(crew))
			{
				return false;
			}
			Ship? currentShip = crew.CurrentShip;
			if (currentShip != null && !currentShip.AllowAutoCrewExit)
			{
				if (!((IResourceSource)crew).IsSinkReachable(Sink, false, false))
				{
					return false;
				}
				if (Source != null && !_headedToSink.Contains(crew) && !Source.IsSinkReachable(Sink, allowDifferentShips: false, allowAirlockTraversal: false))
				{
					return false;
				}
			}
		}
		Job curJob = crew.Job;
		if (curJob == this)
		{
			if (_headedToSink.Contains(crew))
			{
				return crew.CarriedResource.QuantityOfType(ResourceType) > 0;
			}
			return IsSourceValid();
		}
		if (curJob != null)
		{
			if (crew.CarriedResource.Quantity > 0 && curJob is ResourceTransferJob resourceTransferJob)
			{
				IResourceSource curSource = resourceTransferJob.Source;
				if (curSource != null && (curSource == Sink || ((curSource.HasTargets(ResourceType) || Sink.IsTargeted(ResourceType)) && !Sink.IsTargetedBy(curSource))))
				{
					return false;
				}
			}
			Part doingJobForPart = curJob.Part;
			if (doingJobForPart != null)
			{
				return !doingJobForPart.Rules.IsDownstreamResourceSupplierForType(ResourceType);
			}
			return true;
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
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (_headedToSink.Contains(crew))
		{
			Destination dest = Sink.GetDeliveryDestination(crew, null);
			if (Sink.AllowExternalDelivery)
			{
				_TryConvertToExternalSink(ref dest, force: false);
			}
			return dest;
		}
		if (Source != null)
		{
			Destination dest2 = Source.GetPickUpDestination();
			if (Source.AllowExternalPickup)
			{
				_TryConvertToExternalSource(ref dest2, Sink.InternalDeliveryShip != crew.CurrentShip);
			}
			return dest2;
		}
		return default;
		void _TryConvertToExternalSink(ref Destination reference, bool force)
		{
			if (reference.Part?.Ship != null)
			{
				if (!force && crew.Form is ShipCrew sc)
				{
					IntVector2? shipCell = reference.ShipCell;
					if (shipCell.HasValue)
					{
						IntVector2 destCell = shipCell.GetValueOrDefault();
						if (!sc.CurrentPart.HasPathTo(sc.CurrentCell, reference.Part, destCell))
						{
							ConvertDestinationToExternal(ref reference, Sink.OverrideExternalDeliveryLocation);
						}
					}
					else if (!sc.CurrentPart.HasPathTo(sc.CurrentCell, reference.Part))
					{
						ConvertDestinationToExternal(ref reference, Sink.OverrideExternalDeliveryLocation);
					}
				}
				else
				{
					ConvertDestinationToExternal(ref reference, Sink.OverrideExternalDeliveryLocation);
				}
			}
		}
		void _TryConvertToExternalSource(ref Destination reference, bool force)
		{
			if (reference.Part?.Ship != null)
			{
				if (!force && crew.Form is ShipCrew sc)
				{
					IntVector2? shipCell = reference.ShipCell;
					if (shipCell.HasValue)
					{
						IntVector2 destCell = shipCell.GetValueOrDefault();
						if (!sc.CurrentPart.HasPathTo(sc.CurrentCell, reference.Part, destCell))
						{
							ConvertDestinationToExternal(ref reference, Source.OverrideExternalPickupLocation);
						}
					}
					else if (!sc.CurrentPart.HasPathTo(sc.CurrentCell, reference.Part))
					{
						ConvertDestinationToExternal(ref reference, Source.OverrideExternalPickupLocation);
					}
				}
				else
				{
					ConvertDestinationToExternal(ref reference, Source.OverrideExternalPickupLocation);
				}
			}
		}
	}

	/// <summary>
	/// Should be called when the specified crew assigned to this job has arrived at its destination.
	/// </summary>
	public override void OnCrewArrived(CrewSoul crew, Time dt, out Destination newDest)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (!_headedToSink.Contains(crew))
		{
			PickupResources(crew, out newDest);
		}
		else if (Sink.RequireMainThreadDelivery)
		{
			_EnqueueDelivery();
			newDest = default;
		}
		else
		{
			DeliverResources(crew, out newDest);
		}
		void _EnqueueDelivery()
		{
			Sim.EnqueueDeterministic(crew.UniqueID, () =>
			{
				DeliverResources(crew, out var newDest2);
				crew.Destination = newDest2;
			});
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
		if (IsSourceValid())
		{
			origin = Source.GetCrewSearchOrigin();
			distanceToOrigin = Distance;
			IntRect? tileRect = Source.TileRect;
			if (tileRect.HasValue)
			{
				IntRect tileRect2 = tileRect.GetValueOrDefault();
				distanceToOrigin += tileRect2.Width + tileRect2.Height;
			}
			Ship? ship = Source.Ship;
			Ship additionalSearchShip = (((ship != null && ship.IsSamePlayerAs(Sink.Ship)) || TradeType != TradeType.None) ? Sink.Ship : null);
			if (IsManual && origin.Value.Part != null && Source.AllowExternalPickup && !Source.IsSinkReachable(Sink, allowDifferentShips: false, allowAirlockTraversal: false))
			{
				Destination newOrigin = origin.Value;
				ConvertDestinationToExternal(ref newOrigin, null);
				origin = newOrigin;
				if (additionalSearchShip == Ship)
				{
					additionalSearchShip = Source.Ship;
				}
			}
			if (Sink.IsConstructionSink)
			{
				Job.GetNearbyConstructionHelperShips(Sink.Ship, additionalSearchShips);
			}
			else if (additionalSearchShip != null && !additionalSearchShips.Contains(additionalSearchShip))
			{
				additionalSearchShips.Add(additionalSearchShip);
			}
			return true;
		}
		origin = null;
		distanceToOrigin = 0f;
		return false;
	}

	/// <summary>
	/// Returns the priority for the specified crew.
	/// </summary>
	public override int? GetPriority(CrewSoul c, bool maybeBeingReplaced = false)
	{
		bool carryingAmmoForUs = c.Job == this && c.CarriedResource.QuantityOfType(ResourceType) > 0;
		if (carryingAmmoForUs)
		{
			if (IsManual)
			{
				return int.MaxValue;
			}
			if (_waitingAtSource.Contains(c))
			{
				return int.MaxValue;
			}
			if (Source != null && Sink.IsTargetedBy(Source))
			{
				return int.MaxValue;
			}
		}
		int? baseRolePriority = GetBaseRolePriority(c.Role);
		if (baseRolePriority.HasValue)
		{
			int p = baseRolePriority.GetValueOrDefault();
			if (carryingAmmoForUs & maybeBeingReplaced)
			{
				return p + 100;
			}
			CrewSource crewSource = c.CrewSource;
			if (crewSource?.TargetedParts != null)
			{
				Part sinkPart = Sink.Part;
				if (sinkPart != null && crewSource.IsTargetingPart(sinkPart))
				{
					return p + 100;
				}
				Part sourcePart = Source?.Part;
				if (sourcePart != null && crewSource.IsTargetingPart(sourcePart))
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
	public override int? GetBaseRolePriority(Role? role)
	{
		if (Ship == null)
		{
			return null;
		}
		if (Source is Nugget n && !Sink.IsConstructionSink)
		{
			if (n.LinearVelocity.LengthSquared > GameApp.Rules.Crew.MaxNuggetCollectSpeed.Squared())
			{
				return null;
			}
			int p;
			if (Ship.Rules.AssociateCollectNuggetJobWithPart.HasValue)
			{
				PriorityKey key = new PriorityKey(Ship.Rules.AssociateCollectNuggetJobWithPart.Value, FakeCollectJobComponentID);
				if (role == null || !role.Priorities.TryGetValue(key, out p))
				{
					p = Ship.Rules.DefaultCollectNuggetPriority;
				}
			}
			else
			{
				p = Ship.Rules.DefaultCollectNuggetPriority;
			}
			if (p <= 0)
			{
				return null;
			}
			return p;
		}
		return Sink.GetBaseRolePriority(role, ResourceType);
	}

	/// <summary>
	/// Returns the current maximum priority bonus for this part.
	/// </summary>
	public override int GetMaxPriorityBonus()
	{
		Part sinkPart = Sink.Part;
		if (sinkPart != null && CrewSource.IsPartTargeted(sinkPart))
		{
			return 100;
		}
		Part sourcePart = Source?.Part;
		if (sourcePart != null && CrewSource.IsPartTargeted(sourcePart))
		{
			return 100;
		}
		return 0;
	}

	/// <summary>
	/// Returns the total remaining distance that the specified crew doing this job has to travel.
	/// </summary>
	public override float GetRemainingDistance(CrewSoul crew)
	{
		float dist = base.GetRemainingDistance(crew);
		if (dist < float.MaxValue && !_headedToSink.Contains(crew))
		{
			dist += Distance;
		}
		return dist;
	}

	/// <summary>
	/// Returns the debug text for the specified crew.
	/// </summary>
	public override string GetDebugText(CrewSoul crew)
	{
		return base.GetDebugText(crew) + $"\nSource: {Source?.Part?.Rules.ID}\nSink: {Sink.Part?.Rules.ID}\nResource Type: {ResourceType}";
	}

	/// <summary>
	/// Returns the string representation of this Job.
	/// </summary>
	public override string ToString()
	{
		return base.ToString() + $" -- {Source?.Part} to {Sink.Part} ({ResourcesRequested.Confirmed} of {ResourceType})";
	}

	/// <summary>
	/// Returns the name of this job to display for the specified crew.
	/// </summary>
	public override string GetJobName(CrewSoul c)
	{
		string sinkName = Sink.Name;
		if (sinkName == null)
		{
			return "";
		}
		if (_headedToSink.Contains(c))
		{
			return Strings.FormatText("Jobs/ResourceDeliverFmt", ResourceTypeRules.NameKey.Text, sinkName);
		}
		return Strings.FormatText("Jobs/ResourceGetFmt", ResourceTypeRules.NameKey.Text, sinkName);
	}

	/// <summary>
	/// Cancels this transfer job.
	/// </summary>
	/// <returns>The amount actually canceled.</returns>
	public int Cancel(int amount = int.MaxValue)
	{
		return Cancel(amount, returnPrePurchased: true).Quantity;
	}

	/// <summary>
	/// Cancels this transfer job.
	/// </summary>
	/// <param name="returnPrePurchased">If true and this transfer is for pre-purchased resources, the canceled resources will be returned to the source's pre-purchased count.</param>
	/// <returns>The amount actually canceled and its instantly refundable value.</returns>
	public CostedQuantityTotal Cancel(int amount, bool returnPrePurchased)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount <= 0)
		{
			return default;
		}
		amount = Mathx.Min(amount, ResourcesRequested.Confirmed);
		MPValue<int> requested = default;
		requested.Confirmed = ResourcesRequested.Confirmed - amount;
		requested.Displayed = requested.Confirmed;
		TempList<CrewSoul> crewWithResources = null;
		int carriedCanceled = 0;
		if (AssignedCrew.Count > 0)
		{
			using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc(AssignedCrew);
			crew.Sort((CrewSoul crewSoul, CrewSoul crewSoul2) => crewSoul.CarriedResource.QuantityOfType(ResourceType).CompareTo(crewSoul2.CarriedResource.QuantityOfType(ResourceType)));
			while (AnticipatedDelivery > requested.Confirmed)
			{
				CrewSoul c = crew[0];
				int carried = c.CarriedResource.QuantityOfType(ResourceType);
				if (carried > 0 && ResourcesInHand - carried < requested.Confirmed)
				{
					break;
				}
				if (TradeType == TradeType.Buy)
				{
					Game?.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AddMoney(-carried * PricePerResource);
				}
				UnassignCrew(c);
				crew.RemoveAt(0);
				carriedCanceled += carried;
				if (carried > 0 && Source?.Ship != null)
				{
					if (crewWithResources == null)
					{
						crewWithResources = TempList<CrewSoul>.Alloc();
					}
					crewWithResources.Add(c);
				}
			}
		}
		ResourcesRequested = requested;
		int refundCount = Mathx.Max(amount - carriedCanceled, 0);
		int instantRefund = refundCount * PricePerResource;
		if (returnPrePurchased && TradeType == TradeType.PrePurchased)
		{
			Source?.Ship?.Resources.AddPrePurchaseResources(Ship, ResourceType, refundCount, PricePerResource);
		}
		if (crewWithResources != null)
		{
			foreach (CrewSoul c2 in crewWithResources)
			{
				int carried2 = c2.CarriedResource.QuantityOfType(ResourceType);
				IResourceSink sink = Source.Ship.Resources.GetBestReceivingSink(c2, carried2, MPValueType.Confirmed, out var capacity);
				if (sink != null)
				{
					TradeType newTradeType = TradeType switch
					{
						TradeType.None => TradeType.None, 
						TradeType.Buy => TradeType.SellBack, 
						TradeType.BuyBack => TradeType.BuyBack, 
						TradeType.Sell => TradeType.BuyBack, 
						TradeType.SellBack => TradeType.SellBack, 
						TradeType.NpcTrade => TradeType.NpcTrade, 
						TradeType.PrePurchased => returnPrePurchased ? TradeType.PrePurchasedReturn : TradeType.SellBack, 
						TradeType.PrePurchasedReturn => TradeType.PrePurchasedReturn, 
						_ => throw new ArgumentOutOfRangeException(), 
					};
					Ship.Resources.CarriedResourceTransfer(c2, sink, Mathx.Min(carried2, capacity), newTradeType, PricePerResource);
				}
			}
			crewWithResources.Dispose();
		}
		return new CostedQuantityTotal(amount, instantRefund);
	}

	/// <summary>
	/// Returns all of the crew that are currently headed to the sink with resources.
	/// </summary>
	public IEnumerable<CrewSoul> GetCrewHeadedToSink()
	{
		return _headedToSink;
	}

	/// <summary>
	/// Returns whether this ResourceTransferJob has either finished transferring all requested resources, or at least as much as could be transferred.
	/// </summary>
	public bool GetFinished(MPValueType valueType, bool checkSourceValid)
	{
		if (ResourcesRequested.GetValue(valueType) <= 0)
		{
			return true;
		}
		if (Sink.Sim == null)
		{
			return true;
		}
		if (IsManual)
		{
			ID<ResourceRules>? manualType = Sink.GetManualReceivableResourceType(valueType);
			if (manualType != default(ID<ResourceRules>) && manualType != (ID<ResourceRules>?)ResourceType)
			{
				return true;
			}
		}
		else
		{
			ID<ResourceRules> type = Sink.GetResourceType(valueType);
			if (type != default(ID<ResourceRules>) && type != ResourceType)
			{
				return true;
			}
		}
		if (_headedToSink.Count > 0)
		{
			return false;
		}
		if (checkSourceValid && !IsSourceValid())
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	public virtual void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Source", Source, typeof(IResourceSource));
		writer.WriteToPath("Sink", Sink, typeof(IResourceSink));
		writer.WriteToPath("ResourceType", ResourceType);
		writer.WriteToPath("ResourcesRequested", ResourcesRequested.Confirmed - ResourcesInHand);
		writer.WriteToPath("Distance", Distance);
		writer.WriteToPath("ManualID", ManualID, typeof(CommandID?));
		writer.WriteToPath("IsSticky", IsSticky);
		writer.WriteToPath("TradeType", TradeType);
		writer.WriteToPath("PricePerResource", PricePerResource);
		writer.WriteToPath("AutoCancel", AutoCancel);
		WriteAssignedCrew(writer);
	}

	/// <summary>
	/// Returns all of the ResourceTransferJobs that are either picking up from or delivering to the specified ship.
	/// The order of the returned jobs is NOT deterministic!
	/// </summary>
	public static IEnumerable<ResourceTransferJob> GetTransferJobsFor(Ship ship, MPValueType valueType)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (!s_shipTransferJobs.TryGetValue(ship, out List<ResourceTransferJob> list))
		{
			yield break;
		}
		foreach (ResourceTransferJob job in list)
		{
			if (job.ResourcesRequested.GetValue(valueType) > 0 && (job.Ship == ship || job.Source?.Ship == ship || job.Sink.Ship == ship))
			{
				yield return job;
			}
		}
	}

	/// <summary>
	/// Returns whether there are any manual ResourceTransferJobs that are either picking up from or delivering to the specified ship.
	/// </summary>
	public static bool HasManualTransferJobsFor(Ship ship, MPValueType valueType, Predicate<ResourceTransferJob>? condition = null)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipTransferJobs.TryGetValue(ship, out List<ResourceTransferJob> list))
		{
			foreach (ResourceTransferJob job in list)
			{
				if (job.ResourcesRequested.GetValue(valueType) > 0 && job.IsManual && (condition == null || condition(job)) && (job.Ship == ship || job.Source?.Ship == ship || job.Sink.Ship == ship))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the ResourceTransferJobs that are picking up from the specified source.
	/// The order of the returned jobs is NOT deterministic!
	/// </summary>
	public static IEnumerable<ResourceTransferJob> GetTransferJobsFor(IResourceSource source, MPValueType valueType)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (s_sourceTransferJobs.TryGetValue(source, out List<ResourceTransferJob> list))
		{
			return list.Where((ResourceTransferJob j) => j.ResourcesRequested.GetValue(valueType) > 0);
		}
		return Enumerable.Empty<ResourceTransferJob>();
	}

	/// <summary>
	/// Returns all of the ResourceTransferJobs that are delivering to the specified sink.
	/// The order of the returned jobs is NOT deterministic!
	/// </summary>
	public static IEnumerable<ResourceTransferJob> GetTransferJobsFor(IResourceSink sink, MPValueType valueType)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		if (s_sinkTransferJobs.TryGetValue(sink, out List<ResourceTransferJob> list))
		{
			return list.Where((ResourceTransferJob j) => j.ResourcesRequested.GetValue(valueType) > 0);
		}
		return Enumerable.Empty<ResourceTransferJob>();
	}

	/// <summary>
	/// Returns whether the resource source is currently valid.
	/// </summary>
	[MemberNotNullWhen(true, "Source")]
	private bool IsSourceValid()
	{
		if (Source == null)
		{
			return false;
		}
		if (Source is CrewSoul cs && cs.Job != this)
		{
			return false;
		}
		if (Ship != null && Source.Ship != null)
		{
			if (IsManual)
			{
				switch (TradeType)
				{
				case TradeType.None:
					if (!Source.Ship.Commands.IsCommandableBy(Ship.Metadata.PlayerIndex))
					{
						return false;
					}
					break;
				case TradeType.Buy:
				case TradeType.BuyBack:
				case TradeType.NpcTrade:
				case TradeType.PrePurchased:
					if (!Sim.Mode.AllowResourceTrade(Sink.Ship, Source.Ship))
					{
						return false;
					}
					break;
				case TradeType.Sell:
				case TradeType.SellBack:
				case TradeType.PrePurchasedReturn:
					if (!Sim.Mode.AllowResourceTrade(Source.Ship, Sink.Ship))
					{
						return false;
					}
					break;
				default:
					throw new ArgumentOutOfRangeException();
				}
			}
			else if (Source.Ship != Ship)
			{
				return false;
			}
		}
		if (Source.ResourceType != ResourceType)
		{
			return false;
		}
		if (IsManual)
		{
			if (!Source.IsValidManualResourceSource)
			{
				return false;
			}
		}
		else
		{
			if (!Source.IsValidResourceSource)
			{
				return false;
			}
			if (!Sink.CheckPriority(Source, externalDelivery: false, (!IsNonActive) ? MPValueType.Confirmed : MPValueType.Displayed))
			{
				return false;
			}
		}
		if (Ship != null && Ship != Source.Ship && !Source.IsWithinSightOfTeam(Ship.Metadata.Team) && !Sink.IsConstructionSink)
		{
			return false;
		}
		if (!Source.IsSinkReachable(Sink, IsManual, allowAirlockTraversal: true))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when a crew has been assigned to this job.
	/// </summary>
	protected sealed override void OnCrewAssigned(CrewSoul crew)
	{
		int carried = crew.CarriedResource.QuantityOfType(ResourceType);
		ResourcesInHand += carried;
		if (crew != Source)
		{
			ResourcesRequested = new MPValue<int>(ResourcesRequested.Displayed + carried, ResourcesRequested.Confirmed + carried);
		}
		if (carried > 0 && (!(Source is Nugget { Quantity: >0 }) || carried >= ResourceTypeRules.MaxPerNugget))
		{
			_headedToSink.Add(crew);
			ResourcesInRoute += carried;
		}
		RefreshAnticipated();
	}

	/// <summary>
	/// Called when a crew has been unassigned from this job.
	/// </summary>
	protected sealed override void OnCrewUnassigned(CrewSoul crew)
	{
		int carried = crew.CarriedResource.QuantityOfType(ResourceType);
		ResourcesInHand -= carried;
		if (_headedToSink.Remove(crew))
		{
			ResourcesInRoute -= carried;
		}
		else if (_waitingAtSource.Remove(crew))
		{
			((IResourceManagerMembers)(Ship?.Resources))?.RemoveWaitingCrew(Source, crew);
		}
		if (crew != Source)
		{
			ResourcesRequested = new MPValue<int>(ResourcesRequested.Displayed - carried, ResourcesRequested.Confirmed - carried);
		}
		RefreshAnticipated();
		OnCrewUnassigned2(crew);
	}

	/// <summary>
	/// Called when a crew has been unassigned from this job.
	/// </summary>
	protected virtual void OnCrewUnassigned2(CrewSoul crew)
	{
	}

	/// <summary>
	/// Picks up resources from the source and gives them to the specified crew.
	/// </summary>
	protected virtual void PickupResources(CrewSoul crew, out Destination newDest)
	{
		bool isGeneratingResources = Source.IsGeneratingResources;
		int curResources = crew.CarriedResource.QuantityOfType(ResourceType);
		int maxPickUp = (IsSourceValid() ? Mathx.Min(Source.MaxPickUp, AnticipatedPickUp + curResources) : 0);
		int expectedPickUp = (isGeneratingResources ? maxPickUp : Source.MinPickUp);
		int priority = GetPriority(crew) ?? int.MinValue;
		int delta = 0;
		if (maxPickUp > curResources && ((IResourceManagerMembers)Ship.Resources).CanGiveResourcesToWaitingCrew(Source, priority, expectedPickUp))
		{
			delta = Source.GiveResources(crew, 1f / (float)GameApp.Rules.Crew.CrewUpdatesPerSecond, maxPickUp - curResources);
			curResources += delta;
			AnticipatedPickUp -= delta;
			ResourcesInHand += delta;
			bool flag;
			switch (TradeType)
			{
			case TradeType.Buy:
			case TradeType.Sell:
			case TradeType.PrePurchased:
			case TradeType.PrePurchasedReturn:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				Sim.Mode.OnResourceTradePickup(TradeType, ResourceType, delta, crew, Source.Ship, Sink.Ship);
				Game?.EventHub.OnResourceTradePickup(TradeType, ResourceType, delta, crew, Source.Ship, Sink.Ship);
			}
		}
		isGeneratingResources = Source.IsGeneratingResources;
		if (curResources >= expectedPickUp || (!isGeneratingResources && delta == 0 && curResources > 0))
		{
			if (_waitingAtSource.Remove(crew))
			{
				((IResourceManagerMembers)Ship.Resources).RemoveWaitingCrew(Source, crew);
			}
			if (curResources < ResourceTypeRules.MaxPerNugget && Source is Nugget)
			{
				ResourceTransferJob nextJob = FindNextNuggetJob(crew.SpaceCrew);
				if (nextJob != null)
				{
					UnassignCrew(crew);
					nextJob.AssignCrew(crew);
					newDest = nextJob.GetDestination(crew);
					return;
				}
			}
			_headedToSink.Add(crew);
			ResourcesInRoute += curResources;
			newDest = GetDestination(crew);
			RefreshAnticipated();
		}
		else if (isGeneratingResources || (curResources < expectedPickUp && delta > 0))
		{
			newDest = new Destination(crew.ShipCrew.CurrentPart);
			_waitingAtSource.Add(crew);
			((IResourceManagerMembers)Ship.Resources).AddOrUpdateWaitingCrew(Source, crew, priority);
		}
		else
		{
			UnassignCrew(crew);
			newDest = default;
		}
	}

	/// <summary>
	/// Returns the ResourceTransferJob for a nearby nugget that is being delivered to the same sink as this job.
	/// </summary>
	private ResourceTransferJob? FindNextNuggetJob(SpaceCrew sc)
	{
		float closestSqrDist = sc.Rules.ExtraNuggetCollectDistance.Squared();
		ObjectID nuggetID = default;
		ResourceTransferJob closestJob = null;
		foreach (ResourceTransferJob otherJob in GetTransferJobsFor(Sink, MPValueType.Confirmed))
		{
			if (otherJob != this && otherJob.Source is Nugget n && otherJob.ResourcesRequested.Confirmed > otherJob.AnticipatedDelivery)
			{
				float dd = sc.DetWorldLocation.DistanceSquaredTo(n.DetWorldLocation);
				if (dd < closestSqrDist || (dd.Equals(closestSqrDist) && n.UniqueID < nuggetID))
				{
					closestSqrDist = dd;
					nuggetID = n.UniqueID;
					closestJob = otherJob;
				}
			}
		}
		return closestJob;
	}

	/// <summary>
	/// Gives resources from the specified crew to the sink.
	/// </summary>
	protected virtual void DeliverResources(CrewSoul crew, out Destination newDest, int maxDelivery = int.MaxValue)
	{
		int wasCarrying = crew.CarriedResource.Quantity;
		int received = Sink.ReceiveResources(crew.CarriedResource.Type, Mathx.Min(wasCarrying, maxDelivery), isCrewDelivery: true, IsSticky);
		ResourceRules rr = ResourceTypeRules;
		int nowCarrying = ((!rr.LoseExcessOnDelivery) ? (wasCarrying - received) : 0);
		crew.CarriedResource = crew.CarriedResource.UpdateQuantity(nowCarrying);
		int subtracted = wasCarrying - nowCarrying;
		switch (TradeType)
		{
		case TradeType.Buy:
		{
			int cost = PricePerResource * received;
			Game?.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AddMoney(-cost);
			break;
		}
		case TradeType.Sell:
		{
			int refund = PricePerResource * received;
			Game?.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AddMoney(refund);
			break;
		}
		case TradeType.SellBack:
		{
			int refund2 = PricePerResource * received;
			Game?.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AddMoney(refund2);
			break;
		}
		case TradeType.PrePurchasedReturn:
			Sink.Ship?.Resources.AddPrePurchaseResources(Ship, ResourceType, received, PricePerResource);
			break;
		}
		TradeType tradeType = TradeType;
		if ((tradeType == TradeType.Buy || tradeType == TradeType.Sell) ? true : false)
		{
			Sim.Mode.OnResourceTradeDelivery(TradeType, ResourceType, received, crew, Source?.Ship, Sink.Ship);
			Game?.EventHub.OnResourceTradeDelivery(TradeType, ResourceType, received, crew, Source?.Ship, Sink.Ship);
		}
		ResourcesInHand -= subtracted;
		ResourcesInRoute -= subtracted;
		ResourcesRequested = new MPValue<int>(ResourcesRequested.Displayed - subtracted, ResourcesRequested.Confirmed - subtracted);
		int carried;
		if (crew.Job == this)
		{
			carried = crew.CarriedResource.QuantityOfType(ResourceType);
			if (Ship != null && received > 0 && AssignedCrew.Count <= _GetDesiredCrew())
			{
				if (carried > 0)
				{
					newDest = default;
					return;
				}
				if (IsSourceValid())
				{
					bool removed = _headedToSink.Remove(crew);
					RefreshAnticipated();
					newDest = GetDestination(crew);
					return;
				}
			}
			Ship curShip = crew.CurrentShip;
			if (curShip != null && curShip != Ship)
			{
				_Enqueue();
			}
			else
			{
				UnassignCrew(crew);
			}
		}
		newDest = default;
		void _Enqueue()
		{
			if (Ship != null)
			{
				Sim?.EnqueueDeterministic(Ship.UniqueID, () =>
				{
					UnassignCrew(crew);
				});
			}
		}
		int _GetDesiredCrew()
		{
			int ret = DesiredCrew;
			if (carried == 0 || ResourcesRequested.Confirmed == 0)
			{
				ret--;
			}
			return ret;
		}
	}

	/// <summary>
	/// Returns the type of resource, if any, that is desired by this job and thus makes it okay for this job to use crew carrying that resource.
	/// </summary>
	protected override ID<ResourceRules> GetDesiredResourceType()
	{
		return ResourceType;
	}

	/// <summary>
	/// Returns an integrity hash that represents the type of this job.
	/// </summary>
	protected override int GetTypeIntegrityHash()
	{
		return 82357659;
	}

	/// <summary>
	/// Updates the requested and anticipated pickup and delivery deltas.
	/// </summary>
	private void UpdateDeltas(int sign)
	{
		if (Ship != null)
		{
			((IResourceManagerMembers)Ship.Resources).UpdateAnticipatedDelivery(Sink, ResourceType, AnticipatedDelivery * sign, IsManual, _sinkShip);
			((IResourceManagerMembers)Ship.Resources).UpdateRequestedDelivery(Sink, ResourceType, new MPValue<int>(ResourcesRequested.Displayed * sign, ResourcesRequested.Confirmed * sign), IsManual, _sinkShip);
			if (Source != null)
			{
				((IResourceManagerMembers)Ship.Resources).UpdateAnticipatedPickUp(Source, ResourceType, AnticipatedPickUp * sign, IsManual, _sourceShip);
				MPValue<int> requestedPickUp = CalculatePickUp(ResourcesRequested, ResourcesInHand);
				((IResourceManagerMembers)Ship.Resources).UpdateRequestedPickUp(Source, ResourceType, new MPValue<int>(requestedPickUp.Displayed * sign, requestedPickUp.Confirmed * sign), IsManual, _sourceShip);
			}
		}
	}

	/// <summary>
	/// Calculates the number of resources remaining to be picked up.
	/// </summary>
	private static MPValue<int> CalculatePickUp(MPValue<int> requested, int inHand)
	{
		return new MPValue<int>(Mathx.Max(requested.Displayed - inHand, 0), Mathx.Max(requested.Confirmed - inHand, 0));
	}

	/// <summary>
	/// Called when this job is added to a ship.
	/// </summary>
	protected override void OnAddedToShip()
	{
		List<ResourceTransferJob> list = s_sinkTransferJobs.GetValue(Sink, (IResourceSink _) => new List<ResourceTransferJob>());
		lock (list)
		{
			list.Add(this);
		}
		if (Source != null)
		{
			List<ResourceTransferJob> list2 = s_sourceTransferJobs.GetValue(Source, (IResourceSource _) => new List<ResourceTransferJob>());
			lock (list2)
			{
				list2.Add(this);
			}
			foreach (CrewSoul c in _waitingAtSource)
			{
				((IResourceManagerMembers)Ship.Resources).AddOrUpdateWaitingCrew(Source, c, GetPriority(c) ?? int.MinValue);
			}
		}
		for (int i = 0; i < AssignedCrew.Count; i++)
		{
			CrewSoul c2 = AssignedCrew[i];
			int carried = c2.CarriedResource.QuantityOfType(ResourceType);
			if (carried > 0 && c2.Form is ShipCrew { Ship: var ship } sc)
			{
				ship?.Resources.UpdateCarriedResourceTotal(ResourceType, -carried, null);
				sc.Ship?.Resources.UpdateCarriedResourceTotal(ResourceType, carried, this);
			}
		}
		foreach (Ship ship2 in _associatedShips)
		{
			List<ResourceTransferJob> list3 = s_shipTransferJobs.GetValue(ship2, (Ship _) => new List<ResourceTransferJob>());
			lock (list3)
			{
				list3.Add(this);
			}
		}
	}

	/// <summary>
	/// Called when this job is about to be removed from a ship.
	/// </summary>
	protected override void OnRemovingFromShip()
	{
		if (s_sinkTransferJobs.TryGetValue(Sink, out List<ResourceTransferJob> list))
		{
			lock (list)
			{
				bool removed = list.Remove(this);
			}
		}
		if (Source != null)
		{
			if (s_sourceTransferJobs.TryGetValue(Source, out List<ResourceTransferJob> list2))
			{
				lock (list2)
				{
					bool removed2 = list2.Remove(this);
				}
			}
			foreach (CrewSoul c in _waitingAtSource)
			{
				((IResourceManagerMembers)Ship.Resources).RemoveWaitingCrew(Source, c);
			}
		}
		for (int i = 0; i < AssignedCrew.Count; i++)
		{
			CrewSoul c2 = AssignedCrew[i];
			int carried = c2.CarriedResource.QuantityOfType(ResourceType);
			if (carried > 0 && c2.Form is ShipCrew { Ship: var ship } sc)
			{
				ship?.Resources.UpdateCarriedResourceTotal(ResourceType, -carried, this);
				sc.Ship?.Resources.UpdateCarriedResourceTotal(ResourceType, carried, null);
			}
		}
		foreach (Ship ship2 in _associatedShips)
		{
			if (s_shipTransferJobs.TryGetValue(ship2, out List<ResourceTransferJob> list3))
			{
				lock (list3)
				{
					bool removed3 = list3.Remove(this);
				}
			}
		}
	}

	/// <summary>
	/// Called when this job's ship is added to a game simulation.
	/// </summary>
	protected override void OnAddedToSim(SimRoot sim)
	{
		UpdateDeltas(1);
		GameRoot game = sim.Game;
		if (game == null)
		{
			return;
		}
		switch (TradeType)
		{
		case TradeType.Buy:
			if (SerialState.CurrentOperation == null)
			{
				PlayerState ps = game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true);
				ps.AddMoney(-ResourcesRequested.Confirmed * PricePerResource);
			}
			break;
		case TradeType.Sell:
			game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AnticipatedMoneyDelta += ResourcesRequested.Confirmed * PricePerResource;
			break;
		case TradeType.SellBack:
			game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AnticipatedMoneyDelta += ResourcesRequested.Confirmed * PricePerResource;
			break;
		case TradeType.BuyBack:
			break;
		}
	}

	/// <summary>
	/// Called when this job is about to be removed from a game simulation.
	/// </summary>
	protected override void OnRemovingFromSim()
	{
		UpdateDeltas(-1);
		GameRoot game = Game;
		if (game == null)
		{
			return;
		}
		switch (TradeType)
		{
		case TradeType.Buy:
			if (SerialState.CurrentOperation == null)
			{
				PlayerState ps = game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true);
				ps.AddMoney(ResourcesRequested.Confirmed * PricePerResource);
			}
			break;
		case TradeType.Sell:
			game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AnticipatedMoneyDelta -= ResourcesRequested.Confirmed * PricePerResource;
			break;
		case TradeType.SellBack:
			game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AnticipatedMoneyDelta -= ResourcesRequested.Confirmed * PricePerResource;
			break;
		case TradeType.BuyBack:
			break;
		}
	}

	/// <summary>
	/// Updates the number of resources that are currently anticipated for pick-up.
	/// </summary>
	private void RefreshAnticipated()
	{
		AnticipatedPickUp = Mathx.Min((AssignedCrew.Count - _headedToSink.Count) * (Source?.MaxPickUp ?? 0), Mathx.Max(Mathx.MultipleCeiling(Mathx.Max(ResourcesRequested.Confirmed - ResourcesInRoute, 0), Source?.MinPickUp ?? 1) - (ResourcesInHand - ResourcesInRoute), 0));
		AnticipatedDelivery = AnticipatedPickUp + ResourcesInHand;
	}

	/// <summary>
	/// Returns whether this job should be able to take crew that are otherwise exclusively assigned to other parts.
	/// </summary>
	protected override bool OverrideExclusiveAssignment()
	{
		if (!IsManual)
		{
			return Sink.OverrideExclusiveCrewAssignment;
		}
		return true;
	}

	/// <summary>
	/// Converts the specified Destination object to an external destination.
	/// </summary>
	private static void ConvertDestinationToExternal(ref Destination dest, Vector2? overrideLocation)
	{
		dest = new Destination(dest.Ship, overrideLocation ?? dest.SpecificPoint ?? dest.Part.LocalPhysicalCenter);
	}
}
