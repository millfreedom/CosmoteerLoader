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

internal class SubnetworkResourceSinkQueryResult<TPart, TComponent> : BaseSubnetworkQueryResult<TPart, TComponent, IPartNetworkResourceSink, NetworkResourceSinkData, IPartNetworkResourceSink>, ISubnetworkResourceSinkQueryResult, IPartNetworkResourceSink, IPartNetworkResourceComponent, IPartNetworkFilterable, IPartNetworkSearchable<IPartNetworkResourceSink> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private readonly SubnetworkQueryCache<TPart, TComponent> _cache;

	private bool _suppressEvents;

	private long _availableCapacity;

	private long _totalCapacity;

	private bool _invokeOnOperationEnd;

	public PartNetworkResourceQuery Query { get; }

	public int AvailableCapacity => (int)Mathx.Min(2147483647L, _availableCapacity);

	public int TotalCapacity => (int)Mathx.Min(2147483647L, _totalCapacity);

	public IEnumerable<ID<PartNetworkCategory>>? Categories => Query.Filter.Categories;

	public ID<ResourceRules> ResourceType => Query.ResourceType;

	public event EventHandler<EventArgs>? AvailableCapacityChanged;

	public event EventHandler<EventArgs>? TotalCapacityChanged;

	public SubnetworkResourceSinkQueryResult(SubnetworkQueryCache<TPart, TComponent> cache, PartNetworkResourceQuery query)
	{
		Query = query;
		_cache = cache;
	}

	public int PushResources(int amount, MultiResourceStorageMode mode, Rand rand)
	{
		if (amount < 0)
		{
			throw new NotSupportedException("Removing resources from sinks is not supported.");
		}
		if (amount == 0)
		{
			return 0;
		}
		using (TempDictionary<NetworkResourceSinkData, int> deltas = TempDictionary<NetworkResourceSinkData, int>.Alloc())
		{
			int remainder = ResourceDistributor.Distribute(_data, amount, mode, deltas, _GetSinkValue, rand);
			if (deltas.Count == 0)
			{
				return remainder;
			}
			_suppressEvents = true;
			_cache.OnResourceOperationStart();
			foreach (var (entry, delta) in deltas)
			{
				if (entry.DataSource is ISubnetworkResourceSinkQueryResult queryResult)
				{
					queryResult.PushResources(delta, mode, rand);
				}
				else
				{
					entry.DataSource.AddResources(delta);
				}
				UpdateDataFor(entry.DataSource);
			}
			_suppressEvents = false;
			_cache.OnResourceOperationEnd();
			AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
			TotalCapacityChanged?.Invoke(this, EventArgs.Empty);
			return remainder;
		}
		static int _GetSinkValue(NetworkResourceSinkData sink, ResourceDistributor.ContainerValue type)
		{
			return type switch
			{
				ResourceDistributor.ContainerValue.TotalCapacity => sink.TotalCapacity, 
				ResourceDistributor.ContainerValue.RemainingCapacity => sink.AvailableCapacity, 
				ResourceDistributor.ContainerValue.Resources => sink.DataSource.Resources, 
				_ => throw new ArgumentOutOfRangeException("type", type, null), 
			};
		}
	}

	public override void OnCacheResourceOperationEnded(SubnetworkQueryCache<TPart, TComponent> cache)
	{
		if (_invokeOnOperationEnd)
		{
			_invokeOnOperationEnd = false;
			AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
			TotalCapacityChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	protected override void OnClearingForRebuild()
	{
		foreach (NetworkResourceSinkData entry in _data)
		{
			entry.DataSource.AvailableCapacityChanged -= OnAvailableCapacityChanged;
			entry.DataSource.TotalCapacityChanged -= OnTotalCapacityChanged;
		}
		_availableCapacity = 0L;
		_totalCapacity = 0L;
	}

	protected override void OnModificationsFinished()
	{
		AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
		TotalCapacityChanged?.Invoke(this, EventArgs.Empty);
	}

	protected override IPartNetworkResourceSink GetDataSource(PartSubnetwork<TPart, TComponent> subnet)
	{
		return subnet.Queries.QueryResourceSinks(Query);
	}

	protected override NetworkResourceSinkData OnAddition(IPartNetworkResourceSink component)
	{
		component.AvailableCapacityChanged += OnAvailableCapacityChanged;
		component.TotalCapacityChanged += OnTotalCapacityChanged;
		_availableCapacity += component.AvailableCapacity;
		_totalCapacity += component.TotalCapacity;
		return new NetworkResourceSinkData(component, component.AvailableCapacity, component.TotalCapacity);
	}

	protected override void OnRemoval(IPartNetworkResourceSink component, in NetworkResourceSinkData data)
	{
		component.AvailableCapacityChanged -= OnAvailableCapacityChanged;
		component.TotalCapacityChanged -= OnTotalCapacityChanged;
		_availableCapacity -= data.AvailableCapacity;
		_totalCapacity -= data.TotalCapacity;
	}

	protected override bool MatchesCriteria(IPartNetworkResourceSink component)
	{
		if (component.IsReceivingSupported && component.ResourceType == Query.ResourceType)
		{
			return Query.Filter.IsMatch(component);
		}
		return false;
	}

	private void OnAvailableCapacityChanged(object? sender, EventArgs e)
	{
		if (!_suppressEvents)
		{
			if (!(sender is IPartNetworkResourceSink sink))
			{
				throw new UnreachableException();
			}
			UpdateDataFor(sink);
			if (_cache.ResourceOperationOngoing)
			{
				_invokeOnOperationEnd = true;
			}
			else
			{
				AvailableCapacityChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	private void OnTotalCapacityChanged(object? sender, EventArgs e)
	{
		if (!_suppressEvents)
		{
			if (!(sender is IPartNetworkResourceSink sink))
			{
				throw new UnreachableException();
			}
			UpdateDataFor(sink);
			if (_cache.ResourceOperationOngoing)
			{
				_invokeOnOperationEnd = true;
			}
			else
			{
				TotalCapacityChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	private void UpdateDataFor(IPartNetworkResourceSink sink)
	{
		int index = _dataIndices[sink];
		NetworkResourceSinkData oldData = _data[index];
		_data[index] = _data[index] with
		{
			AvailableCapacity = sink.AvailableCapacity,
			TotalCapacity = sink.TotalCapacity
		};
		int availableCapacityDelta = sink.AvailableCapacity - oldData.AvailableCapacity;
		_availableCapacity += availableCapacityDelta;
		int totalCapacityDelta = sink.TotalCapacity - oldData.TotalCapacity;
		_totalCapacity += totalCapacityDelta;
	}
}
