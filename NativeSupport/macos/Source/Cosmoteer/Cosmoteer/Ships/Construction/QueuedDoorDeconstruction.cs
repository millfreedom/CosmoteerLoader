using System;
using System.Collections.Generic;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Doors;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Binary;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Construction;

/// <summary>
/// Stores the state of a door queued for deconstruction.
/// </summary>
[TrackMultipleReferences(ExcludeSerializers = new Type[] { typeof(BinarySerializer) })]
internal class QueuedDoorDeconstruction : SimpleShipComponent, ConstructionManager.IQueuedConstructionMembers, IGenericSerializable
{
	private readonly Dictionary<ID<ResourceRules>, int> _anticipatedResourceDeltas = new Dictionary<ID<ResourceRules>, int>();

	/// <summary>
	/// Gets the door to be deconstructed.
	/// </summary>
	public Door Door { get; }

	/// <summary>
	/// Gets the DeconstructDoorJob that actually deconstructs the door.
	/// </summary>
	public DeconstructDoorJob DeconstructionJob { get; }

	/// <summary>
	/// Gets the anticipated resource deltas needed to construct the part.
	/// </summary>
	public IReadOnlyDictionary<ID<ResourceRules>, int> AnticipatedResourceDeltas => _anticipatedResourceDeltas;

	/// <summary>
	/// Gets whether the part is ready for construction.
	/// </summary>
	public bool IsReady { get; private set; }

	/// <summary>
	/// Creates a QueuedDoorDeconstruction for the specified door.
	/// </summary>
	public QueuedDoorDeconstruction(Ship ship, Door door)
		: base(ship)
	{
		Door = door;
		DoorConstructionTracker tracker = GetTracker();
		if (tracker != null)
		{
			(ID<ResourceRules>, int)[] resources = door.Rules.Resources;
			for (int i = 0; i < resources.Length; i++)
			{
				ID<ResourceRules> type = resources[i].Item1;
				_anticipatedResourceDeltas.Add(type, tracker.GetStoredResources(type));
			}
		}
		else
		{
			(ID<ResourceRules>, int)[] resources2 = door.Rules.Resources;
			for (int j = 0; j < resources2.Length; j++)
			{
				var (type2, amount) = resources2[j];
				_anticipatedResourceDeltas.Add(type2, amount);
			}
		}
		DeconstructionJob = new DeconstructDoorJob(door);
		DeconstructionJob.ResourcesRemoved += OnResourcesRemovedFromDoor;
	}

	/// <summary>
	/// Reads a new QueuedDoorDeconstruction from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected QueuedDoorDeconstruction(GenericSerialReader reader)
		: this(SerialState.CurrentOperation.GetCustomObject<Ship>(), reader.ReadFromPath<Door>("Door"))
	{
		reader.TryReadContentFromPath("DeconstructionJob", DeconstructionJob);
	}

	/// <summary>
	/// Returns the DoorConstructionTracker for the under-construction door, if it exists yet.
	/// </summary>
	public DoorConstructionTracker? GetTracker()
	{
		Door existing = Ship.Doors.GetExactDoor(Door);
		if (existing != null && existing.IsUnderConstruction)
		{
			return DoorConstructionTracker.GetConstructionTracker(existing);
		}
		return null;
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Door", Door);
		writer.WriteToPath("DeconstructionJob", DeconstructionJob);
	}

	/// <summary>
	/// Re-checks whether the door is ready to be deconstructed and updates the job as appropriate.
	/// </summary>
	void ConstructionManager.IQueuedConstructionMembers.RefreshReady(bool? forceReady)
	{
		bool wasReady = IsReady;
		IsReady = forceReady ?? GetIsReady();
		if (!wasReady && IsReady)
		{
			Ship.Jobs.AddJob(DeconstructionJob);
		}
		else if (wasReady && !IsReady)
		{
			Ship.Jobs.RemoveJob(DeconstructionJob, unassignCrew: true);
		}
	}

	/// <summary>
	/// Should be called when door deconstruction is canceled.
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
		if (Door.Ship != Ship || !Ship.ConstructionManager.IsActive)
		{
			return false;
		}
		IntVector2 c1 = Door.Location.Cell;
		IntVector2 c2 = Door.Location.OppositeCell;
		if (Ship.ConstructionManager.IsConstructionQueued(c1) || Ship.ConstructionManager.IsConstructionQueued(c2) || Ship.ConstructionManager.IsDeconstructionQueued(c1) || Ship.ConstructionManager.IsDeconstructionQueued(c2))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when resources are removed from the deconstructing door.
	/// </summary>
	private void OnResourcesRemovedFromDoor(ID<ResourceRules> type, int amount)
	{
		_anticipatedResourceDeltas.AddCount(type, -amount);
		Ship.ConstructionManager.AddAnticipatedResourceDelta(type, -amount);
	}
}
