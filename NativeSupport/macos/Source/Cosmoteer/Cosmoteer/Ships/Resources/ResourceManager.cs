using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Crew.Pathing;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Crew;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Resources;

/// <summary>
/// Tracks and orchestrates transfers between all of the resources, resource sources, and resource sinks on a ship.
/// </summary>
internal class ResourceManager : PermanentShipComponent, ResourceTransferJob.IResourceManagerMembers
{
	/// <summary>
	/// Stores a resource source and any associated information about it.
	/// </summary>
	private class SourceInfo
	{
		public readonly IResourceSource Source;

		public ResourceManager? Owner;

		public PerShipCount? AnticipatedPickUp;

		public PerShipCount? RequestedPickUp;

		public Dictionary<CrewSoul, int>? WaitingCrewPriorities;

		public Action<ContiguousPathSet, IntRect>? OnAddedToSet;

		public Action<ContiguousPathSet, IntRect>? OnRemovedFromSet;

		public (IntVector2 DoorTile, int Dist)? NearestDoorAndDist;

		/// <summary>
		/// Creates a new SourceInfo for the specified resource source.
		/// </summary>
		public SourceInfo(IResourceSource source)
		{
			Source = source;
		}
	}

	/// <summary>
	/// Stores a resource sink and any associated information about it.
	/// </summary>
	private class SinkInfo
	{
		private readonly List<ResourceTransferJob> _autoJobs = new List<ResourceTransferJob>();

		private readonly Dictionary<IResourceSource, ResourceTransferJob> _autoJobsBySource = new Dictionary<IResourceSource, ResourceTransferJob>();

		private readonly Dictionary<(IResourceSource Source, TradeType TradeType, int PricePerResource), ResourceTransferJob> _manualJobsBySource = new Dictionary<(IResourceSource, TradeType, int), ResourceTransferJob>();

		public readonly IResourceSink Sink;

		public ResourceManager? Owner;

		public readonly List<(SourceInfo Source, float Dist, float Time)> Sources = new List<(SourceInfo, float, float)>();

		public ID<ResourceRules> SourceType;

		public MPValue<int> AnticipatedDelivery;

		public MPValue<int> RequestedDelivery;

		public bool HighPriority;

		public bool WasSatisfied;

		public IEnumerable<ResourceTransferJob> AutoJobs => _autoJobs;

		/// <summary>
		/// Creates a new SinkInfo for the specified resource sink.
		/// </summary>
		public SinkInfo(IResourceSink sink)
		{
			Sink = sink;
		}

		/// <summary>
		/// Called when this sink has been added to a ResourceManager.
		/// </summary>
		public void OnAdded(Ship ship)
		{
			for (int i = 0; i < _autoJobs.Count; i++)
			{
				ship.Jobs.AddJob(_autoJobs[i]);
			}
		}

		/// <summary>
		/// Called when this sink has been removed from a ResourceManager.
		/// </summary>
		public void OnRemoved(Ship ship)
		{
			for (int i = 0; i < _autoJobs.Count; i++)
			{
				ship.Jobs.RemoveJob(_autoJobs[i], unassignCrew: false);
			}
		}

		/// <summary>
		/// Adds or increases the automatic resource transfer job that transfers the specified amount of resources from the specified source.
		/// </summary>
		public void CreateOrIncreaseAutoJob(IResourceSource source, int amount, float dist, ref TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int AmountDelta, float NewDist)>? jobUpdates)
		{
			if (jobUpdates == null)
			{
				jobUpdates = TempList<(ResourceTransferJob, JobUpdateMode, int, float)>.Alloc();
			}
			if (_autoJobsBySource.TryGetValue(source, out ResourceTransferJob job))
			{
				int newRequested = Mathx.Min(job.ResourcesRequested.Confirmed, job.AnticipatedDelivery) + amount;
				if (newRequested != job.ResourcesRequested.Confirmed)
				{
					jobUpdates.Add((job, JobUpdateMode.Update, newRequested, dist));
				}
			}
			else
			{
				job = Sink.CreateJob(source, new MPValue<int>(amount), dist);
				_autoJobs.Add(job);
				_autoJobsBySource.Add(source, job);
				jobUpdates.Add((job, JobUpdateMode.Add, 0, 0f));
			}
		}

		/// <summary>
		/// Adds or increases the manual resource transfer job that transfers the specified amount of resources from the specified source.
		/// </summary>
		public ResourceTransferJob CreateOrIncreaseManualJob(Ship ship, IResourceSource source, int amount, bool sticky, TradeType tradeType, int pricePerResource, bool autoCancel, bool confirmed, CommandID manualID)
		{
			(IResourceSource, TradeType, int) key = (source, tradeType, pricePerResource);
			if (_manualJobsBySource.TryGetValue(key, out ResourceTransferJob job))
			{
				if (confirmed)
				{
					Ship oldShip = job.Ship;
					oldShip?.Jobs.RemoveJob(job, unassignCrew: false);
					amount = Mathx.Min(amount, source.Resources - job.ResourcesRequested.Confirmed + job.ResourcesInHand);
					job.ResourcesRequested = new MPValue<int>(job.ResourcesRequested.Confirmed + amount);
					job.IsSticky |= sticky;
					job.AutoCancel = new MPValue<bool>(autoCancel);
					ship.Jobs.AddJob(job);
					bool? removed = oldShip?.Resources._manualTransferJobs.Remove(job);
					ship.Resources._manualTransferJobs.Add(job);
					if (manualID != job.ManualID.Value || oldShip != ship)
					{
						removed = oldShip?.Resources._manualTransferJobsByID.Remove(job.ManualID.Value);
						((IResourceTransferJobMembers)job).ManualID = manualID;
						ship.Resources._manualTransferJobsByID.Add(manualID, job);
					}
					ship.Resources.ManualJobAdded?.Invoke(job);
				}
				else
				{
					amount = Mathx.Min(amount, source.Resources - job.ResourcesRequested.Displayed + job.ResourcesInHand);
					job.ResourcesRequested = new MPValue<int>(job.ResourcesRequested.Displayed + amount, job.ResourcesRequested.Confirmed);
					job.AutoCancel = new MPValue<bool>(autoCancel, job.AutoCancel.Confirmed);
				}
			}
			else
			{
				amount = Mathx.Min(amount, source.Resources);
				MPValue<int> mpAmount = new MPValue<int>(amount, confirmed ? amount : 0);
				job = new ResourceTransferJob(source, Sink, source.ResourceType, mpAmount, 0f, manualID, sticky, tradeType, pricePerResource, autoCancel);
				_manualJobsBySource.Add(key, job);
				ship.Resources._manualTransferJobs.Add(job);
				ship.Resources._manualTransferJobsByID.Add(manualID, job);
				ship.Jobs.AddJob(job);
				ship.Resources.ManualJobAdded?.Invoke(job);
			}
			return job;
		}

		/// <summary>
		/// Registers a job with this sink.
		/// </summary>
		public void RegisterJob(ResourceTransferJob job)
		{
			if (job.IsManual)
			{
				if (job.Source != null)
				{
					(IResourceSource, TradeType, int) key = (job.Source, job.TradeType, job.PricePerResource);
					_manualJobsBySource.Add(key, job);
				}
			}
			else
			{
				_autoJobs.Add(job);
				if (job.Source != null)
				{
					_autoJobsBySource.Add(job.Source, job);
				}
			}
		}

		/// <summary>
		/// Unregisters a job from this sink.
		/// </summary>
		public void UnregisterJob(ResourceTransferJob job)
		{
			if (job.IsManual)
			{
				if (job.Source != null)
				{
					(IResourceSource, TradeType, int) key = (job.Source, job.TradeType, job.PricePerResource);
					_manualJobsBySource.Remove(key);
				}
			}
			else
			{
				_autoJobs.Remove(job);
				if (job.Source != null)
				{
					_autoJobsBySource.Remove(job.Source);
				}
			}
		}

		/// <summary>
		/// Removes any resource requests for automatic jobs that don't already have crew assigned to them.
		/// </summary>
		public void ExpireRequestedResources()
		{
			for (int i = 0; i < _autoJobs.Count; i++)
			{
				ResourceTransferJob job = _autoJobs[i];
				if (!job.IsManual)
				{
					job.ResourcesRequested = new MPValue<int>(Mathx.Min(job.AnticipatedDelivery, job.ResourcesRequested.Displayed), Mathx.Min(job.AnticipatedDelivery, job.ResourcesRequested.Confirmed));
				}
			}
		}

		/// <summary>
		/// Cancels all auto jobs whose resource type differs from the specified type.
		/// </summary>
		public void CancelAutoJobsOtherThan(ID<ResourceRules> resourceType)
		{
			for (int i = _autoJobs.Count - 1; i >= 0; i--)
			{
				ResourceTransferJob job = _autoJobs[i];
				if (!job.IsManual && job.ResourceType != resourceType)
				{
					job.Cancel();
					Owner.Ship.Jobs.RemoveJob(job, unassignCrew: true);
					_autoJobs.RemoveAt(i);
					if (job.Source != null)
					{
						_autoJobsBySource.Remove(job.Source);
					}
				}
			}
		}

		/// <summary>
		/// Removes all automatic jobs that are finished.
		/// </summary>
		public void RemoveFinishedAutoJobs(ref TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int AmountDelta, float NewDist)>? jobUpdates)
		{
			for (int i = _autoJobs.Count - 1; i >= 0; i--)
			{
				ResourceTransferJob job = _autoJobs[i];
				if (job.GetFinished(MPValueType.Confirmed, checkSourceValid: true) && !_IsUpdated(jobUpdates, job))
				{
					_autoJobs.RemoveAt(i);
					if (job.Source != null)
					{
						_autoJobsBySource.Remove(job.Source);
					}
					if (jobUpdates == null)
					{
						jobUpdates = TempList<(ResourceTransferJob, JobUpdateMode, int, float)>.Alloc();
					}
					jobUpdates.Add((job, JobUpdateMode.Remove, 0, 0f));
				}
			}
			static bool _IsUpdated(TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int AmountDelta, float NewDist)>? tempList, ResourceTransferJob resourceTransferJob)
			{
				if (tempList == null)
				{
					return false;
				}
				int count = tempList.Count;
				for (int j = 0; j < count; j++)
				{
					if (tempList[j].Job == resourceTransferJob)
					{
						return true;
					}
				}
				return false;
			}
		}

		/// <summary>
		/// Returns the type of resource desired by this sink.
		/// </summary>
		public ID<ResourceRules> GetDesiredResourceType()
		{
			ID<ResourceRules> type = Sink.ResourceType;
			if (type == ResourceRules.Stackable && _autoJobs.Count > 0)
			{
				return _autoJobs[0].ResourceType;
			}
			return type;
		}
	}

	/// <summary>
	/// Keeps track of a resource count per-ship.
	/// </summary>
	private class PerShipCount
	{
		private readonly List<(WeakReference<Ship> Ship, MPValue<int> Count)> _countsForShips = new List<(WeakReference<Ship>, MPValue<int>)>();

		/// <summary>
		/// Returns the current count as knowable by the specified ship.
		/// </summary>
		public int GetCount(Ship perspectiveShip, MPValueType valueType)
		{
			lock (_countsForShips)
			{
				bool hasDead = false;
				int total = 0;
				for (int i = 0; i < _countsForShips.Count; i++)
				{
					var (shipRef, count) = _countsForShips[i];
					if (shipRef.TryGetTarget(out var ship))
					{
						if (!ship.IsEnemiesWith(perspectiveShip))
						{
							total += count.GetValue(valueType);
						}
					}
					else
					{
						hasDead = true;
					}
				}
				if (hasDead)
				{
					_countsForShips.RemoveAll(((WeakReference<Ship> Ship, MPValue<int> Count) entry) => !entry.Ship.TryGetTarget(out Ship _));
				}
				return total;
			}
		}

		/// <summary>
		/// Adds (or subtracts if negative) the specified amount to the specified ship's current count.
		/// </summary>
		public MPValue<int> AddCount(Ship perspectiveShip, MPValue<int> amount)
		{
			lock (_countsForShips)
			{
				for (int i = 0; i < _countsForShips.Count; i++)
				{
					var (shipRef, count) = _countsForShips[i];
					if (shipRef.TryGetTarget(out var ship))
					{
						if (ship == perspectiveShip)
						{
							count.Displayed += amount.Displayed;
							count.Confirmed += amount.Confirmed;
							_countsForShips[i] = (shipRef, count);
							return count;
						}
						continue;
					}
					shipRef.SetTarget(perspectiveShip);
					_countsForShips[i] = (shipRef, amount);
					return amount;
				}
				_countsForShips.Add((new WeakReference<Ship>(perspectiveShip), amount));
				return amount;
			}
		}
	}

	/// <summary>
	/// Specifies the action to take when updating a job.
	/// </summary>
	private enum JobUpdateMode
	{
		Add,
		Remove,
		Update
	}

	/// <summary>
	/// Contains member sof ResourceTransferJob that should only be called by ResourceManager.
	/// </summary>
	public interface IResourceTransferJobMembers
	{
		/// <summary>
		/// Gets or sets the ID unique within the game of this manual transfer job, or null if this job isn't manual.
		/// </summary>
		CommandID? ManualID { get; set; }
	}

	public const int SORT_PRIORITY_WRONG_TYPE = -1310720;

	public const int SORT_PRIORITY_PRODUCER_HAS_DESIRE = -65536;

	public const int SORT_PRIORITY_ANY_TYPE = 0;

	public const int SORT_PRIORITY_PRODUCER_NO_DESIRE = 65536;

	public const int SORT_PRIORITY_IMPLICIT_TYPE = 131072;

	public const int SORT_PRIORITY_PREFERRED_TYPE = 196608;

	public const int SORT_PRIORITY_CONSUMER = 262144;

	public const int SORT_PRIORITY_ADD_EXTERNAL = 655360;

	private static readonly ConditionalWeakTable<IResourceSource, SourceInfo> s_infosBySource = new ConditionalWeakTable<IResourceSource, SourceInfo>();

	private static readonly ConditionalWeakTable<IResourceSink, SinkInfo> s_infosBySink = new ConditionalWeakTable<IResourceSink, SinkInfo>();

	private readonly Dictionary<ID<ResourceRules>, Dictionary<IntVector2, TempList<SourceInfo>>> _tileSources = new Dictionary<ID<ResourceRules>, Dictionary<IntVector2, TempList<SourceInfo>>>();

	private static readonly ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>>> s_pathSetSources = new ConcurrentDictionary<ID<ResourceRules>, ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>>>();

	private readonly List<SinkInfo> _sinks = new List<SinkInfo>();

	private readonly List<SourceInfo> _sources = new List<SourceInfo>();

	private readonly List<SinkInfo> _prioritySearchQueue = new List<SinkInfo>();

	private readonly List<SinkInfo> _toSearch = new List<SinkInfo>();

	private readonly List<(int SinkIndex, TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int NewRequested, float NewDist)> List)> _jobUpdates = new List<(int, TempList<(ResourceTransferJob, JobUpdateMode, int, float)>)>();

	private readonly List<int> _highPriorityFlags = new List<int>();

	private float _accumulatedSearches;

	private int _nextSearchIndex;

	private int _sourceCount;

	private readonly List<ResourceTransferJob> _manualTransferJobs = new List<ResourceTransferJob>();

	private readonly Dictionary<CommandID, ResourceTransferJob> _manualTransferJobsByID = new Dictionary<CommandID, ResourceTransferJob>();

	private float _accumulatedManualJobExpensiveChecks;

	private int _nextManualJobExpensiveCheckIndex;

	private readonly List<SalvageJob> _salvageJobs = new List<SalvageJob>();

	private float _accumulatedSalvageJobExpensiveChecks;

	private int _nextSalvageJobExpensiveCheckIndex;

	private readonly Dictionary<Part, SalvageJob> _salvageJobsByPart = new Dictionary<Part, SalvageJob>();

	private readonly Dictionary<ID<ResourceRules>, int> _storedResourceTotals = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, int> _heldResourceTotals = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, int> _inTransitResourceTotals = new Dictionary<ID<ResourceRules>, int>();

	private readonly Dictionary<ID<ResourceRules>, long> _explicitCapacityTotals = new Dictionary<ID<ResourceRules>, long>();

	private readonly Dictionary<ID<ResourceRules>, long> _implicitCapacityTotals = new Dictionary<ID<ResourceRules>, long>();

	private readonly Dictionary<ID<ResourceRules>, MPValue<int>> _anticipatedResourceDeliveries = new Dictionary<ID<ResourceRules>, MPValue<int>>();

	private readonly Dictionary<ID<ResourceRules>, MPValue<int>> _anticipatedResourcePickups = new Dictionary<ID<ResourceRules>, MPValue<int>>();

	private readonly PrePurchaseHandler _prePurchaseHandler = new PrePurchaseHandler();

	private bool _needsRefreshFixedUpdatingEnabled;

	/// <summary>
	/// Gets all of the resource sources currently affiliated with the ship.
	/// </summary>
	public IEnumerable<IResourceSource> Sources => _sources.Select((SourceInfo s) => s.Source);

	/// <summary>
	/// Gets all of the resource sinks currently affiliated with the ship.
	/// </summary>
	public IEnumerable<IResourceSink> Sinks => _sinks.Select((SinkInfo s) => s.Sink);

	/// <summary>
	/// Gets all of the manual resource transfer jobs owned by the ship.
	/// </summary>
	public IReadOnlyList<ResourceTransferJob> ManualTransferJobs => _manualTransferJobs;

	/// <summary>
	/// Gets the total money value of all of the resources stored on the ship, including both resources in storage components and carried by crew.
	/// </summary>
	public int TotalMoneyValue
	{
		get
		{
			int total = 0;
			ID<ResourceRules> key;
			int value;
			foreach (KeyValuePair<ID<ResourceRules>, int> storedResourceTotal in _storedResourceTotals)
			{
				storedResourceTotal.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType = key;
				int quantity = value;
				total += resourceType.GetResourceRules().BuyPrice * quantity;
			}
			foreach (KeyValuePair<ID<ResourceRules>, int> heldResourceTotal in _heldResourceTotals)
			{
				heldResourceTotal.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType2 = key;
				int quantity2 = value;
				total += resourceType2.GetResourceRules().BuyPrice * quantity2;
			}
			foreach (KeyValuePair<ID<ResourceRules>, int> inTransitResourceTotal in _inTransitResourceTotals)
			{
				inTransitResourceTotal.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType3 = key;
				int quantity3 = value;
				total += resourceType3.GetResourceRules().BuyPrice * quantity3;
			}
			return total;
		}
	}

	/// <summary>
	/// Gets the total sell value of all of the resources stored on the ship, including both resources in storage components and carried by crew.
	/// </summary>
	public int TotalSellValue
	{
		get
		{
			int total = 0;
			ID<ResourceRules> key;
			int value;
			foreach (KeyValuePair<ID<ResourceRules>, int> storedResourceTotal in _storedResourceTotals)
			{
				storedResourceTotal.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType = key;
				int quantity = value;
				total += Sim.Mode.GetResourceSellRefund(resourceType, null) * quantity;
			}
			foreach (KeyValuePair<ID<ResourceRules>, int> heldResourceTotal in _heldResourceTotals)
			{
				heldResourceTotal.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType2 = key;
				int quantity2 = value;
				total += Sim.Mode.GetResourceSellRefund(resourceType2, null) * quantity2;
			}
			foreach (KeyValuePair<ID<ResourceRules>, int> inTransitResourceTotal in _inTransitResourceTotals)
			{
				inTransitResourceTotal.Deconstruct(out key, out value);
				ID<ResourceRules> resourceType3 = key;
				int quantity3 = value;
				total += Sim.Mode.GetResourceSellRefund(resourceType3, null) * quantity3;
			}
			return total;
		}
	}

	/// <summary>
	/// Gets whether any other ships have pre-purchased resources from this ship that haven't been delivered yet.
	/// </summary>
	public bool HasPendingPrePurchasedResources => _prePurchaseHandler.HasPendingPrePurchasedResources;

	/// <summary>
	/// Invoked when a manual ResourceTransferJob is added to the ship.
	/// </summary>
	public event Action<ResourceTransferJob>? ManualJobAdded;

	/// <summary>
	/// Creates the ResourceManager for a ship.
	/// </summary>
	public ResourceManager(Ship ship)
		: base(ship)
	{
		FixedUpdateBucket = -17;
		SetNeedsRefreshFixedUpdatingEnabled();
		ship.StructureContiguity.ShipSplitting += OnShipSplitting;
		ship.Crew.CrewAssigned += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		ship.Crew.CrewUnassigned += delegate
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		};
		ship.Components.Add(this);
	}

	/// <summary>
	/// Generates the integrity hash for this crew.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		FixedUpdatingEnabled.GetIntegrityHash(iHash);
		_sinks.Count.GetIntegrityHash(iHash);
		_sourceCount.GetIntegrityHash(iHash);
		_accumulatedSearches.GetIntegrityHash(iHash);
		_nextSearchIndex.GetIntegrityHash(iHash);
		_accumulatedManualJobExpensiveChecks.GetIntegrityHash(iHash);
		_accumulatedSalvageJobExpensiveChecks.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Writes the current state of the ship's crew to the specified GenericSerialWriter.
	/// </summary>
	public void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		List<ResourceTransferJob> jobs = new List<ResourceTransferJob>();
		foreach (SinkInfo sink in _sinks)
		{
			jobs.AddRange(sink.AutoJobs.Where((ResourceTransferJob j) => !j.IsNonActive));
		}
		jobs.AddRange(_manualTransferJobs.Where((ResourceTransferJob j) => !j.IsNonActive));
		writer.WriteToPath("TransferJobs", jobs);
		writer.WriteToPath("SalvageJobs", new List<SalvageJob>(_salvageJobs.Where((SalvageJob j) => !j.IsNonActive)));
		_prePurchaseHandler.WriteTo(writer.GetWriterForPath("PrePurchasedResources"));
	}

	/// <summary>
	/// Reads the current state of the ship's crew from the specified GenericSerialReader.
	/// </summary>
	public void ReadFrom(GenericSerialReader reader)
	{
		if (reader == null)
		{
			throw new ArgumentNullException("reader");
		}
		if (reader.TryReadFromPath<List<ResourceTransferJob>>("TransferJobs", out var transferJobs))
		{
			foreach (ResourceTransferJob job in transferJobs)
			{
				if (job != null)
				{
					SinkInfo info = GetSinkInfo(job.Sink);
					try
					{
						info.RegisterJob(job);
					}
					catch
					{
						continue;
					}
					if (job.IsManual)
					{
						_manualTransferJobs.Add(job);
						_manualTransferJobsByID.Add(job.ManualID.Value, job);
						Ship.Jobs.AddJob(job);
						ManualJobAdded?.Invoke(job);
					}
					else if (info.Owner == this)
					{
						Ship.Jobs.AddJob(job);
					}
				}
			}
		}
		if (reader.TryReadFromPath<List<SalvageJob>>("SalvageJobs", out var salvageJobs))
		{
			foreach (SalvageJob job2 in salvageJobs)
			{
				_salvageJobs.Add(job2);
				_salvageJobsByPart.Add(job2.SalvagePart, job2);
				Ship.Jobs.AddJob(job2);
			}
		}
		if (reader.TryGetReaderForPath("PrePurchasedResources", out GenericSerialReader pprReader))
		{
			_prePurchaseHandler.ReadFrom(pprReader);
		}
		foreach (var allPrePurchase in _prePurchaseHandler.GetAllPrePurchases())
		{
			ID<ResourceRules> resourceType = allPrePurchase.Item1;
			IReadOnlyCostedQuantities purchases = allPrePurchase.Item2;
			int quantity = purchases.GetTotalQuantity();
			_anticipatedResourcePickups.TryGetValue(resourceType, out var curDelta);
			_anticipatedResourcePickups[resourceType] = new MPValue<int>(curDelta.Displayed + quantity, curDelta.Confirmed + quantity);
		}
		_prePurchaseHandler.PrePurchasesChanged += OnPrePurchasesChanged;
		SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Adds the specified amount of resources of the specified type to this ship, wherever they can be stored.
	/// </summary>
	/// <param name="excludeConstructionSinks">If true, the resources will not be given to any queued constructions or repairs.</param>
	/// <returns>The amount of resources actually added, which may be less than the amount requested.</returns>
	public int AddResources(ID<ResourceRules> resourceType, int amount, bool ignoreAllowManualReceiveToggles = true, bool excludeConstructionSinks = false)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		int originalAmount = amount;
		while (amount > 0)
		{
			IResourceSink sink = GetBestReceivingSink(resourceType, amount, MPValueType.Confirmed, out var _, includeAnticipatedDeliveries: false, externalDelivery: false, excludeDeconstructionQueued: false, ignoreAllowManualReceiveToggles, excludeConstructionSinks);
			if (sink == null)
			{
				break;
			}
			int added = sink.ReceiveResources(resourceType, amount, isCrewDelivery: false, sticky: false, playSound: false);
			amount -= added;
		}
		return originalAmount - amount;
	}

	/// <summary>
	/// Removes the specified amount of resources of the specified type from this ship.
	/// </summary>
	/// <returns>The amount of resources actually removed, which may be less than the amount requested.</returns>
	public int RemoveResources(ID<ResourceRules> resourceType, int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		int originalAmount = amount;
		while (amount > 0)
		{
			IResourceSource source = GetBestSendingSource(resourceType, MPValueType.Confirmed, out var _);
			if (source == null)
			{
				break;
			}
			int removed = source.SubtractResources(amount);
			amount -= removed;
		}
		return originalAmount - amount;
	}

	/// <summary>
	/// Registers the specified resource source so that it can supply resources to registered sinks.
	/// </summary>
	public void RegisterSource(IResourceSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		SourceInfo info = GetSourceInfo(source);
		if (info.Owner != null)
		{
			throw new InvalidOperationException("The specified source already belongs to a ship.");
		}
		info.Owner = this;
		ID<ResourceRules> type = source.ResourceType;
		ResourceRules rr = GameApp.Rules.GetResourceRules(type);
		_sources.Add(info);
		IntRect? tileRect = source.TileRect;
		IntRect rect;
		if (tileRect.HasValue)
		{
			rect = tileRect.GetValueOrDefault();
			_AddToTiles(type);
			if (rr.IsStackable)
			{
				_AddToTiles(ResourceRules.Stackable);
			}
		}
		IEnumerable<ContiguousPathSet> sets = source.ContiguousPathSets;
		if (sets != null)
		{
			_AddToSets(type);
			if (rr.IsStackable)
			{
				_AddToSets(ResourceRules.Stackable);
			}
		}
		source.AddedToContiguousPathSet += (info.OnAddedToSet = _OnSourceAddedToSet);
		source.RemovedFromContiguousPathSet += (info.OnRemovedFromSet = _OnSourceRemovedFromSet);
		_sourceCount++;
		void _AddToSet(ContiguousPathSet set, ID<ResourceRules> resourceType)
		{
			ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>> setTable = s_pathSetSources.GetOrAdd(resourceType, (ID<ResourceRules> _) => new ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>>());
			TempList<SourceInfo> setList = setTable.GetValue(set, (ContiguousPathSet _) => TempList<SourceInfo>.Alloc());
			setList.Add(info);
		}
		void _AddToSets(ID<ResourceRules> resourceType)
		{
			ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>> setTable = s_pathSetSources.GetOrAdd(resourceType, (ID<ResourceRules> _) => new ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>>());
			foreach (ContiguousPathSet set in sets)
			{
				TempList<SourceInfo> setList = setTable.GetValue(set, (ContiguousPathSet _) => TempList<SourceInfo>.Alloc());
				setList.Add(info);
			}
		}
		void _AddToTiles(ID<ResourceRules> resourceType)
		{
			if (!_tileSources.TryGetValue(resourceType, out Dictionary<IntVector2, TempList<SourceInfo>> dict))
			{
				_tileSources.Add(resourceType, dict = new Dictionary<IntVector2, TempList<SourceInfo>>());
			}
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				for (int x = rect.Left; x < rect.Right; x++)
				{
					IntVector2 tile = new IntVector2(x, y);
					if (!dict.TryGetValue(tile, out var tileList))
					{
						dict.Add(tile, tileList = TempList<SourceInfo>.Alloc());
					}
					tileList.Add(info);
				}
			}
		}
		void _OnSourceAddedToSet(ContiguousPathSet set, IntRect r)
		{
			IntRect? tileRect2 = info.Source.TileRect;
			if (!tileRect2.HasValue || tileRect2.GetValueOrDefault().IntersectsWith(in r))
			{
				_AddToSet(set, info.Source.ResourceType);
				if (rr.IsStackable)
				{
					_AddToSet(set, ResourceRules.Stackable);
				}
			}
		}
		void _OnSourceRemovedFromSet(ContiguousPathSet set, IntRect r)
		{
			IntRect? tileRect2 = info.Source.TileRect;
			if (!tileRect2.HasValue || tileRect2.GetValueOrDefault().IntersectsWith(in r))
			{
				_RemoveFromSet(set, info.Source.ResourceType);
				if (rr.IsStackable)
				{
					_RemoveFromSet(set, ResourceRules.Stackable);
				}
			}
		}
		void _RemoveFromSet(ContiguousPathSet set, ID<ResourceRules> resourceType)
		{
			if (!s_pathSetSources.TryGetValue(resourceType, out ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>> setTable))
			{
				throw new InvalidOperationException("Source was not associated with its set.");
			}
			if (!setTable.TryGetValue(set, out var setList))
			{
				throw new InvalidOperationException("Source was not associated with its set.");
			}
			setList.Remove(info);
			if (setList.Count == 0)
			{
				setTable.Remove(set);
				setList.Dispose();
			}
		}
	}

	/// <summary>
	/// Unregisters the specified resource source so that it can no supply resources to sinks.
	/// </summary>
	public void UnregisterSource(IResourceSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		SourceInfo info = GetSourceInfo(source);
		if (info.Owner != this)
		{
			throw new InvalidOperationException("The specified source does not belong to this ship.");
		}
		info.Owner = null;
		bool removed = _sources.Remove(info);
		ID<ResourceRules> type = source.ResourceType;
		ResourceRules rr = GameApp.Rules.GetResourceRules(type);
		IntRect? tileRect = source.TileRect;
		IntRect rect;
		if (tileRect.HasValue)
		{
			rect = tileRect.GetValueOrDefault();
			_RemoveFromTiles(type);
			if (rr.IsStackable)
			{
				_RemoveFromTiles(ResourceRules.Stackable);
			}
		}
		IEnumerable<ContiguousPathSet> sets = source.ContiguousPathSets;
		if (sets != null)
		{
			_RemoveFromSets(type);
			if (rr.IsStackable)
			{
				_RemoveFromSets(ResourceRules.Stackable);
			}
			source.AddedToContiguousPathSet -= info.OnAddedToSet;
			source.RemovedFromContiguousPathSet -= info.OnRemovedFromSet;
		}
		_sourceCount--;
		void _RemoveFromSets(ID<ResourceRules> resourceType)
		{
			if (!s_pathSetSources.TryGetValue(resourceType, out ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>> setTable))
			{
				throw new InvalidOperationException("Source was not associated with its set.");
			}
			foreach (ContiguousPathSet set in sets)
			{
				if (!setTable.TryGetValue(set, out var setList))
				{
					throw new InvalidOperationException("Source was not associated with its set.");
				}
				setList.Remove(info);
				if (setList.Count == 0)
				{
					setTable.Remove(set);
					setList.Dispose();
				}
			}
		}
		void _RemoveFromTiles(ID<ResourceRules> resourceType)
		{
			if (!_tileSources.TryGetValue(resourceType, out Dictionary<IntVector2, TempList<SourceInfo>> dict))
			{
				throw new InvalidOperationException("Source was not associated with its tiles.");
			}
			for (int y = rect.Top; y < rect.Bottom; y++)
			{
				for (int x = rect.Left; x < rect.Right; x++)
				{
					IntVector2 tile = new IntVector2(x, y);
					if (!dict.TryGetValue(tile, out var tileList))
					{
						throw new InvalidOperationException("Source was not associated with one of its tiles.");
					}
					tileList.Remove(info);
					if (tileList.Count == 0)
					{
						dict.Remove(tile);
						tileList.Dispose();
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns whether this ship has the specified resource source registered.
	/// </summary>
	public bool IsSourceRegistered(IResourceSource source)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (s_infosBySource.TryGetValue(source, out SourceInfo info))
		{
			return info.Owner == this;
		}
		return false;
	}

	/// <summary>
	/// Registers the specified resource sink so that it can get resources from registered sources.
	/// </summary>
	public void RegisterSink(IResourceSink sink)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		SinkInfo info = GetSinkInfo(sink);
		if (info.Owner != null)
		{
			throw new InvalidOperationException("The specified sink already belongs to a ship.");
		}
		info.Owner = this;
		_sinks.Add(info);
		info.OnAdded(Ship);
	}

	/// <summary>
	/// Unregisters the specified resource sink so that it can no longer get resources from sources.
	/// </summary>
	public void UnregisterSink(IResourceSink sink)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		SinkInfo info = GetSinkInfo(sink);
		if (info.Owner != this)
		{
			throw new InvalidOperationException("The specified sink does not belong to this ship.");
		}
		info.Owner = null;
		bool removed = _sinks.Remove(info);
		if (info.HighPriority)
		{
			_prioritySearchQueue.Remove(info);
			info.HighPriority = false;
		}
		info.OnRemoved(Ship);
	}

	/// <summary>
	/// Returns whether this ship has the specified resource sink registered.
	/// </summary>
	public bool IsSinkRegistered(IResourceSink sink)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		if (s_infosBySink.TryGetValue(sink, out SinkInfo info))
		{
			return info.Owner == this;
		}
		return false;
	}

	/// <summary>
	/// Returns the total number of resources that are anticipated to be delivered to the specified sink.
	/// </summary>
	public int GetAnticipatedDelivery(IResourceSink sink, MPValueType valueType)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		return GetSinkInfo(sink).AnticipatedDelivery.GetValue(valueType);
	}

	/// <summary>
	/// Returns the total number of resources that are currently requested to be delivered to the specified sink.
	/// </summary>
	public int GetRequestedDelivery(IResourceSink sink, MPValueType valueType)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		return GetSinkInfo(sink).RequestedDelivery.GetValue(valueType);
	}

	/// <summary>
	/// Returns the total number of resources that are anticipated to be picked up from the specified source.
	/// </summary>
	public int GetAnticipatedPickUp(IResourceSource source, MPValueType valueType)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return GetSourceInfo(source).AnticipatedPickUp?.GetCount(Ship, valueType) ?? 0;
	}

	/// <summary>
	/// Returns the total number of resources that are currently requested to be picked up from the specified source.
	/// </summary>
	public int GetRequestedPickUp(IResourceSource source, MPValueType valueType)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		return GetSourceInfo(source).RequestedPickUp?.GetCount(Ship, valueType) ?? 0;
	}

	/// <summary>
	/// Returns all active resource transfer jobs associated with the ship.
	/// </summary>
	public IEnumerable<ResourceTransferJob> GetTransferJobs(bool autoJobs = true, bool manualJobs = true, MPValueType? onlyUnfinished = null)
	{
		if (autoJobs)
		{
			for (int i = 0; i < _sinks.Count; i++)
			{
				foreach (ResourceTransferJob job in _sinks[i].AutoJobs)
				{
					if (onlyUnfinished.HasValue)
					{
						MPValueType vt = onlyUnfinished.GetValueOrDefault();
						if (job.GetFinished(vt, checkSourceValid: true))
						{
							continue;
						}
					}
					yield return job;
				}
			}
		}
		if (!manualJobs)
		{
			yield break;
		}
		foreach (ResourceTransferJob job2 in _manualTransferJobs)
		{
			if (onlyUnfinished.HasValue)
			{
				MPValueType vt2 = onlyUnfinished.GetValueOrDefault();
				if (job2.GetFinished(vt2, checkSourceValid: true))
				{
					continue;
				}
			}
			yield return job2;
		}
	}

	/// <summary>
	/// Initiates a manual resource transfer of the specified amount from the specified source to the specified sink.
	/// </summary>
	public ResourceTransferJob ManualResourceTransfer(IResourceSource source, IResourceSink sink, int amount, bool sticky, TradeType tradeType, int pricePerResource, bool autoCancel, bool confirmed, CommandID manualID)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		if (amount <= 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		SinkInfo info = GetSinkInfo(sink);
		if (confirmed)
		{
			info.CancelAutoJobsOtherThan(source.ResourceType);
		}
		ResourceTransferJob job = info.CreateOrIncreaseManualJob(Ship, source, amount, sticky, tradeType, pricePerResource, autoCancel, confirmed, manualID);
		if (confirmed)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
		return job;
	}

	/// <summary>
	/// Initiates a transfer from the specified crew's carried resources to the specified sink.
	/// </summary>
	public ResourceTransferJob CarriedResourceTransfer(CrewSoul crew, IResourceSink sink, int amount, TradeType tradeType = TradeType.None, int pricePerResource = 0)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (crew.CarriedResource.Quantity <= 0)
		{
			throw new ArgumentException("Crew is not carrying any resources.", "crew");
		}
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		if (amount < 0 || amount > crew.CarriedResource.Quantity)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		ResourceTransferJob job = ManualResourceTransfer(crew, sink, amount, sticky: false, tradeType, pricePerResource, autoCancel: false, confirmed: true, Ship.Jobs.AllocGlobalJobID());
		job.AssignCrew(crew);
		return job;
	}

	/// <summary>
	/// Removes the specified manual ResourceTransferJob from this ship.
	/// </summary>
	public void RemoveManualTransferJob(ResourceTransferJob job)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		CommandID id = job.ManualID ?? throw new ArgumentException("The specified job is not a manual job.", "job");
		if (!_manualTransferJobsByID.Remove(id))
		{
			throw new ArgumentException("The specified job was not registered with this ResourceManager.", "job");
		}
		if (job.TradeType == TradeType.PrePurchased)
		{
			int notPickedUp = job.ResourcesRequested.Confirmed - job.ResourcesInHand;
			if (notPickedUp > 0)
			{
				job.Source?.Ship?.Resources.AddPrePurchaseResources(Ship, job.ResourceType, notPickedUp, job.PricePerResource);
			}
		}
		bool wasActive = !job.IsNonActive;
		bool removed = _manualTransferJobs.Remove(job);
		Ship.Jobs.RemoveJob(job, unassignCrew: true);
		GetSinkInfo(job.Sink).UnregisterJob(job);
		if (wasActive)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
	}

	/// <summary>
	/// Returns whether there is at least one resource transfer job associated with this ship that has one or both endpoints outside the ship.
	/// </summary>
	public bool HasManualExternalTransferJobs(MPValueType valueType = MPValueType.Confirmed, bool pendingPickupOnly = false)
	{
		foreach (ResourceTransferJob job in _manualTransferJobs)
		{
			int threshold = (pendingPickupOnly ? job.ResourcesInHand : 0);
			if (job.ResourcesRequested.GetValue(valueType) > threshold && !job.GetFinished(valueType, checkSourceValid: true) && (job.Source?.Ship != Ship || job.Sink.Ship != Ship))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is at least one resource transfer job associated with this ship that is for part construction.
	/// </summary>
	public bool HasConstructionTransferJobs(MPValueType valueType = MPValueType.Confirmed, bool pendingPickupOnly = false)
	{
		foreach (ResourceTransferJob job in _manualTransferJobs)
		{
			int threshold = (pendingPickupOnly ? job.ResourcesInHand : 0);
			if (job.ResourcesRequested.GetValue(valueType) > threshold && job.Sink.IsConstructionSink && !job.GetFinished(valueType, checkSourceValid: true))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Removes all manual resource transfer jobs associated with this ship that have one or both endpoints outside the ship.
	/// </summary>
	public void ClearAllManualExternalTransferJobs()
	{
		using TempList<ResourceTransferJob> toRemove = TempList<ResourceTransferJob>.Alloc();
		foreach (ResourceTransferJob job in _manualTransferJobs)
		{
			if (job.Source?.Ship != Ship || job.Sink.Ship != Ship)
			{
				toRemove.Add(job);
			}
		}
		foreach (ResourceTransferJob job2 in toRemove)
		{
			RemoveManualTransferJob(job2);
		}
	}

	/// <summary>
	/// Removes all manual resource transfer jobs.
	/// </summary>
	public void ClearAllManualTransferJobs()
	{
		for (int i = _manualTransferJobs.Count - 1; i >= 0; i--)
		{
			RemoveManualTransferJob(_manualTransferJobs[i]);
		}
	}

	/// <summary>
	/// Returns the ResourceTransferJob with the specified ID, or null if there is no such job on this ship.
	/// </summary>
	public ResourceTransferJob? GetManualTransferJob(CommandID manualID)
	{
		_manualTransferJobsByID.TryGetValue(manualID, out ResourceTransferJob job);
		return job;
	}

	/// <summary>
	/// Registers a custom ResourceTransferJob so that it becomes managed by this ResourceManager.
	/// This will take care of adding the job to the jobs manager.
	/// </summary>
	public void RegisterCustomTransferJob(ResourceTransferJob job)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		SinkInfo sink = GetSinkInfo(job.Sink);
		sink.RegisterJob(job);
		if (job.IsManual)
		{
			_manualTransferJobs.Add(job);
			_manualTransferJobsByID.Add(job.ManualID.Value, job);
		}
		Ship.Jobs.AddJob(job);
		ManualJobAdded?.Invoke(job);
		if (!job.IsNonActive)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
	}

	/// <summary>
	/// Initiates a job to salvage the specified part, if such a job does not already exist.
	/// </summary>
	public SalvageJob SalvagePart(Part part, HashSet<ID<ResourceRules>>? autoCollectResourceTypes, bool autoCancel, bool confirmed)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (!_salvageJobsByPart.TryGetValue(part, out SalvageJob job))
		{
			job = new SalvageJob(part, autoCollectResourceTypes, autoCancel, isDeconstruction: false, new MPValue<bool>(displayed: true, confirmed));
			_salvageJobs.Add(job);
			_salvageJobsByPart.Add(part, job);
			Ship.Jobs.AddJob(job);
		}
		else if (confirmed)
		{
			Ship.Jobs.RemoveJob(job, unassignCrew: false);
			job.Enabled = new MPValue<bool>(value: true);
			job.AutoCancel = new MPValue<bool>(autoCancel);
			Ship.Jobs.AddJob(job);
		}
		else
		{
			job.Enabled = new MPValue<bool>(displayed: true, job.Enabled.Confirmed);
			job.AutoCancel = new MPValue<bool>(autoCancel, job.AutoCancel.Confirmed);
		}
		if (confirmed)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
		return job;
	}

	/// <summary>
	/// Removes the specified SalvageJob from this ship.
	/// </summary>
	public void RemoveSalvageJob(SalvageJob job)
	{
		if (job == null)
		{
			throw new ArgumentNullException("job");
		}
		if (!_salvageJobs.Remove(job) | !_salvageJobsByPart.Remove(job.SalvagePart))
		{
			throw new ArgumentException("The specified job was not registered with this ResourceManager.", "job");
		}
		bool wasActive = !job.IsNonActive;
		Ship.Jobs.RemoveJob(job, unassignCrew: true);
		if (wasActive)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
	}

	/// <summary>
	/// Removes all salvage jobs associated with this ship.
	/// </summary>
	public void ClearAllSalvageJobs()
	{
		using TempList<SalvageJob> toRemove = TempList<SalvageJob>.Alloc(_salvageJobs);
		foreach (SalvageJob job in toRemove)
		{
			RemoveSalvageJob(job);
		}
	}

	/// <summary>
	/// Returns the SalvageJob for the specified part, or null if there is no such job.
	/// </summary>
	public SalvageJob? GetSalvageJob(Part part, MPValueType valueType)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_salvageJobsByPart.TryGetValue(part, out SalvageJob job) && job.Enabled.GetValue(valueType))
		{
			return job;
		}
		return null;
	}

	/// <summary>
	/// Returns whether the specified part is being salvaged by this ship.
	/// </summary>
	public bool IsSalvaging(Part part, MPValueType valueType)
	{
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		if (_salvageJobsByPart.TryGetValue(part, out SalvageJob job) && job.Enabled.GetValue(valueType))
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether there is at least one salvage job associated with this ship.
	/// </summary>
	public bool HasSalvageJobs(MPValueType valueType)
	{
		foreach (SalvageJob job in _salvageJobs)
		{
			if (job.Enabled.GetValue(valueType) && !job.GetFinished(checkSightAndDist: false))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns all of the salvage jobs associated with this ship.
	/// </summary>
	public IEnumerable<SalvageJob> GetSalvageJobs(MPValueType valueType, bool onlyUnfinished = true)
	{
		int count = _salvageJobs.Count;
		for (int i = 0; i < count; i++)
		{
			SalvageJob job = _salvageJobs[i];
			if (job.Enabled.GetValue(valueType) && (!onlyUnfinished || !job.GetFinished(checkSightAndDist: false)))
			{
				yield return job;
			}
		}
	}

	/// <summary>
	/// Cancels all salvage and transfer jobs that are set to auto-cancel.
	/// </summary>
	public void AutoCancelJobs(bool confirmed)
	{
		if (confirmed)
		{
			foreach (SalvageJob job in GetSalvageJobs(MPValueType.Confirmed))
			{
				if (job.AutoCancel.Confirmed)
				{
					job.Cancel(confirmed: true);
				}
			}
			{
				foreach (ResourceTransferJob job2 in _manualTransferJobs)
				{
					if (job2.AutoCancel.Confirmed)
					{
						job2.Cancel();
					}
				}
				return;
			}
		}
		foreach (SalvageJob job3 in GetSalvageJobs(MPValueType.Displayed))
		{
			if (job3.AutoCancel.Displayed)
			{
				job3.Cancel(confirmed: false);
			}
		}
		foreach (ResourceTransferJob job4 in _manualTransferJobs)
		{
			if (job4.AutoCancel.Displayed)
			{
				job4.ResourcesRequested = new MPValue<int>(0, job4.ResourcesRequested.Confirmed);
			}
		}
	}

	/// <summary>
	/// Adds or subtracts the specified amount from the tracked total stored of the specified resource.
	/// </summary>
	public void UpdateStoredResourceTotal(ID<ResourceRules> resourceType, int delta)
	{
		_storedResourceTotals.AddCount(resourceType, delta);
	}

	/// <summary>
	/// Adds or subtracts the specified amount from the tracked total carried of the specified resource.
	/// </summary>
	public void UpdateCarriedResourceTotal(ID<ResourceRules> resourceType, int delta, Job? crewJob)
	{
		if (crewJob is ResourceTransferJob rtj && rtj.ResourceType == resourceType && rtj.Ship != null)
		{
			_inTransitResourceTotals.AddCount(resourceType, delta);
		}
		else
		{
			_heldResourceTotals.AddCount(resourceType, delta);
		}
	}

	/// <summary>
	/// Returns the total quantity of the specified resource existing on the ship, either in storage or actively carried by crew.
	/// </summary>
	/// <param name="resourceType"></param>
	/// <param name="includeStored">If true, resources stored in this ship's parts will be included in the returned total.</param>
	/// <param name="includeCarried">If true, resources carried by crew on this ship will be included in the returned total.</param>
	/// <param name="includeOffShipCarried">If true, resources carried by the ship's crew but not actually on the ship will be included in the returned total.</param>
	/// <param name="includeAnticipatedDeliveries">If true, any resources that are anticipated to be delivered to this ship will be added to the returned value.</param>
	/// <param name="includeAnticipatedPickups">If true, any resources that are anticipated to be picked up from this ship will be subtracted from the returned value.</param>
	public int GetResourceTotal(ID<ResourceRules> resourceType, bool includeStored = true, bool includeCarried = true, bool includeOffShipCarried = false, bool includeAnticipatedDeliveries = false, bool includeAnticipatedPickups = false, MPValueType valueType = MPValueType.Confirmed)
	{
		int total = 0;
		if (includeStored)
		{
			_storedResourceTotals.TryGetValue(resourceType, out var delta);
			total += delta;
		}
		if (includeCarried)
		{
			_heldResourceTotals.TryGetValue(resourceType, out var delta2);
			total += delta2;
			if (!includeAnticipatedDeliveries)
			{
				_inTransitResourceTotals.TryGetValue(resourceType, out delta2);
				total += delta2;
			}
		}
		if (includeOffShipCarried)
		{
			foreach (CrewSoul c in Ship.Crew.OffShipAssigned)
			{
				total += c.CarriedResource.QuantityOfType(resourceType);
			}
		}
		if (includeAnticipatedDeliveries)
		{
			_anticipatedResourceDeliveries.TryGetValue(resourceType, out var delta3);
			total += delta3.GetValue(valueType);
		}
		if (includeAnticipatedPickups)
		{
			_anticipatedResourcePickups.TryGetValue(resourceType, out var delta4);
			total -= delta4.GetValue(valueType);
		}
		return total;
	}

	/// <summary>
	/// Returns the net total number of resources of the specified type that are anticipated to be delivered to (positive) or picked up from (negative) this ship.
	/// </summary>
	public int GetResourceNetAnticipated(ID<ResourceRules> resourceType, MPValueType valueType)
	{
		_anticipatedResourceDeliveries.TryGetValue(resourceType, out var deliveries);
		_anticipatedResourcePickups.TryGetValue(resourceType, out var pickups);
		_inTransitResourceTotals.TryGetValue(resourceType, out var carried);
		return deliveries.GetValue(valueType) - pickups.GetValue(valueType) - carried;
	}

	/// <summary>
	/// Adds or subtracts the specified explicitly-typed amount from the tracked total of the specified resource capacity.
	/// </summary>
	/// <param name="resourceType">The type of resource whose total should be updated, or null to indicate number of untyped and empty flex tiles.</param>
	public void UpdateExplicitCapacityTotal(ID<ResourceRules>? resourceType, int delta)
	{
		lock (_explicitCapacityTotals)
		{
			_explicitCapacityTotals.AddCount(resourceType.GetValueOrDefault(), delta);
		}
	}

	/// <summary>
	/// Adds or subtracts the specified implicitly-typed amount from the tracked total of the specified resource capacity.
	/// </summary>
	/// <param name="resourceType">The type of resource whose total should be updated, or null to indicate number of untyped and empty flex tiles.</param>
	public void UpdateImplicitCapacityTotal(ID<ResourceRules>? resourceType, int delta)
	{
		lock (_implicitCapacityTotals)
		{
			_implicitCapacityTotals.AddCount(resourceType.GetValueOrDefault(), delta);
		}
	}

	/// <summary>
	/// Returns the total capacity of the specified resource on the ship, not counting crew carrying capacity.
	/// </summary>
	/// <param name="includeUntyped">If true, untyped and empty flex tiles will contribute to the returned total.</param>
	/// <param name="plannedDelivery">If not null, these resources will be assumed to be planned for delivery to this ship, which make take up untyped storage tiles.</param>
	public int GetCapacityTotal(ID<ResourceRules>? resourceType, bool includeImplicit = true, bool includeUntyped = true, bool applyResourceLimit = true, IDictionary<ID<ResourceRules>, int>? plannedDelivery = null, MPValueType valueType = MPValueType.Confirmed)
	{
		long total;
		if (includeImplicit)
		{
			lock (_implicitCapacityTotals)
			{
				_implicitCapacityTotals.TryGetValue(resourceType.GetValueOrDefault(), out total);
			}
		}
		else
		{
			lock (_explicitCapacityTotals)
			{
				_explicitCapacityTotals.TryGetValue(resourceType.GetValueOrDefault(), out total);
			}
		}
		if (includeUntyped && resourceType.HasValue)
		{
			int untypedTiles = GetCapacityTotal(null, includeImplicit, includeUntyped: false, applyResourceLimit: false, null, valueType);
			if (plannedDelivery != null)
			{
				foreach (KeyValuePair<ID<ResourceRules>, int> item in plannedDelivery)
				{
					item.Deconstruct(out var key, out var value);
					ID<ResourceRules> plannedType = key;
					int plannedAmount = value;
					ID<ResourceRules>? iD = resourceType;
					key = plannedType;
					if (!(iD == key))
					{
						ResourceRules rr = plannedType.GetResourceRules();
						int curResources = GetResourceTotal(plannedType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, valueType);
						int typedCapacity = GetCapacityTotal(plannedType, includeImplicit, includeUntyped: false, applyResourceLimit: true, null, valueType);
						int untypedAmount = Mathx.Max(plannedAmount + curResources - typedCapacity, 0);
						untypedTiles -= (untypedAmount + rr.MaxStackSize - 1) / rr.MaxStackSize;
					}
				}
			}
			total += Mathx.Max(untypedTiles, 0) * resourceType.Value.GetResourceRules().MaxStackSize;
		}
		if (applyResourceLimit && resourceType.HasValue)
		{
			int limit = Ship.Metadata.GetResourceLimit(resourceType.Value, valueType);
			total = Mathx.Min(total, limit);
		}
		return (int)total;
	}

	/// <summary>
	/// Returns the number of resources of the specified type that are desired by this ship.
	/// This will be the limit, if one has been set, or otherwise the designated capacity.
	/// </summary>
	public int GetDesired(ID<ResourceRules> resourceType, MPValueType valueType = MPValueType.Confirmed)
	{
		int desire = Ship.Metadata.GetResourceDesire(resourceType, valueType);
		if (desire > 0)
		{
			int capacity = GetCapacityTotal(resourceType, includeImplicit: true, includeUntyped: true, applyResourceLimit: false, null, valueType);
			return Mathx.Min(desire, capacity);
		}
		return GetCapacityTotal(resourceType, includeImplicit: false, includeUntyped: false, applyResourceLimit: false);
	}

	/// <summary>
	/// Returns the net remaining capacity for the specified type of resource.
	/// </summary>
	/// <param name="includeUntypedStorages">If true, untyped and empty flex tiles will contribute to the returned total.</param>
	/// <param name="includeStored">If true, resources stored in this ship's parts will be included in the returned total.</param>
	/// <param name="includeCarried">If true, resources carried by crew on this ship will be included in the returned total.</param>
	/// <param name="includeOffShipCarried">If true, resources carried by the ship's crew but not actually on the ship will be included in the returned total.</param>
	/// <param name="includeAnticipatedDeliveries">If true, any resources that are anticipated to be delivered to this ship will be added to the returned value.</param>
	/// <param name="includeAnticipatedPickups">If true, any resources that are anticipated to be picked up from this ship will be subtracted from the returned value.</param>
	/// <param name="plannedDelivery">If not null, these resources will be assumed to be planned for delivery to this ship, which make take up untyped storage tiles.</param>
	public int GetRemainingCapacity(ID<ResourceRules> resourceType, bool includeUntypedStorages, bool includeStored = true, bool includeCarried = true, bool includeOffShipCarried = false, bool includeAnticipatedDeliveries = false, bool includeAnticipatedPickups = false, bool applyResourceLimit = true, IDictionary<ID<ResourceRules>, int>? plannedDelivery = null, MPValueType valueType = MPValueType.Confirmed)
	{
		int current = GetResourceTotal(resourceType, includeStored, includeCarried, includeOffShipCarried, includeAnticipatedDeliveries, includeAnticipatedPickups, valueType);
		if (plannedDelivery != null)
		{
			current += plannedDelivery.GetCount(resourceType);
		}
		int capacity = GetCapacityTotal(resourceType, includeUntypedStorages, includeUntypedStorages, applyResourceLimit, plannedDelivery);
		return capacity - current;
	}

	/// <summary>
	/// Returns the net total requested transfer of resources from this to the specified ship (positive) or vice-versa (negative).
	/// </summary>
	public int GetRequestedManualTransferTo(ID<ResourceRules> resourceType, Ship toShip, MPValueType valueType = MPValueType.Confirmed)
	{
		if (toShip == null)
		{
			throw new ArgumentNullException("toShip");
		}
		int total = 0;
		foreach (ResourceTransferJob job in _manualTransferJobs)
		{
			_CountJob(job);
		}
		foreach (ResourceTransferJob job2 in toShip.Resources._manualTransferJobs)
		{
			_CountJob(job2);
		}
		return total;
		void _CountJob(ResourceTransferJob resourceTransferJob)
		{
			if (resourceTransferJob.ResourceType == resourceType)
			{
				if (resourceTransferJob.Source?.Ship == Ship && resourceTransferJob.Sink.Ship == toShip)
				{
					total += resourceTransferJob.ResourcesRequested.GetValue(valueType);
				}
				else if (resourceTransferJob.Source?.Ship == toShip && resourceTransferJob.Sink.Ship == Ship)
				{
					total -= resourceTransferJob.ResourcesRequested.GetValue(valueType);
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all resource sources with at least one of the specified resource type on the ship.
	/// </summary>
	public void GetAllAvailableResourceSources(ID<ResourceRules> resourceType, MPValueType valueType, List<(IResourceSource Source, int AnticipatedResources)> sources, bool includeAnticipatedPickups, Ship? perspectiveShip = null, bool sortBestFirst = false)
	{
		if (sources == null)
		{
			throw new ArgumentNullException("sources");
		}
		foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(Ship))
		{
			if (storage.ResourceType == resourceType && !(storage is TypedResourceGrid))
			{
				_TryAddSource(storage);
			}
		}
		foreach (TypedResourceGrid grid in TypedResourceGrid.GetAllOnShip(Ship))
		{
			if (!(grid.ResourceType == resourceType))
			{
				continue;
			}
			foreach (TypedResourceGrid.ResourceTile tile in grid)
			{
				_TryAddSource(tile);
			}
		}
		foreach (FlexResourceGrid grid2 in FlexResourceGrid.GetAllOnShip(Ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile2 in grid2)
			{
				_TryAddSource(tile2);
			}
		}
		if (sortBestFirst)
		{
			sources.Sort(CompareSourcesForTaking);
		}
		void _TryAddSource(IResourceSource source)
		{
			if (source.ResourceType == resourceType && source.IsValidManualResourceSource)
			{
				int anticipatedPickUp = (includeAnticipatedPickups ? (perspectiveShip ?? Ship).Resources.GetAnticipatedPickUp(source, valueType) : 0);
				int anticipatedResources = source.Resources - anticipatedPickUp;
				if (anticipatedResources > 0)
				{
					sources.Add((source, anticipatedResources));
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all resource sinks that can hold at least one additional resource of the specified type on the ship.
	/// </summary>
	public void GetAllAvailableResourceSinks(ID<ResourceRules> resourceType, MPValueType valueType, ICollection<(IResourceSink Sink, int AnticipatedCapacity)> sinks, bool includeAnticipatedDeliveries, bool excludeDeconstructionQueued = false, bool ignoreAllowManualReceiveToggles = true, Ship? perspectiveShip = null, bool excludeConstructionSinks = false)
	{
		if (sinks == null)
		{
			throw new ArgumentNullException("sinks");
		}
		if (!excludeConstructionSinks)
		{
			ConstructionManager cm = Ship.OptionalConstructionManager;
			if (cm != null)
			{
				using TempList<IResourceSink> constructionSinks = TempList<IResourceSink>.Alloc();
				cm.GetAllConstructionSinks(resourceType, constructionSinks);
				foreach (IResourceSink sink in constructionSinks)
				{
					_TryAddSink(sink);
				}
			}
		}
		foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(Ship))
		{
			if (storage.ResourceType == resourceType && !(storage is TypedResourceGrid))
			{
				_TryAddSink(storage);
			}
		}
		foreach (TypedResourceGrid grid in TypedResourceGrid.GetAllOnShip(Ship))
		{
			if (!(grid.ResourceType == resourceType))
			{
				continue;
			}
			foreach (TypedResourceGrid.ResourceTile tile in grid)
			{
				_TryAddSink(tile);
			}
		}
		foreach (FlexResourceGrid grid2 in FlexResourceGrid.GetAllOnShip(Ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile2 in grid2)
			{
				_TryAddSink(tile2);
			}
		}
		void _TryAddSink(IResourceSink resourceSink)
		{
			ID<ResourceRules>? receivableType = (ignoreAllowManualReceiveToggles ? new ID<ResourceRules>?(resourceSink.GetResourceType(valueType)) : resourceSink.GetManualReceivableResourceType(valueType));
			if (receivableType == (ID<ResourceRules>?)resourceType || receivableType == default(ID<ResourceRules>))
			{
				if (excludeDeconstructionQueued)
				{
					Part sinkPart = resourceSink.Part;
					if (sinkPart != null)
					{
						ConstructionManager? optionalConstructionManager = Ship.OptionalConstructionManager;
						if (optionalConstructionManager != null && optionalConstructionManager.IsDeconstructionQueued(sinkPart, includeUnderlying: true))
						{
							return;
						}
					}
				}
				int anticipatedDelivery = (includeAnticipatedDeliveries ? (perspectiveShip ?? Ship).Resources.GetAnticipatedDelivery(resourceSink, valueType) : 0);
				int anticipatedCapacity = resourceSink.GetRemainingCapacity(resourceType, allowPreferredTypeMismatch: false) - anticipatedDelivery;
				if (anticipatedCapacity > 0)
				{
					sinks.Add((resourceSink, anticipatedCapacity));
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all resource sources reachable from the specified ship that have at least one of the specified type of resource.
	/// The sources will be sorted in approximate closest-first order.
	/// </summary>
	public void SearchAllAvailableResourceSources(Ship sinkShip, ID<ResourceRules> resourceType, MPValueType valueType, ICollection<(IResourceSource Source, int AnticipatedResources, float Distance)> sources, Ship? perspectiveShip = null)
	{
		if (sinkShip == null)
		{
			throw new ArgumentNullException("sinkShip");
		}
		foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(Ship))
		{
			if (!(storage is TypedResourceGrid))
			{
				_TryAddSource(storage);
			}
		}
		foreach (TypedResourceGrid grid in TypedResourceGrid.GetAllOnShip(Ship))
		{
			foreach (TypedResourceGrid.ResourceTile tile in grid)
			{
				_TryAddSource(tile);
			}
		}
		foreach (FlexResourceGrid grid2 in FlexResourceGrid.GetAllOnShip(Ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile2 in grid2)
			{
				_TryAddSource(tile2);
			}
		}
		void _TryAddSource(IResourceSource source)
		{
			if (source.ResourceType == resourceType && source.IsValidManualResourceSource && (source.AllowExternalPickup || Airlock.HasContiguousWith(source.Part)))
			{
				int anticipatedPickUp = (perspectiveShip ?? Ship).Resources.GetAnticipatedPickUp(source, valueType);
				int anticipatedResources = source.Resources - anticipatedPickUp;
				if (anticipatedResources > 0)
				{
					float dist = Ship.DetTransformPointToWorld(source.Center).DistanceTo(sinkShip.DetWorldCenter);
					sources.Add((source, anticipatedResources, dist));
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all resource sinks reachable from the specified ship that can hold at least one of the specified type of resource.
	/// The sinks will be sorted in approximate closest-first order.
	/// </summary>
	public void SearchAllAvailableResourceSinks(Ship sourceShip, ID<ResourceRules> resourceType, MPValueType valueType, ICollection<(IResourceSink Sink, int AnticipatedCapacity, float Distance)> sinks, Ship? perspectiveShip = null)
	{
		if (sourceShip == null)
		{
			throw new ArgumentNullException("sourceShip");
		}
		foreach (BaseResourceStorage storage in BaseResourceStorage.GetAllSuppliersOnShip(Ship))
		{
			if (storage is TypedResourceGrid grid)
			{
				foreach (TypedResourceGrid.ResourceTile tile in grid)
				{
					_TryAddSink(tile);
				}
			}
			else
			{
				_TryAddSink(storage);
			}
		}
		foreach (TypedResourceGrid grid2 in TypedResourceGrid.GetAllOnShip(Ship))
		{
			foreach (TypedResourceGrid.ResourceTile tile2 in grid2)
			{
				_TryAddSink(tile2);
			}
		}
		foreach (FlexResourceGrid grid3 in FlexResourceGrid.GetAllOnShip(Ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile3 in grid3)
			{
				_TryAddSink(tile3);
			}
		}
		void _TryAddSink(IResourceSink sink)
		{
			ID<ResourceRules>? receivableType = sink.GetManualReceivableResourceType(valueType);
			if ((receivableType == (ID<ResourceRules>?)resourceType || receivableType == default(ID<ResourceRules>)) && (sink.AllowExternalDelivery || Airlock.HasContiguousWith(sink.Part)))
			{
				int anticipatedDelivery = (perspectiveShip ?? Ship).Resources.GetAnticipatedDelivery(sink, valueType);
				int anticipatedCapacity = sink.GetRemainingCapacity(resourceType, allowPreferredTypeMismatch: false) - anticipatedDelivery;
				if (anticipatedCapacity > 0)
				{
					float dist = Ship.DetTransformPointToWorld(sink.Center).DistanceTo(sourceShip.DetWorldCenter);
					sinks.Add((sink, anticipatedCapacity, dist));
				}
			}
		}
	}

	/// <summary>
	/// Returns the resource sink that is the best one to receive resources from the specified source, or null if there are none.
	/// </summary>
	public IResourceSink? GetBestReceivingSink(IResourceSource source, int quantity, MPValueType valueType, out int bestCapacity, bool allowDifferentShips = true, bool allowAirlockTraversal = true, bool excludeDeconstructionQueued = false, bool ignoreAllowManualReceiveToggles = true)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		using TempList<(IResourceSink, int)> sinks = TempList<(IResourceSink, int)>.Alloc();
		GetAllAvailableResourceSinks(source.ResourceType, valueType, sinks, includeAnticipatedDeliveries: true, excludeDeconstructionQueued, ignoreAllowManualReceiveToggles);
		return GetBestReceivingSink(source, quantity, valueType, out bestCapacity, sinks, allowDifferentShips, allowAirlockTraversal);
	}

	/// <summary>
	/// Returns the resource sink that is the best one to receive resources from the specified source, or null if there are none.
	/// </summary>
	public IResourceSink? GetBestReceivingSink(IResourceSource source, int quantity, MPValueType valueType, out int bestCapacity, List<(IResourceSink Sink, int AnticipatedCapacity)> availableSinks, bool allowDifferentShips = true, bool allowAirlockTraversal = true)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		int bestIndex = -1;
		for (int i = availableSinks.Count - 1; i >= 0; i--)
		{
			(IResourceSink, int) s = availableSinks[i];
			if (source.IsSinkReachable(s.Item1, allowDifferentShips, allowAirlockTraversal))
			{
				bool externalDelivery = source.Ship != Ship;
				if (bestIndex < 0 || ComparesSinksForReceiving(s, availableSinks[bestIndex], quantity, externalDelivery) < 0)
				{
					bestIndex = i;
				}
			}
		}
		if (bestIndex >= 0)
		{
			IResourceSink bestSink = availableSinks[bestIndex].Sink;
			bestCapacity = availableSinks[bestIndex].AnticipatedCapacity;
			int remainingCapacity = bestCapacity - quantity;
			if (remainingCapacity <= 0)
			{
				availableSinks.RemoveAt(bestIndex);
			}
			else
			{
				availableSinks[bestIndex] = (bestSink, remainingCapacity);
			}
			return bestSink;
		}
		bestCapacity = 0;
		return null;
	}

	/// <summary>
	/// Returns the construction resource sink that is the best one to receive resources from the specified source, or null if there are none.
	/// </summary>
	public IResourceSink? GetBestConstructionSink(IResourceSource source, int quantity, MPValueType valueType, out int bestCapacity)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		using TempList<IResourceSink> sinks = TempList<IResourceSink>.Alloc();
		Ship.ConstructionManager.GetAllConstructionSinks(source.ResourceType, sinks);
		IResourceSink best = null;
		bestCapacity = 0;
		foreach (IResourceSink sink in sinks)
		{
			int anticipatedDelivery = Ship.Resources.GetAnticipatedDelivery(sink, valueType);
			int anticipatedCapacity = sink.GetRemainingCapacity(source.ResourceType, allowPreferredTypeMismatch: false) - anticipatedDelivery;
			if (anticipatedCapacity > 0 && source.IsSinkReachable(sink, allowDifferentShips: true, allowAirlockTraversal: true))
			{
				bool externalDelivery = source.Ship != Ship;
				if (best == null || ComparesSinksForReceiving((Sink: sink, Capacity: anticipatedCapacity), (Sink: best, Capacity: bestCapacity), quantity, externalDelivery) < 0)
				{
					best = sink;
					bestCapacity = anticipatedCapacity;
				}
			}
		}
		return best;
	}

	/// <summary>
	/// Returns the resource sink that is the best one to receive the specified resources, or null if there are none.
	/// </summary>
	public IResourceSink? GetBestReceivingSink(ID<ResourceRules> resourceType, int quantity, MPValueType valueType, out int bestCapacity, bool includeAnticipatedDeliveries, bool externalDelivery, bool excludeDeconstructionQueued = false, bool ignoreAllowManualReceiveToggles = true, bool excludeConstructionSinks = false)
	{
		using TempList<(IResourceSink, int)> sinks = TempList<(IResourceSink, int)>.Alloc();
		GetAllAvailableResourceSinks(resourceType, valueType, sinks, includeAnticipatedDeliveries, excludeDeconstructionQueued, ignoreAllowManualReceiveToggles, null, excludeConstructionSinks);
		(IResourceSink, int) best = default;
		foreach (var s in sinks)
		{
			if (best.Item1 == null || ComparesSinksForReceiving(s, best, quantity, externalDelivery) < 0)
			{
				best = s;
			}
		}
		bestCapacity = best.Item2;
		return best.Item1;
	}

	/// <summary>
	/// Returns the resource source that is the best one to send the specified resource, or null if there are none.
	/// </summary>
	public IResourceSource? GetBestSendingSource(ID<ResourceRules> resourceType, MPValueType valueType, out int bestResources)
	{
		using TempList<(IResourceSource, int)> sources = TempList<(IResourceSource, int)>.Alloc();
		GetAllAvailableResourceSources(resourceType, valueType, sources, includeAnticipatedPickups: true);
		(IResourceSource, int) best = default;
		foreach (var s in sources)
		{
			if (best.Item1 == null || CompareSourcesForTaking(s, best) < 0)
			{
				best = s;
			}
		}
		bestResources = best.Item2;
		return best.Item1;
	}

	/// <summary>
	/// Returns whether this ship has capacity for the specified resource nugget.
	/// </summary>
	public bool HasCapacityFor(Nugget nugget, MPValueType valueType, bool allowPartial, bool applyResourceLimit = true)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		int requiredCapacity = (allowPartial ? 1 : Mathx.Max(nugget.Quantity - GetAnticipatedPickUp(nugget, valueType), 1));
		return GetRemainingCapacity(nugget.ResourceType, includeUntypedStorages: true, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true, includeAnticipatedPickups: false, applyResourceLimit, null, valueType) >= requiredCapacity;
	}

	/// <summary>
	/// Returns the total amount of the specified resource type that can be used to construct this ship.
	/// </summary>
	public int GetUsableConstructionResourceTotal(ID<ResourceRules> resourceType, bool includeAnticipated, MPValueType valueType = MPValueType.Confirmed)
	{
		int total = 0;
		if (includeAnticipated)
		{
			ConstructionManager cm = Ship.OptionalConstructionManager;
			if (cm != null)
			{
				total += cm.GetAnticipatedResourceDelta(resourceType);
			}
		}
		Circle search = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		if (Sim.Mode.DontUsePlayerNuggetsForConstruction(Ship))
		{
			total = ((!includeAnticipated) ? (total + Sim.Nuggets.DetCountIntersectingWith(resourceType, search, (Nugget n) => ((n.Flags & NuggetFlags.BelongsToPlayer) == 0 && n.IsWithinSightOfTeam(Ship.Metadata.Team)) ? n.Quantity : 0)) : (total + Sim.Nuggets.DetCountIntersectingWith(resourceType, search, (Nugget n) => ((n.Flags & NuggetFlags.BelongsToPlayer) == 0 && n.IsWithinSightOfTeam(Ship.Metadata.Team)) ? (n.Quantity - GetAnticipatedPickUp(n, valueType)) : 0)));
		}
		else
		{
			total = ((!includeAnticipated) ? (total + Sim.Nuggets.DetCountIntersectingWith(resourceType, search, (Nugget n) => n.IsWithinSightOfTeam(Ship.Metadata.Team) ? n.Quantity : 0)) : (total + Sim.Nuggets.DetCountIntersectingWith(resourceType, search, (Nugget n) => n.IsWithinSightOfTeam(Ship.Metadata.Team) ? (n.Quantity - GetAnticipatedPickUp(n, valueType)) : 0)));
		}
		using TempList<Ship> sourceShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetUsableConstructionResourceShips(sourceShips);
		foreach (Ship ship in sourceShips)
		{
			total += ship.Resources.GetResourceTotal(resourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipated, includeAnticipated, valueType);
		}
		if (!includeAnticipated)
		{
			using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
			GetUsableConstructionResourceCrew(resourceType, crew, sourceShips, nearestFirst: false);
			foreach (CrewSoul c in crew)
			{
				int amount = c.CarriedResource.QuantityOfType(resourceType);
				total += amount;
			}
		}
		if (includeAnticipated)
		{
			using TempList<Ship> buyableShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			GetBuyableConstructionResourceShips(buyableShips);
			foreach (Ship ship2 in buyableShips)
			{
				total += ship2.Resources._prePurchaseHandler.GetPrePurchasedQuantity(Ship, resourceType);
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the total capacity of the specified resource type that can be used to construct this ship.
	/// </summary>
	public int GetUsableConstructionResourceCapacity(ID<ResourceRules> resourceType)
	{
		int total = 0;
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetUsableConstructionResourceShips(ships);
		foreach (Ship ship in ships)
		{
			total += ship.Resources.GetCapacityTotal(resourceType);
		}
		return total;
	}

	/// <summary>
	/// Returns total amount of the specified resource type that are available for purchase by this ship from nearby ships.
	/// </summary>
	public int GetBuyableConstructionResourcesTotal(ID<ResourceRules> resourceType, MPValueType valueType = MPValueType.Confirmed)
	{
		int total = 0;
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(ships, resourceType);
		foreach (Ship sourceShip in ships)
		{
			total += sourceShip.Resources.GetBuyableConstructionResources(resourceType, valueType);
		}
		return total;
	}

	/// <summary>
	/// Fills the specified list with total amounts of the specified resource type that are available for purchase by this ship at each price.
	/// The list will be ordered from cheapest to most expensive.
	/// </summary>
	public void GetBuyableConstructionResourceTotals(ID<ResourceRules> resourceType, CostedQuantities collection, MPValueType valueType = MPValueType.Confirmed)
	{
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(ships, resourceType);
		foreach (Ship sourceShip in ships)
		{
			int available = sourceShip.Resources.GetBuyableConstructionResources(resourceType, valueType);
			if (available > 0)
			{
				int price = Sim.Mode.GetResourceBuyCost(resourceType, sourceShip.Metadata.PlayerIndex);
				collection.Add(available, price);
			}
		}
	}

	/// <summary>
	/// Returns the number of construction resources of the specified type that can be bought from this ship.
	/// </summary>
	public int GetBuyableConstructionResources(ID<ResourceRules> resourceType, MPValueType valueType = MPValueType.Confirmed)
	{
		int net = GetResourceTotal(resourceType, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: true, valueType);
		return Mathx.Max(net, 0);
	}

	/// <summary>
	/// Fills the specified collection with all of the construction resources that are currently usable by this ship.
	/// </summary>
	public void GetUsableConstructionResources(Dictionary<ID<ResourceRules>, int> resources, bool includeAnticipated, MPValueType valueType = MPValueType.Confirmed)
	{
		if (resources == null)
		{
			throw new ArgumentNullException("resources");
		}
		if (includeAnticipated)
		{
			ConstructionManager cm = Ship.OptionalConstructionManager;
			if (cm != null)
			{
				foreach (ID<ResourceRules> resourceType in Ship.Rules.ConstructionResources)
				{
					resources.AddCount(resourceType, cm.GetAnticipatedResourceDelta(resourceType));
				}
			}
		}
		Circle search = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		bool dontUsePlayerNuggets = Sim.Mode.DontUsePlayerNuggetsForConstruction(Ship);
		foreach (ID<ResourceRules> type in Ship.Rules.ConstructionResources)
		{
			int count;
			if (dontUsePlayerNuggets)
			{
				count = ((!includeAnticipated) ? Sim.Nuggets.DetCountIntersectingWith(type, search, (Nugget n) => ((n.Flags & NuggetFlags.BelongsToPlayer) == 0 && n.IsWithinSightOfTeam(Ship.Metadata.Team)) ? n.Quantity : 0) : Sim.Nuggets.DetCountIntersectingWith(type, search, (Nugget n) => ((n.Flags & NuggetFlags.BelongsToPlayer) == 0 && n.IsWithinSightOfTeam(Ship.Metadata.Team)) ? (n.Quantity - GetAnticipatedPickUp(n, valueType)) : 0));
			}
			else
			{
				count = ((!includeAnticipated) ? Sim.Nuggets.DetCountIntersectingWith(type, search, (Nugget n) => n.IsWithinSightOfTeam(Ship.Metadata.Team) ? n.Quantity : 0) : Sim.Nuggets.DetCountIntersectingWith(type, search, (Nugget n) => n.IsWithinSightOfTeam(Ship.Metadata.Team) ? (n.Quantity - GetAnticipatedPickUp(n, valueType)) : 0));
			}
			resources.AddCount(type, count);
		}
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetUsableConstructionResourceShips(ships);
		foreach (Ship ship in ships)
		{
			foreach (ID<ResourceRules> resourceType2 in Ship.Rules.ConstructionResources)
			{
				int count2 = ship.Resources.GetResourceTotal(resourceType2, includeStored: true, includeCarried: false, includeOffShipCarried: false, includeAnticipated, includeAnticipated, valueType);
				resources.AddCount(resourceType2, count2);
			}
		}
		if (!includeAnticipated)
		{
			using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
			GetUsableConstructionResourceCrew(crew, ships, nearestFirst: false);
			foreach (CrewSoul c in crew)
			{
				resources.AddCount(c.CarriedResource.Type, c.CarriedResource.Quantity);
			}
		}
		if (!includeAnticipated)
		{
			return;
		}
		using TempList<Ship> buyableShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(buyableShips);
		foreach (Ship ship2 in buyableShips)
		{
			if (!ship2.Resources._prePurchaseHandler.TryGetPrePurchases(Ship, out IReadOnlyCostedResourceMap purchaseMap))
			{
				continue;
			}
			foreach (var (type2, purchases) in purchaseMap)
			{
				resources.AddCount(type2, purchases.GetTotalQuantity());
			}
		}
	}

	/// <summary>
	/// Fills the specified collection with all of the construction resources that are currently buyable by this ship.
	/// </summary>
	public void GetBuyableConstructionResources(Dictionary<ID<ResourceRules>, CostedQuantities> resources, MPValueType valueType = MPValueType.Confirmed)
	{
		if (resources == null)
		{
			throw new ArgumentNullException("resources");
		}
		foreach (ID<ResourceRules> resourceType in Ship.Rules.ConstructionResources)
		{
			CostedQuantities list = CostedQuantities.Alloc();
			GetBuyableConstructionResourceTotals(resourceType, list, valueType);
			if (list.Count > 0)
			{
				resources.Add(resourceType, list);
			}
			else
			{
				list.Dispose();
			}
		}
	}

	/// <summary>
	/// Pre-purchases the specified amount of resources at the specified price for the specified ship.
	/// Does not actually modify the player's money, but merely marks those resources as already purchased.
	/// </summary>
	public void AddPrePurchaseResources(Ship purchaser, ID<ResourceRules> resourceType, int amount, int price)
	{
		_prePurchaseHandler.AddPrePurchase(purchaser, resourceType, amount, price);
	}

	/// <summary>
	/// Pre-purchases the specified number of construction resources from nearby ships for use by this ship.
	/// </summary>
	public int PrePurchaseBuyableResources(ID<ResourceRules> resourceType, int amount, out int totalCost)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			totalCost = 0;
			return 0;
		}
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(ships, resourceType);
		int totalBought = 0;
		totalCost = 0;
		foreach (Ship sourceShip in ships)
		{
			int available = sourceShip.Resources.GetBuyableConstructionResources(resourceType);
			int toBuy = Mathx.Min(amount, available);
			int price = Sim.Mode.GetResourceBuyCost(resourceType, sourceShip.Metadata.PlayerIndex);
			sourceShip.Resources.AddPrePurchaseResources(Ship, resourceType, toBuy, price);
			totalCost += toBuy * price;
			totalBought += toBuy;
			amount -= toBuy;
			if (amount <= 0)
			{
				break;
			}
		}
		return totalBought;
	}

	/// <summary>
	/// Cancels the specified number of resources of the specified type that were pre-purchased by this ship or are en-route and thus still refundable.
	/// If multiple purchases were made at different prices, prioritizes canceling the most expensive ones first.
	/// </summary>
	/// <returns>The number of purchased resources actually canceled and their instantly refundable value, not including any in-flight resources, which will be refunded upon delivery back to this ship.</returns>
	public CostedQuantityTotal CancelRefundableResources(ID<ResourceRules> resourceType, int amount)
	{
		if (amount == 0)
		{
			return default;
		}
		using TempList<(object, int, int)> cancelables = TempList<(object, int, int)>.Alloc();
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(ships, resourceType);
		foreach (Ship sourceShip in ships)
		{
			if (!sourceShip.Resources._prePurchaseHandler.TryGetPrePurchases(Ship, resourceType, out IReadOnlyCostedQuantities purchases))
			{
				continue;
			}
			foreach (var (quantity, price) in purchases)
			{
				cancelables.Add((sourceShip, quantity, price));
			}
		}
		foreach (ResourceTransferJob rtj in _manualTransferJobs)
		{
			TradeType tradeType = rtj.TradeType;
			if ((uint)(tradeType - 6) <= 1u)
			{
				int requested = rtj.ResourcesRequested.GetValue(MPValueType.Confirmed);
				if (requested > 0)
				{
					cancelables.Add((rtj, rtj.ResourcesRequested.Confirmed, rtj.PricePerResource));
				}
			}
		}
		CostedQuantityTotal totalCanceled = default;
		foreach (var item in cancelables.OrderBy(((object Source, int Quantity, int Price) c) => -c.Price))
		{
			object source = item.Item1;
			int quantity2 = item.Item2;
			int toCancel = Mathx.Min(amount, quantity2);
			CostedQuantityTotal costedQuantityTotal;
			if (!(source is Ship sourceShip2))
			{
				if (!(source is ResourceTransferJob rtj2))
				{
					throw new ArgumentOutOfRangeException();
				}
				costedQuantityTotal = rtj2.Cancel(toCancel, returnPrePurchased: false);
			}
			else
			{
				costedQuantityTotal = sourceShip2.Resources._prePurchaseHandler.RemovePrePurchases(Ship, resourceType, toCancel);
			}
			CostedQuantityTotal canceled = costedQuantityTotal;
			amount -= canceled.Quantity;
			totalCanceled += canceled;
			if (amount <= 0)
			{
				break;
			}
		}
		return totalCanceled;
	}

	/// <summary>
	/// Fills the specified collection with all of the construction resources that have been pre-purchased by this ship or are en-route and thus are refundable.
	/// </summary>
	public void GetRefundableConstructionResources(Dictionary<ID<ResourceRules>, CostedQuantities> resources, MPValueType valueType = MPValueType.Confirmed)
	{
		if (resources == null)
		{
			throw new ArgumentNullException("resources");
		}
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(ships);
		foreach (Ship sourceShip in ships)
		{
			if (!sourceShip.Resources._prePurchaseHandler.TryGetPrePurchases(Ship, out IReadOnlyCostedResourceMap purchaseMap))
			{
				continue;
			}
			foreach (var (resourceType, fromList) in purchaseMap)
			{
				if (!resources.TryGetValue(resourceType, out CostedQuantities toList))
				{
					resources.Add(resourceType, toList = CostedQuantities.Alloc());
				}
				toList.Add(fromList);
			}
		}
		foreach (ResourceTransferJob rtj in _manualTransferJobs)
		{
			TradeType tradeType = rtj.TradeType;
			if ((uint)(tradeType - 6) > 1u)
			{
				continue;
			}
			int requested = rtj.ResourcesRequested.GetValue(valueType);
			if (requested > 0)
			{
				if (!resources.TryGetValue(rtj.ResourceType, out CostedQuantities toList2))
				{
					resources.Add(rtj.ResourceType, toList2 = CostedQuantities.Alloc());
				}
				toList2.Add(requested, rtj.PricePerResource);
			}
		}
	}

	/// <summary>
	/// Returns the number of construction resources of the specified type that have been pre-purchased by this ship or are en-route and thus are refundable.
	/// </summary>
	public int GetRefundableConstructionResources(ID<ResourceRules> resourceType, MPValueType valueType = MPValueType.Confirmed)
	{
		int total = 0;
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(ships);
		foreach (Ship sourceShip in ships)
		{
			total += sourceShip.Resources._prePurchaseHandler.GetPrePurchasedQuantity(Ship, resourceType);
		}
		foreach (ResourceTransferJob rtj in _manualTransferJobs)
		{
			TradeType tradeType = rtj.TradeType;
			bool flag = (uint)(tradeType - 6) <= 1u;
			if (flag && rtj.ResourceType == resourceType)
			{
				total += rtj.ResourcesRequested.GetValue(valueType);
			}
		}
		return total;
	}

	/// <summary>
	/// Spends the specified amount of the specified type of construction resources.
	/// An exception will be thrown if there aren't enough resources on the ship.
	/// </summary>
	public void SpendConstructionResources(ID<ResourceRules> resourceType, int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			return;
		}
		using TempList<Nugget> nuggets = TempList<Nugget>.Alloc();
		GetUsableConstructionResourceNuggets(resourceType, nuggets, nearestFirst: true);
		foreach (Nugget n in nuggets)
		{
			amount -= ((IResourceSource)n).SubtractResources(Mathx.Min(amount, n.Quantity));
			if (amount <= 0)
			{
				return;
			}
		}
		using TempList<Ship> sourceShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetUsableConstructionResourceShips(sourceShips);
		foreach (Ship ship in sourceShips)
		{
			using TempList<(IResourceSource, int)> sources = TempList<(IResourceSource, int)>.Alloc();
			ship.Resources.GetAllAvailableResourceSources(resourceType, MPValueType.Confirmed, sources, includeAnticipatedPickups: false);
			sources.Sort(CompareSourcesForTaking);
			for (int i = 0; i < sources.Count; i++)
			{
				(IResourceSource, int) tuple = sources[i];
				IResourceSource source = tuple.Item1;
				int anticipated = tuple.Item2;
				amount -= source.SubtractResources(Mathx.Min(amount, anticipated));
				if (amount <= 0)
				{
					return;
				}
			}
		}
		using TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc();
		GetUsableConstructionResourceCrew(resourceType, crew, sourceShips, nearestFirst: true);
		foreach (CrewSoul c in crew)
		{
			int carried = c.CarriedResource.QuantityOfType(resourceType);
			ResourceTransferJob job = c.Job as ResourceTransferJob;
			job?.UnassignCrew(c);
			int toUse = Mathx.Min(carried, amount);
			c.CarriedResource = c.CarriedResource.SubtractQuantity(toUse);
			if (c.CarriedResource.Quantity > 0)
			{
				job?.AssignCrew(c);
			}
			amount -= toUse;
			if (amount <= 0)
			{
				return;
			}
		}
		using TempList<Ship> buyableShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
		GetBuyableConstructionResourceShips(buyableShips, resourceType);
		foreach (Ship ship2 in buyableShips)
		{
			if (!ship2.Resources._prePurchaseHandler.TryGetPrePurchases(Ship, resourceType, out IReadOnlyCostedQuantities purchases))
			{
				continue;
			}
			using TempList<(IResourceSource, int)> sources2 = TempList<(IResourceSource, int)>.Alloc();
			ship2.Resources.GetAllAvailableResourceSources(resourceType, MPValueType.Confirmed, sources2, includeAnticipatedPickups: true);
			sources2.Sort(CompareSourcesForTaking);
			int remaining = purchases.GetTotalQuantity();
			for (int j = 0; j < sources2.Count; j++)
			{
				if (remaining <= 0)
				{
					break;
				}
				(IResourceSource, int) tuple2 = sources2[j];
				IResourceSource source2 = tuple2.Item1;
				int anticipated2 = tuple2.Item2;
				int used = source2.SubtractResources(Mathx.Min(Mathx.Min(amount, remaining), anticipated2));
				amount -= used;
				remaining -= used;
				if (amount <= 0)
				{
					return;
				}
			}
		}
		throw new InvalidOperationException("Tried to spend more resources than we had.");
	}

	/// <summary>
	/// Transfers the specified amount of construction resources to the specified sink.
	/// </summary>
	public void TransferConstructionResourcesTo(ID<ResourceRules> resourceType, int amount, IResourceSink sink)
	{
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			return;
		}
		using (TempList<Ship> usableShips = TempList<Cosmoteer.Ships.Ship>.Alloc())
		{
			GetUsableConstructionResourceShips(usableShips);
			using (TempList<CrewSoul> crew = TempList<CrewSoul>.Alloc())
			{
				GetUsableConstructionResourceCrew(resourceType, crew, usableShips, nearestFirst: true);
				foreach (CrewSoul c in crew)
				{
					if (c.Job is ResourceTransferJob resourceTransferJob)
					{
						IResourceSink sink2 = resourceTransferJob.Sink;
						if (sink2 != null && sink2.IsConstructionSink)
						{
							continue;
						}
					}
					int carried = c.CarriedResource.QuantityOfType(resourceType);
					c.Job?.UnassignCrew(c);
					int toUse = Mathx.Min(carried, amount);
					CarriedResourceTransfer(c, sink, toUse);
					amount -= toUse;
					if (amount <= 0)
					{
						return;
					}
				}
			}
			ConstructionManager cm = Ship.OptionalConstructionManager;
			if (cm != null)
			{
				for (int i = 0; i < cm.DeconstructionNuggets.Count; i++)
				{
					Nugget n = cm.DeconstructionNuggets[i];
					if (n.ResourceType != resourceType || n.Sim != Sim || !n.IsWithinSightOfTeam(Ship.Metadata.Team))
					{
						continue;
					}
					GetAnticipatedConstructionPickups(n, out var anticipatedConstruction, out var anticipatedNonConstruction);
					int usable = n.Quantity - anticipatedConstruction;
					if (usable > 0)
					{
						int amountToUse = Mathx.Min(usable, amount);
						int usableWithoutCanceling = usable - anticipatedNonConstruction;
						int toCancel = amountToUse - usableWithoutCanceling;
						_CancelNonConstructionTransfers(n, toCancel);
						ManualResourceTransfer(n, sink, amountToUse, sticky: false, TradeType.None, 0, autoCancel: false, confirmed: true, Ship.Jobs.AllocGlobalJobID());
						amount -= amountToUse;
						if (amount <= 0)
						{
							return;
						}
					}
				}
			}
			using (TempList<(IResourceSource, int)> sources = TempList<(IResourceSource, int)>.Alloc())
			{
				foreach (Ship sourceShip in usableShips)
				{
					sourceShip.Resources.GetAllAvailableResourceSources(resourceType, MPValueType.Confirmed, sources, includeAnticipatedPickups: true);
					sources.Sort(CompareSourcesForTaking);
					for (int j = 0; j < sources.Count; j++)
					{
						var (source, anticipated) = sources[j];
						if (source.AllowExternalPickup || source.IsSinkReachable(sink, allowDifferentShips: true, allowAirlockTraversal: true))
						{
							int amountToUse2 = Mathx.Min(amount, anticipated);
							ManualResourceTransfer(source, sink, amountToUse2, sticky: false, TradeType.None, 0, autoCancel: false, confirmed: true, Ship.Jobs.AllocGlobalJobID());
							amount -= amountToUse2;
							if (amount <= 0)
							{
								return;
							}
						}
					}
					sources.Clear();
				}
			}
			using (TempList<Nugget> nuggets = TempList<Nugget>.Alloc())
			{
				GetUsableConstructionResourceNuggets(resourceType, nuggets, nearestFirst: true);
				foreach (Nugget n2 in nuggets)
				{
					GetAnticipatedConstructionPickups(n2, out var anticipatedConstruction2, out var anticipatedNonConstruction2);
					int usable2 = n2.Quantity - anticipatedConstruction2;
					if (usable2 > 0)
					{
						int amountToUse3 = Mathx.Min(usable2, amount);
						int usableWithoutCanceling2 = usable2 - anticipatedNonConstruction2;
						int toCancel2 = amountToUse3 - usableWithoutCanceling2;
						_CancelNonConstructionTransfers(n2, toCancel2);
						ManualResourceTransfer(n2, sink, amountToUse3, sticky: false, TradeType.None, 0, autoCancel: false, confirmed: true, Ship.Jobs.AllocGlobalJobID());
						amount -= amountToUse3;
						if (amount <= 0)
						{
							return;
						}
					}
				}
			}
			using TempList<(object, int, int)> bundles = TempList<(object, int, int)>.Alloc();
			foreach (ResourceTransferJob rtj in _manualTransferJobs)
			{
				bool flag = rtj.ResourceType == resourceType;
				bool flag2 = flag;
				if (flag2)
				{
					TradeType tradeType = rtj.TradeType;
					bool flag3 = ((tradeType == TradeType.SellBack || tradeType == TradeType.PrePurchasedReturn) ? true : false);
					flag2 = flag3;
				}
				if (flag2 && rtj.AssignedCrew.Count > 0)
				{
					int requested = rtj.ResourcesRequested.GetValue(MPValueType.Confirmed);
					if (requested > 0)
					{
						bundles.Add((rtj, rtj.ResourcesRequested.Confirmed, rtj.PricePerResource));
					}
				}
			}
			using TempList<Ship> buyableShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
			GetBuyableConstructionResourceShips(buyableShips, resourceType);
			foreach (Ship sourceShip2 in buyableShips)
			{
				if (!sourceShip2.Resources._prePurchaseHandler.TryGetPrePurchases(Ship, resourceType, out IReadOnlyCostedQuantities purchases))
				{
					continue;
				}
				foreach (var (quantity, price) in purchases)
				{
					if (quantity > 0)
					{
						bundles.Add((sourceShip2, quantity, price));
					}
				}
			}
			foreach (var item in bundles.OrderBy(((object Source, int Quantity, int Price) b) => b.Price))
			{
				object sourceObj = item.Item1;
				int q = item.Item2;
				int price2 = item.Item3;
				int quantity2 = q;
				if (!(sourceObj is Ship sourceShip3))
				{
					if (sourceObj is ResourceTransferJob rtj2)
					{
						CrewSoul c2 = rtj2.AssignedCrew[0];
						int carried2 = c2.CarriedResource.QuantityOfType(resourceType);
						if (carried2 > amount)
						{
							continue;
						}
						rtj2.UnassignCrew(c2);
						rtj2.Cancel();
						CarriedResourceTransfer(c2, sink, carried2, TradeType.PrePurchased, price2);
						if (rtj2.TradeType == TradeType.SellBack)
						{
							Ship sinkShip = rtj2.Sink.Ship;
							if (sinkShip != null)
							{
								CostedQuantityTotal totals = sinkShip.Resources._prePurchaseHandler.RemovePrePurchases(Ship, resourceType, carried2);
								Game.GetPlayerState(Ship.Metadata.PlayerIndex, deterministic: true).AddMoney(totals.TotalValue);
							}
						}
						amount -= carried2;
						if (amount <= 0)
						{
							break;
						}
						continue;
					}
					throw new ArgumentOutOfRangeException();
				}
				using TempList<(IResourceSource, int)> shipSources = TempList<(IResourceSource, int)>.Alloc();
				sourceShip3.Resources.GetAllAvailableResourceSources(resourceType, MPValueType.Confirmed, shipSources, includeAnticipatedPickups: true);
				shipSources.Sort(CompareSourcesForTaking);
				for (int i2 = 0; i2 < shipSources.Count; i2++)
				{
					(IResourceSource, int) tuple2 = shipSources[i2];
					IResourceSource source2 = tuple2.Item1;
					int anticipated2 = tuple2.Item2;
					int amountToUse4 = Mathx.Min(Mathx.Min(amount, quantity2), anticipated2);
					ManualResourceTransfer(source2, sink, amountToUse4, sticky: false, TradeType.PrePurchased, price2, autoCancel: false, confirmed: true, Ship.Jobs.AllocGlobalJobID());
					sourceShip3.Resources._prePurchaseHandler.RemovePrePurchases(Ship, resourceType, amountToUse4);
					amount -= amountToUse4;
					if (amount <= 0)
					{
						return;
					}
					quantity2 -= amountToUse4;
					if (quantity2 <= 0)
					{
						break;
					}
				}
			}
		}
		static void _CancelNonConstructionTransfers(Nugget source3, int num3)
		{
			if (num3 <= 0)
			{
				return;
			}
			foreach (ResourceTransferJob job in from resourceTransferJob2 in ResourceTransferJob.GetTransferJobsFor(source3, MPValueType.Confirmed)
				orderby resourceTransferJob2.ManualID
				select resourceTransferJob2)
			{
				if (!job.Sink.IsConstructionSink)
				{
					num3 -= job.Cancel(num3);
					if (num3 <= 0)
					{
						break;
					}
				}
			}
		}
	}

	/// <summary>
	/// Removes the specified amount of the specified type of construction resources from *other*
	/// nearby ships that can sell resources to this ship. This does *not* subtract from the players credits,
	/// it merely removes the bought resources.
	/// </summary>
	public void RemoveBoughtConstructionResources(ID<ResourceRules> resourceType, int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			return;
		}
		using TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc();
		using TempList<(IResourceSource, int)> sources = TempList<(IResourceSource, int)>.Alloc();
		GetBuyableConstructionResourceShips(ships, resourceType);
		foreach (Ship ship in ships)
		{
			ship.Resources.GetAllAvailableResourceSources(resourceType, MPValueType.Confirmed, sources, includeAnticipatedPickups: true);
			sources.Sort(CompareSourcesForTaking);
			for (int i = 0; i < sources.Count; i++)
			{
				if (amount <= 0)
				{
					break;
				}
				(IResourceSource, int) tuple = sources[i];
				IResourceSource source = tuple.Item1;
				int anticipated = tuple.Item2;
				amount -= source.SubtractResources(Mathx.Min(amount, anticipated));
			}
			sources.Clear();
		}
		if (amount > 0)
		{
			throw new InvalidOperationException("Tried to buy more resources than were available.");
		}
	}

	/// <summary>
	/// Attempts to put the specified amount of the specified type of construction resources back into the ship's storage.
	/// The amount parameter will be set to however many resources are left over and could not be put into storage.
	/// </summary>
	public void ReturnConstructionResources(ID<ResourceRules> resourceType, ref int amount)
	{
		if (amount < 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		if (amount == 0)
		{
			return;
		}
		using TempList<(IResourceSink, int)> sinks = TempList<(IResourceSink, int)>.Alloc();
		GetAllAvailableResourceSinks(resourceType, MPValueType.Confirmed, sinks, includeAnticipatedDeliveries: true);
		sinks.Sort(((IResourceSink Sink, int AnticipatedCapacity) s1, (IResourceSink Sink, int AnticipatedCapacity) s2) => ComparesSinksForReceiving(s1, s2, 0, externalDelivery: false));
		for (int i = 0; i < sinks.Count; i++)
		{
			if (amount <= 0)
			{
				break;
			}
			var (sink, capacity) = sinks[i];
			amount -= sink.ReceiveResources(resourceType, Mathx.Min(amount, capacity), isCrewDelivery: false, sticky: false, playSound: false);
		}
	}

	/// <summary>
	/// Instantly finishes any in-progress resource trades.
	/// </summary>
	/// <returns>Whether there were any trades to finish.</returns>
	public bool InstantlyFinishInProgressTrades()
	{
		bool ret = false;
		foreach (ResourceTransferJob job in GetTransferJobs(autoJobs: false))
		{
			if (job.TradeType != TradeType.NpcTrade || job.ResourcesRequested.Confirmed <= 0)
			{
				continue;
			}
			job.Sink.ReceiveResources(job.ResourceType, job.ResourcesRequested.Confirmed, isCrewDelivery: true, sticky: false, playSound: false);
			job.Source?.SubtractResources(Mathx.Max(job.ResourcesRequested.Confirmed - job.ResourcesInHand, 0));
			job.ResourcesRequested = new MPValue<int>(job.ResourcesInHand);
			foreach (CrewSoul c in new List<CrewSoul>(job.AssignedCrew))
			{
				job.UnassignCrew(c);
				if (c.CarriedResource.QuantityOfType(job.ResourceType) > 0)
				{
					c.CarriedResource = CarriedResource.None;
				}
			}
			job.Cancel();
			ret = true;
		}
		return ret;
	}

	/// <summary>
	/// Adds or subtracts the specified delta from the current anticipated delivery amount for the specified sink.
	/// </summary>
	void ResourceTransferJob.IResourceManagerMembers.UpdateAnticipatedDelivery(IResourceSink sink, ID<ResourceRules> resourceType, int delta, bool isManual, Ship? sinkShip)
	{
		if (delta == 0 || isManual)
		{
			return;
		}
		SinkInfo info = GetSinkInfo(sink);
		int newValue = Interlocked.Add(ref info.AnticipatedDelivery.Displayed, delta);
		newValue = Interlocked.Add(ref info.AnticipatedDelivery.Confirmed, delta);
		if (sinkShip != null && sink.IncludeInShipDeltas)
		{
			lock (sinkShip.Resources._anticipatedResourceDeliveries)
			{
				sinkShip.Resources._anticipatedResourceDeliveries.TryGetValue(resourceType, out var curDelta);
				sinkShip.Resources._anticipatedResourceDeliveries[resourceType] = new MPValue<int>(curDelta.Displayed + delta, curDelta.Confirmed + delta);
			}
		}
		sink.UpdateAnticipatedDelivery(resourceType, new MPValue<int>(delta));
	}

	/// <summary>
	/// Adds or subtracts the specified delta from the current requested delivery amount for the specified sink.
	/// </summary>
	void ResourceTransferJob.IResourceManagerMembers.UpdateRequestedDelivery(IResourceSink sink, ID<ResourceRules> resourceType, MPValue<int> delta, bool isManual, Ship? sinkShip)
	{
		if (delta.Displayed == 0 && delta.Confirmed == 0)
		{
			return;
		}
		SinkInfo info = GetSinkInfo(sink);
		int newValue = Interlocked.Add(ref info.RequestedDelivery.Displayed, delta.Displayed);
		newValue = Interlocked.Add(ref info.RequestedDelivery.Confirmed, delta.Confirmed);
		if (!isManual)
		{
			return;
		}
		newValue = Interlocked.Add(ref info.AnticipatedDelivery.Displayed, delta.Displayed);
		newValue = Interlocked.Add(ref info.AnticipatedDelivery.Confirmed, delta.Confirmed);
		if (sinkShip != null && sink.IncludeInShipDeltas)
		{
			lock (sinkShip.Resources._anticipatedResourceDeliveries)
			{
				sinkShip.Resources._anticipatedResourceDeliveries.TryGetValue(resourceType, out var curDelta);
				sinkShip.Resources._anticipatedResourceDeliveries[resourceType] = new MPValue<int>(curDelta.Displayed + delta.Displayed, curDelta.Confirmed + delta.Confirmed);
			}
		}
		sink.UpdateAnticipatedDelivery(resourceType, delta);
		if (delta.Confirmed != 0)
		{
			SetNeedsRefreshFixedUpdatingEnabled();
		}
	}

	/// <summary>
	/// Adds or subtracts the specified delta from the current anticipated pick-up amount for the specified source.
	/// </summary>
	void ResourceTransferJob.IResourceManagerMembers.UpdateAnticipatedPickUp(IResourceSource source, ID<ResourceRules> resourceType, int delta, bool isManual, Ship? sourceShip)
	{
		if (delta == 0 || isManual)
		{
			return;
		}
		SourceInfo info = GetSourceInfo(source);
		LazyInitializer.EnsureInitialized(ref info.AnticipatedPickUp, () => new PerShipCount());
		lock (info.AnticipatedPickUp)
		{
			MPValue<int> newCount = info.AnticipatedPickUp.AddCount(Ship, new MPValue<int>(delta, delta));
		}
		if (sourceShip == null || !source.IncludeInShipDeltas)
		{
			return;
		}
		lock (sourceShip.Resources._anticipatedResourcePickups)
		{
			sourceShip.Resources._anticipatedResourcePickups.TryGetValue(resourceType, out var curDelta);
			sourceShip.Resources._anticipatedResourcePickups[resourceType] = new MPValue<int>(curDelta.Displayed + delta, curDelta.Confirmed + delta);
		}
	}

	/// <summary>
	/// Adds or subtracts the specified delta from the current requested pick-up amount for the specified source.
	/// </summary>
	void ResourceTransferJob.IResourceManagerMembers.UpdateRequestedPickUp(IResourceSource source, ID<ResourceRules> resourceType, MPValue<int> delta, bool isManual, Ship? sourceShip)
	{
		if (delta.Displayed == 0 && delta.Confirmed == 0)
		{
			return;
		}
		SourceInfo info = GetSourceInfo(source);
		LazyInitializer.EnsureInitialized(ref info.RequestedPickUp, () => new PerShipCount());
		lock (info.RequestedPickUp)
		{
			info.RequestedPickUp.AddCount(Ship, delta);
		}
		if (!isManual)
		{
			return;
		}
		LazyInitializer.EnsureInitialized(ref info.AnticipatedPickUp, () => new PerShipCount());
		lock (info.AnticipatedPickUp)
		{
			info.AnticipatedPickUp.AddCount(Ship, delta);
		}
		if (sourceShip != null && source.IncludeInShipDeltas)
		{
			lock (sourceShip.Resources._anticipatedResourcePickups)
			{
				sourceShip.Resources._anticipatedResourcePickups.TryGetValue(resourceType, out var curDelta);
				sourceShip.Resources._anticipatedResourcePickups[resourceType] = new MPValue<int>(curDelta.Displayed + delta.Displayed, curDelta.Confirmed + delta.Confirmed);
			}
		}
	}

	/// <summary>
	/// Adds the specified crew to the list of waiting crew for the specified source, or updates the priority of that crew in the list.
	/// </summary>
	void ResourceTransferJob.IResourceManagerMembers.AddOrUpdateWaitingCrew(IResourceSource source, CrewSoul c, int priority)
	{
		SourceInfo info = GetSourceInfo(source);
		SourceInfo sourceInfo = info;
		if (sourceInfo.WaitingCrewPriorities == null)
		{
			sourceInfo.WaitingCrewPriorities = new Dictionary<CrewSoul, int>();
		}
		info.WaitingCrewPriorities[c] = priority;
	}

	/// <summary>
	/// Removes the specified crew from the list of waiting crew for the specified source.
	/// </summary>
	void ResourceTransferJob.IResourceManagerMembers.RemoveWaitingCrew(IResourceSource source, CrewSoul c)
	{
		SourceInfo info = GetSourceInfo(source);
		bool removed = info.WaitingCrewPriorities.Remove(c);
	}

	/// <summary>
	/// Returns whether a full stack of resources can be given to a crew with the specified priority by the specified source.
	/// </summary>
	bool ResourceTransferJob.IResourceManagerMembers.CanGiveResourcesToWaitingCrew(IResourceSource source, int priority, int maxPickUp)
	{
		SourceInfo info = GetSourceInfo(source);
		int total = info.Source.Resources;
		if (info.WaitingCrewPriorities != null)
		{
			foreach (var (c, p) in info.WaitingCrewPriorities)
			{
				if (p > priority)
				{
					total -= maxPickUp - c.CarriedResource.QuantityOfType(source.ResourceType);
				}
			}
		}
		return total > 0;
	}

	private void OnPrePurchasesChanged(object? sender, PrePurchaseEventArgs e)
	{
		UpdateAnticipatedPickupQuantities(e.ResourceType, e.QuantityDelta);
	}

	private void UpdateAnticipatedPickupQuantities(ID<ResourceRules> resourceType, int quantityDelta)
	{
		lock (_anticipatedResourcePickups)
		{
			_anticipatedResourcePickups.TryGetValue(resourceType, out var curDelta);
			_anticipatedResourcePickups[resourceType] = new MPValue<int>(curDelta.Displayed + quantityDelta, curDelta.Confirmed + quantityDelta);
		}
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		if (Game == null)
		{
			return;
		}
		bool isOwnShipJumping = Game.ShipsInJumpLimbo.Contains(Ship);
		TempList<ResourceTransferJob> toCancel = null;
		foreach (ResourceTransferJob job in ResourceTransferJob.GetTransferJobsFor(Ship, MPValueType.Confirmed))
		{
			if (job.Ship != Ship)
			{
				if (toCancel == null)
				{
					toCancel = TempList<ResourceTransferJob>.Alloc();
				}
				toCancel.Add(job);
			}
		}
		if (toCancel != null)
		{
			foreach (ResourceTransferJob job2 in toCancel)
			{
				CostedQuantityTotal cancelTotals = job2.Cancel(int.MaxValue, returnPrePurchased: false);
				if (job2.Ship != null && _ShouldRefund(job2.Ship))
				{
					PlayerState buyerState = Game.GetPlayerState(job2.Ship.Metadata.PlayerIndex, deterministic: true);
					buyerState.AddMoney(cancelTotals.TotalValue);
				}
			}
			toCancel.Dispose();
		}
		foreach (var (buyer, resourcePurchases) in _prePurchaseHandler.GetPrePurchases())
		{
			if (_ShouldRefund(buyer))
			{
				PlayerState buyerState2 = Game.GetPlayerState(buyer.Metadata.PlayerIndex, deterministic: true);
				buyerState2.AddMoney(resourcePurchases.GetTotalValue());
			}
		}
		_prePurchaseHandler.ClearPrePurchases();
		bool _ShouldRefund(Ship value)
		{
			if (Game.IsDoingNodeJump)
			{
				if (!isOwnShipJumping)
				{
					return Game.ShipsInJumpLimbo.Contains(value);
				}
				return true;
			}
			return true;
		}
	}

	/// <summary>
	/// Returns the SourceInfo to use for the specified IResourceSource, creating it if necessary.
	/// </summary>
	private static SourceInfo GetSourceInfo(IResourceSource source)
	{
		return s_infosBySource.GetValue(source, (IResourceSource s) => new SourceInfo(s));
	}

	/// <summary>
	/// Returns the SinkInfo to use for the specified IResourceSink, creating it if necessary.
	/// </summary>
	private static SinkInfo GetSinkInfo(IResourceSink sink)
	{
		return s_infosBySink.GetValue(sink, (IResourceSink s) => new SinkInfo(s));
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		SearchForSources(fixedUpdater);
		UpdateSinkJobs(fixedUpdater.Interval);
		ExpireManualTransferJobs(fixedUpdater.Interval);
		ExpireSalvageJobs(fixedUpdater.Interval);
		RefundExpiredPrePurchasedResources();
	}

	/// <summary>
	/// Searches for sources for sinks in rate-limited quantities.
	/// </summary>
	private void SearchForSources(FixedUpdater fixedUpdater)
	{
		_accumulatedSearches += GameApp.Rules.Crew.ResourceSearchesPerSecond * (float)fixedUpdater.Interval;
		int searches = (int)Mathx.Floor(_accumulatedSearches);
		_accumulatedSearches -= searches;
		using TempHashSet<SinkInfo> alreadySearched = TempHashSet<SinkInfo>.Alloc();
		if (_prioritySearchQueue.Count > 0)
		{
			int count = Mathx.Min(searches, _prioritySearchQueue.Count);
			for (int i = 0; i < count; i++)
			{
				SinkInfo sink = _prioritySearchQueue[i];
				_toSearch.Add(sink);
				sink.HighPriority = false;
				alreadySearched.Add(sink);
			}
			_prioritySearchQueue.RemoveRange(0, count);
			searches -= count;
		}
		if (_sinks.Count > searches)
		{
			for (int j = 0; j < searches; j++)
			{
				int index = _nextSearchIndex % _sinks.Count;
				SinkInfo sink2 = _sinks[index];
				if (!alreadySearched.Contains(sink2))
				{
					_toSearch.Add(sink2);
				}
				_nextSearchIndex = index + 1;
			}
		}
		else
		{
			for (int k = 0; k < _sinks.Count; k++)
			{
				SinkInfo sink3 = _sinks[k];
				if (!alreadySearched.Contains(sink3))
				{
					_toSearch.Add(sink3);
				}
			}
			_nextSearchIndex = 0;
		}
		FastParallel.For(0, _toSearch.Count, (int start, int end, object? data) =>
		{
			((ResourceManager)data).SearchForSourcesAsync(start, end);
		}, this, copyStackData: false, null, "SearchForSources");
		for (int i2 = 0; i2 < _toSearch.Count; i2++)
		{
			_toSearch[i2].ExpireRequestedResources();
		}
		_toSearch.Clear();
	}

	/// <summary>
	/// Updates the possible sources for the specified range of sinks.
	/// </summary>
	private void SearchForSourcesAsync(int fromInclusive, int toExclusive)
	{
		for (int i = fromInclusive; i < toExclusive; i++)
		{
			SearchForSources(_toSearch[i]);
		}
	}

	/// <summary>
	/// Updates the possible sources for the specified sink. This is an expensive search operation.
	/// </summary>
	private void SearchForSources(SinkInfo sink)
	{
		sink.Sources.Clear();
		sink.SourceType = sink.GetDesiredResourceType();
		int anticipatedDelivery = sink.AnticipatedDelivery.Confirmed;
		int needed = ((!(sink.SourceType != ResourceRules.Stackable)) ? 1 : Mathx.Max(sink.Sink.GetRemainingCapacity(sink.SourceType, allowPreferredTypeMismatch: false) - anticipatedDelivery, 1));
		if (needed <= 0)
		{
			return;
		}
		Destination dest = sink.Sink.GetDeliveryDestination(null, null);
		Part deliveryPart = dest.Part;
		IntRect deliveryRect = (dest.SpecificPoint.HasValue ? new IntRect(Cosmoteer.Ships.Ship.GetCellFromShipLoc(dest.SpecificPoint.Value), in IntVector2.One) : deliveryPart.PhysicalRect);
		float crewSpeed = GameApp.Rules.Crew.BaseSpeed;
		float predictedResources = 0f;
		float predictedUpToTime = 0f;
		using (TempHashSet<SourceInfo> examinedSources = TempHashSet<SourceInfo>.Alloc())
		{
			if (_tileSources.TryGetValue(sink.SourceType, out Dictionary<IntVector2, TempList<SourceInfo>> tileDict))
			{
				foreach (var item in Ship.Paths.SearchCellsFrom(deliveryRect, useTraffic: true, Ship.Rules.MaxPartSearchIterations))
				{
					IntVector2 tile = item.Cell;
					float dist = item.Dist;
					float time = dist / crewSpeed;
					if (!tileDict.TryGetValue(tile, out var sources))
					{
						continue;
					}
					for (int i = 0; i < sources.Count; i++)
					{
						SourceInfo source = sources[i];
						if (examinedSources.Add(source) && _IsSourceValid(source))
						{
							if (sink.SourceType == ResourceRules.Stackable)
							{
								sink.SourceType = source.Source.ResourceType;
								needed = Mathx.Max(sink.Sink.GetRemainingCapacity(sink.SourceType, allowPreferredTypeMismatch: true) - anticipatedDelivery, 1);
								tileDict = _tileSources[sink.SourceType];
								sources = tileDict[tile];
								i = -1;
							}
							sink.Sources.Add((source, dist, time));
							int stored = source.Source.Resources - (source.AnticipatedPickUp?.GetCount(Ship, MPValueType.Confirmed) ?? 0);
							predictedResources += (float)stored;
							predictedUpToTime = time;
						}
					}
				}
			}
			if (predictedResources >= (float)needed || !s_pathSetSources.TryGetValue(sink.SourceType, out ConditionalWeakTable<ContiguousPathSet, TempList<SourceInfo>> setTable))
			{
				return;
			}
			foreach (var item2 in Ship.PathContiguity.SearchSetsFrom(deliveryPart, deliveryRect))
			{
				ContiguousPathSet set = item2.Set;
				int iters = item2.Iters;
				float dist2 = (float)(Mathx.Max(iters, 1) * 10) / Ship.Rules.SlowestCrewSpeedFactor;
				float time2 = dist2 / crewSpeed;
				if (!setTable.TryGetValue(set, out var setSources) || setSources.Count <= 0)
				{
					continue;
				}
				using TempList<(SourceInfo, int)> sortedSources = TempList<(SourceInfo, int)>.Alloc();
				IntRect? tileRect = sink.Sink.TileRect;
				if (tileRect.HasValue)
				{
					IntRect sinkRect = tileRect.GetValueOrDefault();
					SourceInfo s;
					int d3;
					for (int j = 0; j < setSources.Count; sortedSources.Add((s, d3)), j++)
					{
						s = setSources[j];
						Part part = s.Source.Part;
						if (part != null)
						{
							tileRect = s.Source.TileRect;
							if (tileRect.HasValue)
							{
								IntRect r = tileRect.GetValueOrDefault();
								SourceInfo sourceInfo = s;
								(IntVector2, int)? tuple = sourceInfo.NearestDoorAndDist ?? (sourceInfo.NearestDoorAndDist = GetNearestDoorAndDist(part, r));
								if (tuple.HasValue)
								{
									(IntVector2, int) valueOrDefault = tuple.GetValueOrDefault();
									IntVector2 doorTile = valueOrDefault.Item1;
									int d2 = valueOrDefault.Item2;
									d3 = d2 + doorTile.ManhattanDistanceTo(in sinkRect);
								}
								else
								{
									d3 = int.MaxValue;
								}
								continue;
							}
						}
						d3 = int.MaxValue;
					}
					sortedSources.Sort(((SourceInfo Info, int Dist) tuple4, (SourceInfo Info, int Dist) tuple5) => tuple4.Dist.CompareTo(tuple5.Dist));
				}
				else
				{
					for (int i2 = 0; i2 < setSources.Count; i2++)
					{
						SourceInfo s2 = setSources[i2];
						sortedSources.Add((s2, 0));
					}
				}
				for (int i3 = 0; i3 < sortedSources.Count; i3++)
				{
					SourceInfo source2 = sortedSources[i3].Item1;
					if (!examinedSources.Add(source2) || !_IsSourceValid(source2))
					{
						continue;
					}
					if (sink.SourceType == ResourceRules.Stackable)
					{
						sink.SourceType = source2.Source.ResourceType;
						needed = Mathx.Max(sink.Sink.GetRemainingCapacity(sink.SourceType, allowPreferredTypeMismatch: true) - anticipatedDelivery, 1);
						if (!s_pathSetSources.TryGetValue(sink.SourceType, out setTable))
						{
							throw new Exception("Internal error: Set table not found for narrowed search type.");
						}
						if (!setTable.TryGetValue(set, out setSources))
						{
							throw new Exception("Internal error: Set list not found for narrowed search type.");
						}
						i3 = -1;
					}
					sink.Sources.Add((source2, dist2, time2));
					int stored2 = source2.Source.Resources - (source2.AnticipatedPickUp?.GetCount(Ship, MPValueType.Confirmed) ?? 0);
					predictedResources += (float)stored2;
					if (predictedResources >= (float)needed)
					{
						return;
					}
					predictedUpToTime = time2;
				}
			}
			if (!sink.Sink.AllowNonContiguousSourceSearch)
			{
				return;
			}
			using TempHashSet<int> searchedContiguityNums = TempHashSet<int>.Alloc();
			if (deliveryPart.ContiguousPathSets != null)
			{
				foreach (var (set2, subPart) in deliveryPart.ContiguousPathSets)
				{
					if (subPart.IntersectsWith(in deliveryRect))
					{
						searchedContiguityNums.Add(set2.ContiguityNumber);
					}
				}
			}
			if (!sink.Sink.AllowExternalDelivery && !Airlock.HasContiguousWith(deliveryPart, deliveryRect.Location))
			{
				return;
			}
			foreach (Airlock a in Airlock.GetAllOnShip(Ship))
			{
				if (a.Part.ContiguousPathSets == null)
				{
					continue;
				}
				IntVector2 cell = Cosmoteer.Ships.Ship.GetCellFromShipLoc(a.LocalEnterExitPoint);
				foreach (var (airlockSet, subPart2) in a.Part.ContiguousPathSets)
				{
					if (!subPart2.Contains(in cell) || !searchedContiguityNums.Add(airlockSet.ContiguityNumber))
					{
						continue;
					}
					foreach (var item3 in Ship.PathContiguity.SearchSetsFrom(cell))
					{
						ContiguousPathSet set3 = item3.Set;
						if (predictedResources >= (float)needed)
						{
							return;
						}
						if (!setTable.TryGetValue(set3, out var setSources2))
						{
							continue;
						}
						for (int i4 = 0; i4 < setSources2.Count; i4++)
						{
							SourceInfo source3 = setSources2[i4];
							if (!examinedSources.Add(source3) || !_IsSourceValid(source3))
							{
								continue;
							}
							if (sink.SourceType == ResourceRules.Stackable)
							{
								sink.SourceType = source3.Source.ResourceType;
								needed = Mathx.Max(sink.Sink.GetRemainingCapacity(sink.SourceType, allowPreferredTypeMismatch: true) - anticipatedDelivery, 1);
								if (!s_pathSetSources.TryGetValue(sink.SourceType, out setTable))
								{
									throw new Exception("Internal error: Set table not found for narrowed search type.");
								}
								if (!setTable.TryGetValue(set3, out setSources2))
								{
									throw new Exception("Internal error: Set list not found for narrowed search type.");
								}
								i4 = -1;
							}
							sink.Sources.Add((source3, float.PositiveInfinity, predictedUpToTime));
							int stored3 = source3.Source.Resources - (source3.AnticipatedPickUp?.GetCount(Ship, MPValueType.Confirmed) ?? 0);
							predictedResources += (float)stored3;
							if (predictedResources >= (float)needed)
							{
								return;
							}
						}
					}
				}
			}
		}
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		bool _IsSourceValid(SourceInfo sourceInfo2)
		{
			if (sourceInfo2.Source.IsValidResourceSource)
			{
				return sink.Sink.CheckPriority(sourceInfo2.Source, externalDelivery: false, MPValueType.Confirmed);
			}
			return false;
		}
	}

	/// <summary>
	/// Returns the "door tile" adjacent and pathable to the specified part that is nearest the specified rect.
	/// </summary>
	private static (IntVector2 DoorTile, int Dist)? GetNearestDoorAndDist(Part part, IntRect r)
	{
		foreach (var tile in part.Ship.Paths.BreadthFirstPassabilitySearch(r))
		{
			if (part.Ship.Parts[tile.Cell] != part)
			{
				return tile;
			}
		}
		return null;
	}

	/// <summary>
	/// Updates the jobs for all sinks.
	/// </summary>
	private void UpdateSinkJobs(Time dt)
	{
		FastParallel.For(0, _sinks.Count, (int start, int end, object? data) =>
		{
			((ResourceManager)data).UpdateSinkJobsAsync(start, end);
		}, this, copyStackData: false, null, "UpdateSinkJobs");
		if (_jobUpdates.Count > 0)
		{
			_jobUpdates.Sort(((int SinkIndex, TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int NewRequested, float NewDist)> List) a, (int SinkIndex, TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int NewRequested, float NewDist)> List) b) => a.SinkIndex.CompareTo(b.SinkIndex));
			for (int i = 0; i < _jobUpdates.Count; i++)
			{
				TempList<(ResourceTransferJob, JobUpdateMode, int, float)> list = _jobUpdates[i].List;
				for (int j = 0; j < list.Count; j++)
				{
					var (job, mode, newRequested, newDist) = list[j];
					switch (mode)
					{
					case JobUpdateMode.Add:
						Ship.Jobs.AddJob(job);
						break;
					case JobUpdateMode.Remove:
						Ship.Jobs.RemoveJob(job, unassignCrew: true);
						break;
					case JobUpdateMode.Update:
						job.ResourcesRequested = new MPValue<int>(newRequested);
						job.Distance = newDist;
						break;
					default:
						throw new ArgumentOutOfRangeException();
					}
				}
				list.Dispose();
			}
			_jobUpdates.Clear();
		}
		if (_highPriorityFlags.Count <= 0)
		{
			return;
		}
		_highPriorityFlags.Sort();
		for (int i2 = 0; i2 < _highPriorityFlags.Count; i2++)
		{
			SinkInfo sink = _sinks[_highPriorityFlags[i2]];
			if (!sink.HighPriority)
			{
				sink.HighPriority = true;
				_prioritySearchQueue.Add(sink);
			}
		}
		_highPriorityFlags.Clear();
	}

	/// <summary>
	/// Updates the jobs for the specified range of sinks.
	/// </summary>
	private void UpdateSinkJobsAsync(int fromInclusive, int toExclusive)
	{
		for (int i = fromInclusive; i < toExclusive; i++)
		{
			UpdateSinkJobs(i);
		}
	}

	/// <summary>
	/// Updates the jobs for the specified sink.
	/// </summary>
	private void UpdateSinkJobs(int index)
	{
		SinkInfo sink = _sinks[index];
		TempList<(ResourceTransferJob Job, JobUpdateMode Mode, int AmountDelta, float NewDist)> jobUpdates = null;
		int additionalNeeded;
		if (sink.Sources.Count > 0)
		{
			ID<ResourceRules> resourceType = sink.SourceType;
			ID<ResourceRules> sinkResourceType = sink.Sink.ResourceType;
			additionalNeeded = ((resourceType == sinkResourceType || sinkResourceType == ResourceRules.Stackable) ? (sink.Sink.GetRemainingCapacity(resourceType, allowPreferredTypeMismatch: false) - sink.RequestedDelivery.Confirmed) : (-1));
			if (additionalNeeded >= sink.Sink.ResupplyThreshold)
			{
				float predictedResources = 0f;
				float predictedUpToTime = 0f;
				float generationRate = 0f;
				for (int i = 0; i <= sink.Sources.Count; i++)
				{
					if (i == sink.Sources.Count)
					{
						float targetTime = predictedUpToTime + ((float)additionalNeeded - predictedResources) / generationRate;
						_DoRequests(targetTime);
						break;
					}
					var (source, _, time) = sink.Sources[i];
					if (!source.Source.IsValidResourceSource || !sink.Sink.CheckPriority(source.Source, externalDelivery: false, MPValueType.Confirmed) || source.Source.ResourceType != resourceType || !source.Source.IsSinkReachable(sink.Sink, allowDifferentShips: false, allowAirlockTraversal: true))
					{
						sink.Sources.RemoveAt(i);
						i--;
						continue;
					}
					float generated = (time - predictedUpToTime) * generationRate;
					if (predictedResources + generated >= (float)additionalNeeded)
					{
						float targetTime2 = predictedUpToTime + ((float)additionalNeeded - predictedResources) / generationRate;
						_DoRequests(targetTime2);
						break;
					}
					predictedResources += generated;
					int stored = source.Source.Resources - (source.AnticipatedPickUp?.GetCount(Ship, MPValueType.Confirmed) ?? 0);
					if (predictedResources + (float)stored >= (float)additionalNeeded)
					{
						_DoRequests(time);
						break;
					}
					predictedResources += (float)stored;
					predictedUpToTime = time;
					generationRate += source.Source.ExpectedResourceGenerationRate;
				}
			}
			bool isSatisfied = additionalNeeded >= 0 && additionalNeeded <= sink.Sink.ResupplyThreshold;
			if (sink.WasSatisfied && !isSatisfied)
			{
				lock (_highPriorityFlags)
				{
					_highPriorityFlags.Add(index);
				}
			}
			sink.WasSatisfied = isSatisfied;
		}
		sink.RemoveFinishedAutoJobs(ref jobUpdates);
		if (jobUpdates != null)
		{
			lock (_jobUpdates)
			{
				_jobUpdates.Add((index, jobUpdates));
			}
		}
		void _DoRequests(float num)
		{
			for (int j = 0; j < sink.Sources.Count; j++)
			{
				(SourceInfo Source, float Dist, float Time) tuple2 = sink.Sources[j];
				SourceInfo source2 = tuple2.Source;
				float dist = tuple2.Dist;
				float time2 = tuple2.Time;
				int available = source2.Source.Resources - (source2.AnticipatedPickUp?.GetCount(Ship, MPValueType.Confirmed) ?? 0);
				float genRate = source2.Source.ExpectedResourceGenerationRate;
				if (genRate > 0f)
				{
					available += (int)Mathx.Ceiling(genRate * (num - time2));
				}
				if (available > 0)
				{
					int requestAmount = Mathx.Min(additionalNeeded, available);
					sink.CreateOrIncreaseAutoJob(source2.Source, requestAmount, dist, ref jobUpdates);
					additionalNeeded -= requestAmount;
					if (additionalNeeded <= 0)
					{
						break;
					}
				}
			}
		}
	}

	/// <summary>
	/// Removes any manual resource transfer jobs that are no longer valid.
	/// </summary>
	private void ExpireManualTransferJobs(Time dt)
	{
		if (_manualTransferJobs.Count == 0)
		{
			_accumulatedManualJobExpensiveChecks = 0f;
			return;
		}
		TempList<ResourceTransferJob> confirmed = null;
		TempList<ResourceTransferJob> displayed = null;
		TempList<ResourceTransferJob> toRemove = null;
		for (int i = 0; i < _manualTransferJobs.Count; i++)
		{
			ResourceTransferJob rtj = _manualTransferJobs[i];
			if (rtj.ResourcesRequested.Confirmed > 0)
			{
				if (confirmed == null)
				{
					confirmed = TempList<ResourceTransferJob>.Alloc();
				}
				confirmed.Add(rtj);
			}
			else
			{
				if (displayed == null)
				{
					displayed = TempList<ResourceTransferJob>.Alloc();
				}
				displayed.Add(rtj);
			}
		}
		if (confirmed != null)
		{
			_accumulatedManualJobExpensiveChecks += (float)confirmed.Count * (float)dt * GameApp.Rules.Crew.ManualTransferJobExpensiveCheckInterval;
			int expensiveCount = (int)_accumulatedManualJobExpensiveChecks;
			_accumulatedManualJobExpensiveChecks -= expensiveCount;
			int endExpensiveIndex = _nextManualJobExpensiveCheckIndex + expensiveCount;
			for (int j = 0; j < confirmed.Count; j++)
			{
				ResourceTransferJob job = confirmed[j];
				bool expensive = j >= _nextManualJobExpensiveCheckIndex && j < endExpensiveIndex;
				if (job.GetFinished((!job.IsNonActive) ? MPValueType.Confirmed : MPValueType.Displayed, expensive))
				{
					if (toRemove == null)
					{
						toRemove = TempList<ResourceTransferJob>.Alloc();
					}
					toRemove.Add(job);
				}
				else if (job.Source != null)
				{
					if (job.Source.Sim != Sim || (expensive && !job.Source.IsSinkReachable(job.Sink, allowDifferentShips: true, allowAirlockTraversal: true)))
					{
						_SetResourcesRequested(new MPValue<int>(job.ResourcesInHand));
					}
					else if (job.ResourcesRequested.Confirmed - job.ResourcesInHand > job.Source.Resources)
					{
						_SetResourcesRequested(new MPValue<int>(job.Source.Resources + job.ResourcesInHand));
					}
				}
				void _SetResourcesRequested(MPValue<int> requested)
				{
					Sim.EnqueueDeterministic(Ship.UniqueID, () =>
					{
						job.ResourcesRequested = requested;
					});
				}
			}
		}
		else
		{
			_accumulatedManualJobExpensiveChecks = 0f;
		}
		if (displayed != null)
		{
			for (int k = 0; k < displayed.Count; k++)
			{
				ResourceTransferJob job2 = displayed[k];
				if (job2.GetFinished((!job2.IsNonActive) ? MPValueType.Confirmed : MPValueType.Displayed, checkSourceValid: false))
				{
					if (toRemove == null)
					{
						toRemove = TempList<ResourceTransferJob>.Alloc();
					}
					toRemove.Add(job2);
				}
				else if (job2.Source != null)
				{
					if (job2.Source.Sim != Sim)
					{
						job2.ResourcesRequested = new MPValue<int>(job2.ResourcesInHand, 0);
					}
					else if (job2.ResourcesRequested.Displayed - job2.ResourcesInHand > job2.Source.Resources)
					{
						job2.ResourcesRequested = new MPValue<int>(job2.Source.Resources + job2.ResourcesInHand, 0);
					}
				}
			}
		}
		confirmed?.Dispose();
		displayed?.Dispose();
		if (toRemove != null)
		{
			_RemoveFinishedJobs();
		}
		void _RemoveFinishedJobs()
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				for (int l = 0; l < toRemove.Count; l++)
				{
					RemoveManualTransferJob(toRemove[l]);
				}
				toRemove.Dispose();
			});
		}
	}

	/// <summary>
	/// Removes any salvage jobs that are no longer valid.
	/// </summary>
	private void ExpireSalvageJobs(Time dt)
	{
		if (_salvageJobs.Count == 0)
		{
			_accumulatedSalvageJobExpensiveChecks = 0f;
			return;
		}
		TempList<SalvageJob> confirmed = null;
		TempList<SalvageJob> displayed = null;
		for (int i = 0; i < _salvageJobs.Count; i++)
		{
			SalvageJob sj = _salvageJobs[i];
			if (sj.Enabled.Confirmed)
			{
				if (confirmed == null)
				{
					confirmed = TempList<SalvageJob>.Alloc();
				}
				confirmed.Add(sj);
			}
			else
			{
				if (displayed == null)
				{
					displayed = TempList<SalvageJob>.Alloc();
				}
				displayed.Add(sj);
			}
		}
		if (confirmed != null)
		{
			_accumulatedSalvageJobExpensiveChecks += (float)confirmed.Count * (float)dt * GameApp.Rules.Crew.SalvageJobExpensiveCheckInterval;
			int expensiveCount = (int)_accumulatedSalvageJobExpensiveChecks;
			_accumulatedSalvageJobExpensiveChecks -= expensiveCount;
			int endExpensiveIndex = _nextSalvageJobExpensiveCheckIndex + expensiveCount;
			for (int j = 0; j < confirmed.Count; j++)
			{
				bool expensive = j >= _nextSalvageJobExpensiveCheckIndex && j < endExpensiveIndex;
				SalvageJob sj2 = confirmed[j];
				if (sj2.GetFinished(expensive))
				{
					_RemoveSalvageJobs(sj2);
				}
			}
			_nextSalvageJobExpensiveCheckIndex = ((endExpensiveIndex < confirmed.Count) ? endExpensiveIndex : 0);
		}
		else
		{
			_accumulatedSalvageJobExpensiveChecks = 0f;
		}
		if (displayed != null)
		{
			for (int k = 0; k < displayed.Count; k++)
			{
				SalvageJob sj3 = displayed[k];
				if (sj3.GetFinished(checkSightAndDist: false))
				{
					_RemoveSalvageJobs(sj3);
				}
			}
		}
		confirmed?.Dispose();
		displayed?.Dispose();
		void _RemoveSalvageJobs(SalvageJob job)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				RemoveSalvageJob(job);
			});
		}
	}

	/// <summary>
	/// Removes and refunds any expired pre-purchased resources.
	/// </summary>
	private void RefundExpiredPrePurchasedResources()
	{
		if (!_prePurchaseHandler.HasPendingPrePurchasedResources)
		{
			return;
		}
		using TempList<Ship> toRemove = TempList<Cosmoteer.Ships.Ship>.Alloc();
		float maxDist = GameApp.Rules.Crew.LoseHomeShipWarningDistance;
		foreach (Ship otherShip in _prePurchaseHandler.Buyers)
		{
			if (!otherShip.ExistsInSim(Sim, falseIfNoParts: false) || otherShip.DetWorldBoundingCircle.DistanceTo(Ship.DetWorldBoundingCircle) >= maxDist)
			{
				toRemove.Add(otherShip);
			}
		}
		foreach (Ship ship in toRemove)
		{
			CostedQuantityTotal totals = _prePurchaseHandler.RemovePrePurchases(ship);
			Game.GetPlayerState(ship.Metadata.PlayerIndex, deterministic: true).AddMoney(totals.TotalValue);
		}
	}

	/// <summary>
	/// Called when the ship is being split into a new ship.
	/// </summary>
	private void OnShipSplitting(Ship oldShip, Ship newShip)
	{
		using TempList<ResourceTransferJob> toMove = TempList<ResourceTransferJob>.Alloc();
		foreach (ResourceTransferJob job in _manualTransferJobs)
		{
			if (job.Sink.Ship == newShip)
			{
				toMove.Add(job);
			}
		}
		for (int i = 0; i < toMove.Count; i++)
		{
			ResourceTransferJob job2 = toMove[i];
			oldShip.Jobs.RemoveJob(job2, unassignCrew: false);
			bool removed = _manualTransferJobs.Remove(job2);
			removed = _manualTransferJobsByID.Remove(job2.ManualID.Value);
			newShip.Jobs.AddJob(job2);
			newShip.Resources._manualTransferJobs.Add(job2);
			newShip.Resources._manualTransferJobsByID.Add(job2.ManualID.Value, job2);
			newShip.Resources.ManualJobAdded?.Invoke(job2);
		}
		SetNeedsRefreshFixedUpdatingEnabled();
		newShip.Resources.SetNeedsRefreshFixedUpdatingEnabled();
	}

	/// <summary>
	/// Fills the specified list with all of the ships (including this one) that can provide construction resources for this ship.
	/// </summary>
	private void GetUsableConstructionResourceShips(List<Ship> ships)
	{
		Circle search = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		Sim.Ships.DetFindIntersectingWith(search, ships, approximate: false, Ship.IsJunk, (Ship s) => s.IsSamePlayerAs(Ship));
		if (Ship.Parts.Count == 0 && !ships.Contains(Ship))
		{
			ships.Add(Ship);
		}
		ships.Sort(_CompareDistances);
		int _CompareDistances(Ship s1, Ship s2)
		{
			float d1 = s1.DetWorldCenter.DistanceSquaredTo(Ship.DetWorldCenter);
			float d2 = s2.DetWorldCenter.DistanceSquaredTo(Ship.DetWorldCenter);
			return d1.CompareTo(d2);
		}
	}

	/// <summary>
	/// Fills the specified list with all nuggets of the specified type that can be used to construct this ship.
	/// </summary>
	private void GetUsableConstructionResourceNuggets(ID<ResourceRules> resourceType, List<Nugget> nuggets, bool nearestFirst)
	{
		Circle search = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		if (Sim.Mode.DontUsePlayerNuggetsForConstruction(Ship))
		{
			Sim.Nuggets.DetFindIntersectingWith(resourceType, search, nuggets, (Nugget n) => (n.Flags & NuggetFlags.BelongsToPlayer) == 0 && n.IsWithinSightOfTeam(Ship.Metadata.Team));
		}
		else
		{
			Sim.Nuggets.DetFindIntersectingWith(resourceType, search, nuggets, (Nugget n) => n.IsWithinSightOfTeam(Ship.Metadata.Team));
		}
		Vector2 shipCenter;
		if (nearestFirst)
		{
			shipCenter = Ship.DetWorldCenter;
			nuggets.Sort(_CompareDistances);
		}
		int _CompareDistances(Nugget n1, Nugget n2)
		{
			float d1 = n1.DetWorldLocation.DistanceSquaredTo(in shipCenter);
			float d2 = n2.DetWorldLocation.DistanceSquaredTo(in shipCenter);
			return d1.CompareTo(d2);
		}
	}

	/// <summary>
	/// Fills the specified list with all crew carrying the specified type of resource that can be used to construct this ship.
	/// </summary>
	private void GetUsableConstructionResourceCrew(ID<ResourceRules> resourceType, List<CrewSoul> crew, List<Ship> usableShips, bool nearestFirst)
	{
		Circle search = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		using (TempList<SpaceCrew> spaceCrew = TempList<SpaceCrew>.Alloc())
		{
			Sim.Crew.DetFindSpaceCrewIntersectingWith(search, spaceCrew);
			for (int i = 0; i < spaceCrew.Count; i++)
			{
				CrewSoul c = spaceCrew[i].Soul;
				if (c.CarriedResource.QuantityOfType(resourceType) > 0)
				{
					Ship? homeShip = c.HomeShip;
					if (homeShip != null && homeShip.IsSamePlayerAs(Ship))
					{
						crew.Add(c);
					}
				}
			}
		}
		for (int j = 0; j < usableShips.Count; j++)
		{
			Ship ship = usableShips[j];
			for (int k = 0; k < ship.Crew.OnShip.Count; k++)
			{
				CrewSoul c2 = ship.Crew.OnShip[k].Soul;
				if (c2.CarriedResource.QuantityOfType(resourceType) > 0)
				{
					Ship? homeShip2 = c2.HomeShip;
					if (homeShip2 != null && homeShip2.IsSamePlayerAs(Ship))
					{
						crew.Add(c2);
					}
				}
			}
		}
		if (nearestFirst)
		{
			crew.Sort(_CompareDistances);
		}
		int _CompareDistances(CrewSoul crewSoul, CrewSoul crewSoul2)
		{
			float d1 = crewSoul.Form.DetWorldLocation.DistanceSquaredTo(Ship.DetWorldCenter);
			float d2 = crewSoul2.Form.DetWorldLocation.DistanceSquaredTo(Ship.DetWorldCenter);
			return d1.CompareTo(d2);
		}
	}

	/// <summary>
	/// Fills the specified list with all crew carrying any type of construction resource that can be used to construct this ship.
	/// </summary>
	private void GetUsableConstructionResourceCrew(List<CrewSoul> crew, List<Ship> usableShips, bool nearestFirst)
	{
		Circle search = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		using (TempList<SpaceCrew> spaceCrew = TempList<SpaceCrew>.Alloc())
		{
			Sim.Crew.DetFindSpaceCrewIntersectingWith(search, spaceCrew);
			for (int i = 0; i < spaceCrew.Count; i++)
			{
				CrewSoul c = spaceCrew[i].Soul;
				Ship? homeShip = c.HomeShip;
				if (homeShip != null && homeShip.IsSamePlayerAs(Ship) && c.CarriedResource.Quantity > 0 && Ship.Rules.ConstructionResources.Contains(c.CarriedResource.Type))
				{
					crew.Add(c);
				}
			}
		}
		for (int j = 0; j < usableShips.Count; j++)
		{
			Ship ship = usableShips[j];
			for (int k = 0; k < ship.Crew.OnShip.Count; k++)
			{
				CrewSoul c2 = ship.Crew.OnShip[k].Soul;
				if (c2.CarriedResource.Quantity > 0 && Ship.Rules.ConstructionResources.Contains(c2.CarriedResource.Type))
				{
					Ship? homeShip2 = c2.HomeShip;
					if (homeShip2 != null && homeShip2.IsSamePlayerAs(Ship))
					{
						crew.Add(c2);
					}
				}
			}
		}
		if (nearestFirst)
		{
			crew.Sort(_CompareDistances);
		}
		int _CompareDistances(CrewSoul crewSoul, CrewSoul crewSoul2)
		{
			float d1 = crewSoul.Form.DetWorldLocation.DistanceSquaredTo(Ship.DetWorldCenter);
			float d2 = crewSoul2.Form.DetWorldLocation.DistanceSquaredTo(Ship.DetWorldCenter);
			return d1.CompareTo(d2);
		}
	}

	/// <summary>
	/// Fills the specified list with all of the ships that can sell construction resources to this ship.
	/// </summary>
	private void GetBuyableConstructionResourceShips(List<Ship> ships)
	{
		Circle c = Ship.DetWorldBoundingCircle.Inflate(GameApp.Rules.Crew.LoseHomeShipWarningDistance);
		Sim.Ships.DetFindIntersectingWith(c, ships, approximate: false, false, (Ship s) => !s.IsSamePlayerAs(Ship) && Sim.Mode.AllowResourceTrade(Ship, s));
	}

	/// <summary>
	/// Fills the specified list with all of the ships that can sell construction resources to this ship.
	/// The ships will be ordered first by cheap-to-expensive and then buy near-to-far.
	/// </summary>
	private void GetBuyableConstructionResourceShips(List<Ship> ships, ID<ResourceRules> resourceType)
	{
		GetBuyableConstructionResourceShips(ships);
		ships.Sort(_CompareShips);
		int _CompareShips(Ship s1, Ship s2)
		{
			int price1 = Sim.Mode.GetResourceBuyCost(resourceType, s1.Metadata.PlayerIndex);
			int price2 = Sim.Mode.GetResourceBuyCost(resourceType, s2.Metadata.PlayerIndex);
			int ret = price1.CompareTo(price2);
			if (ret != 0)
			{
				return ret;
			}
			float d1 = s1.DetWorldCenter.DistanceSquaredTo(Ship.DetWorldCenter);
			float d2 = s2.DetWorldCenter.DistanceSquaredTo(Ship.DetWorldCenter);
			return d1.CompareTo(d2);
		}
	}

	/// <summary>
	/// Refreshes whether fixed updating is enabled or disabled.
	/// </summary>
	private void SetNeedsRefreshFixedUpdatingEnabled()
	{
		if (Sim == null)
		{
			_Refresh();
		}
		else if (!_needsRefreshFixedUpdatingEnabled)
		{
			_needsRefreshFixedUpdatingEnabled = true;
			Sim.EnqueueDeterministic(Ship.UniqueID, _Refresh);
		}
		void _Refresh()
		{
			FixedUpdatingEnabled = Ship.Crew.Assigned.Count > 0 || _salvageJobs.Any((SalvageJob j) => !j.IsNonActive) || _manualTransferJobs.Any((ResourceTransferJob j) => !j.IsNonActive);
			_needsRefreshFixedUpdatingEnabled = false;
		}
	}

	/// <summary>
	/// Outputs the number of resources anticipated to be picked up from the specified source,
	/// broken down by construction-related and non-construction destinations.
	/// </summary>
	private static void GetAnticipatedConstructionPickups(IResourceSource source, out int totalConstruction, out int totalNonConstruction)
	{
		totalConstruction = 0;
		totalNonConstruction = 0;
		foreach (ResourceTransferJob job in ResourceTransferJob.GetTransferJobsFor(source, MPValueType.Confirmed))
		{
			int anticipated = (job.IsManual ? (job.ResourcesRequested.Confirmed - job.ResourcesInHand) : job.AnticipatedPickUp);
			if (job.Sink.IsConstructionSink)
			{
				totalConstruction += anticipated;
			}
			else
			{
				totalNonConstruction += anticipated;
			}
		}
	}

	/// <summary>
	/// Compares the specified resource sources to determine which one should be preferred when taking resources.
	/// </summary>
	private static int CompareSourcesForTaking((IResourceSource Source, int Resources) s1, (IResourceSource Source, int Resources) s2)
	{
		int ret = s1.Source.SortPriority.CompareTo(s2.Source.SortPriority);
		if (ret != 0)
		{
			return ret;
		}
		return s1.Resources.CompareTo(s2.Resources);
	}

	/// <summary>
	/// Compares the specified resource sinks to determine which one should be preferred when receiving resources.
	/// </summary>
	private static int ComparesSinksForReceiving((IResourceSink Sink, int Capacity) s1, (IResourceSink Sink, int Capacity) s2, int quantity, bool externalDelivery)
	{
		int p1 = s1.Sink.GetSortPriority(externalDelivery, MPValueType.Confirmed);
		int ret = s2.Sink.GetSortPriority(externalDelivery, MPValueType.Confirmed).CompareTo(p1);
		if (ret != 0)
		{
			return ret;
		}
		int s1Amount = Mathx.Min(s1.Capacity, quantity);
		ret = Mathx.Min(s2.Capacity, quantity).CompareTo(s1Amount);
		if (ret != 0)
		{
			return ret;
		}
		return s1.Capacity.CompareTo(s2.Capacity);
	}
}
