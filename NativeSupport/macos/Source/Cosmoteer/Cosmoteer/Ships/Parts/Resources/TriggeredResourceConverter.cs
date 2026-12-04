using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Collections;
using Halfling.Scene2D;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

internal class TriggeredResourceConverter : OperationalPartComponent, IPartComponentToggle, IComponentToggleProvider, IPartComponentTrigger, IComponentTriggerProvider, IPartComponentValue, IComponentValueProvider, IAnticipatedResourceSource
{
	private class Manager : ShipComponent, IComparer<TriggeredResourceConverter>
	{
		private readonly MinQueue<TriggeredResourceConverter> _queue;

		public Manager(Ship ship)
		{
			_queue = new MinQueue<TriggeredResourceConverter>(this);
			FixedUpdateBucket = -25;
		}

		public void Enqueue(TriggeredResourceConverter converter)
		{
			if (converter._inQueue)
			{
				return;
			}
			_queue.Enqueue(converter);
			converter._inQueue = true;
			if (!FixedUpdatingEnabled)
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, this, (object? self) =>
				{
					Unsafe.As<Manager>(self).FixedUpdatingEnabled = true;
				});
			}
		}

		public void RemoveQueued(TriggeredResourceConverter converter)
		{
			_queue.Remove(converter);
			converter._inQueue = false;
		}

		int IComparer<TriggeredResourceConverter>.Compare(TriggeredResourceConverter? x, TriggeredResourceConverter? y)
		{
			return x._delayEndTime.CompareTo(y._delayEndTime);
		}

		protected sealed override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			Time time = Sim.LogicalTime;
			TriggeredResourceConverter converter;
			while (_queue.TryPeek(out converter) && time >= converter._delayEndTime)
			{
				converter = _queue.Dequeue();
				converter._inQueue = false;
				converter.OnDelayFinished(this);
			}
			if (_queue.Count == 0)
			{
				Sim.EnqueueDeterministic(Ship.UniqueID, this, (object? self) =>
				{
					Unsafe.As<Manager>(self).FixedUpdatingEnabled = false;
				});
			}
		}
	}

	private static readonly ConditionalWeakTable<Ship, Manager> s_managers = new ConditionalWeakTable<Ship, Manager>();

	private readonly IResourceStorage?[] _fromStorages;

	private readonly IResourceStorage?[] _toStorages;

	private readonly int[] _toStoragesAnticipated;

	private IComponentTriggerProvider? _trigger;

	private Time _delayEndTime = Time.NegativeInfinity;

	private bool _inQueue;

	public new TriggeredResourceConverterRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<TriggeredResourceConverterRules>(base.Rules);
		}
	}

	public override bool HasSaveState => true;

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

	bool IComponentToggleProvider.IsToggleOnAnticipated => IsToggleOn;

	float IComponentValueProvider.Value
	{
		get
		{
			if (Time.IsInfinity(_delayEndTime))
			{
				return 0f;
			}
			if (IsOperational)
			{
				Time prevConvertTime = _delayEndTime - Rules.Delay.GetValue(Part, 1f);
				return Mathx.InverseLerp(prevConvertTime, _delayEndTime, Sim.LogicalTime);
			}
			return 1f - _delayEndTime / Rules.Delay.GetValue(Part, 1f);
		}
	}

	public event EventHandler<EventArgs>? ToggleChanged;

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

	public event EventHandler<TriggerEventArgs>? Triggered;

	public TriggeredResourceConverter(TriggeredResourceConverterRules rules)
		: base(rules)
	{
		_fromStorages = new IResourceStorage[rules.From.Count];
		_toStorages = new IResourceStorage[rules.To.Count];
		_toStoragesAnticipated = new int[rules.To.Count];
	}

	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_delayEndTime.GetIntegrityHash(iHash);
	}

	public int GetAnticipatedResourcesFor(IResourceStorage storage)
	{
		for (int i = 0; i < _toStoragesAnticipated.Length; i++)
		{
			if (_toStorages[i] == storage)
			{
				return _toStoragesAnticipated[i];
			}
		}
		return 0;
	}

	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		if (!Time.IsInfinity(_delayEndTime))
		{
			Time remainingDelay = (IsOperational ? (_delayEndTime - Sim.LogicalTime) : _delayEndTime);
			writer.WriteToPath("RemainingDelay", remainingDelay);
		}
	}

	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		Time remainingDelay = reader.ReadOptionalFromPath("RemainingDelay", Time.NegativeInfinity);
		_delayEndTime = (IsOperational ? (Sim.LogicalTime + remainingDelay) : remainingDelay);
	}

	protected sealed override void OnAddedToPart2(Part part)
	{
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			_fromStorages[i] = part.GetComponent<IResourceStorage>(Rules.From[i].Storage);
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			IResourceStorage storage = part.GetComponent<IResourceStorage>(Rules.To[j].Storage);
			storage.AddAnticipatedResourceSource(this);
			_toStorages[j] = storage;
		}
		_trigger = Rules.Trigger.Get(part);
		_trigger.Triggered += OnTriggered;
	}

	protected sealed override void OnRemovedFromPart2(Part part)
	{
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			_fromStorages[i] = null;
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			IResourceStorage storage = _toStorages[j];
			storage.RemoveAnticipatedResourceSource(this);
			_toStorages[j] = null;
		}
		_trigger.Triggered -= OnTriggered;
		_trigger = null;
	}

	protected sealed override void OnOperational()
	{
		if (!Time.IsInfinity(_delayEndTime))
		{
			_delayEndTime = Sim.LogicalTime + Rules.Delay.GetValue(Part, 1f);
			Manager manager = GetManager();
			manager.Enqueue(this);
			IsToggleOn = true;
		}
	}

	protected sealed override void OnNonOperational()
	{
		IsToggleOn = false;
		if (!Time.IsInfinity(_delayEndTime))
		{
			_delayEndTime -= Sim.LogicalTime;
			Manager manager = GetManager();
			manager.RemoveQueued(this);
		}
	}

	private void OnTriggered(object? sender, TriggerEventArgs e)
	{
		if (Time.IsInfinity(_delayEndTime))
		{
			IsToggleOn = CanConvert();
			if (IsToggleOn)
			{
				_delayEndTime = Sim.LogicalTime + Rules.Delay.GetValue(Part, 1f);
				GetManager().Enqueue(this);
			}
		}
	}

	private void OnDelayFinished(Manager manager)
	{
		_delayEndTime = Time.NegativeInfinity;
		if (!TryDoConversion())
		{
			IsToggleOn = false;
			for (int i = 0; i < _toStoragesAnticipated.Length; i++)
			{
				_toStoragesAnticipated[i] = 0;
			}
		}
		else
		{
			if (!Rules.OnlyUpdateToggleOnTrigger)
			{
				IsToggleOn = false;
			}
			Triggered?.Invoke(this, TriggerEventArgs.Default);
		}
	}

	private bool CanConvert()
	{
		if (!IsOperational)
		{
			return false;
		}
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			ResourceConverterRules.ResourceInfo rules = Rules.From[i];
			IResourceStorage storage = _fromStorages[i];
			int minQuantity = rules.MinQuantityForConversion?.GetValue(Part, 1f) ?? rules.Quantity.GetValue(Part, 1f);
			if (storage.ResourcesReadyToUse < minQuantity)
			{
				return _Reset();
			}
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			if (!TryGetToQuantity(j, out var quantity))
			{
				return _Reset();
			}
			_toStoragesAnticipated[j] = quantity;
		}
		return true;
		bool _Reset()
		{
			for (int k = 0; k < _toStoragesAnticipated.Length; k++)
			{
				_toStoragesAnticipated[k] = 0;
			}
			return false;
		}
	}

	private bool TryDoConversion()
	{
		if (!CanConvert())
		{
			return false;
		}
		for (int i = 0; i < _fromStorages.Length; i++)
		{
			ResourceConverterRules.ResourceInfo rules = Rules.From[i];
			IResourceStorage storage = _fromStorages[i];
			int maxQuantity = rules.Quantity.GetValue(Part, 1f);
			int quantity = Mathx.Clamp(maxQuantity, 0, storage.ResourcesReadyToUse);
			storage.AddResources(-quantity);
		}
		for (int j = 0; j < _toStorages.Length; j++)
		{
			int quantity2 = _toStoragesAnticipated[j];
			_toStoragesAnticipated[j] = 0;
			_toStorages[j].AddResources(quantity2);
		}
		return true;
	}

	private bool TryGetToQuantity(int toIndex, out int quantity)
	{
		quantity = 0;
		ResourceConverterRules.ResourceInfo rules = Rules.To[toIndex];
		IResourceStorage storage = _toStorages[toIndex];
		int minQuantity = rules.MinQuantityForConversion?.GetValue(Part, 1f) ?? 1;
		int resources = (rules.CheckAnticipatedCapacity ? storage.AnticipatedResources : storage.Resources);
		int remainingCapacity = storage.MaxResources - resources;
		if (remainingCapacity < minQuantity)
		{
			return false;
		}
		if (Rules.CheckResourceLimits)
		{
			int totalResources = Ship.Resources.GetResourceTotal(storage.ResourceType, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: true);
			int totalCapacity = Ship.Resources.GetCapacityTotal(storage.ResourceType);
			int desired = Ship.Metadata.GetResourceDesire(storage.ResourceType, MPValueType.Confirmed);
			if (desired > 0 && desired < totalCapacity)
			{
				totalCapacity = desired;
			}
			int remainingShipCapacity = totalCapacity - totalResources;
			if (remainingShipCapacity < minQuantity)
			{
				return false;
			}
			remainingCapacity = Mathx.Min(remainingCapacity, remainingShipCapacity);
		}
		int maxQuantity = rules.Quantity.GetValue(Part, 1f);
		quantity = Mathx.Clamp(maxQuantity, 0, remainingCapacity);
		return true;
	}

	private Manager GetManager()
	{
		if (!s_managers.TryGetValue(Ship, out Manager manager))
		{
			manager = new Manager(Ship);
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				Ship.Components.Add(manager);
			});
			s_managers.Add(Ship, manager);
		}
		return manager;
	}
}
