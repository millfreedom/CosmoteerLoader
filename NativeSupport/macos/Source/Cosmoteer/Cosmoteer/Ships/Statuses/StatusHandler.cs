using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Statuses.Subhandlers;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Handles instances of a single <see cref="P:Cosmoteer.Ships.Statuses.StatusHandler`1.StatusType" /> on a ship.
/// </summary>
[TrackMultipleReferences]
internal abstract class StatusHandler<TLocation> : IStatusSource<TLocation>, IFixedUpdateableSceneObject, IActivationCallbacks, IGenericSerializable where TLocation : notnull
{
	protected delegate IStatusStore<TLocation> StoreFactory(Ship ship, StatusType statusType);

	private readonly StatusApplicator<TLocation> _statusApplicator;

	private readonly StatusEffectApplicator<TLocation> _effectApplicator;

	private readonly StatusCustomShapeEffectHandler<TLocation>? _customShapeEffectHandler;

	private readonly StatusExpiryTracker<TLocation> _expiryTracker;

	private readonly StatusTicker<TLocation>? _ticker;

	private readonly StatusIndicatorHandler<TLocation>? _indicatorHandler;

	private readonly StatusResourceSinkHandler<TLocation>? _resourceSinkHandler;

	private readonly StatusSoftRepairHandler<TLocation>? _softRepairHandler;

	protected readonly Ship Ship;

	public IStatusEffectDataProvider<TLocation> DataProvider;

	/// <summary>
	/// The <see cref="P:Cosmoteer.Ships.Statuses.StatusHandler`1.StatusType" /> that this handler is assigned to.
	/// </summary>
	public StatusType StatusType { get; }

	/// <summary>
	/// The number of currently active status instances in this handler.
	/// </summary>
	public int StatusCount { get; private set; }

	public int TickingStatusCount => _ticker?.Count ?? 0;

	public IntRect Bounds => BoundsTracker.Bounds;

	protected IStatusStore<TLocation> Store { get; }

	protected StatusBoundsTracker BoundsTracker { get; }

	public event Action<Status<TLocation>>? StatusAdded;

	public event Action<Status<TLocation>>? StatusRemoved;

	public event Action<TLocation>? StatusLocationPopulated;

	public event Action<TLocation>? StatusLocationEmptied;

	public event Action? StatusesCleared;

	public event EventHandler<StatusValueModifiedArgs<TLocation>>? StatusValueModified;

	protected StatusHandler(StatusType statusType, Ship ship, StoreFactory getStore, IStatusEffectDataProvider<TLocation> effectDataProvider)
		: this(statusType, ship, getStore, effectDataProvider, false)
	{
	}

	private StatusHandler(StatusType statusType, Ship ship, StoreFactory getStore, IStatusEffectDataProvider<TLocation> effectDataProvider, bool isDeserializing)
	{
		ArgumentNullException.ThrowIfNull(statusType, "statusType");
		ArgumentNullException.ThrowIfNull(ship, "ship");
		StatusType = statusType;
		Ship = ship;
		DataProvider = effectDataProvider;
		Store = getStore(Ship, StatusType);
		Store.StatusListCreated += OnStatusListCreated;
		_statusApplicator = new StatusApplicator<TLocation>(Ship, StatusType, DataProvider);
		_statusApplicator.StatusCreated += OnStatusCreated;
		_statusApplicator.StatusRemoved += OnStatusRemoved;
		_statusApplicator.StatusExpiryModified += OnStatusExpiryModified;
		_statusApplicator.StatusValueModified += OnStatusValueModified;
		_effectApplicator = new StatusEffectApplicator<TLocation>(Ship, StatusType, effectDataProvider);
		if (StatusType.CustomShapeEffects != null)
		{
			_customShapeEffectHandler = new StatusCustomShapeEffectHandler<TLocation>(Ship, StatusType, effectDataProvider, this);
		}
		_expiryTracker = new StatusExpiryTracker<TLocation>();
		_expiryTracker.StatusExpired += OnStatusExpired;
		if (StatusType.TickingEffects != null || StatusType.TickingMediaEffects != null)
		{
			_ticker = new StatusTicker<TLocation>(StatusType, statusType.TickInterval);
			_ticker.StatusTicked += DoStatusTick;
		}
		if (StatusType.IndicatorSprite != null)
		{
			_indicatorHandler = new StatusIndicatorHandler<TLocation>(Ship, StatusType.IndicatorSprite, effectDataProvider);
		}
		if (StatusType.ResourceSink != null && !isDeserializing)
		{
			_resourceSinkHandler = new StatusResourceSinkHandler<TLocation>(Ship, StatusType, this, effectDataProvider, _effectApplicator);
			_resourceSinkHandler.StatusValueModified += OnStatusValueModified;
		}
		if (StatusType.SoftRepair != null)
		{
			_softRepairHandler = new StatusSoftRepairHandler<TLocation>(Ship, StatusType.SoftRepair, this, effectDataProvider);
			_softRepairHandler.StatusValueModified += OnStatusValueModified;
		}
		BoundsTracker = new StatusBoundsTracker(Ship);
	}

	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		writer.WriteToPath("Statuses", Store.ToArray());
		if (_resourceSinkHandler != null)
		{
			writer.WriteToPath("StatusSinks", _resourceSinkHandler.ResourceSinks);
			writer.WriteToPath("SinkHandler", _resourceSinkHandler);
		}
	}

	protected StatusHandler(GenericSerialReader reader, StoreFactory getStore, IStatusEffectDataProvider<TLocation> effectDataProvider)
		: this(DeserializeStatusType(reader), SerialState.CurrentOperation.GetCustomObject<Ship>(), getStore, effectDataProvider, true)
	{
		bool hasSinkRules = StatusType.ResourceSink != null;
		Dictionary<Status<TLocation>, StatusResourceSink<TLocation>> deserializedSinks = reader.ReadOptionalFromPath<Dictionary<Status<TLocation>, StatusResourceSink<TLocation>>>("StatusSinks", null);
		if (hasSinkRules)
		{
			StatusResourceSinkHandler<TLocation> sinkHandler = reader.ReadOptionalFromPath<StatusResourceSinkHandler<TLocation>>("SinkHandler", null);
			if (sinkHandler != null)
			{
				_resourceSinkHandler = sinkHandler;
				_resourceSinkHandler.StatusSource = this;
				_resourceSinkHandler.DataProvider = effectDataProvider;
				_resourceSinkHandler.EffectApplicator = _effectApplicator;
			}
			else
			{
				_resourceSinkHandler = new StatusResourceSinkHandler<TLocation>(Ship, StatusType, this, effectDataProvider, _effectApplicator);
			}
			_resourceSinkHandler.StatusValueModified += OnStatusValueModified;
		}
		Status<TLocation>[] statuses = reader.ReadFromPath<Status<TLocation>[]>("Statuses");
		if (!SerialState.CurrentOperation.TryGetCustomObject<SimRoot>(out var sim))
		{
			sim = GameRoot.Current.Sim;
		}
		Time logicalTime = sim.LogicalTime;
		Status<TLocation>[] array = statuses;
		foreach (Status<TLocation> status in array)
		{
			_statusApplicator.ApplyDeserializedStatus(Store.GetOrCreateStatusList(status.Location), status, logicalTime);
		}
		_InitializeDeserializedStatuses();
		void _InitializeDeserializedStatuses()
		{
			foreach (StatusList<TLocation> statusList in Store.GetAllStatusLists())
			{
				_InitializeStatusLists(statusList);
				void _InitializeStatusLists(StatusList<TLocation> statusList2)
				{
					BoundsTracker.Track(DataProvider.GetLocalRect(statusList2[0].Location, Ship));
					foreach (Status<TLocation> status2 in statusList2)
					{
						_OnStatusDeserialized(statusList2, status2);
						void _OnStatusDeserialized(StatusList<TLocation> statusList3, Status<TLocation> status3)
						{
							StatusCount++;
							_ticker?.AddStatus(status3);
							_expiryTracker.HandleAddedStatus(status3);
							if (_resourceSinkHandler != null)
							{
								_RegisterStatusSink(status3);
							}
							StatusAdded?.Invoke(status3);
							void _RegisterStatusSink(Status<TLocation> status4)
							{
								if (deserializedSinks != null && deserializedSinks.TryGetValue(status4, out StatusResourceSink<TLocation> sink) && sink.ResourceType == StatusType.ResourceSink.Resource)
								{
									_resourceSinkHandler.RegisterStatusSink(sink);
								}
								else
								{
									_resourceSinkHandler.RegisterStatusSink(status4);
								}
							}
						}
					}
					StatusLocationPopulated?.Invoke(statusList2[0].Location);
				}
			}
		}
	}

	protected static StatusType DeserializeStatusType(GenericSerialReader reader)
	{
		ID<StatusType> id = (ID<StatusType>)SerialState.CurrentOperation.GetCustomObject("Key");
		if (!GameApp.Rules.Statuses.TryGetStatusType(id, out StatusType statusType))
		{
			throw new DeserializeAsNullException();
		}
		return statusType;
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusStore`1.GetStatuses(`0)" />
	public IEnumerable<Status<TLocation>> GetStatuses(TLocation location)
	{
		return Store.GetStatuses(location);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.Subhandlers.StatusStore`1.GetStatuses(`0,System.Collections.Generic.ICollection{Cosmoteer.Ships.Statuses.Status{`0}})" />
	public void GetStatuses(TLocation location, ICollection<Status<TLocation>> results)
	{
		Store.GetStatuses(location, results);
	}

	/// <summary>
	/// Attempts to retrieve the populated status location info for a <paramref name="location" /> and returns whether it was successful.
	/// </summary>
	public bool TryGetActiveLocationInfo(TLocation location, [NotNullWhen(true)] out IStatusLocationInfo? info)
	{
		if (Store.TryGetStatusList(location, out StatusList<TLocation> list) && list.Count > 0)
		{
			info = list;
			return true;
		}
		info = null;
		return false;
	}

	/// <summary>
	/// Returns all the handler's status locations and their infos that contain at least one status instance. 
	/// </summary>
	public IEnumerable<(TLocation location, IStatusLocationInfo info)> GetActiveStatusLocations()
	{
		foreach (StatusList<TLocation> list in Store.GetAllStatusLists())
		{
			if (list.Count != 0)
			{
				yield return (location: list[0].Location, info: list);
			}
		}
	}

	public bool HasStatusAtCell(IntVector2 cell, [NotNullWhen(true)] out TLocation? location)
	{
		if (DataProvider.TryGetLocationAtCell(cell, Ship, out location))
		{
			return Store.HasStatuses(location);
		}
		return false;
	}

	public bool TryGetStatusAtCell(IntVector2 cell, [NotNullWhen(true)] out Status<TLocation>? status)
	{
		if (DataProvider.TryGetLocationAtCell(cell, Ship, out TLocation location) && Store.TryGetStatusList(location, out StatusList<TLocation> list) && list.Count > 0)
		{
			status = list[0];
			return true;
		}
		status = null;
		return false;
	}

	/// <summary>
	/// Returns whether a status can be applied to a location.
	/// </summary>
	public virtual bool CanApplyStatus(TLocation location)
	{
		if (StatusType.StatusCombineMode == StatusCombineMode.AbortApplication)
		{
			return !Store.HasStatuses(location);
		}
		return true;
	}

	/// <summary>
	/// Applies a status to a <paramref name="location" /> based on the combination rules of the <see cref="P:Cosmoteer.Ships.Statuses.StatusHandler`1.StatusType" />.
	/// </summary>
	/// <param name="initialDuration">The duration provided to the status only if it's a new instance.</param>
	public void ApplyStatus(TLocation location, Time duration, float value, Ship? sourceShip, Part? sourcePart, int? sourcePlayerIndex, BaseCollider? resistingCollider = null, bool ignoreResistances = false, Time? initialDuration = null, float maxValue = float.MaxValue)
	{
		if (CanApplyStatus(location))
		{
			_statusApplicator.ApplyStatus(Store.GetOrCreateStatusList(location), location, duration, value, sourceShip, sourcePart, sourcePlayerIndex, resistingCollider, ignoreResistances, initialDuration, maxValue);
		}
	}

	public StatusValueModificationResult ApplyValueModification(TLocation location, in StatusValueModificationInput inputData)
	{
		if (!Store.TryGetStatusList(location, out StatusList<TLocation> statusList))
		{
			return default;
		}
		return _statusApplicator.ApplyValueModification(statusList, inputData);
	}

	public StatusValueModificationResult ApplyValueModification(TLocation location, float targetValue, float valueDelta, float valueDeltaPool, StatusPickingMode pickingMode)
	{
		return ApplyValueModification(location, new StatusValueModificationInput(targetValue, valueDelta, valueDeltaPool, pickingMode));
	}

	/// <summary>
	/// Removes a status, optionally triggering its removal effects.
	/// </summary>
	public void RemoveStatus(Status<TLocation> status, bool triggerEffects = true, bool dispose = true)
	{
		if (Store.TryGetStatusList(status.Location, out StatusList<TLocation> statuses) && statuses.Remove(status))
		{
			OnStatusRemoved(statuses, status, triggerEffects, dispose);
		}
	}

	/// <summary>
	/// Removes all statuses at a <paramref name="location" />, optionally triggering their removal effects.
	/// </summary>
	public void RemoveStatuses(TLocation location, bool triggerEffects = true, ICollection<Status<TLocation>>? removed = null, bool dispose = true)
	{
		if (Store.TryGetStatusList(location, out StatusList<TLocation> statuses))
		{
			for (int i = statuses.Count - 1; i >= 0; i--)
			{
				Status<TLocation> status = statuses[i];
				statuses.RemoveAt(i);
				removed?.Add(status);
				OnStatusRemoved(statuses, status, triggerEffects, dispose);
			}
		}
	}

	/// <summary>
	/// Removes and disposes all status instances.
	/// </summary>
	public void ClearStatuses()
	{
		StatusCount = 0;
		_ticker?.Clear();
		_expiryTracker.Clear();
		_indicatorHandler?.ClearIndicators();
		_resourceSinkHandler?.ClearStatusSinks();
		_effectApplicator.StopAllContinuousEffects(immediate: false);
		_softRepairHandler?.Clear();
		BoundsTracker.Clear();
		_customShapeEffectHandler?.DestroyEffects(immediate: false);
		_customShapeEffectHandler?.ClearEffectRects();
		foreach (StatusList<TLocation> statusList in Store.GetAllStatusLists())
		{
			foreach (Status<TLocation> status in statusList)
			{
				status.Dispose();
			}
			statusList.Clear();
		}
		StatusesCleared?.Invoke();
	}

	/// <summary>
	/// Unsets the source player data for all statuses matching a source player index if <see cref="F:Cosmoteer.Ships.Statuses.StatusType.ClearPlayerSourcesOnAggressionLoss" />
	/// or the <paramref name="force" /> parameter are true.
	/// </summary>
	public void ClearPlayerSources(int playerIndex, bool force = false)
	{
		if (!StatusType.ClearPlayerSourcesOnAggressionLoss && !force)
		{
			return;
		}
		foreach (Status<TLocation> status in Store)
		{
			if (status.SourcePlayerIndex == playerIndex)
			{
				status.SourcePlayerIndex = -5;
			}
		}
	}

	public void GetIntegrityHash(IntegrityHash iHash)
	{
		StatusCount.GetIntegrityHash(iHash);
	}

	void IFixedUpdateableSceneObject.FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_expiryTracker.Update(Ship.Sim.LogicalTime);
		_ticker?.Update(Ship.Sim.LogicalTime);
		_ModulateStatusValues();
		_customShapeEffectHandler?.UpdateIntensity();
		_effectApplicator.UpdateContinuousEffects();
		OnFixedUpdate(fixedUpdater, root);
		float _GetValueResist(TLocation location)
		{
			if (!StatusType.ValueModulationResistanceRange.IsRanged)
			{
				return StatusType.ValueModulationResistanceRange.Min;
			}
			float baseResist = _effectApplicator.EffectDataProvider.GetPartAtLocation(location, Ship)?.GetStatusResistance(StatusType.ID, null).value ?? 0f;
			return Mathx.Clamp(baseResist, StatusType.ValueModulationResistanceRange);
		}
		void _ModulateStatusValues()
		{
			if (StatusType.ValueModulators == null)
			{
				return;
			}
			TempList<(Status<TLocation>, float)> modified = TempList<(Status<TLocation>, float)>.Alloc();
			TempDictionary<StatusType, IStatusLocationInfo> statuses = TempDictionary<Cosmoteer.Ships.Statuses.StatusType, IStatusLocationInfo>.Alloc();
			foreach (Status<TLocation> status in Store)
			{
				statuses.Clear();
				IReadOnlyDictionary<BuffType, float> buffs = _effectApplicator.EffectDataProvider.GetBuffs(status, Ship);
				_effectApplicator.EffectDataProvider.PopulateStatuses(status, Ship, statuses);
				float resistance = _GetValueResist(status.Location);
				ValueModulationData data = new ValueModulationData(status.Value, resistance, StatusType.ValueClampRange, fixedUpdater.Interval, buffs, statuses);
				float result = Mathx.Clamp(StatusType.ValueModulators.ModulateValue(data), StatusType.ValueClampRange);
				if (!status.Value.Equals(result))
				{
					modified.Add((status, status.Value));
					status.Value = result;
				}
			}
			foreach (var (status2, oldValue) in modified)
			{
				OnStatusValueModified(status2, oldValue);
			}
		}
	}

	protected virtual void OnFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
	}

	void IActivationCallbacks.OnActivation()
	{
		if (StatusCount > 0)
		{
			_customShapeEffectHandler?.CreateEffects();
		}
		if (StatusType.ContinuousMediaEffects != null)
		{
			_StartContinuousMediaEffects();
		}
		if (_indicatorHandler != null)
		{
			_CreateIndicators();
		}
		OnActivation();
		void _CreateIndicators()
		{
			foreach (var activeStatusLocation in GetActiveStatusLocations())
			{
				TLocation location = activeStatusLocation.location;
				_indicatorHandler.AddIndicator(location);
			}
		}
		void _StartContinuousMediaEffects()
		{
			foreach (Status<TLocation> status in Store)
			{
				_effectApplicator.DoEffects(status, StatusType.ContinuousMediaEffects, isMediaContinuous: true);
			}
		}
	}

	void IActivationCallbacks.OnDeactivation()
	{
		if (StatusCount > 0)
		{
			_customShapeEffectHandler?.DestroyEffects(immediate: true);
		}
		_effectApplicator.StopAllContinuousEffects(immediate: true);
		_indicatorHandler?.ClearIndicators();
		OnDeactivation();
	}

	protected virtual void OnActivation()
	{
	}

	protected virtual void OnDeactivation()
	{
	}

	protected bool TryGetStatusList(TLocation location, [NotNullWhen(true)] out StatusList<TLocation>? statusList)
	{
		return Store.TryGetStatusList(location, out statusList);
	}

	protected void TransferStatus(Status<TLocation> status, TLocation targetLocation)
	{
		_statusApplicator.TransferStatus(Store.GetOrCreateStatusList(targetLocation), status, targetLocation);
	}

	protected void TransferStatuses(List<Status<TLocation>> statuses, TLocation targetLocation)
	{
		StatusList<TLocation> statusList = Store.GetOrCreateStatusList(targetLocation);
		foreach (Status<TLocation> status in statuses)
		{
			_statusApplicator.TransferStatus(statusList, status, targetLocation);
		}
	}

	protected virtual void OnStatusListCreated(TLocation part, StatusList<TLocation> list)
	{
	}

	private void OnStatusCreated(object? _, StatusApplicator<TLocation>.StatusListChangeArgs args)
	{
		OnStatusCreated(args.StatusList, args.Status, !args.IgnoreEffects);
	}

	protected void OnStatusCreated(StatusList<TLocation> statusList, Status<TLocation> status, bool triggerEffects)
	{
		StatusCount++;
		_ticker?.AddStatus(status);
		_expiryTracker.HandleAddedStatus(status);
		_indicatorHandler?.AddIndicator(status.Location);
		_resourceSinkHandler?.RegisterStatusSink(status);
		if (triggerEffects)
		{
			DoStatusApplicationEffects(status);
		}
		if (StatusType.ContinuousMediaEffects != null)
		{
			_effectApplicator.DoEffects(status, StatusType.ContinuousMediaEffects, isMediaContinuous: true);
		}
		StatusAdded?.Invoke(status);
		if (statusList.Count == 1)
		{
			BoundsTracker.Track(DataProvider.GetLocalRect(status.Location, Ship));
			StatusLocationPopulated?.Invoke(status.Location);
		}
		if (StatusCount == 1)
		{
			_customShapeEffectHandler?.CreateEffects();
		}
	}

	private void OnStatusRemoved(object? _, StatusApplicator<TLocation>.StatusListChangeArgs args)
	{
		OnStatusRemoved(args.StatusList, args.Status, triggerEffects: true, dispose: true);
	}

	private void OnStatusRemoved(StatusList<TLocation> statusList, Status<TLocation> status, bool triggerEffects, bool dispose)
	{
		StatusCount--;
		_ticker?.RemoveStatus(status);
		_expiryTracker.HandleRemovedStatus(status);
		if (!Store.HasStatuses(status.Location))
		{
			_indicatorHandler?.RemoveIndicator(status.Location);
		}
		_resourceSinkHandler?.DeregisterStatusSink(status);
		_effectApplicator.StopContinuousEffects(status, immediate: false);
		if (triggerEffects)
		{
			DoStatusRemovalEffects(status);
		}
		StatusRemoved?.Invoke(status);
		if (statusList.Count == 0)
		{
			BoundsTracker.Untrack(DataProvider.GetLocalRect(status.Location, Ship));
			StatusLocationEmptied?.Invoke(status.Location);
		}
		if (StatusCount == 0)
		{
			_customShapeEffectHandler?.DestroyEffects(immediate: false);
		}
		if (dispose)
		{
			status.Dispose();
		}
	}

	private void OnStatusExpiryModified(Status<TLocation> status)
	{
		_expiryTracker.HandleModifiedStatusExpiry(status);
	}

	private void OnStatusExpired(Status<TLocation> status)
	{
		RemoveStatus(status);
	}

	private void OnStatusValueModified(object? sender, StatusValueModifiedArgs<TLocation> args)
	{
		OnStatusValueModified(args.Status, args.OldValue, silent: true);
		StatusValueModified?.Invoke(sender, args);
	}

	protected void OnStatusValueModified(Status<TLocation> status, float oldValue, bool silent = false)
	{
		OnStatusValueModified(status, oldValue, Store.GetOrCreateStatusList(status.Location), silent);
	}

	protected void OnStatusValueModified(Status<TLocation> status, float oldValue, StatusList<TLocation> statusList, bool silent = false)
	{
		if (_ShouldRemoveForMinValue())
		{
			Ship.Sim.EnqueueDeterministic(Ship.UniqueID, status, RemoveMinValueStatusCallback);
		}
		statusList.SetDirty();
		if (!silent)
		{
			StatusValueModified?.Invoke(this, new StatusValueModifiedArgs<TLocation>(status, oldValue));
		}
		bool _ShouldRemoveForMinValue()
		{
			if (StatusType.RemoveAtMinValue)
			{
				return status.Value.Equals(StatusType.ValueClampRange.Min);
			}
			return false;
		}
	}

	private void RemoveMinValueStatusCallback(object? data)
	{
		Status<TLocation> status = (Status<TLocation>)data;
		RemoveStatus(status, StatusType.TriggerEffectsOnMinValueRemove);
	}

	private void DoStatusApplicationEffects(Status<TLocation> status)
	{
		_effectApplicator.TryDoEffects(status, StatusType.ApplicationEffects, StatusType.ApplicationMediaEffects, isMediaContinuous: false);
	}

	private void DoStatusRemovalEffects(Status<TLocation> status)
	{
		_effectApplicator.TryDoEffects(status, StatusType.RemovalEffects, StatusType.RemovalMediaEffects, isMediaContinuous: false);
	}

	private void DoStatusTick(Status<TLocation> status)
	{
		_effectApplicator.TryDoEffects(status, StatusType.TickingEffects, StatusType.TickingMediaEffects, isMediaContinuous: false);
	}

	Status<TLocation> IStatusSource<TLocation>.GetRandomStatus(Rand rand)
	{
		int remainingIndex = rand.Int32(0, StatusCount - 1);
		foreach (StatusList<TLocation> statusList in Store.GetAllStatusLists())
		{
			if (remainingIndex >= statusList.Count)
			{
				remainingIndex -= statusList.Count;
				continue;
			}
			return statusList[remainingIndex];
		}
		throw new IndexOutOfRangeException();
	}
}
