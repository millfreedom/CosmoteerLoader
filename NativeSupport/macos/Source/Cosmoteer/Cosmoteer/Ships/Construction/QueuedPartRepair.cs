using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Construction;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Construction;

/// <summary>
/// Stores the state of a part queued for repairing.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class QueuedPartRepair : SimpleShipComponent, ConstructionManager.IQueuedConstructionMembers, IGenericSerializable
{
	/// <summary>
	/// Implements IResourceSink for a given type of resource for a given repairable part.
	/// </summary>
	public class PartRepairSink : IResourceSink
	{
		/// <summary>
		/// Gets the QueuedPartRepair that owns this sink.
		/// </summary>
		public QueuedPartRepair Owner { get; }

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
		/// Gets the human-readable name for this sink.
		/// </summary>
		public string Name => Strings.FormatText("Jobs/ForRepairsFmt", Owner.Part.Rules.NameKey.Text);

		/// <summary>
		/// Gets the ship-relative visual center of this sink.
		/// </summary>
		public Vector2 Center => ((Rect)Owner.Part.PhysicalRect).Center;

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
		public bool AllowPartialConstruction => Owner.AllowPartialRepair;

		/// <summary>
		/// Gets whether this sink is currently able to receive resources.
		/// </summary>
		public bool CanReceive => Owner.IsReady;

		/// <summary>
		/// Initializes a new PartRepairSink.
		/// </summary>
		public PartRepairSink(QueuedPartRepair qpr, ID<ResourceRules> resourceType)
		{
			Owner = qpr;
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
			if (!Owner.Part.ExistsInSim(Owner.Sim) || Owner.Part.DamageFraction <= 0f)
			{
				return 0;
			}
			PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(Owner.Part);
			return tracker.GetRemainingResourcesNeeded(resourceType);
		}

		/// <summary>
		/// Returns the destination to which crew should go to deliver resources to this sink.
		/// </summary>
		public Destination GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
		{
			Vector2 loc = crew?.Form?.Rand.PointInside(((Rect)Owner.Part.PhysicalRect).Inflate(-0.25f)) ?? Center;
			return new Destination(Owner.Ship, loc);
		}

		/// <summary>
		/// Gets the priority with which crews of the specified role should deliver to this sink,
		/// or null if they should not deliver to this sink.
		/// </summary>
		public int? GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
		{
			int p;
			if (Owner.Ship.Rules.AssociateRepairJobWithPart.HasValue)
			{
				PriorityKey key = new PriorityKey(Owner.Ship.Rules.AssociateRepairJobWithPart.Value, RepairPartJob.FakeComponentID);
				if (role == null || !role.Priorities.TryGetValue(key, out p))
				{
					p = Owner.Ship.Rules.DefaultRepairPriority;
				}
			}
			else
			{
				p = Owner.Ship.Rules.DefaultRepairPriority;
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
			if (!Owner.Part.ExistsInSim(Owner.Sim) || Owner.Part.DamageFraction <= 0f)
			{
				return 0;
			}
			PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(Owner.Part);
			int received = tracker.ReceiveResources(resourceType, amount, playSound);
			Owner._anticipatedResourceDeltas.AddCount(resourceType, received);
			Owner.Ship.ConstructionManager.AddAnticipatedResourceDelta(resourceType, received);
			return received;
		}
	}

	private readonly Dictionary<ID<ResourceRules>, int> _anticipatedResourceDeltas = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, PartRepairSink> _sinksByType = new Dictionary<ID<ResourceRules>, PartRepairSink>();

	/// <summary>
	/// Gets the part to be repaired.
	/// </summary>
	public Part Part { get; }

	/// <summary>
	/// Gets the RepairPartJob that actually repairs the part.
	/// </summary>
	public RepairPartJob RepairJob { get; }

	/// <summary>
	/// Gets the type-specific resource sinks to which crew need to deliver resources.
	/// </summary>
	public List<PartRepairSink> ResourceSinks { get; }

	/// <summary>
	/// Gets whether this QueuedPartRepair allows the ship to have a negative resource balance.
	/// </summary>
	public bool AllowPartialRepair { get; }

	/// <summary>
	/// Gets the anticipated resource deltas needed to construct the part.
	/// </summary>
	public IReadOnlyDictionary<ID<ResourceRules>, int> AnticipatedResourceDeltas => _anticipatedResourceDeltas;

	/// <summary>
	/// Gets whether the part is ready for construction.
	/// </summary>
	public bool IsReady { get; private set; }

	/// <summary>
	/// Creates a QueuedPartRepair for the specified part.
	/// </summary>
	public QueuedPartRepair(Ship ship, Part part, bool allowPartialRepair)
		: base(ship)
	{
		Part = part;
		RepairJob = new RepairPartJob(part);
		AllowPartialRepair = allowPartialRepair;
		List<PartRepairSink> sinks = new List<PartRepairSink>();
		ResourceSinks = sinks;
		PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(part);
		(ID<ResourceRules>, int)[] resources = Part.Rules.Resources;
		for (int i = 0; i < resources.Length; i++)
		{
			ID<ResourceRules> type = resources[i].Item1;
			PartRepairSink sink = new PartRepairSink(this, type);
			ResourceSinks.Add(sink);
			_sinksByType.Add(type, sink);
			int repairCost = tracker.GetRemainingResourcesNeeded(type);
			_anticipatedResourceDeltas.Add(type, -repairCost);
		}
		part.HealthChanged += OnPartHealthChanged;
		tracker.TrackerRemoved += OnTrackerRemoved;
	}

	/// <summary>
	/// Reads a new QueuedPartRepair from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected QueuedPartRepair(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<Ship>(), reader.ReadFromPath<Part>("Part") ?? throw new DeserializeAsNullException(), reader.ReadOptionalFromPath("AllowPartialRepair", defaultValue: false))
	{
		reader.TryReadContentFromPath("RepairJob", RepairJob);
	}

	/// <summary>
	/// Returns the resource sink to which resources of the specified type should be delivered to repair this part.
	/// </summary>
	public PartRepairSink GetRepairSink(ID<ResourceRules> resourceType)
	{
		if (!_sinksByType.TryGetValue(resourceType, out PartRepairSink sink))
		{
			sink = new PartRepairSink(this, resourceType);
			_sinksByType.Add(resourceType, sink);
		}
		return sink;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Part", Part);
		writer.WriteToPath("RepairJob", RepairJob);
		writer.WriteToPath("AllowPartialRepair", AllowPartialRepair);
	}

	/// <summary>
	/// Re-checks whether the part is ready to be constructed and updates the job as appropriate.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.RefreshReady(bool? forceReady)
	{
		bool wasReady = IsReady;
		IsReady = forceReady ?? GetIsReady();
		if (!wasReady && IsReady)
		{
			Ship.Jobs.AddJob(RepairJob);
		}
		else
		{
			if (!wasReady || IsReady)
			{
				return;
			}
			Ship.Jobs.RemoveJob(RepairJob, unassignCrew: true);
			foreach (PartRepairSink sink in ResourceSinks)
			{
				List<ResourceTransferJob> list = new List<ResourceTransferJob>(ResourceTransferJob.GetTransferJobsFor(sink, MPValueType.Confirmed));
				list.Sort((ResourceTransferJob j1, ResourceTransferJob j2) => j1.ManualID.Value.CompareTo(j2.ManualID.Value));
				foreach (ResourceTransferJob job in list)
				{
					job.Cancel();
				}
			}
		}
	}

	/// <summary>
	/// Should be called when a part repair is canceled.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.OnRemoved()
	{
		((ConstructionManager.IQueuedConstructionMembers)this).RefreshReady((bool?)false);
		Part.HealthChanged -= OnPartHealthChanged;
		PartRepairTracker tracker = PartRepairTracker.GetRepairTracker(Part);
		if (tracker != null)
		{
			tracker.TrackerRemoved -= OnTrackerRemoved;
		}
	}

	/// <summary>
	/// Returns whether the part is ready to be repaired.
	/// </summary>
	private bool GetIsReady()
	{
		if (Part.Ship == Ship)
		{
			return Ship.ConstructionManager.IsActive;
		}
		return false;
	}

	/// <summary>
	/// Called when the part's health has changed.
	/// </summary>
	private void OnPartHealthChanged(Part part, int oldHealth, int newHealth, int oldSalvageDamage, int newSalvageDamage)
	{
		if (newHealth > 0)
		{
			PartRepairTracker tracker = PartRepairTracker.GetOrCreateRepairTracker(part);
			(ID<ResourceRules>, int)[] resources = Part.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				ID<ResourceRules> type = resources[i].Item1;
				int oldDelta = _anticipatedResourceDeltas.GetCount(type);
				int newDelta = -tracker.GetRemainingResourcesNeeded(type);
				_anticipatedResourceDeltas[type] = newDelta;
				Ship.ConstructionManager.AddAnticipatedResourceDelta(type, newDelta - oldDelta);
			}
		}
	}

	private void OnTrackerRemoved(object? sender, EventArgs e)
	{
		if (Part.IsDestroyed)
		{
			return;
		}
		Ship.Sim.EnqueueDeterministic(Ship.UniqueID, () =>
		{
			if (Ship.ConstructionManager.IsRepairQueued(Part))
			{
				Ship.ConstructionManager.CancelRepairPart(Part);
			}
		});
	}
}
