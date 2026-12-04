using System;
using System.Collections.Generic;
using System.Diagnostics;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;

namespace Cosmoteer.Ships.Networks.Queries;

internal class SubnetworkValueQueryResult<TPart, TComponent> : BaseSubnetworkQueryResult<TPart, TComponent, IPartNetworkValue, NetworkValueData, IPartNetworkValue>, ISubnetworkValueQueryResult, IPartNetworkValue, IPartComponentValue, IComponentValueProvider, IPartNetworkSearchable<IPartNetworkValue>, IPartNetworkFilterable where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private readonly SubnetworkQueryCache<TPart, TComponent> _cache;

	private bool _invokeOnOperationEnd;

	public PartNetworkValueQuery Query { get; }

	public float TotalValue { get; private set; }

	public int ValueCount => _data.Count;

	float IComponentValueProvider.Value => TotalValue;

	public IEnumerable<NetworkValueData> Data => _data;

	bool IPartNetworkValue.IsMultiValue => true;

	/// <summary>
	/// Recursively enumerates all values (including values within referenced <see cref="T:Cosmoteer.Ships.Networks.Queries.SubnetworkValueQueryResult`2" /> objects).
	/// </summary>
	public IEnumerable<float> Values
	{
		get
		{
			foreach (NetworkValueData data in Data)
			{
				if (!data.DataSource.IsMultiValue)
				{
					yield return data.Value;
					continue;
				}
				foreach (float value in data.DataSource.Values)
				{
					yield return value;
				}
			}
		}
	}

	public IEnumerable<ID<PartNetworkCategory>>? Categories => Query.Filter.Categories;

	public event EventHandler<EventArgs>? ValueChanged;

	public SubnetworkValueQueryResult(SubnetworkQueryCache<TPart, TComponent> cache, PartNetworkValueQuery query)
	{
		Query = query;
		_cache = cache;
	}

	public override void OnCacheResourceOperationEnded(SubnetworkQueryCache<TPart, TComponent> cache)
	{
		if (_invokeOnOperationEnd)
		{
			_invokeOnOperationEnd = false;
			ValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	protected override void OnClearingForRebuild()
	{
		foreach (NetworkValueData datum in _data)
		{
			datum.DataSource.ValueChanged -= OnValueChanged;
		}
		TotalValue = 0f;
	}

	protected override void OnModificationsFinished()
	{
		ValueChanged?.Invoke(this, EventArgs.Empty);
	}

	protected override IPartNetworkValue GetDataSource(PartSubnetwork<TPart, TComponent> subnet)
	{
		return subnet.Queries.QueryValues(Query);
	}

	protected override NetworkValueData OnAddition(IPartNetworkValue component)
	{
		component.ValueChanged += OnValueChanged;
		TotalValue += component.Value;
		return new NetworkValueData(component, component.Value);
	}

	protected override void OnRemoval(IPartNetworkValue component, in NetworkValueData data)
	{
		component.ValueChanged -= OnValueChanged;
		TotalValue -= component.Value;
	}

	protected override bool MatchesCriteria(IPartNetworkValue component)
	{
		return Query.Filter.IsMatch(component);
	}

	private void OnValueChanged(object? sender, EventArgs _)
	{
		if (!(sender is IPartNetworkValue value))
		{
			throw new UnreachableException();
		}
		UpdateDataFor(value);
		if (_cache.ResourceOperationOngoing)
		{
			_invokeOnOperationEnd = true;
		}
		else
		{
			ValueChanged?.Invoke(this, EventArgs.Empty);
		}
	}

	private void UpdateDataFor(IPartNetworkValue component)
	{
		int index = _dataIndices[component];
		NetworkValueData oldData = _data[index];
		_data[index] = _data[index] with
		{
			Value = component.Value
		};
		float delta = component.Value - oldData.Value;
		TotalValue += delta;
	}
}
