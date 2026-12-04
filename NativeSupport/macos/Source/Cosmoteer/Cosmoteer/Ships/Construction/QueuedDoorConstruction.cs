using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Construction;

/// <summary>
/// Stores the state of a door queued to be constructed.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class QueuedDoorConstruction : SimpleShipComponent, ConstructionManager.IQueuedConstructionMembers, IGenericSerializable
{
	/// <summary>
	/// Implements IResourceSink for a given type of resource for a given under-construction door.
	/// </summary>
	public class DoorConstructionSink : IResourceSink
	{
		/// <summary>
		/// Gets the QueuedDoorConstruction that owns this sink.
		/// </summary>
		public QueuedDoorConstruction Owner { get; }

		/// <summary>
		/// Gets the type of resource consumed by this sink.
		/// </summary>
		public ID<ResourceRules> ResourceType { get; }

		/// <summary>
		/// Gets the SimRoot that contains this sink, or null if it is not in a simulation.
		/// </summary>
		public SimRoot? Sim
		{
			get
			{
				if (!Owner.IsReady)
				{
					return null;
				}
				return Owner.Sim;
			}
		}

		/// <summary>
		/// Gets the ship that owns this sink, or null if it is not owned by a sink.
		/// </summary>
		public Ship Ship => Owner.Ship;

		/// <summary>
		/// Gets the ship to which crew can delivery resources to this sink from the inside of the ship.
		/// </summary>
		public Ship InternalDeliveryShip => Owner.Ship;

		/// <summary>
		/// Gets the human-readable name for this sink.
		/// </summary>
		public string Name => Strings.FormatText("Jobs/ForConstructionFmt", Owner.Door.Rules.NameKey.Text);

		/// <summary>
		/// Gets the ship-relative visual center of this sink.
		/// </summary>
		public Vector2 Center => Owner.Door.Location.Center;

		/// <summary>
		/// Gets whether crew can deliver resources to this sink from the outside of its ship.
		/// </summary>
		public bool AllowExternalDelivery => true;

		/// <summary>
		/// Gets whether this sink's resources are used for construction and thus should any incoming
		/// resources should not be diverted to other construction projects.
		/// </summary>
		public bool IsConstructionSink => true;

		/// <summary>
		/// Gets whether this construction sink will not cancel pending constructions if the ship has a negative construction resource balance.
		/// </summary>
		public bool AllowPartialConstruction => Owner.AllowPartialConstruction;

		/// <summary>
		/// Gets whether this sink is currently able to receive resources.
		/// </summary>
		public bool CanReceive => Owner.IsReady;

		/// <summary>
		/// Gets whether this sink requires resource deliveries to happen on the main scene thread.
		/// </summary>
		public bool RequireMainThreadDelivery => true;

		/// <summary>
		/// Initializes a new DoorConstructionSink.
		/// </summary>
		public DoorConstructionSink(QueuedDoorConstruction qdc, ID<ResourceRules> resourceType)
		{
			Owner = qdc;
			ResourceType = resourceType;
		}

		/// <summary>
		/// Gets the amount of resource capacity remaining in this sink, assuming it will be storing the specified type of resource.
		/// </summary>
		public int GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
		{
			if (resourceType != ResourceType)
			{
				return 0;
			}
			DoorConstructionTracker tracker = Owner.GetTracker(out var hasExistingDoor);
			if (tracker != null)
			{
				return tracker.GetRemainingResourcesNeeded(resourceType);
			}
			if (!hasExistingDoor)
			{
				return _GetTotalNeeded();
			}
			return 0;
			int _GetTotalNeeded()
			{
				(ID<ResourceRules>, int)[] resources = Owner.Door.Rules.Resources;
				for (int i = 0; i < resources.Length; i++)
				{
					var (type, amount) = resources[i];
					if (type == resourceType)
					{
						return amount;
					}
				}
				return 0;
			}
		}

		/// <summary>
		/// Returns the destination to which crew should go to deliver resources to this sink.
		/// </summary>
		public Destination GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
		{
			return new Destination(Ship, Owner.Door.Location.Center);
		}

		/// <summary>
		/// Gets the priority with which crews of the specified role should deliver to this sink,
		/// or null if they should not deliver to this sink.
		/// </summary>
		public int? GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
		{
			int p;
			if (Owner.Ship.Rules.AssociateConstructJobWithPart.HasValue)
			{
				PriorityKey key = new PriorityKey(Owner.Ship.Rules.AssociateConstructJobWithPart.Value, ConstructPartJob.FakeComponentID);
				if (role == null || !role.Priorities.TryGetValue(key, out p))
				{
					p = Owner.Ship.Rules.DefaultConstructPriority;
				}
			}
			else
			{
				p = Owner.Ship.Rules.DefaultConstructPriority;
			}
			if (p <= 0)
			{
				return null;
			}
			return p;
		}

		/// <summary>
		/// Gets the priority at which resources are consumed by this sink.
		/// Resources can only be supplied to this source from a resource source of lesser priority.
		/// This is expected to not change during the lifetime of this sink.
		/// </summary>
		public int GetSortPriority(bool externalDelivery, MPValueType valueType)
		{
			return 917504;
		}

		/// <summary>
		/// Attempts to receive the specified type and amount of resources.
		/// </summary>
		/// <returns>The amount of resources received from the crew.</returns>
		public int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound)
		{
			if (resourceType != ResourceType || !Owner.IsReady)
			{
				return 0;
			}
			Door door = Owner.GetOrCreateDoor();
			DoorConstructionTracker tracker = DoorConstructionTracker.GetConstructionTracker(door);
			int received = tracker.ReceiveResources(resourceType, amount, playSound);
			Owner._anticipatedResourceDeltas.AddCount(resourceType, received);
			Owner.Ship.ConstructionManager.AddAnticipatedResourceDelta(resourceType, received);
			return received;
		}
	}

	private readonly Dictionary<ID<ResourceRules>, int> _anticipatedResourceDeltas = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, DoorConstructionSink> _sinksByType = new Dictionary<ID<ResourceRules>, DoorConstructionSink>();

	/// <summary>
	/// Gets the door to be constructed.
	/// </summary>
	public DoorInfo Door { get; }

	/// <summary>
	/// Gets the type-specific resource sinks to which crew need to deliver resources.
	/// </summary>
	public IReadOnlyList<DoorConstructionSink> ResourceSinks { get; }

	/// <summary>
	/// Gets whether the construction is actually a repair/rebuild of a destroyed door.
	/// </summary>
	public bool IsRepair { get; }

	/// <summary>
	/// Gets whether this QueuedDoorConstruction allows the ship to have a negative resource balance.
	/// </summary>
	public bool AllowPartialConstruction { get; }

	/// <summary>
	/// Gets the anticipated resource deltas needed to construct the part.
	/// </summary>
	public IReadOnlyDictionary<ID<ResourceRules>, int> AnticipatedResourceDeltas => _anticipatedResourceDeltas;

	/// <summary>
	/// Gets whether the part is ready for construction.
	/// </summary>
	public bool IsReady { get; private set; }

	/// <summary>
	/// Initializes a new QueuedDoorConstruction for the specified door.
	/// </summary>
	public QueuedDoorConstruction(Ship ship, DoorInfo door, bool isRepair, bool allowPartialConstruction)
		: base(ship)
	{
		Door = door;
		IsRepair = isRepair;
		AllowPartialConstruction = allowPartialConstruction;
		DoorConstructionTracker tracker = GetTracker(out var hasExistingDoor);
		if (tracker != null)
		{
			(ID<ResourceRules>, int)[] resources = door.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				ID<ResourceRules> type = resources[i].Item1;
				_anticipatedResourceDeltas.Add(type, -tracker.GetRemainingResourcesNeeded(type));
			}
		}
		else if (!hasExistingDoor)
		{
			(ID<ResourceRules>, int)[] resources2 = door.Rules.Resources;
			for (int j = 0; j < resources2.Length; j++)
			{
				var (type2, amount) = resources2[j];
				_anticipatedResourceDeltas.Add(type2, -amount);
			}
		}
		List<DoorConstructionSink> sinks = (List<DoorConstructionSink>)(ResourceSinks = new List<DoorConstructionSink>());
		(ID<ResourceRules>, int)[] resources3 = door.Rules.Resources;
		for (int k = 0; k < resources3.Length; k++)
		{
			ID<ResourceRules> type3 = resources3[k].Item1;
			DoorConstructionSink sink = new DoorConstructionSink(this, type3);
			sinks.Add(sink);
			_sinksByType.Add(type3, sink);
		}
	}

	/// <summary>
	/// Reads a new QueuedDoorConstruction from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected QueuedDoorConstruction(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<Ship>(), reader.ReadFromPath<DoorInfo>("Door"), reader.ReadOptionalFromPath("IsRepair", defaultValue: false), reader.ReadOptionalFromPath("AllowPartialConstruction", defaultValue: false))
	{
	}

	/// <summary>
	/// Returns the resource sink to which resources of the specified type should be delivered to construct this door.
	/// </summary>
	public DoorConstructionSink GetConstructionSink(ID<ResourceRules> resourceType)
	{
		if (!_sinksByType.TryGetValue(resourceType, out DoorConstructionSink sink))
		{
			sink = new DoorConstructionSink(this, resourceType);
			_sinksByType.Add(resourceType, sink);
		}
		return sink;
	}

	/// <summary>
	/// Returns the DoorConstructionTracker for the under-construction door, if it exists yet.
	/// </summary>
	public DoorConstructionTracker? GetTracker(out bool hasExistingDoor)
	{
		Door existing = Ship.Doors.GetExactDoor(Door);
		if (existing != null)
		{
			hasExistingDoor = true;
			if (existing.IsUnderConstruction)
			{
				return DoorConstructionTracker.GetConstructionTracker(existing);
			}
			return null;
		}
		hasExistingDoor = false;
		return null;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Door", Door);
		writer.WriteToPath("IsRepair", IsRepair);
		writer.WriteToPath("AllowPartialConstruction", AllowPartialConstruction);
	}

	/// <summary>
	/// Re-checks whether the door is ready to be constructed and updates the job as appropriate.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.RefreshReady(bool? forceReady)
	{
		bool wasReady = IsReady;
		IsReady = forceReady ?? GetIsReady();
		if (!wasReady || IsReady)
		{
			return;
		}
		foreach (DoorConstructionSink sink in ResourceSinks)
		{
			List<ResourceTransferJob> list = new List<ResourceTransferJob>(ResourceTransferJob.GetTransferJobsFor(sink, MPValueType.Confirmed));
			list.Sort((ResourceTransferJob j1, ResourceTransferJob j2) => j1.ManualID.Value.CompareTo(j2.ManualID.Value));
			foreach (ResourceTransferJob job in list)
			{
				job.Cancel();
			}
		}
	}

	/// <summary>
	/// Should be called when door construction is canceled.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.OnRemoved()
	{
		((ConstructionManager.IQueuedConstructionMembers)this).RefreshReady((bool?)false);
	}

	/// <summary>
	/// Returns whether the door is ready to be constructed.
	/// </summary>
	private bool GetIsReady()
	{
		if (!Ship.ConstructionManager.IsActive)
		{
			return false;
		}
		IntVector2 c1 = Door.Location.Cell;
		IntVector2 c2 = Door.Location.OppositeCell;
		if (Ship.ConstructionManager.IsConstructionQueued(c1) || Ship.ConstructionManager.IsConstructionQueued(c2) || Ship.ConstructionManager.IsDeconstructionQueued(c1) || Ship.ConstructionManager.IsDeconstructionQueued(c2))
		{
			return false;
		}
		return Ship.Doors.GetExactDoor(Door)?.IsUnderConstruction ?? Ship.Doors.CanAddDoorAt(Door.Location);
	}

	/// <summary>
	/// Returns the door that should be constructed, creating it if necessary.
	/// </summary>
	private Door GetOrCreateDoor()
	{
		Ship ship = Ship;
		return ship.Doors.GetExactDoor(Door) ?? ship.Doors.CreateDoor(Door.Rules, Door.Location, ship.IsHumanPlayerShip, underConstruction: true);
	}
}
