using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Parts.Logic;
using Halfling;
using Halfling.Gui.Quick;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Combines multiple other resource storages into a single logical storage, distributing the resources between them.
/// </summary>
internal class MultiResourceStorage : BaseResourceStorage
{
	private readonly List<IResourceStorage> _storages = new List<IResourceStorage>();

	private readonly BuffMultiProxyHandler<IResourceStorage>? _viaBuffs;

	private int? _cachedResources;

	private int? _cachedMaxResources;

	private int? _cachedTotalAnticipatedResources;

	private readonly Dictionary<IResourceStorage, int> _cachedAnticipatedResourceDeltas = new Dictionary<IResourceStorage, int>();

	private bool _suppressResourcesChanged;

	/// <summary>
	/// Gets the rules for the multi resource storage component.
	/// </summary>
	public new MultiResourceStorageRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<MultiResourceStorageRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of resources in this storage.
	/// </summary>
	public override int Resources
	{
		get
		{
			if (!_cachedResources.HasValue)
			{
				long total = 0L;
				for (int i = 0; i < _storages.Count; i++)
				{
					total += _storages[i].Resources;
					if (total >= int.MaxValue)
					{
						total = 2147483647L;
						break;
					}
				}
				_cachedResources = Mathx.Min((int)total, Rules.LimitMaxResources);
			}
			return _cachedResources.Value;
		}
		set
		{
			AddResources(value - Resources);
		}
	}

	/// <summary>
	/// Gets the maximum amount of resources that this storage can hold.
	/// </summary>
	public override int MaxResources
	{
		get
		{
			if (!_cachedMaxResources.HasValue)
			{
				long total = 0L;
				for (int i = 0; i < _storages.Count; i++)
				{
					total += _storages[i].MaxResources;
					if (total >= int.MaxValue)
					{
						total = 2147483647L;
						break;
					}
				}
				_cachedMaxResources = Mathx.Min((int)total, Rules.LimitMaxResources);
			}
			return _cachedMaxResources.Value;
		}
	}

	/// <summary>
	/// Gets the amount of resources currently anticipated to be stored in the near future.
	/// </summary>
	public override int AnticipatedResources
	{
		get
		{
			int total = 0;
			for (int i = 0; i < _storages.Count; i++)
			{
				total += _storages[i].AnticipatedResources;
			}
			return total;
		}
	}

	/// <summary>
	/// Gets the amount of resources that are currently ready to use.
	/// </summary>
	public override int ResourcesReadyToUse
	{
		get
		{
			int total = 0;
			for (int i = 0; i < _storages.Count; i++)
			{
				total += _storages[i].ResourcesReadyToUse;
			}
			return total;
		}
	}

	/// <summary>
	/// Invoked when the maximum amount of storable resources in this component has changed.
	/// </summary>
	public override event EventHandler<EventArgs>? MaxResourcesChanged;

	/// <summary>
	/// Creates a new multi resource storage part component.
	/// </summary>
	public MultiResourceStorage(MultiResourceStorageRules rules)
		: base(rules)
	{
		if (Rules.ViaBuffs != null)
		{
			_viaBuffs = new BuffMultiProxyHandler<IResourceStorage>(Rules.ViaBuffs, OnViaBuffStorageAdded, OnViaBuffStorageRemoved);
		}
	}

	/// <summary>
	/// Adds the specified amount of resources to this resource storage.
	/// Specify a negative number to remove resources.
	/// </summary>
	public override void AddResources(int amount)
	{
		if (amount > 0)
		{
			DoAddResources(amount);
		}
		else if (amount < 0)
		{
			DoSubtractResources(-amount);
		}
	}

	/// <summary>
	/// Returns the amount of resources that are anticipated to be delivered by this source to the specified storage.
	/// </summary>
	public override int GetAnticipatedResourcesFor(IResourceStorage storage)
	{
		IReadOnlyList<IAnticipatedResourceSource> anticipatedSources = GetAnticipatedResourceSources();
		if (anticipatedSources == null || anticipatedSources.Count == 0)
		{
			return 0;
		}
		int totalAnticipated = 0;
		for (int i = 0; i < anticipatedSources.Count; i++)
		{
			totalAnticipated += anticipatedSources[i].GetAnticipatedResourcesFor(this);
		}
		lock (_cachedAnticipatedResourceDeltas)
		{
			if (totalAnticipated != _cachedTotalAnticipatedResources)
			{
				_cachedAnticipatedResourceDeltas.Clear();
				ResourceDistributor.Distribute(_storages, totalAnticipated, Rules.AddMode, _cachedAnticipatedResourceDeltas, GetStorageValue, Rand);
				_cachedTotalAnticipatedResources = totalAnticipated;
			}
			_cachedAnticipatedResourceDeltas.TryGetValue(storage, out var ret);
			return ret;
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		for (int i = 0; i < _storages.Count; i++)
		{
			PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_storages[i], $"#{i}");
		}
		if (_viaBuffs != null)
		{
			for (int j = 0; j < _viaBuffs.ProxiedComponents.Count; j++)
			{
				PartDebugger.DoExpandableComponentGui(gui, (PartComponent)_viaBuffs.ProxiedComponents[j], "via buff");
			}
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart2(Part part)
	{
		if (Rules.ResourceStorages != null)
		{
			for (int i = 0; i < Rules.ResourceStorages.Length; i++)
			{
				IResourceStorage storage = part.GetComponent<IResourceStorage>(Rules.ResourceStorages[i]);
				storage.ResourcesChanged += OnStorageResourcesChanged;
				storage.MaxResourcesChanged += OnStorageMaxResourcesChanged;
				storage.AddAnticipatedResourceSource(this);
				_storages.Add(storage);
			}
		}
		OnStorageResourcesChanged(null, null);
		OnStorageMaxResourcesChanged(null, null);
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart2(Part part)
	{
		_viaBuffs?.OnPartDetaching(part);
		for (int i = 0; i < _storages.Count; i++)
		{
			IResourceStorage storage = _storages[i];
			storage.ResourcesChanged -= OnStorageResourcesChanged;
			storage.MaxResourcesChanged -= OnStorageMaxResourcesChanged;
			storage.RemoveAnticipatedResourceSource(this);
		}
		_storages.Clear();
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		_viaBuffs?.OnPartAttached(Part);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching2()
	{
		_viaBuffs?.OnPartDetaching(Part);
	}

	/// <summary>
	/// Adds the specified amount of resources to the list of additions.
	/// </summary>
	private void DoAddResources(int total)
	{
		using TempDictionary<IResourceStorage, int> resourceDeltas = TempDictionary<IResourceStorage, int>.Alloc();
		ResourceDistributor.Distribute(_storages, total, Rules.AddMode, resourceDeltas, GetStorageValue, Rand);
		if (resourceDeltas.Count <= 0)
		{
			return;
		}
		_suppressResourcesChanged = true;
		foreach (KeyValuePair<IResourceStorage, int> kvp in resourceDeltas)
		{
			kvp.Key.AddResources(kvp.Value);
		}
		_suppressResourcesChanged = false;
		OnResourcesChanged();
		if (Rules.CycleStorageOnAdd)
		{
			CycleStorages();
		}
	}

	/// <summary>
	/// Converts the added resources to a single pool of resources and then subtracts the specified amount.
	/// </summary>
	private void DoSubtractResources(int total)
	{
		using TempDictionary<IResourceStorage, int> resourceDeltas = TempDictionary<IResourceStorage, int>.Alloc();
		ResourceDistributor.Distribute(_storages, -total, Rules.RemoveMode, resourceDeltas, GetStorageValue, Rand);
		if (resourceDeltas.Count <= 0)
		{
			return;
		}
		_suppressResourcesChanged = true;
		foreach (KeyValuePair<IResourceStorage, int> kvp in resourceDeltas)
		{
			kvp.Key.AddResources(-kvp.Value);
		}
		_suppressResourcesChanged = false;
		OnResourcesChanged();
		if (Rules.CycleStorageOnRemove)
		{
			CycleStorages();
		}
	}

	private static int GetStorageValue(IResourceStorage storage, ResourceDistributor.ContainerValue valueType)
	{
		return valueType switch
		{
			ResourceDistributor.ContainerValue.TotalCapacity => storage.MaxResources, 
			ResourceDistributor.ContainerValue.RemainingCapacity => storage.RemainingCapacity, 
			ResourceDistributor.ContainerValue.Resources => storage.Resources, 
			_ => throw new ArgumentOutOfRangeException("valueType", valueType, null), 
		};
	}

	/// <summary>
	/// Rotates the order of storages so that we use different storages during ties.
	/// </summary>
	private void CycleStorages()
	{
		if (_storages.Count > 0)
		{
			IResourceStorage firstStorage = _storages[0];
			_storages.RemoveAt(0);
			_storages.Add(firstStorage);
		}
	}

	/// <summary>
	/// Called when a storage is added via the buff system.
	/// </summary>
	private void OnViaBuffStorageAdded(IResourceStorage storage)
	{
		storage.ResourcesChanged += OnStorageResourcesChanged;
		storage.MaxResourcesChanged += OnStorageMaxResourcesChanged;
		storage.AddAnticipatedResourceSource(this);
		_storages.Add(storage);
		_cachedResources = null;
		_cachedMaxResources = null;
		_cachedTotalAnticipatedResources = null;
		_cachedAnticipatedResourceDeltas.Clear();
		MaxResourcesChanged?.Invoke(this, EventArgs.Empty);
		OnResourcesChanged();
	}

	/// <summary>
	/// Called when a storage is removed via the buff system.
	/// </summary>
	private void OnViaBuffStorageRemoved(IResourceStorage storage)
	{
		storage.ResourcesChanged -= OnStorageResourcesChanged;
		storage.MaxResourcesChanged -= OnStorageMaxResourcesChanged;
		storage.RemoveAnticipatedResourceSource(this);
		_storages.Remove(storage);
		_cachedResources = null;
		_cachedMaxResources = null;
		_cachedTotalAnticipatedResources = null;
		_cachedAnticipatedResourceDeltas.Clear();
		MaxResourcesChanged?.Invoke(this, EventArgs.Empty);
		OnResourcesChanged();
	}

	/// <summary>
	/// Called when the amount of resources in one of the referenced storages is changed.
	/// </summary>
	private void OnStorageResourcesChanged(object? sender, EventArgs? e)
	{
		_cachedResources = null;
		_cachedTotalAnticipatedResources = null;
		_cachedAnticipatedResourceDeltas.Clear();
		if (!_suppressResourcesChanged)
		{
			OnResourcesChanged();
		}
	}

	/// <summary>
	/// Called when the maximum amount of resources storable by one of the referenced storages is changed.
	/// </summary>
	private void OnStorageMaxResourcesChanged(object? sender, EventArgs? e)
	{
		_cachedMaxResources = null;
		_cachedTotalAnticipatedResources = null;
		_cachedAnticipatedResourceDeltas.Clear();
		MaxResourcesChanged?.Invoke(this, EventArgs.Empty);
	}
}
