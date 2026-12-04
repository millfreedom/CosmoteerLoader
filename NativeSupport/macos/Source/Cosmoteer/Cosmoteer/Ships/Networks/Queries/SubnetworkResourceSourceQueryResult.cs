using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling;
using Halfling.Pooling;
using Halfling.Random;

namespace Cosmoteer.Ships.Networks.Queries;

internal class SubnetworkResourceSourceQueryResult<TPart, TComponent> : BaseSubnetworkQueryResult<TPart, TComponent, IPartNetworkResourceSource, NetworkResourceSourceData, IPartNetworkResourceSource>, ISubnetworkResourceSourceQueryResult, IPartNetworkResourceSource, IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSource> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private readonly SubnetworkQueryCache<TPart, TComponent> _cache;

	private bool _suppressEvents;

	private long _availableResources;

	private long _maxResources;

	private bool _invokeOnOperationEnd;

	public PartNetworkResourceQuery Query { get; }

	public int AvailableResources => (int)Mathx.Min(2147483647L, _availableResources);

	public int MaxResources => (int)Mathx.Min(2147483647L, _maxResources);

	public IEnumerable<ID<PartNetworkCategory>>? Categories => Query.Filter.Categories;

	public ID<ResourceRules> ResourceType => Query.ResourceType;

	public event EventHandler<EventArgs>? AvailableResourcesChanged;

	public SubnetworkResourceSourceQueryResult(SubnetworkQueryCache<TPart, TComponent> cache, PartNetworkResourceQuery query)
	{
		Query = query;
		_cache = cache;
	}

	public int PullResources(int amount, MultiResourceStorageMode mode, Rand rand)
	{
		if (amount < 0)
		{
			throw new NotSupportedException("Adding resources to sources is not supported.");
		}
		if (amount == 0)
		{
			return 0;
		}
		using (TempDictionary<NetworkResourceSourceData, int> deltas = TempDictionary<NetworkResourceSourceData, int>.Alloc())
		{
			int remainder = ResourceDistributor.Distribute(_data, -amount, mode, deltas, _GetSourceValue, rand);
			if (deltas.Count == 0)
			{
				return remainder;
			}
			_suppressEvents = true;
			_cache.OnResourceOperationStart();
			foreach (var (entry, delta) in deltas)
			{
				if (entry.DataSource is ISubnetworkResourceSourceQueryResult queryResult)
				{
					queryResult.PullResources(delta, mode, rand);
				}
				else
				{
					entry.DataSource.RemoveResources(delta);
				}
				UpdateDataFor(entry.DataSource);
			}
			_suppressEvents = false;
			_cache.OnResourceOperationEnd();
			AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
			return remainder;
		}
		static int _GetSourceValue(NetworkResourceSourceData source, ResourceDistributor.ContainerValue type)
		{
			return type switch
			{
				ResourceDistributor.ContainerValue.TotalCapacity => source.MaxResources, 
				ResourceDistributor.ContainerValue.RemainingCapacity => source.MaxResources - source.AvailableResources, 
				ResourceDistributor.ContainerValue.Resources => source.AvailableResources, 
				_ => throw new ArgumentOutOfRangeException("type", type, null), 
			};
		}
	}

	public override void OnCacheResourceOperationEnded(SubnetworkQueryCache<TPart, TComponent> cache)
	{
		if (_invokeOnOperationEnd)
		{
			_invokeOnOperationEnd = false;
			AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	protected override void OnClearingForRebuild()
	{
		foreach (NetworkResourceSourceData datum in _data)
		{
			datum.DataSource.AvailableResourcesChanged -= OnAvailableResourcesChanged;
		}
		_availableResources = 0L;
		_maxResources = 0L;
	}

	protected override void OnModificationsFinished()
	{
		AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
	}

	protected override IPartNetworkResourceSource GetDataSource(PartSubnetwork<TPart, TComponent> subnet)
	{
		return subnet.Queries.QueryResourceSources(Query);
	}

	protected override NetworkResourceSourceData OnAddition(IPartNetworkResourceSource component)
	{
		component.AvailableResourcesChanged += OnAvailableResourcesChanged;
		_availableResources += component.AvailableResources;
		_maxResources += component.MaxResources;
		return new NetworkResourceSourceData(component, component.AvailableResources, component.MaxResources);
	}

	protected override void OnRemoval(IPartNetworkResourceSource component, in NetworkResourceSourceData data)
	{
		component.AvailableResourcesChanged -= OnAvailableResourcesChanged;
		_availableResources -= data.AvailableResources;
		_maxResources -= data.MaxResources;
	}

	protected override bool MatchesCriteria(IPartNetworkResourceSource component)
	{
		if (component.IsProvidingSupported && component.ResourceType == Query.ResourceType)
		{
			return Query.Filter.IsMatch(component);
		}
		return false;
	}

	private void OnAvailableResourcesChanged(object? sender, EventArgs e)
	{
		if (!_suppressEvents)
		{
			if (!(sender is IPartNetworkResourceSource component))
			{
				throw new UnreachableException();
			}
			UpdateDataFor(component);
			if (_cache.ResourceOperationOngoing)
			{
				_invokeOnOperationEnd = true;
			}
			else
			{
				AvailableResourcesChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	private void UpdateDataFor(IPartNetworkResourceSource component)
	{
		int index = _dataIndices[component];
		NetworkResourceSourceData oldData = _data[index];
		_data[index] = _data[index] with
		{
			AvailableResources = component.AvailableResources,
			MaxResources = component.MaxResources
		};
		int availableResourceDelta = component.AvailableResources - oldData.AvailableResources;
		_availableResources += availableResourceDelta;
		int maxResourceDelta = component.MaxResources - oldData.MaxResources;
		_maxResources += maxResourceDelta;
	}
}
