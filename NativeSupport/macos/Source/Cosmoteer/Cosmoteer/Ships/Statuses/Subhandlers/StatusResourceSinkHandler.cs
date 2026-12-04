using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Handles creation and registration of resource sinks for status instances according to <see cref="T:Cosmoteer.Ships.Statuses.StatusType.StatusResourceSinkRules" />.
/// </summary>
[TrackMultipleReferences]
internal class StatusResourceSinkHandler<TLocation> : IGenericSerializable where TLocation : notnull
{
	private readonly Dictionary<Status<TLocation>, StatusResourceSink<TLocation>> _resourceSinks = new Dictionary<Status<TLocation>, StatusResourceSink<TLocation>>();

	public Ship Ship { get; }

	public StatusType StatusType { get; }

	public IStatusSource<TLocation> StatusSource { get; set; }

	public IStatusEffectDataProvider<TLocation> DataProvider { get; set; }

	public StatusEffectApplicator<TLocation> EffectApplicator { get; set; }

	public IReadOnlyDictionary<Status<TLocation>, StatusResourceSink<TLocation>> ResourceSinks => _resourceSinks;

	public event EventHandler<StatusValueModifiedArgs<TLocation>>? StatusValueModified;

	public StatusResourceSinkHandler(Ship ship, StatusType statusType, IStatusSource<TLocation> statusSource, IStatusEffectDataProvider<TLocation> dataProvider, StatusEffectApplicator<TLocation> effectApplicator)
	{
		Ship = ship;
		StatusType = statusType;
		StatusSource = statusSource;
		DataProvider = dataProvider;
		EffectApplicator = effectApplicator;
	}

	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Ship", Ship);
		writer.WriteToPath("StatusTypeID", StatusType.ID);
	}

	[GenericConstructor]
	private StatusResourceSinkHandler(GenericSerialReader reader, ProgressTracker? progressTracker, MemberInfo? member)
		: this(reader.ReadFromPath<Ship>("Ship"), DeserializeStatusType(reader), (IStatusSource<TLocation>)null, (IStatusEffectDataProvider<TLocation>)null, (StatusEffectApplicator<TLocation>)null)
	{
	}

	private static StatusType DeserializeStatusType(GenericSerialReader reader)
	{
		ID<StatusType> id = reader.ReadFromPath<ID<StatusType>>("StatusTypeID");
		if (!GameApp.Rules.Statuses.TryGetStatusType(id, out StatusType statusType))
		{
			throw new DeserializeAsNullException();
		}
		return statusType;
	}

	public void RegisterStatusSink(Status<TLocation> status)
	{
		Part part = DataProvider.GetHitPart(status, Ship);
		StatusResourceSink<TLocation> sink = new StatusResourceSink<TLocation>(this, status, part);
		sink.StatusValueChanged += OnSinkStatusValueChanged;
		Ship.Resources.RegisterSink(sink);
		_resourceSinks.Add(status, sink);
	}

	public void RegisterStatusSink(StatusResourceSink<TLocation> statusSink)
	{
		Part part = DataProvider.GetHitPart(statusSink.Status, Ship);
		statusSink.StatusValueChanged += OnSinkStatusValueChanged;
		Ship.Resources.RegisterSink(statusSink);
		_resourceSinks.Add(statusSink.Status, statusSink);
	}

	private void OnSinkStatusValueChanged(object? sender, StatusValueModifiedArgs<TLocation> e)
	{
		StatusValueModified?.Invoke(sender, e);
	}

	public void DeregisterStatusSink(Status<TLocation> status)
	{
		bool removed = _resourceSinks.Remove(status, out StatusResourceSink<TLocation> sink);
		ReassignCrew(sink);
		Ship.Resources.UnregisterSink(sink);
	}

	public bool TryGetSinkAtCell(IntVector2 cell, [NotNullWhen(true)] out StatusResourceSink<TLocation>? sink)
	{
		if (StatusSource.TryGetStatusAtCell(cell, out Status<TLocation> status))
		{
			sink = _resourceSinks[status];
			return true;
		}
		sink = null;
		return false;
	}

	public void ClearStatusSinks()
	{
		foreach (StatusResourceSink<TLocation> sink in _resourceSinks.Values)
		{
			Ship.Resources.UnregisterSink(sink);
		}
		_resourceSinks.Clear();
	}

	private void ReassignCrew(StatusResourceSink<TLocation> originalSink)
	{
		if (StatusType.ResourceSink.ReassignmentSearchIterations <= 0)
		{
			return;
		}
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		foreach (ResourceTransferJob job in ResourceTransferJob.GetTransferJobsFor(originalSink, MPValueType.Confirmed))
		{
			crew.AddRange(job.AssignedCrew);
		}
		crew.Sort((CrewSoul crewSoul, CrewSoul crewSoul2) => crewSoul.UniqueID.CompareTo(crewSoul2.UniqueID));
		foreach (CrewSoul c in crew)
		{
			c.Job.UnassignCrew(c);
		}
		crew.RemoveAll((CrewSoul crewSoul) => crewSoul.CarriedResource.Quantity <= 0);
		if (crew.Count == 0)
		{
			return;
		}
		IntRect sinkRect = DataProvider.GetLocalRect(originalSink.Status.Location, Ship);
		foreach (var item in Ship.Paths.BreadthFirstPassabilitySearch(sinkRect, StatusType.ResourceSink.ReassignmentSearchIterations))
		{
			var (cell, _) = item;
			if (!sinkRect.Contains(in cell) && StatusSource.TryGetStatusAtCell(cell, out Status<TLocation> status))
			{
				StatusResourceSink<TLocation> sink = _resourceSinks[status];
				CrewSoul c2 = crew[crew.Count - 1];
				crew.RemoveAt(crew.Count - 1);
				StatusDeliveryJob newJob = new StatusDeliveryJob(null, sink, new MPValue<int>(c2.CarriedResource.Quantity), 0f);
				Ship.Resources.RegisterCustomTransferJob(newJob);
				newJob.AssignCrew(c2);
				if (crew.Count == 0)
				{
					break;
				}
			}
		}
	}
}
