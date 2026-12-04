using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Ships.Buffs;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Parts.Buffs;

/// <summary>
/// A part sub-component that provides buffs to other parts through chains of receivers.
/// </summary>
internal class PartFloodBuffProvider(PartFloodBuffProviderRules rules) : PartBuffProvider(rules), IBuffProvider
{
	private struct BuffNodeData(IBuffReceiver receiver)
	{
		public readonly IBuffReceiver Receiver = receiver;

		public int AreaKey = 0;
	}

	private TreeNode<BuffNodeData>? _providerNode;

	private readonly Dictionary<IBuffReceiver, TreeNode<BuffNodeData>> _receiverNodes = new Dictionary<IBuffReceiver, TreeNode<BuffNodeData>>();

	private readonly Dictionary<int, TreeNode<BuffNodeData>> _nodesByArea = new Dictionary<int, TreeNode<BuffNodeData>>();

	/// <summary>
	/// Gets the rules for this <see cref="T:Cosmoteer.Ships.Parts.Buffs.PartFloodBuffProvider" />.
	/// </summary>
	public new PartFloodBuffProviderRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartFloodBuffProviderRules>(base.Rules);
		}
	}

	bool IBuffProvider.ShouldBuff(IBuffReceiver receiver)
	{
		return _receiverNodes.ContainsKey(receiver);
	}

	void IBuffProvider.OnBuffReceiverAddedToArea(BuffManager buffManager, IBuffReceiver receiver, int? areaKey)
	{
		ExploreFromReceiver(receiver, areaKey.Value);
	}

	void IBuffProvider.OnBuffReceiverRemoved(IBuffReceiver receiver)
	{
		RemoveReceiver(receiver);
	}

	/// <summary>
	/// Returns whether a currently non-buffed receiver meets the criteria to be buffed.
	/// </summary>
	/// <param name="sourceNode">The node that the provider should use as a proxy.</param>
	/// <exception cref="T:System.ArgumentOutOfRangeException"><paramref name="areaKey" /> does not belong to a node of this provider.</exception>
	private bool ShouldAddReceiver(IBuffReceiver receiver, int areaKey, [NotNullWhen(true)] out TreeNode<BuffNodeData>? sourceNode)
	{
		if (!_nodesByArea.TryGetValue(areaKey, out sourceNode))
		{
			throw new ArgumentOutOfRangeException("areaKey");
		}
		return ShouldAddReceiver(receiver, sourceNode);
	}

	/// <inheritdoc cref="M:Cosmoteer.Ships.Parts.Buffs.PartFloodBuffProvider.ShouldAddReceiver(Cosmoteer.Ships.Buffs.IBuffReceiver,System.Int32,Halfling.Collections.TreeNode{Cosmoteer.Ships.Parts.Buffs.PartFloodBuffProvider.BuffNodeData}@)" />
	private bool ShouldAddReceiver(IBuffReceiver receiver, TreeNode<BuffNodeData> sourceNode)
	{
		if (!_receiverNodes.ContainsKey(receiver) && IsBelowChainLimit(sourceNode))
		{
			return Rules.ShouldBuff(Part, receiver.PartInfo, sourceNode.Data.Receiver.PartInfo);
		}
		return false;
	}

	private bool IsBelowChainLimit(TreeNode<BuffNodeData> sourceNode)
	{
		int? chainLengthLimit = Rules.ChainLengthLimit;
		if (chainLengthLimit.HasValue)
		{
			int valueOrDefault = chainLengthLimit.GetValueOrDefault();
			if (valueOrDefault <= 0)
			{
				return false;
			}
			TreeNode<BuffNodeData> node = sourceNode;
			int chainLength = 0;
			while (node.Parent != null)
			{
				chainLength++;
				node = node.Parent;
			}
			return chainLength < Rules.ChainLengthLimit;
		}
		return true;
	}

	/// <summary>
	/// Explores from <paramref name="receiver" /> using <paramref name="providingAreaKey" /> as a proxy, recursively exploring all chained receivers.
	/// </summary>
	private void ExploreFromReceiver(IBuffReceiver receiver, int providingAreaKey)
	{
		if (!ShouldAddReceiver(receiver, providingAreaKey, out TreeNode<BuffNodeData> sourceNode))
		{
			return;
		}
		using TempList<IBuffReceiver> intersectingReceivers = TempList<IBuffReceiver>.Alloc();
		TreeNode<BuffNodeData> receiverNode = AddReceiver(receiver, sourceNode, intersectingReceivers);
		ExploreFromNode(receiverNode, intersectingReceivers);
	}

	/// <summary>
	/// Explores the receivers in <paramref name="intersectingReceivers" /> from <paramref name="initialNode" />, recursively exploring all chained receivers.
	/// </summary>
	/// <param name="intersectingReceivers">The receivers to explore, typically those intersecting <paramref name="initialNode" />.</param>
	/// <remarks>This method modifies <paramref name="intersectingReceivers" />.</remarks>
	private void ExploreFromNode(TreeNode<BuffNodeData> initialNode, ICollection<IBuffReceiver> intersectingReceivers)
	{
		TempQueue<(IBuffReceiver receiver, TreeNode<BuffNodeData> sourceNode)> toTryAdd = TempQueue<(IBuffReceiver, TreeNode<BuffNodeData>)>.Alloc();
		try
		{
			_EnqueueReceivers(initialNode);
			(IBuffReceiver, TreeNode<BuffNodeData>) current;
			while (toTryAdd.TryDequeue(out current))
			{
				if (ShouldAddReceiver(current.Item1, current.Item2))
				{
					TreeNode<BuffNodeData> currentNode = AddReceiver(current.Item1, current.Item2, intersectingReceivers);
					_EnqueueReceivers(currentNode);
				}
			}
		}
		finally
		{
			if (toTryAdd != null)
			{
				((IDisposable)toTryAdd).Dispose();
			}
		}
		void _EnqueueReceivers(TreeNode<BuffNodeData> sourceNode)
		{
			foreach (IBuffReceiver receiver in intersectingReceivers)
			{
				toTryAdd.Enqueue((receiver, sourceNode));
			}
			intersectingReceivers.Clear();
		}
	}

	/// <summary>
	/// Non-recursively adds <paramref name="receiver" />, using <paramref name="sourceNode" /> as a proxy.
	/// </summary>
	/// <param name="intersectingReceivers">The list to fill with the receivers intersecting <paramref name="receiver" />.</param>
	/// <returns>The newly created node.</returns>
	private TreeNode<BuffNodeData> AddReceiver(IBuffReceiver receiver, TreeNode<BuffNodeData> sourceNode, ICollection<IBuffReceiver> intersectingReceivers)
	{
		TreeNode<BuffNodeData> receiverNode = sourceNode.AddChild(new BuffNodeData(receiver));
		_receiverNodes.Add(receiver, receiverNode);
		BuffManager buffManager = Ship.Parts.GetBuffManager(Rules.BuffType);
		buffManager.ProvideBuff(this, receiver);
		ref BuffNodeData data = ref receiverNode.Data;
		IntRect? approximateArea = Rules.GetApproximateArea(receiver.PartInfo);
		data.AreaKey = buffManager.AddProviderArea(this, approximateArea.HasValue ? new Rect?(approximateArea.GetValueOrDefault()) : ((Rect?)null), intersectingReceivers).Value;
		_nodesByArea.Add(receiverNode.Data.AreaKey, receiverNode);
		OnBuffReceiverAdded(receiver);
		return receiverNode;
	}

	/// <summary>
	/// Remove an existing receiver from the tree, attempting to reconnect its orphaned children.
	/// </summary>
	private void RemoveReceiver(IBuffReceiver receiverToRemove)
	{
		if (!_receiverNodes.Remove(receiverToRemove, out TreeNode<BuffNodeData> removedNode))
		{
			return;
		}
		BuffManager buffManager = Ship.Parts.GetBuffManager(Rules.BuffType);
		_nodesByArea.Remove(removedNode.Data.AreaKey);
		buffManager.RemoveProviderArea(this, removedNode.Data.AreaKey);
		removedNode.SetParent(null);
		OnBuffReceiverRemoved(removedNode.Data.Receiver);
		if (removedNode.Children.Count == 0 || !IsOperational)
		{
			return;
		}
		TempDictionary<IBuffReceiver, TreeNode<BuffNodeData>> orphanedNodes = TempDictionary<IBuffReceiver, TreeNode<BuffNodeData>>.Alloc();
		TempList<TreeNode<BuffNodeData>> children;
		try
		{
			children = TempList<TreeNode<BuffNodeData>>.Alloc();
			try
			{
				removedNode.GetChildren(children);
				foreach (TreeNode<BuffNodeData> child in children)
				{
					orphanedNodes.Add(child.Data.Receiver, child);
					child.SetParent(null);
				}
				children.Clear();
				_TryPathToOrphans();
				_RemoveNodes(orphanedNodes.Values);
			}
			finally
			{
				if (children != null)
				{
					((IDisposable)children).Dispose();
				}
			}
		}
		finally
		{
			if (orphanedNodes != null)
			{
				((IDisposable)orphanedNodes).Dispose();
			}
		}
		void _ReconnectIfOrphan(TreeNode<BuffNodeData> sourceNode, IBuffReceiver receiver)
		{
			if (orphanedNodes.TryGetValue(receiver, out TreeNode<BuffNodeData> orphan) && Rules.ShouldBuff(Part, receiver.PartInfo, sourceNode.Data.Receiver.PartInfo))
			{
				orphan.MakeRoot(children);
				orphan.SetParent(sourceNode);
				orphanedNodes.Remove(orphan.Data.Receiver);
				foreach (TreeNode<BuffNodeData> child2 in children)
				{
					orphanedNodes.Remove(child2.Data.Receiver);
				}
				children.Clear();
			}
		}
		void _RemoveNodes(IEnumerable<TreeNode<BuffNodeData>> nodes)
		{
			foreach (TreeNode<BuffNodeData> node in nodes)
			{
				_receiverNodes.Remove(node.Data.Receiver);
				_nodesByArea.Remove(node.Data.AreaKey);
				buffManager.RemoveBuff(this, node.Data.Receiver);
				buffManager.RemoveProviderArea(this, node.Data.AreaKey);
				OnBuffReceiverRemoved(node.Data.Receiver);
			}
		}
		void _TryConnectFromNode(TreeNode<BuffNodeData> node, TempList<IBuffReceiver> receivers)
		{
			receivers.Clear();
			Ship.Parts.GetBuffManager(Rules.BuffType).GetBuffReceiversForArea(Rules.GetApproximateArea(node.Data.Receiver.PartInfo).Value, receivers);
			foreach (IBuffReceiver receiver in receivers)
			{
				_ReconnectIfOrphan(node, receiver);
			}
		}
		void _TryPathToOrphans()
		{
			using TempQueue<TreeNode<BuffNodeData>> toExplore = TempQueue<TreeNode<BuffNodeData>>.Alloc();
			using TempList<IBuffReceiver> intersectingReceivers = TempList<IBuffReceiver>.Alloc();
			toExplore.Enqueue(_providerNode);
			TreeNode<BuffNodeData> node;
			while (orphanedNodes.Count > 0 && toExplore.TryDequeue(out node))
			{
				_TryConnectFromNode(node, intersectingReceivers);
				toExplore.AddRange(node.Children);
			}
		}
	}

	protected override void AddToBuffManager()
	{
		using TempList<IBuffReceiver> receivers = TempList<IBuffReceiver>.Alloc();
		Ship.Parts.GetBuffManager(Rules.BuffType).AddBuffProvider(this);
		ref BuffNodeData data = ref _providerNode.Data;
		BuffManager buffManager = Ship.Parts.GetBuffManager(Rules.BuffType);
		IntRect? approximateArea = Rules.GetApproximateArea(Part);
		data.AreaKey = buffManager.AddProviderArea(this, approximateArea.HasValue ? new Rect?(approximateArea.GetValueOrDefault()) : ((Rect?)null), receivers).Value;
		_nodesByArea.Add(_providerNode.Data.AreaKey, _providerNode);
		ExploreFromNode(_providerNode, receivers);
	}

	protected override void OnPartAttached()
	{
		_providerNode = new TreeNode<BuffNodeData>(null, new BuffNodeData(Part));
	}

	protected override void OnPartDetaching()
	{
		_providerNode = null;
		_receiverNodes.Clear();
		_nodesByArea.Clear();
	}
}
