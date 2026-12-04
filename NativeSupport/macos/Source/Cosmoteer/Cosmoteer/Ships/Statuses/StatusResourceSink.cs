using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Roles;
using Cosmoteer.Ships.Statuses.Subhandlers;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Provides an <see cref="T:Cosmoteer.Ships.Resources.IResourceSink" /> implementation for a <see cref="T:Cosmoteer.Ships.Statuses.Status`1" /> instance.
/// </summary>
[TrackMultipleReferences]
[SerialDerivedType(TypeName = "PartStatusResourceSink", GenericTypeArguments = new Type[] { typeof(Part) })]
[SerialDerivedType(TypeName = "CellStatusResourceSink", GenericTypeArguments = new Type[] { typeof(IntVector2) })]
internal class StatusResourceSink<TLocation> : IStatusResourceSink, IResourceSink, IGenericSerializable where TLocation : notnull
{
	public required StatusResourceSinkHandler<TLocation> Handler { get; init; }

	public required Status<TLocation> Status { get; init; }

	public StatusType.StatusResourceSinkRules SinkRules => Handler.StatusType.ResourceSink;

	public SimRoot? Sim => Ship.Sim;

	public Ship Ship => Handler.Ship;

	public required Part Part { get; init; }

	public required ID<ResourceRules> ResourceType { get; init; }

	public Vector2 Center => Handler.DataProvider.GetLocalCenter(Status.Location, Ship);

	public bool AllowNonContiguousCrewSearch => Ship.OptionalConstructionManager?.IsRepairQueued(Part) ?? false;

	public bool AllowExternalDelivery => true;

	public event EventHandler<StatusValueModifiedArgs<TLocation>>? StatusValueChanged;

	[SetsRequiredMembers]
	public StatusResourceSink(StatusResourceSinkHandler<TLocation> handler, Status<TLocation> status, Part part)
	{
		Handler = handler;
		ResourceType = Handler.StatusType.ResourceSink.Resource;
		Status = status;
		Part = part;
	}

	[SetsRequiredMembers]
	protected StatusResourceSink(StatusResourceSinkHandler<TLocation> handler, ID<ResourceRules> resourceType, Status<TLocation> status, Part part)
	{
		Handler = handler;
		ResourceType = resourceType;
		Status = status;
		Part = part;
	}

	public void WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Handler", Handler);
		writer.WriteToPath("ResourceType", ResourceType);
		writer.WriteToPath("Status", Status);
		writer.WriteToPath("Part", Part);
	}

	[GenericConstructor]
	[SetsRequiredMembers]
	protected StatusResourceSink(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
		: this(reader.ReadFromPath<StatusResourceSinkHandler<TLocation>>("Handler"), reader.ReadFromPath<ID<ResourceRules>>("ResourceType"), reader.ReadFromPath<Status<TLocation>>("Status"), reader.ReadFromPath<Part>("Part"))
	{
	}

	public bool DestinationIncludesCell(IntVector2 cell)
	{
		return Handler.DataProvider.GetLocalRect(Status.Location, Ship).Contains(in cell);
	}

	public bool TryGetOtherSinkAtCell(IntVector2 cell, [NotNullWhen(true)] out IStatusResourceSink? sink)
	{
		if (Handler.TryGetSinkAtCell(cell, out StatusResourceSink<TLocation> genericSink))
		{
			sink = genericSink;
			return true;
		}
		sink = null;
		return false;
	}

	public int GetRemainingCapacity(ID<ResourceRules> resourceType, bool allowPreferredTypeMismatch)
	{
		StatusType.StatusResourceSinkRules sinkRules = SinkRules;
		if (!sinkRules.AlwaysRequestMaxResources)
		{
			return GetActualDesiredResources();
		}
		return ResourceType.GetResourceRules().MaxPerNugget;
	}

	public Destination GetDeliveryDestination(CrewSoul? crew, Destination? pickupDest)
	{
		return new Destination(Part, Center);
	}

	public int? GetBaseRolePriority(Role? role, ID<ResourceRules> resourceType)
	{
		StatusType.StatusResourceSinkRules sinkRules = SinkRules;
		int priority;
		if (!sinkRules.AssociateJobWithPart.HasValue)
		{
			priority = sinkRules.DefaultPriority;
		}
		else
		{
			PriorityKey pKey = new PriorityKey(sinkRules.AssociateJobWithPart.Value, StatusDeliveryJob.FakeComponentID);
			if (role == null || !role.Priorities.TryGetValue(pKey, out priority))
			{
				priority = sinkRules.DefaultPriority;
			}
		}
		if (priority <= 0)
		{
			return null;
		}
		return priority;
	}

	public int GetSortPriority(bool externalDelivery, MPValueType valueType)
	{
		if (externalDelivery)
		{
			return 917504;
		}
		return 262144;
	}

	public int ReceiveResources(ID<ResourceRules> resourceType, int amount, bool isCrewDelivery, bool sticky, bool playSound)
	{
		int desired = GetActualDesiredResources();
		if (desired == 0)
		{
			return 0;
		}
		int consumed = Mathx.Min(desired, amount);
		float valueDelta = (float)consumed * SinkRules.ValueChangePerResource;
		float oldValue = Status.Value;
		Status.Value = Mathx.Clamp(oldValue + valueDelta, Handler.StatusType.ValueClampRange);
		if (SinkRules.DeliveryHitEffects != null)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				Handler.EffectApplicator.DoEffects(Status, SinkRules.DeliveryHitEffects, consumed);
			});
		}
		if (!Status.Value.Equals(oldValue))
		{
			StatusValueChanged?.Invoke(this, new StatusValueModifiedArgs<TLocation>(Status, oldValue));
		}
		return consumed;
	}

	public ResourceTransferJob CreateJob(IResourceSource source, MPValue<int> resourcesRequested, float distance)
	{
		return new StatusDeliveryJob(source, this, resourcesRequested, distance);
	}

	private int GetActualDesiredResources()
	{
		float valueDiff = SinkRules.TargetValue - Status.Value;
		return Mathx.Max((int)Mathx.Ceiling(valueDiff / SinkRules.ValueChangePerResource), 0);
	}
}
