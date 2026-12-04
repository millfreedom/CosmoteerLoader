using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;

namespace Cosmoteer.Ships.Networks;

internal class PartNetworkResourceStore : BasePartNetworkComponent, IPartNetworkResourceSink, IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSink>, IPartNetworkResourceSource, IPartNetworkSearchable<IPartNetworkResourceSource>
{
	private IResourceStorage? _storage;

	private int? _cachedAvailableResources;

	private int? _cachedAvailableCapacity;

	public new PartNetworkResourceStoreRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartNetworkResourceStoreRules>(base.Rules);
		}
	}

	IEnumerable<ID<PartNetworkCategory>>? IPartNetworkFilterable.Categories => Rules.Categories;

	public ID<ResourceRules> ResourceType => Rules.ResourceType;

	public bool IsProvidingSupported => Rules.AllowProviding;

	public bool IsReceivingSupported => Rules.AllowReceiving;

	public int AvailableResources
	{
		get
		{
			int valueOrDefault = _cachedAvailableResources.GetValueOrDefault();
			if (!_cachedAvailableResources.HasValue)
			{
				valueOrDefault = CalculateAvailableResources();
				_cachedAvailableResources = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	public int AvailableCapacity
	{
		get
		{
			int valueOrDefault = _cachedAvailableCapacity.GetValueOrDefault();
			if (!_cachedAvailableCapacity.HasValue)
			{
				valueOrDefault = CalculateAvailableCapacity();
				_cachedAvailableCapacity = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	public int TotalCapacity => GetMaxResourceQuantity();

	int IPartNetworkResourceSink.Resources => AvailableResources;

	int IPartNetworkResourceSource.MaxResources => TotalCapacity;

	public event EventHandler<EventArgs>? AvailableResourcesChanged;

	public event EventHandler<EventArgs>? AvailableCapacityChanged;

	public event EventHandler<EventArgs>? TotalCapacityChanged;

	public PartNetworkResourceStore(PartNetworkResourceStoreRules rules)
		: base(rules)
	{
	}

	public void AddResources(int amount)
	{
		_storage.AddResources(amount);
	}

	public void RemoveResources(int amount)
	{
		_storage.AddResources(-amount);
	}

	public override void OnNetworkRegistered()
	{
		_storage.ResourcesChanged += OnStorageResourcesChanged;
		_storage.MaxResourcesChanged += OnStorageMaxResourcesChanged;
		AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
		AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
		TotalCapacityChanged?.Invoke(this, EventArgs.Empty);
	}

	protected override void OnAddedToPart2(Part part)
	{
		_storage = part.GetComponent<IResourceStorage>(Rules.ResourceStorage);
	}

	protected override void OnRemovedFromPart2(Part part)
	{
		_storage = null;
	}

	protected override void OnNetworkDeregistering()
	{
		_storage.ResourcesChanged -= OnStorageResourcesChanged;
		_storage.MaxResourcesChanged -= OnStorageMaxResourcesChanged;
	}

	protected override void OnNetworkDeregistered2(IShipPartNetworkManager<Part, PartComponent> network, ComponentNode<Part, PartComponent> node)
	{
		_cachedAvailableResources = null;
		_cachedAvailableCapacity = null;
	}

	private void OnStorageMaxResourcesChanged(object? sender, EventArgs e)
	{
		_cachedAvailableCapacity = null;
		if (Rules.ReservedResourceLevel > 0f && Rules.ResourceLevelsAreFractions)
		{
			_cachedAvailableResources = null;
			AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
		}
		AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
		TotalCapacityChanged?.Invoke(this, EventArgs.Empty);
	}

	private void OnStorageResourcesChanged(object? sender, EventArgs e)
	{
		_cachedAvailableResources = null;
		_cachedAvailableCapacity = null;
		AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
		AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
	}

	private int CalculateAvailableResources()
	{
		return _storage.ResourcesReadyToUse - GetReservedResourceQuantity();
	}

	private int CalculateAvailableCapacity()
	{
		if (Rules.MaxResourceLevel.HasValue)
		{
			return _storage.RemainingCapacity - GetMaxResourceQuantity();
		}
		return _storage.RemainingCapacity;
	}

	private int GetReservedResourceQuantity()
	{
		if (!Rules.ResourceLevelsAreFractions)
		{
			return (int)Rules.ReservedResourceLevel;
		}
		return (int)Mathx.Round(Mathx.Max(Rules.ReservedResourceLevel, 1f) * (float)_storage.MaxResources);
	}

	private int GetMaxResourceQuantity()
	{
		float? maxResourceLevel = Rules.MaxResourceLevel;
		if (maxResourceLevel.HasValue)
		{
			return _GetMaxFromRules();
		}
		return _storage.MaxResources;
		int _GetFractional()
		{
			return (int)Mathx.Round(Rules.MaxResourceLevel.Value * (float)_storage.MaxResources);
		}
		int _GetMaxFromRules()
		{
			return Mathx.Min(_storage.MaxResources, Rules.ResourceLevelsAreFractions ? _GetFractional() : ((int)Rules.MaxResourceLevel.Value));
		}
	}
}
