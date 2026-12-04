using System;
using System.Collections.Generic;
using System.Linq;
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
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Construction;

/// <summary>
/// Stores the state of a part queued for construction.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class QueuedPartConstruction : SimpleShipComponent, ConstructionManager.IQueuedConstructionMembers, IGenericSerializable
{
	/// <summary>
	/// Implements IResourceSink for a given type of resource for a given under-construction part.
	/// </summary>
	public class PartConstructionSink : IResourceSink
	{
		/// <summary>
		/// Gets the QueuedPartConstruction that owns this sink.
		/// </summary>
		public QueuedPartConstruction Owner { get; }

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
		public string Name => Strings.FormatText("Jobs/ForConstructionFmt", Owner.Part.Rules.NameKey.Text);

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
		public bool AllowPartialConstruction => Owner.AllowPartialConstruction;

		/// <summary>
		/// Gets whether this sink is currently able to receive resources.
		/// </summary>
		public bool CanReceive
		{
			get
			{
				if (!Owner.IsReady)
				{
					return false;
				}
				bool blocked = ShipUpdateInfo.TestBlockage(Owner.Ship, Owner.Part.Rect, ignoreJunk: false);
				Owner.IsBlocked = blocked;
				return !blocked;
			}
		}

		/// <summary>
		/// Initializes a new PartConstructionSink.
		/// </summary>
		public PartConstructionSink(QueuedPartConstruction qpc, ID<ResourceRules> resourceType)
		{
			Owner = qpc;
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
			PartConstructionTracker tracker = Owner.GetTracker(out var hasExistingPart);
			if (tracker != null)
			{
				return tracker.GetRemainingResourcesNeeded(resourceType);
			}
			if (!hasExistingPart)
			{
				return Owner.Part.Rules.ResourcesMinusUnderlying.GetCount(resourceType);
			}
			return 0;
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
			Part part = Owner.ConstructionJob.GetOrCreatePart();
			if (part == null)
			{
				return 0;
			}
			PartConstructionTracker tracker = PartConstructionTracker.GetConstructionTracker(part);
			int received = tracker.ReceiveResources(resourceType, amount, playSound, Owner.ConstructionJob);
			Owner._anticipatedResourceDeltas.AddCount(resourceType, received);
			Owner.Ship.ConstructionManager.AddAnticipatedResourceDelta(resourceType, received);
			return received;
		}
	}

	private readonly Dictionary<ID<ResourceRules>, int> _anticipatedResourceDeltas = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, PartConstructionSink> _sinksByType = new Dictionary<ID<ResourceRules>, PartConstructionSink>();

	/// <summary>
	/// Gets the part to be constructed.
	/// </summary>
	public PartInfo Part { get; }

	/// <summary>
	/// Gets the ConstructPartJob that actually builds the part.
	/// </summary>
	public ConstructPartJob ConstructionJob { get; }

	/// <summary>
	/// Gets the type-specific resource sinks to which crew need to deliver resources.
	/// </summary>
	public IReadOnlyList<PartConstructionSink> ResourceSinks { get; }

	/// <summary>
	/// Gets whether the part to be constructed is simply an underlying construction for another part.
	/// </summary>
	public bool IsUnderlying { get; }

	/// <summary>
	/// Gets whether the construction is actually a repair/rebuild of a destroyed part.
	/// </summary>
	public bool IsRepair { get; }

	/// <summary>
	/// Gets whether this QueuedPartConstruction allows the ship to have a negative resource balance.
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
	/// Gets or sets whether construction of this part is currently blocked by something in its way.
	/// </summary>
	public bool IsBlocked
	{
		get;
		set
		{
			if (value != field)
			{
				field = value;
				if (value)
				{
					ConstructionBlocked?.Invoke(this, this);
				}
				else
				{
					ConstructionUnblocked?.Invoke(this, this);
				}
			}
		}
	}

	/// <summary>
	/// Invoked when construction of this part has become blocked by something in its way.
	/// </summary>
	public event EventHandler<QueuedPartConstruction>? ConstructionBlocked;

	/// <summary>
	/// Invoked when construction of this part can resume due to no longer being blocked.
	/// </summary>
	public event EventHandler<QueuedPartConstruction>? ConstructionUnblocked;

	/// <summary>
	/// Creates a QueuedPartConstruction for the specified part.
	/// </summary>
	public QueuedPartConstruction(Ship ship, PartInfo part, bool isUnderlying, bool isRepair, bool allowPartialConstruction)
		: base(ship)
	{
		Part = part;
		IsUnderlying = isUnderlying;
		IsRepair = isRepair;
		AllowPartialConstruction = allowPartialConstruction;
		PartConstructionTracker tracker = GetTracker(out var hasExistingPart);
		if (tracker != null)
		{
			foreach (ID<ResourceRules> type in part.Rules.ResourcesMinusUnderlying.Keys)
			{
				_anticipatedResourceDeltas.Add(type, -tracker.GetRemainingResourcesNeeded(type));
			}
		}
		else if (!hasExistingPart)
		{
			foreach (var (type2, amount) in part.Rules.ResourcesMinusUnderlying)
			{
				_anticipatedResourceDeltas.Add(type2, -amount);
			}
		}
		ConstructionJob = new ConstructPartJob(part);
		List<PartConstructionSink> sinks = (List<PartConstructionSink>)(ResourceSinks = new List<PartConstructionSink>());
		foreach (ID<ResourceRules> type3 in Part.Rules.ResourcesMinusUnderlying.Keys)
		{
			PartConstructionSink sink = new PartConstructionSink(this, type3);
			sinks.Add(sink);
			_sinksByType.Add(type3, sink);
		}
	}

	/// <summary>
	/// Reads a new QueuedPartConstruction from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected QueuedPartConstruction(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<Ship>(), reader.ReadFromPath<PartInfo>("Part"), reader.ReadFromPath<bool>("IsUnderlying"), reader.ReadOptionalFromPath("IsRepair", defaultValue: false), reader.ReadOptionalFromPath("AllowPartialConstruction", defaultValue: false))
	{
		reader.TryReadContentFromPath("ConstructionJob", ConstructionJob);
	}

	/// <summary>
	/// Returns the resource sink to which resources of the specified type should be delivered to construct this part.
	/// </summary>
	public PartConstructionSink GetConstructionSink(ID<ResourceRules> resourceType)
	{
		if (!_sinksByType.TryGetValue(resourceType, out PartConstructionSink sink))
		{
			sink = new PartConstructionSink(this, resourceType);
			_sinksByType.Add(resourceType, sink);
		}
		return sink;
	}

	/// <summary>
	/// Returns the PartConstructionTracker for the under-construction part, if it exists yet.
	/// </summary>
	public PartConstructionTracker? GetTracker(out bool hasExistingPart)
	{
		Part existing = Ship.Parts.GetExactPart(Part);
		if (existing != null)
		{
			hasExistingPart = true;
			if (existing.IsUnderConstruction)
			{
				return PartConstructionTracker.GetConstructionTracker(existing);
			}
			return null;
		}
		hasExistingPart = false;
		return null;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Part", Part);
		writer.WriteToPath("IsUnderlying", IsUnderlying);
		writer.WriteToPath("IsRepair", IsRepair);
		writer.WriteToPath("ConstructionJob", ConstructionJob);
		writer.WriteToPath("AllowPartialConstruction", AllowPartialConstruction);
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
			Ship.Jobs.AddJob(ConstructionJob);
		}
		else
		{
			if (!wasReady || IsReady)
			{
				return;
			}
			Ship.Jobs.RemoveJob(ConstructionJob, unassignCrew: true);
			foreach (PartConstructionSink sink in ResourceSinks)
			{
				List<ResourceTransferJob> list = new List<ResourceTransferJob>(ResourceTransferJob.GetTransferJobsFor(sink, MPValueType.Confirmed));
				list.Sort((ResourceTransferJob j1, ResourceTransferJob j2) => j1.ManualID.Value.CompareTo(j2.ManualID.Value));
				foreach (ResourceTransferJob job in list)
				{
					job.Cancel();
				}
			}
			IsBlocked = false;
		}
	}

	/// <summary>
	/// Should be called when part construction is canceled.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.OnRemoved()
	{
		((ConstructionManager.IQueuedConstructionMembers)this).RefreshReady((bool?)false);
	}

	/// <summary>
	/// Returns whether the part is ready to be constructed.
	/// </summary>
	private bool GetIsReady()
	{
		if (!Ship.ConstructionManager.IsActive)
		{
			return false;
		}
		Part existingExact = Ship.Parts.GetExactPart(Part);
		if (existingExact != null)
		{
			return existingExact.IsUnderConstruction;
		}
		TempList<Part> swappedUnderlyingTiles = null;
		foreach (IntVector2 cell in Part.Rect)
		{
			Part existing = Ship.Parts[cell];
			if (existing == null)
			{
				continue;
			}
			if (!existing.IsUnderlyingOf(Part) || (existing.IsUnderConstruction && existing.Rules.ID != Part.Rules.TempConstructionPartPerTile))
			{
				if (swappedUnderlyingTiles != null)
				{
					foreach (Part simulatedRemovals in swappedUnderlyingTiles)
					{
						Ship.StructureContiguity.UndoSimulateRemovePart(simulatedRemovals);
					}
				}
				return false;
			}
			if (Part.Rules.TempConstructionPartPerTile != default(ID<PartRules>))
			{
				Ship.StructureContiguity.SimulateRemovePart(existing);
				if (swappedUnderlyingTiles == null)
				{
					swappedUnderlyingTiles = TempList<Cosmoteer.Ships.Parts.Part>.Alloc();
				}
				swappedUnderlyingTiles.Add(existing);
			}
		}
		if (swappedUnderlyingTiles != null)
		{
			Part newPartForSwapTest = new Part(Part.Rules, Part.Location, Part.Rotation, Part.FlipX, PartFlags.NoComponents);
			Ship.StructureContiguity.SimulateAddPart(newPartForSwapTest);
			Ship.StructureContiguity.UpdateContiguity();
			bool contiguous = Ship.StructureContiguity.IsContiguous;
			Ship.StructureContiguity.UndoSimulateAddPart(newPartForSwapTest);
			foreach (Part existing2 in swappedUnderlyingTiles)
			{
				Ship.StructureContiguity.UndoSimulateRemovePart(existing2);
			}
			swappedUnderlyingTiles.Dispose();
			swappedUnderlyingTiles = null;
			if (!contiguous)
			{
				return false;
			}
		}
		foreach (var prohibitedCell in Part.Rules.GetProhibitedCells(Part.Location, Part.Rotation, Part.FlipX))
		{
			ID<ProhibitCategory> cat = prohibitedCell.Category;
			IntVector2 cell2 = prohibitedCell.Cell;
			Part part = Ship.Parts[cell2, PartRectType.Physical];
			if (part != null && part.Rules.ProhibitedBy.Contains(cat))
			{
				return false;
			}
		}
		if (Part.Rules.UnderlyingPart != default(ID<PartRules>) || Part.Rules.UnderlyingPartPerTile != default(ID<PartRules>))
		{
			foreach (PartInfo pi in Part.GetUnderlyingConstructions())
			{
				Part exactPart = Ship.Parts.GetExactPart(pi);
				if (exactPart == null || exactPart.IsUnderConstruction)
				{
					return false;
				}
			}
		}
		else
		{
			foreach (ID<ProhibitCategory> cat2 in Part.Rules.ProhibitedBy)
			{
				if (Ship.Parts.IsProhibitedAt(cat2, Part.PhysicalRect))
				{
					return false;
				}
			}
			if (Ship.Parts.Count > 0 && (Ship.Parts.Any((Part p) => !p.IsUnderConstruction && !p.IsUnderlyingOfBlueprint) || Ship.Parts.All((Part p) => p.IsUnderlyingOfBlueprint)))
			{
				if (!Ship.Parts.IsNewPartContiguous(Part))
				{
					return false;
				}
			}
			else
			{
				PartInfo? firstPartToBuild = Ship.ConstructionManager.GetFirstPartToBuild();
				if (firstPartToBuild.HasValue)
				{
					PartInfo first = firstPartToBuild.GetValueOrDefault();
					if (Part.PhysicalRect.Location != first.PhysicalRect.Location)
					{
						return false;
					}
				}
			}
		}
		return true;
	}
}
