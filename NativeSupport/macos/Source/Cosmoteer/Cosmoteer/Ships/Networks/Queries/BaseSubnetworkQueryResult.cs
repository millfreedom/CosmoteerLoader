using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Ships.Parts;

namespace Cosmoteer.Ships.Networks.Queries;

internal abstract class BaseSubnetworkQueryResult<TPart, TComponent, TDataSource, TData, TComponentDataSource> : ISubnetworkChangeListener<TPart, TComponent> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart> where TDataSource : notnull where TData : struct, ISubnetworkQueryDataEntry<TDataSource> where TComponentDataSource : TDataSource
{
	protected List<TData> _data = new List<TData>();

	protected Dictionary<TDataSource, int> _dataIndices = new Dictionary<TDataSource, int>();

	public int DataCount => _data.Count;

	bool ISubnetworkChangeListener<TPart, TComponent>.PreferRebuild => DataCount == 0;

	/// <summary>
	/// Clears and rebuilds the results using visible nodes from a <paramref name="subnet" />.
	/// </summary>
	public void Rebuild(PartSubnetwork<TPart, TComponent> subnet)
	{
		OnClearingForRebuild();
		_data.Clear();
		_dataIndices.Clear();
		Build(subnet);
	}

	public void Build(PartSubnetwork<TPart, TComponent> subnet)
	{
		if (DataCount > 0)
		{
			throw new InvalidOperationException("The subnetwork has already been built.");
		}
		foreach (ComponentNode<TPart, TComponent> node in subnet.MemberNodes.Where((ComponentNode<TPart, TComponent> n) => n.Component.Part != null))
		{
			TryAddEntry(node);
		}
		foreach (PartSubnetwork<TPart, TComponent> accessibleSubnet in subnet.AccessibleSubnetworks)
		{
			AddQueryEntry(accessibleSubnet);
		}
		OnModificationsFinished();
	}

	public void Update(IEnumerable<ComponentNode<TPart, TComponent>>? addedNodes, IEnumerable<ComponentNode<TPart, TComponent>>? removedNodes, IDictionary<PartSubnetwork<TPart, TComponent>, bool> subnetAccessChanges)
	{
		bool updated = false;
		if (addedNodes != null)
		{
			updated |= TryAddEntries(addedNodes);
		}
		if (removedNodes != null)
		{
			updated |= TryRemoveEntries(removedNodes);
		}
		if (updated | HandleSubnetChanges(subnetAccessChanges))
		{
			OnModificationsFinished();
		}
	}

	public void OnNodeRemoved(ComponentNode<TPart, TComponent> node)
	{
		if (TryRemoveEntry(node))
		{
			OnModificationsFinished();
		}
	}

	public void OnSubnetAdded(PartSubnetwork<TPart, TComponent> subnet)
	{
		AddQueryEntry(subnet);
		OnModificationsFinished();
	}

	public void OnSubnetRemoved(PartSubnetwork<TPart, TComponent> subnet)
	{
		if (TryRemoveEntry(GetDataSource(subnet)))
		{
			OnModificationsFinished();
		}
	}

	public virtual void OnCacheResourceOperationStarted(SubnetworkQueryCache<TPart, TComponent> cache)
	{
	}

	public virtual void OnCacheResourceOperationEnded(SubnetworkQueryCache<TPart, TComponent> cache)
	{
	}

	/// <summary>
	/// Prepares for the collections to be cleared and rebuilt. Called once in lieu of <see cref="M:Cosmoteer.Ships.Networks.Queries.BaseSubnetworkQueryResult`5.OnRemoval(`2,`3@)" /> when rebuilding.
	/// </summary>
	protected abstract void OnClearingForRebuild();

	/// <summary>
	/// Finalizes changes after a batch of entry modifications.
	/// </summary>
	/// <remarks>Often appropriate for invocation of change/update events.</remarks>
	protected abstract void OnModificationsFinished();

	protected abstract TDataSource GetDataSource(PartSubnetwork<TPart, TComponent> subnet);

	protected abstract TData OnAddition(TDataSource component);

	/// <summary>
	/// Handles cleanup for a removed entry. During rebuild operations, <see cref="M:Cosmoteer.Ships.Networks.Queries.BaseSubnetworkQueryResult`5.OnClearingForRebuild" /> will be called once instead.
	/// </summary>
	protected abstract void OnRemoval(TDataSource dataSource, in TData data);

	protected abstract bool MatchesCriteria(TComponentDataSource component);

	private bool TryAddEntries(IEnumerable<ComponentNode<TPart, TComponent>> nodes)
	{
		bool updated = false;
		foreach (ComponentNode<TPart, TComponent> node in nodes)
		{
			updated = TryAddEntry(node) | updated;
		}
		return updated;
	}

	private bool TryRemoveEntries(IEnumerable<ComponentNode<TPart, TComponent>> nodes)
	{
		bool updated = false;
		foreach (ComponentNode<TPart, TComponent> node in nodes)
		{
			updated = TryRemoveEntry(node) | updated;
		}
		return updated;
	}

	private bool TryAddEntry(ComponentNode<TPart, TComponent> node)
	{
		if (!(node.Component is TComponentDataSource component) || !MatchesCriteria(component))
		{
			return false;
		}
		int index = _data.Count;
		_data.Add(OnAddition((TDataSource)(object)component));
		_dataIndices.Add((TDataSource)(object)component, index);
		return true;
	}

	private bool TryRemoveEntry(ComponentNode<TPart, TComponent> node)
	{
		if (node.Component is TDataSource dataSource)
		{
			return TryRemoveEntry(dataSource);
		}
		return false;
	}

	private bool TryRemoveEntry(TDataSource dataSource)
	{
		if (!_dataIndices.Remove(dataSource, out var index))
		{
			return false;
		}
		TData removingEntry = _data[index];
		int lastIndex = _data.Count - 1;
		if (index != lastIndex)
		{
			_data[index] = _data[lastIndex];
			_dataIndices[_data[index].DataSource] = index;
		}
		_data.RemoveAt(lastIndex);
		OnRemoval(dataSource, in removingEntry);
		return true;
	}

	private bool HandleSubnetChanges(IDictionary<PartSubnetwork<TPart, TComponent>, bool> subnetAccessChanges)
	{
		bool updated = false;
		foreach (var (subnet, flag2) in subnetAccessChanges)
		{
			if (flag2)
			{
				updated = true;
				AddQueryEntry(subnet);
			}
			else
			{
				updated |= TryRemoveEntry(GetDataSource(subnet));
			}
		}
		return updated;
	}

	private void AddQueryEntry(PartSubnetwork<TPart, TComponent> subnet)
	{
		TDataSource dataSource = GetDataSource(subnet);
		int index = _data.Count;
		_data.Add(OnAddition(dataSource));
		_dataIndices.Add(dataSource, index);
	}
}
