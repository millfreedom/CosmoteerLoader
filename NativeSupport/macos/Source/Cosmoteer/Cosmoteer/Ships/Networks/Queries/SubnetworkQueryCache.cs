using System.Collections.Generic;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks.Queries;

internal class SubnetworkQueryCache<TPart, TComponent> : ISubnetworkQueryCache where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private Dictionary<PartNetworkResourceQuery, SubnetworkResourceSourceQueryResult<TPart, TComponent>>? _resourceSourceQueries;

	private Dictionary<PartNetworkResourceQuery, SubnetworkResourceSinkQueryResult<TPart, TComponent>>? _resourceSinkQueries;

	private Dictionary<PartNetworkValueQuery, SubnetworkValueQueryResult<TPart, TComponent>>? _valueQueries;

	private Dictionary<PartNetworkToggleQuery, SubnetworkToggleQueryResult<TPart, TComponent>>? _toggleQueries;

	private Dictionary<PartNetworkTriggerQuery, SubnetworkTriggerQueryResult<TPart, TComponent>>? _triggerQueries;

	public PartSubnetwork<TPart, TComponent> Subnetwork { get; }

	public bool ResourceOperationOngoing { get; private set; }

	public SubnetworkQueryCache(PartSubnetwork<TPart, TComponent> subnetwork)
	{
		Subnetwork = subnetwork;
	}

	public ISubnetworkResourceSourceQueryResult QueryResourceSources(PartNetworkResourceQuery query)
	{
		if (_resourceSourceQueries == null)
		{
			_resourceSourceQueries = new Dictionary<PartNetworkResourceQuery, SubnetworkResourceSourceQueryResult<TPart, TComponent>>();
		}
		if (!_resourceSourceQueries.TryGetValue(query, out SubnetworkResourceSourceQueryResult<TPart, TComponent> result))
		{
			_resourceSourceQueries.Add(query, result = new SubnetworkResourceSourceQueryResult<TPart, TComponent>(this, query));
			if (!Subnetwork.IsUpdating)
			{
				result.Build(Subnetwork);
			}
		}
		return result;
	}

	public ISubnetworkResourceSinkQueryResult QueryResourceSinks(PartNetworkResourceQuery query)
	{
		if (_resourceSinkQueries == null)
		{
			_resourceSinkQueries = new Dictionary<PartNetworkResourceQuery, SubnetworkResourceSinkQueryResult<TPart, TComponent>>();
		}
		if (!_resourceSinkQueries.TryGetValue(query, out SubnetworkResourceSinkQueryResult<TPart, TComponent> result))
		{
			_resourceSinkQueries.Add(query, result = new SubnetworkResourceSinkQueryResult<TPart, TComponent>(this, query));
			if (!Subnetwork.IsUpdating)
			{
				result.Build(Subnetwork);
			}
		}
		return result;
	}

	public ISubnetworkValueQueryResult QueryValues(PartNetworkValueQuery query)
	{
		if (_valueQueries == null)
		{
			_valueQueries = new Dictionary<PartNetworkValueQuery, SubnetworkValueQueryResult<TPart, TComponent>>();
		}
		if (!_valueQueries.TryGetValue(query, out SubnetworkValueQueryResult<TPart, TComponent> result))
		{
			_valueQueries.Add(query, result = new SubnetworkValueQueryResult<TPart, TComponent>(this, query));
			if (!Subnetwork.IsUpdating)
			{
				result.Build(Subnetwork);
			}
		}
		return result;
	}

	public ISubnetworkToggleQueryResult QueryToggles(PartNetworkToggleQuery query)
	{
		if (_toggleQueries == null)
		{
			_toggleQueries = new Dictionary<PartNetworkToggleQuery, SubnetworkToggleQueryResult<TPart, TComponent>>();
		}
		if (!_toggleQueries.TryGetValue(query, out SubnetworkToggleQueryResult<TPart, TComponent> result))
		{
			_toggleQueries.Add(query, result = new SubnetworkToggleQueryResult<TPart, TComponent>(this, query));
			if (!Subnetwork.IsUpdating)
			{
				result.Build(Subnetwork);
			}
		}
		return result;
	}

	public ISubnetworkTriggerQueryResult QueryTriggers(PartNetworkTriggerQuery query)
	{
		if (_triggerQueries == null)
		{
			_triggerQueries = new Dictionary<PartNetworkTriggerQuery, SubnetworkTriggerQueryResult<TPart, TComponent>>();
		}
		if (!_triggerQueries.TryGetValue(query, out SubnetworkTriggerQueryResult<TPart, TComponent> result))
		{
			_triggerQueries.Add(query, result = new SubnetworkTriggerQueryResult<TPart, TComponent>(query));
			if (!Subnetwork.IsUpdating)
			{
				result.Build(Subnetwork);
			}
		}
		return result;
	}

	public void OnResourceOperationStart()
	{
		ResourceOperationOngoing = true;
		foreach (ISubnetworkChangeListener<TPart, TComponent> queryResult in IterateAllResults())
		{
			queryResult.OnCacheResourceOperationStarted(this);
		}
	}

	public void OnResourceOperationEnd()
	{
		ResourceOperationOngoing = false;
		foreach (ISubnetworkChangeListener<TPart, TComponent> queryResult in IterateAllResults())
		{
			queryResult.OnCacheResourceOperationEnded(this);
		}
	}

	public void OnSubnetworkRebuild()
	{
		foreach (ISubnetworkChangeListener<TPart, TComponent> listener in IterateAllResults())
		{
			listener.Rebuild(Subnetwork);
		}
	}

	public void OnSubnetworkUpdated(IList<ComponentNode<TPart, TComponent>>? addedNodes, IList<ComponentNode<TPart, TComponent>>? removedNodes, IDictionary<PartSubnetwork<TPart, TComponent>, bool> subnetAccessChanges)
	{
		foreach (ISubnetworkChangeListener<TPart, TComponent> listener in IterateAllResults())
		{
			if (listener.PreferRebuild)
			{
				listener.Rebuild(Subnetwork);
			}
			else
			{
				listener.Update(addedNodes, removedNodes, subnetAccessChanges);
			}
		}
	}

	public void OnSubnetworkNodeRemoved(ComponentNode<TPart, TComponent> removedNode)
	{
		foreach (ISubnetworkChangeListener<TPart, TComponent> listener in IterateAllResults())
		{
			if (listener.PreferRebuild)
			{
				listener.Rebuild(Subnetwork);
			}
			else
			{
				listener.OnNodeRemoved(removedNode);
			}
		}
	}

	public void OnAccessibleSubnetworkAdded(PartSubnetwork<TPart, TComponent> accessibleSubnet)
	{
		foreach (ISubnetworkChangeListener<TPart, TComponent> listener in IterateAllResults())
		{
			if (listener.PreferRebuild)
			{
				listener.Rebuild(Subnetwork);
			}
			else
			{
				listener.OnSubnetAdded(accessibleSubnet);
			}
		}
	}

	public void OnAccessibleSubnetworkRemoved(PartSubnetwork<TPart, TComponent> accessibleSubnet)
	{
		foreach (ISubnetworkChangeListener<TPart, TComponent> listener in IterateAllResults())
		{
			if (listener.PreferRebuild)
			{
				listener.Rebuild(Subnetwork);
			}
			else
			{
				listener.OnSubnetRemoved(accessibleSubnet);
			}
		}
	}

	private IEnumerable<ISubnetworkChangeListener<TPart, TComponent>> IterateAllResults()
	{
		Dictionary<PartNetworkResourceQuery, SubnetworkResourceSourceQueryResult<TPart, TComponent>>.ValueCollection sources = _resourceSourceQueries?.Values;
		if (sources != null)
		{
			foreach (SubnetworkResourceSourceQueryResult<TPart, TComponent> item in sources)
			{
				yield return item;
			}
		}
		Dictionary<PartNetworkResourceQuery, SubnetworkResourceSinkQueryResult<TPart, TComponent>>.ValueCollection sinks = _resourceSinkQueries?.Values;
		if (sinks != null)
		{
			foreach (SubnetworkResourceSinkQueryResult<TPart, TComponent> item2 in sinks)
			{
				yield return item2;
			}
		}
		Dictionary<PartNetworkValueQuery, SubnetworkValueQueryResult<TPart, TComponent>>.ValueCollection values = _valueQueries?.Values;
		if (values != null)
		{
			foreach (SubnetworkValueQueryResult<TPart, TComponent> item3 in values)
			{
				yield return item3;
			}
		}
		Dictionary<PartNetworkToggleQuery, SubnetworkToggleQueryResult<TPart, TComponent>>.ValueCollection toggles = _toggleQueries?.Values;
		if (toggles != null)
		{
			foreach (SubnetworkToggleQueryResult<TPart, TComponent> item4 in toggles)
			{
				yield return item4;
			}
		}
		Dictionary<PartNetworkTriggerQuery, SubnetworkTriggerQueryResult<TPart, TComponent>>.ValueCollection triggers = _triggerQueries?.Values;
		if (triggers == null)
		{
			yield break;
		}
		foreach (SubnetworkTriggerQueryResult<TPart, TComponent> item5 in triggers)
		{
			yield return item5;
		}
	}
}
