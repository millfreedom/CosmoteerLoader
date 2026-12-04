using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Collections;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// A part sub-component that converts from one type of resource to another.
/// </summary>
internal class ResourceConverter : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentValue, IComponentValueProvider
{
	/// <summary>
	/// Manages all of the ResourceConverter components on a particular ship.
	/// </summary>
	private class ResourceConverterManager : ShipComponent, IComparer<ResourceConverter>
	{
		private readonly MinQueue<ResourceConverter> _convertQueue;

		/// <summary>
		/// Creates a new ResourceConverterManager.
		/// </summary>
		public ResourceConverterManager(Ship ship)
		{
			_convertQueue = new MinQueue<ResourceConverter>(this);
			FixedUpdateBucket = -24;
		}

		/// <summary>
		/// Enqueues the specified ResourceConverter to trigger once in the future at the time indicated by its _convertTime field.
		/// </summary>
		public void EnqueueConversion(ResourceConverter converter)
		{
			if (converter._inQueue)
			{
				return;
			}
			_convertQueue.Enqueue(converter);
			converter._inQueue = true;
			if (!FixedUpdatingEnabled)
			{
				Sim.EnqueueDeterministic(converter.Ship.UniqueID, this, (object? self) =>
				{
					((ResourceConverterManager)self).FixedUpdatingEnabled = true;
				});
			}
		}

		/// <summary>
		/// Removes the specified ResourceConverter from the queue.
		/// </summary>
		public void RemoveQueuedConversion(ResourceConverter converter)
		{
			_convertQueue.Remove(converter);
			converter._inQueue = false;
		}

		/// <summary>
		/// Compares the specified ResourceConverter objects for order in the conversion queue.
		/// </summary>
		int IComparer<ResourceConverter>.Compare(ResourceConverter? x, ResourceConverter? y)
		{
			return x._convertTime.CompareTo(y._convertTime);
		}

		/// <summary>
		/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
		/// inserted into the SceneRoot's FixedUpdateables collection.
		/// </summary>
		protected sealed override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			Time time = Sim.LogicalTime;
			ResourceConverter converter;
			while (_convertQueue.TryPeek(out converter) && time >= converter._convertTime)
			{
				converter = _convertQueue.Dequeue();
				converter._inQueue = false;
				converter.OnConversionTick(this);
			}
			if (_convertQueue.Count == 0)
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, this, (object? self) =>
				{
					((ResourceConverterManager)self).FixedUpdatingEnabled = false;
				});
			}
		}
	}

	private static readonly ConditionalWeakTable<Ship, ResourceConverterManager> s_managers = new ConditionalWeakTable<Ship, ResourceConverterManager>();

	private readonly IResourceStorage?[] _fromStorages;

	private readonly IResourceStorage?[] _toStorages;

	private IComponentTriggerProvider? _delayTrigger;

	private Time _convertTime = Time.NegativeInfinity;

	private Time _lastInterval;

	private bool _inQueue;

	private readonly ComponentValueProvider _lastConversionValue = new ComponentValueProvider();

	/// <summary>
	/// Gets the rules for this resource converter.
	/// </summary>
	public new ResourceConverterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ResourceConverterRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets whether this component has state that should be saved and loaded.
	/// </summary>
	public override bool HasSaveState => true;

	/// <summary>
	/// Gets whether this toggle is currently on.
	/// </summary>
	public bool IsToggleOn
	{
		get;
		private set
		{
			if (value != field)
			{
				field = value;
				ToggleChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	/// <summary>
	/// Gets whether it is anticipated for the toggle to be on in the near future.
	/// </summary>
	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	/// <summary>
	/// Gets the current value.
	/// </summary>
	float IComponentValueProvider.Value
	{
		get
		{
			if (IsOperational)
			{
				Time prevConvertTime = _convertTime - Rules.Interval.GetValue(Part, 1f);
				return Mathx.InverseLerp(prevConvertTime, _convertTime, Sim.LogicalTime);
			}
			return 1f - _convertTime / Rules.Interval.GetValue(Part, 1f);
		}
	}

	/// <summary>
	/// Invoked when the IsToggleOn property changes.
	/// </summary>
	public event EventHandler<EventArgs>? ToggleChanged;

	/// <summary>
	/// Invoked when the Value property changes.
	/// </summary>
	event EventHandler<EventArgs> IComponentValueProvider.ValueChanged
	{
		add
		{
			throw new NotSupportedException("Cannot register/unregister for the ResourceConverter.ValueChanged event.");
		}
		remove
		{
			throw new NotSupportedException("Cannot register/unregister for the ResourceConverter.ValueChanged event.");
		}
	}

	/// <summary>
	/// Invoked when any listening components should trigger their actions.
	/// </summary>
	public event EventHandler<TriggerEventArgs>? Triggered;

	/// <summary>
	/// Creates a new resource converter part component.
	/// </summary>
	public ResourceConverter(ResourceConverterRules rules)
		: base(rules)
	{
		_fromStorages = new IResourceStorage[rules.From.Count];
		_toStorages = new IResourceStorage[rules.To.Count];
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_convertTime.GetIntegrityHash(iHash);
	}

	bool IPartComponentValue.TryGetValueProvider(ID<float> valueID, [NotNullWhen(true)] out IComponentValueProvider? valueProvider)
	{
		if (valueID == ResourceConverterRules.LastConversionID)
		{
			valueProvider = _lastConversionValue;
			return true;
		}
		valueProvider = null;
		return false;
	}

	/// <summary>
	/// Writes the state of this PartComponent to the specified GenericSerialWriter.
	/// </summary>
	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		Time remainingConvertTime = (IsOperational ? (_convertTime - Sim.LogicalTime) : _convertTime);
		writer.WriteToPath("RemainingConvertTime", remainingConvertTime);
	}

	/// <summary>
	/// Reads the state of this PartComponent from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		Time remainingConvertTime = reader.ReadOptionalFromPath("RemainingConvertTime", Time.NegativeInfinity);
		_convertTime = (IsOperational ? (Sim.LogicalTime + remainingConvertTime) : remainingConvertTime);
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			_fromStorages[i] = part.GetComponent<IResourceStorage>(Rules.From[i].Storage);
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			_toStorages[j] = part.GetComponent<IResourceStorage>(Rules.To[j].Storage);
		}
		if (Rules.DelayTrigger != null)
		{
			_delayTrigger = Rules.DelayTrigger.Get(part);
			_delayTrigger.Triggered += OnDelayTriggered;
		}
		if (Rules.Interval.IsModifiable)
		{
			part.BuffAdded += OnPartBuffsChanged;
			part.BuffUpdated += OnPartBuffsChanged;
			part.BuffRemoved += OnPartBuffsChanged;
			part.StatusInfoPopulated += OnStatusesChanged;
			part.StatusInfoValueChanged += OnStatusesChanged;
			part.StatusInfoEmptied += OnStatusesChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			_fromStorages[i] = null;
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			_toStorages[j] = null;
		}
		if (_delayTrigger != null)
		{
			_delayTrigger.Triggered -= OnDelayTriggered;
			_delayTrigger = null;
		}
		if (Rules.Interval.IsModifiable)
		{
			part.BuffAdded -= OnPartBuffsChanged;
			part.BuffUpdated -= OnPartBuffsChanged;
			part.BuffRemoved -= OnPartBuffsChanged;
			part.StatusInfoPopulated -= OnStatusesChanged;
			part.StatusInfoValueChanged -= OnStatusesChanged;
			part.StatusInfoEmptied -= OnStatusesChanged;
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		if (_convertTime <= Time.Zero)
		{
			Time interval = Rules.Interval.GetValue(Part, 1f);
			_convertTime = Rules.InitialDelay?.GetValue(Part, 1f) ?? interval;
			_lastInterval = interval;
		}
		_convertTime += Sim.LogicalTime;
		ResourceConverterManager manager = GetManager();
		manager.EnqueueConversion(this);
		IsToggleOn = WantsResourceConversion();
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		IsToggleOn = false;
		_convertTime = Mathx.Max(_convertTime - Sim.LogicalTime, float.Epsilon);
		ResourceConverterManager manager = GetManager();
		manager.RemoveQueuedConversion(this);
	}

	/// <summary>
	/// Called every time this ResourceConverter should check to see if it can convert resources.
	/// </summary>
	private void OnConversionTick(ResourceConverterManager manager)
	{
		if (WantsResourceConversion())
		{
			_RemoveFromStorages();
			for (int i = 0; i < _toStorages.Length; i++)
			{
				_toStorages[i].AddResources(Rules.To[i].Quantity.GetValue(Part, 1f));
			}
			Triggered?.Invoke(this, TriggerEventArgs.Default);
			if (IsOperational)
			{
				IsToggleOn = WantsResourceConversion();
			}
		}
		else
		{
			IsToggleOn = false;
			_lastConversionValue.Value = 0f;
		}
		Time interval = Rules.Interval.GetValue(Part, 1f);
		_convertTime += interval;
		_lastInterval = interval;
		if (IsOperational)
		{
			manager.EnqueueConversion(this);
		}
		void _RemoveFromStorages()
		{
			int total = 0;
			for (int j = 0; j < _fromStorages.Length; j++)
			{
				IResourceStorage storage = _fromStorages[j];
				int amount = -Rules.From[j].Quantity.GetValue(Part, 1f);
				total += Mathx.Clamp(storage.Resources + amount, 0, storage.MaxResources) - storage.Resources;
				_fromStorages[j].AddResources(amount);
			}
			_lastConversionValue.Value = -total;
		}
	}

	/// <summary>
	/// Returns whether a resource conversion is currently desired.
	/// </summary>
	private bool WantsResourceConversion()
	{
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			int quantity = Rules.From[i].MinQuantityForConversion?.GetValue(Part, 1f) ?? Rules.From[i].Quantity.GetValue(Part, 1f);
			if (_fromStorages[i].ResourcesReadyToUse < quantity)
			{
				return false;
			}
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			int quantity2 = Rules.To[j].MinQuantityForConversion?.GetValue(Part, 1f) ?? 1;
			IResourceStorage s = _toStorages[j];
			int resources = (Rules.To[j].CheckAnticipatedCapacity ? s.AnticipatedResources : s.Resources);
			if (resources > s.MaxResources - quantity2)
			{
				return false;
			}
			if (Rules.CheckResourceLimits)
			{
				int totalResources = Ship.Resources.GetResourceTotal(s.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true);
				int totalCapacity = Ship.Resources.GetCapacityTotal(s.ResourceType);
				int desired = Ship.Metadata.GetResourceDesire(s.ResourceType, MPValueType.Confirmed);
				if (desired > 0)
				{
					totalCapacity = Mathx.Min(totalCapacity, desired);
				}
				if (totalResources > totalCapacity - quantity2)
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Called when a delay has been triggered.
	/// </summary>
	private void OnDelayTriggered(object? sender, EventArgs e)
	{
		if (IsOperational)
		{
			_convertTime = Sim.LogicalTime + Rules.DelayAfterTrigger.GetValue(Part, 1f);
			ResourceConverterManager manager = GetManager();
			manager.RemoveQueuedConversion(this);
			manager.EnqueueConversion(this);
		}
	}

	private void OnStatusesChanged(object? sender, StatusLocationEventArgs e)
	{
		if (Rules.Interval.IsModifiedBy(e.LocationInfo.StatusType))
		{
			OnIntervalPotentiallyChanged();
		}
	}

	private void OnPartBuffsChanged(BuffType buffType, float value)
	{
		if (Rules.Interval.IsModifiedBy(buffType))
		{
			OnIntervalPotentiallyChanged();
		}
	}

	private void OnIntervalPotentiallyChanged()
	{
		Time interval = Rules.Interval.GetValue(Part, 1f);
		if (interval.Equals(_lastInterval))
		{
			return;
		}
		if (_convertTime <= 0f)
		{
			_lastInterval = interval;
			return;
		}
		Time delta = interval - _lastInterval;
		_convertTime += delta;
		_lastInterval = interval;
		if (IsOperational)
		{
			ResourceConverterManager manager = GetManager();
			manager.RemoveQueuedConversion(this);
			manager.EnqueueConversion(this);
		}
	}

	/// <summary>
	/// Returns the ResourceConverterManager for this ResourceConverter's ship.
	/// </summary>
	private ResourceConverterManager GetManager()
	{
		if (!s_managers.TryGetValue(Ship, out ResourceConverterManager manager))
		{
			manager = new ResourceConverterManager(Ship);
			Ship ship = Ship;
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				ship.Components.Add(manager);
			});
			s_managers.Add(Ship, manager);
		}
		return manager;
	}
}
