using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using Cosmoteer.Ships.Networks.Queries;
using Cosmoteer.Ships.Parts;
using Halfling.Collections;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// A subset of nodes within a part-network that share the same routing visibility.
/// Access to any node within the subnetwork implies access to all other nodes within the same subnetwork.
/// </summary>
internal class PartSubnetwork<TPart, TComponent> : IEnumerable<ComponentNode<TPart, TComponent>>, IEnumerable where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	/// <summary>
	/// Nodes that can be both routed from and to within the subnet.
	/// </summary>
	private readonly List<ComponentNode<TPart, TComponent>> _memberNodes = new List<ComponentNode<TPart, TComponent>>();

	/// <summary>
	/// The number of referencing border nodes for adjacent subnetworks that can be routed to from the subnet.
	/// </summary>
	private readonly Dictionary<PartSubnetwork<TPart, TComponent>, int> _accessibleSubnetworks = new Dictionary<PartSubnetwork<TPart, TComponent>, int>();

	/// <summary>
	/// The adjacent subnetworks that can route to this subnet.
	/// </summary>
	private readonly HashSet<PartSubnetwork<TPart, TComponent>> _accessibleFromSubnetworks = new HashSet<PartSubnetwork<TPart, TComponent>>();

	/// <summary>
	/// The immediate accessible nodes outside the subnetwork.
	/// </summary>
	private readonly List<ComponentNode<TPart, TComponent>> _accessibleBorderNodes = new List<ComponentNode<TPart, TComponent>>();

	private readonly Dictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> _allNodes = new Dictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags>();

	private readonly SubnetworkQueryCache<TPart, TComponent> _queryCache;

	public PartSubnetworkHandler<TPart, TComponent> SubnetworkHandler { get; }

	public ISubnetworkQueryCache Queries => _queryCache;

	public int MemberCount => _memberNodes.Count;

	public bool IsUpdating { get; private set; }

	public IReadOnlyList<ComponentNode<TPart, TComponent>> MemberNodes => _memberNodes;

	public IReadOnlyList<ComponentNode<TPart, TComponent>> AccessibleBorderNodes => _accessibleBorderNodes;

	public IReadOnlyCollection<PartSubnetwork<TPart, TComponent>> AccessibleSubnetworks => _accessibleSubnetworks.Keys;

	public IReadOnlyCollection<PartSubnetwork<TPart, TComponent>> AccessibleFromSubnetworks => _accessibleFromSubnetworks;

	public PartSubnetwork(PartSubnetworkHandler<TPart, TComponent> subnetworkHandler)
	{
		SubnetworkHandler = subnetworkHandler;
		_queryCache = new SubnetworkQueryCache<TPart, TComponent>(this);
	}

	/// <summary>
	/// Populates the subnetwork by exploring from an <paramref name="originNode" />.
	/// </summary>
	public void PopulateFrom(ComponentNode<TPart, TComponent> originNode)
	{
		using TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> promotions = PartSubnetworkBuilder<TPart, TComponent>.BuildFrom(originNode);
		AddAllFromPromotions(promotions);
		_queryCache.OnSubnetworkRebuild();
	}

	/// <summary>
	/// Enumerates the collection of all nodes outwardly accessible from the subnetwork.
	/// </summary>
	public IEnumerable<ComponentNode<TPart, TComponent>> GetAllVisibleNodes()
	{
		foreach (ComponentNode<TPart, TComponent> memberNode in _memberNodes)
		{
			yield return memberNode;
		}
		foreach (PartSubnetwork<TPart, TComponent> subnet in _accessibleSubnetworks.Keys)
		{
			foreach (ComponentNode<TPart, TComponent> allVisibleNode in subnet.GetAllVisibleNodes())
			{
				yield return allVisibleNode;
			}
		}
	}

	/// <summary>
	/// Recursively enumerates all other subnetworks that are accessible to the calling subnetwork.
	/// </summary>
	public IEnumerable<PartSubnetwork<TPart, TComponent>> GetAllDownstreamSubnetworks()
	{
		foreach (PartSubnetwork<TPart, TComponent> subnet in _accessibleSubnetworks.Keys)
		{
			yield return subnet;
			foreach (PartSubnetwork<TPart, TComponent> allDownstreamSubnetwork in subnet.GetAllDownstreamSubnetworks())
			{
				yield return allDownstreamSubnetwork;
			}
		}
	}

	/// <summary>
	/// Recursively enumerates all other subnetworks that can access the calling subnetwork.  
	/// </summary>
	public IEnumerable<PartSubnetwork<TPart, TComponent>> GetAllUpstreamSubnetworks()
	{
		foreach (PartSubnetwork<TPart, TComponent> subnet in _accessibleFromSubnetworks)
		{
			yield return subnet;
			foreach (PartSubnetwork<TPart, TComponent> allUpstreamSubnetwork in subnet.GetAllUpstreamSubnetworks())
			{
				yield return allUpstreamSubnetwork;
			}
		}
	}

	/// <summary>
	/// Returns whether the <paramref name="node" /> can be routed to from this subnetwork.
	/// </summary>
	public bool IsNodeVisible(ComponentNode<TPart, TComponent> node)
	{
		if (node.Subnetwork == null)
		{
			return false;
		}
		if (node.Subnetwork == this)
		{
			return true;
		}
		foreach (PartSubnetwork<TPart, TComponent> subnet in _accessibleSubnetworks.Keys)
		{
			if (subnet.IsNodeVisible(node))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether this subnetwork can be routed to from the node.
	/// Inverse of <see cref="M:Cosmoteer.Ships.Networks.PartSubnetwork`2.IsNodeVisible(Cosmoteer.Ships.Networks.ComponentNode{`0,`1})" />.
	/// </summary>
	public bool IsVisibleFromNode(ComponentNode<TPart, TComponent> node)
	{
		if (node.Subnetwork == null)
		{
			return false;
		}
		if (node.Subnetwork == this)
		{
			return true;
		}
		foreach (PartSubnetwork<TPart, TComponent> subnet in _accessibleFromSubnetworks)
		{
			if (subnet.IsVisibleFromNode(node))
			{
				return true;
			}
		}
		return false;
	}

	public bool HasNode(ComponentNode<TPart, TComponent> node)
	{
		return _allNodes.ContainsKey(node);
	}

	public void OnNetworkChanged(NetworkChangedArgs<TPart, TComponent> e)
	{
		foreach (NetworkRoute<TPart, TComponent> destroyedRoute in e.DestroyedRoutes)
		{
			if (_IsSubnetworkRoute(destroyedRoute))
			{
				Rebuild();
				return;
			}
		}
		IsUpdating = true;
		TempList<ComponentNode<TPart, TComponent>> removedNodes = null;
		using (TempDictionary<PartSubnetwork<TPart, TComponent>, bool> subnetAccessChanges = TempDictionary<PartSubnetwork<TPart, TComponent>, bool>.Alloc())
		{
			foreach (ComponentNode<TPart, TComponent> removedNode in e.RemovedComponents)
			{
				if (EnsureNodeRemoved(removedNode, out PartSubnetwork<TPart, TComponent> removedSubnet))
				{
					if (removedNodes == null)
					{
						removedNodes = TempList<ComponentNode<TPart, TComponent>>.Alloc();
					}
					removedNodes.Add(removedNode);
					if (removedSubnet != null)
					{
						subnetAccessChanges[removedSubnet] = false;
					}
				}
			}
			using TempList<ComponentNode<TPart, TComponent>> addedNodes = CheckRoutesForExtension(e.CreatedRoutes, subnetAccessChanges);
			IsUpdating = false;
			_queryCache.OnSubnetworkUpdated(addedNodes, removedNodes, subnetAccessChanges);
			removedNodes?.Dispose();
		}
		bool _IsSubnetworkRoute(NetworkRoute<TPart, TComponent> route)
		{
			if (HasNode(route.Origin))
			{
				return HasNode(route.Endpoint);
			}
			return false;
		}
	}

	/// <summary>
	/// Extends the subnetwork to include any nodes made newly accessible by <paramref name="routes" />.
	/// </summary>
	/// <returns>The collection of newly visible nodes.</returns>
	private TempList<ComponentNode<TPart, TComponent>>? CheckRoutesForExtension(IEnumerable<NetworkRoute<TPart, TComponent>> routes, Dictionary<PartSubnetwork<TPart, TComponent>, bool> subnetworkAccessChanges)
	{
		TempHashSet<ComponentNode<TPart, TComponent>> extensionSources = null;
		TempList<ComponentNode<TPart, TComponent>> addedMemberNodes = null;
		foreach (NetworkRoute<TPart, TComponent> route in routes)
		{
			_TryAddExtensionFrom(route);
		}
		if (extensionSources != null)
		{
			using TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> existingNodes = TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags>.Alloc();
			_PopulateExistingNodes(existingNodes);
			using TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> results = PartSubnetworkBuilder<TPart, TComponent>.Extend(extensionSources, existingNodes);
			addedMemberNodes = TempList<ComponentNode<TPart, TComponent>>.Alloc();
			ProcessPromotions(results, addedMemberNodes, subnetworkAccessChanges);
		}
		extensionSources?.Dispose();
		return addedMemberNodes;
		void _PopulateExistingNodes(Dictionary<ComponentNode<TPart, TComponent>, SubnetworkNodeAccessFlags> dictionary)
		{
			foreach (ComponentNode<TPart, TComponent> node in _memberNodes)
			{
				dictionary.Add(node, SubnetworkNodeAccessFlags.InboundOutbound);
			}
			foreach (ComponentNode<TPart, TComponent> node2 in _accessibleBorderNodes)
			{
				dictionary.Add(node2, SubnetworkNodeAccessFlags.Outbound);
			}
		}
		void _TryAddExtensionFrom(NetworkRoute<TPart, TComponent> networkRoute)
		{
			SubnetworkNodeAccessFlags originAccess = _allNodes.GetValueOrDefault(networkRoute.Origin);
			SubnetworkNodeAccessFlags endpointAccess = _allNodes.GetValueOrDefault(networkRoute.Endpoint);
			if (originAccess != endpointAccess)
			{
				if (originAccess.HasFlag(SubnetworkNodeAccessFlags.Outbound) && !endpointAccess.HasFlag(SubnetworkNodeAccessFlags.Outbound))
				{
					if (extensionSources == null)
					{
						extensionSources = TempHashSet<ComponentNode<TPart, TComponent>>.Alloc();
					}
					extensionSources.Add(networkRoute.Origin);
				}
				else if (endpointAccess.HasFlag(SubnetworkNodeAccessFlags.Inbound) && !originAccess.HasFlag(SubnetworkNodeAccessFlags.Inbound))
				{
					if (extensionSources == null)
					{
						extensionSources = TempHashSet<ComponentNode<TPart, TComponent>>.Alloc();
					}
					extensionSources.Add(networkRoute.Endpoint);
				}
			}
		}
	}

	private void Rebuild()
	{
		IsUpdating = true;
		_ClearNonMemberNodes();
		ComponentNode<TPart, TComponent> originNode = _GetRebuildOriginNode();
		if (originNode == null)
		{
			_RemoveMembers(_memberNodes);
			_memberNodes.Clear();
			_allNodes.Clear();
			return;
		}
		using (TempHashSet<ComponentNode<TPart, TComponent>> removedMembers = TempHashSet<ComponentNode<TPart, TComponent>>.Alloc())
		{
			removedMembers.AddRange(_memberNodes);
			_memberNodes.Clear();
			_allNodes.Clear();
			using TempDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> promotions = PartSubnetworkBuilder<TPart, TComponent>.BuildFrom(originNode);
			foreach (var (node, promotion) in promotions)
			{
				if (promotion.AccessFlags.HasFlag(SubnetworkNodeAccessFlags.InboundOutbound))
				{
					AddMemberNode(node);
					removedMembers.Remove(node);
				}
				else if (promotion.AccessFlags.HasFlag(SubnetworkNodeAccessFlags.Outbound))
				{
					AddAccessibleNode(node);
				}
			}
			_RemoveMembers(removedMembers);
			IsUpdating = false;
			_queryCache.OnSubnetworkRebuild();
		}
		void _ClearNonMemberNodes()
		{
			foreach (ComponentNode<TPart, TComponent> accessibleNode in _accessibleBorderNodes)
			{
				if (accessibleNode.ParentNode != null)
				{
					accessibleNode.SubnetworkChanged -= OnBorderNodeSubnetworkChanged;
					accessibleNode.AccessorSubnetworks.Remove(this);
					if (accessibleNode.Subnetwork != null)
					{
						RemoveAccessibleSubnetworkReference(accessibleNode.Subnetwork);
					}
				}
			}
			_accessibleBorderNodes.Clear();
		}
		ComponentNode<TPart, TComponent>? _GetRebuildOriginNode()
		{
			foreach (ComponentNode<TPart, TComponent> memberNode in _memberNodes)
			{
				if (memberNode.ParentNode != null)
				{
					return memberNode;
				}
			}
			return null;
		}
		void _RemoveMembers(IEnumerable<ComponentNode<TPart, TComponent>> toRemove)
		{
			foreach (ComponentNode<TPart, TComponent> node2 in toRemove)
			{
				if (node2.Subnetwork == this)
				{
					node2.Subnetwork = null;
				}
			}
		}
	}

	private void ProcessPromotions(IDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> promotions, List<ComponentNode<TPart, TComponent>>? newMemberNodes = null, Dictionary<PartSubnetwork<TPart, TComponent>, bool>? subnetworkAccessChanges = null)
	{
		if (_allNodes.Count == 0)
		{
			AddAllFromPromotions(promotions, newMemberNodes, subnetworkAccessChanges);
			return;
		}
		IsUpdating = true;
		foreach (var (node, promotion) in promotions)
		{
			if (promotion.AccessFlags == SubnetworkNodeAccessFlags.Inbound)
			{
				continue;
			}
			switch (promotion.OldAccessFlags)
			{
			case SubnetworkNodeAccessFlags.Outbound:
			{
				PartSubnetwork<TPart, TComponent> removedSubnet = RemoveAccessibleNode(node);
				if (removedSubnet != null && subnetworkAccessChanges != null)
				{
					subnetworkAccessChanges[removedSubnet] = false;
				}
				break;
			}
			case SubnetworkNodeAccessFlags.InboundOutbound:
				throw new InvalidOperationException("Node cannot be promoted from InboundOutbound.");
			default:
				throw new InvalidEnumArgumentException("OldAccessFlags");
			case (SubnetworkNodeAccessFlags)0:
			case SubnetworkNodeAccessFlags.Inbound:
				break;
			}
			PartSubnetwork<TPart, TComponent> addedSubnet = AddNode(node, promotion.AccessFlags);
			if (node.Subnetwork == this)
			{
				newMemberNodes?.Add(node);
			}
			if (addedSubnet != null && subnetworkAccessChanges != null)
			{
				subnetworkAccessChanges[addedSubnet] = true;
			}
		}
		IsUpdating = false;
	}

	private void AddAllFromPromotions(IDictionary<ComponentNode<TPart, TComponent>, SubnetworkNodePromotion> promotions, List<ComponentNode<TPart, TComponent>>? newMemberNodes = null, Dictionary<PartSubnetwork<TPart, TComponent>, bool>? subnetworkAccessChanges = null)
	{
		IsUpdating = true;
		foreach (var (node, promotion) in promotions)
		{
			if (promotion.AccessFlags != SubnetworkNodeAccessFlags.Inbound)
			{
				PartSubnetwork<TPart, TComponent> subnet = AddNode(node, promotion.AccessFlags);
				if (node.Subnetwork == this)
				{
					newMemberNodes?.Add(node);
				}
				if (subnetworkAccessChanges != null && subnet != null)
				{
					subnetworkAccessChanges[subnet] = true;
				}
			}
		}
		IsUpdating = false;
	}

	private bool EnsureNodeRemoved(ComponentNode<TPart, TComponent> node, out PartSubnetwork<TPart, TComponent>? inaccessibleSubnetwork)
	{
		inaccessibleSubnetwork = null;
		if (!_allNodes.Remove(node, out var accessFlags))
		{
			return false;
		}
		inaccessibleSubnetwork = RemoveNode(node, accessFlags);
		return true;
	}

	/// <summary>
	/// Adds a node to the network.
	/// </summary>
	/// <returns>The newly accessible subnetwork, if relevant.</returns>
	private PartSubnetwork<TPart, TComponent>? AddNode(ComponentNode<TPart, TComponent> node, SubnetworkNodeAccessFlags accessFlags)
	{
		if (accessFlags.HasFlag(SubnetworkNodeAccessFlags.InboundOutbound))
		{
			AddMemberNode(node);
			return null;
		}
		if (accessFlags.HasFlag(SubnetworkNodeAccessFlags.Outbound))
		{
			return AddAccessibleNode(node);
		}
		throw new InvalidEnumArgumentException("accessFlags", (int)accessFlags, typeof(SubnetworkNodeAccessFlags));
	}

	/// <summary>
	/// Removes a node from the subnetwork and returns the now inaccessible subnetwork if relevant.
	/// </summary>
	private PartSubnetwork<TPart, TComponent>? RemoveNode(ComponentNode<TPart, TComponent> node, SubnetworkNodeAccessFlags accessFlags)
	{
		if (accessFlags.HasFlag(SubnetworkNodeAccessFlags.InboundOutbound))
		{
			RemoveMemberNode(node);
			return null;
		}
		if (accessFlags.HasFlag(SubnetworkNodeAccessFlags.Outbound))
		{
			return RemoveAccessibleNode(node);
		}
		throw new InvalidOperationException();
	}

	private void AddMemberNode(ComponentNode<TPart, TComponent> node)
	{
		_memberNodes.Add(node);
		_allNodes.Add(node, SubnetworkNodeAccessFlags.InboundOutbound);
		if (node.Subnetwork != this)
		{
			node.Subnetwork?.OnMemberNodeTransferred(node);
			node.Subnetwork = this;
		}
	}

	/// <summary>
	/// Adds an accessible node to the subnetwork and returns its newly accessible subnetwork, if relevant.
	/// </summary>
	private PartSubnetwork<TPart, TComponent>? AddAccessibleNode(ComponentNode<TPart, TComponent> node)
	{
		_accessibleBorderNodes.Add(node);
		_allNodes.Add(node, SubnetworkNodeAccessFlags.Outbound);
		node.AccessorSubnetworks.Add(this);
		node.SubnetworkChanged += OnBorderNodeSubnetworkChanged;
		if (node.Subnetwork == null || !AddAccessibleSubnetworkReference(node.Subnetwork))
		{
			return null;
		}
		return node.Subnetwork;
	}

	/// <summary>
	/// Increases the ref count for an accessible <paramref name="subnetwork" /> and returns whether the subnetwork is newly accessible.
	/// </summary>
	private bool AddAccessibleSubnetworkReference(PartSubnetwork<TPart, TComponent> subnetwork)
	{
		if (_accessibleSubnetworks.TryGetValue(subnetwork, out var refCount))
		{
			_accessibleSubnetworks[subnetwork] = refCount + 1;
			return false;
		}
		_accessibleSubnetworks.Add(subnetwork, 1);
		subnetwork._accessibleFromSubnetworks.Add(this);
		return true;
	}

	private void RemoveMemberNode(ComponentNode<TPart, TComponent> node)
	{
		bool removed = _memberNodes.Remove(node);
		_allNodes.Remove(node);
		node.Subnetwork = null;
	}

	/// <summary>
	/// Removes an accessible node from the subnetwork and returns its now inaccessible subnetwork, if relevant.
	/// </summary>
	private PartSubnetwork<TPart, TComponent>? RemoveAccessibleNode(ComponentNode<TPart, TComponent> node)
	{
		bool removed = _accessibleBorderNodes.Remove(node);
		_allNodes.Remove(node);
		node.AccessorSubnetworks.Remove(this);
		node.SubnetworkChanged -= OnBorderNodeSubnetworkChanged;
		if (node.Subnetwork == null || !RemoveAccessibleSubnetworkReference(node.Subnetwork))
		{
			return null;
		}
		return node.Subnetwork;
	}

	/// <summary>
	/// Reduces the ref count for an accessible <paramref name="subnetwork" /> and returns whether the subnetwork is no longer accessible.
	/// </summary>
	private bool RemoveAccessibleSubnetworkReference(PartSubnetwork<TPart, TComponent> subnetwork)
	{
		int refCount = _accessibleSubnetworks[subnetwork];
		if (refCount > 1)
		{
			_accessibleSubnetworks[subnetwork] = refCount - 1;
			return false;
		}
		_accessibleSubnetworks.Remove(subnetwork);
		subnetwork._accessibleFromSubnetworks.Remove(this);
		return true;
	}

	private void OnMemberNodeTransferred(ComponentNode<TPart, TComponent> node)
	{
		RemoveMemberNode(node);
		_queryCache.OnSubnetworkNodeRemoved(node);
	}

	private void OnBorderNodeSubnetworkChanged(object? sender, SubnetworkChangedArgs<TPart, TComponent> e)
	{
		if (e.OldSubnetwork != null && RemoveAccessibleSubnetworkReference(e.OldSubnetwork))
		{
			_queryCache.OnAccessibleSubnetworkRemoved(e.OldSubnetwork);
		}
		if (!(sender is ComponentNode<TPart, TComponent> componentNode))
		{
			return;
		}
		PartSubnetwork<TPart, TComponent> subnet = componentNode.Subnetwork;
		if (subnet != null)
		{
			if (subnet == this)
			{
				throw new InvalidOperationException("A subnetwork cannot reference itself as 'accessible'");
			}
			if (AddAccessibleSubnetworkReference(subnet))
			{
				_queryCache.OnAccessibleSubnetworkAdded(subnet);
			}
		}
	}

	public IEnumerator<ComponentNode<TPart, TComponent>> GetEnumerator()
	{
		foreach (ComponentNode<TPart, TComponent> memberNode in _memberNodes)
		{
			yield return memberNode;
		}
		foreach (PartSubnetwork<TPart, TComponent> subnet in _accessibleSubnetworks.Keys)
		{
			foreach (ComponentNode<TPart, TComponent> item in subnet)
			{
				yield return item;
			}
		}
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}
}
