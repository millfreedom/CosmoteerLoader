using System;
using System.Collections.Generic;
using Cosmoteer.Ships.Parts;
using Halfling.Pooling;

namespace Cosmoteer.Ships.Networks;

internal static class PartNetworkSearch<T, TPart, TComponent> where T : IPartNetworkSearchable<T> where TPart : CommonBasePart where TComponent : class, IPartComponent<TPart>
{
	private class Context : IDisposable
	{
		public readonly TempMinQueue<Node> OpenNodes = TempMinQueue<Node>.Alloc(NodeComparer.Instance);

		public readonly TempDictionary<ComponentNode<TPart, TComponent>, Node> Nodes = TempDictionary<ComponentNode<TPart, TComponent>, Node>.Alloc();

		public void Dispose()
		{
			OpenNodes.Dispose();
			Nodes.Dispose();
		}
	}

	private sealed class Node(ComponentNode<TPart, TComponent> networkNode, NetworkRoute<TPart, TComponent>? route, Node? sourceNode)
	{
		public ComponentNode<TPart, TComponent> NetworkNode { get; } = networkNode;

		public NetworkRoute<TPart, TComponent>? SourceRoute { get; set; } = route;

		public Node? SourceNode { get; set; } = sourceNode;

		public float CostFromSource { get; set; } = float.PositiveInfinity;

		public bool Visited { get; set; }
	}

	private class NodeComparer : IComparer<Node>
	{
		public static readonly NodeComparer Instance = new NodeComparer();

		public int Compare(Node? x, Node? y)
		{
			ArgumentNullException.ThrowIfNull(x, "x");
			ArgumentNullException.ThrowIfNull(y, "y");
			int costComparison = x.CostFromSource.CompareTo(y.CostFromSource);
			if (costComparison == 0)
			{
				return -1;
			}
			return costComparison;
		}
	}

	public static IEnumerable<PartNetworkSearchResult<T, TPart, TComponent>> FindAll(ComponentNode<TPart, TComponent> origin, Func<T, bool>? predicate = null)
	{
		using (Context context = new Context())
		{
			Node originNode = GetOrCreateNode(context, origin, null, null, out var _);
			originNode.CostFromSource = 0f;
			context.OpenNodes.Enqueue(originNode);
			Node currentNode;
			while (context.OpenNodes.TryDequeue(out currentNode))
			{
				if (currentNode.NetworkNode.Component is T targetComponent && targetComponent.IsValidResult && (predicate?.Invoke(targetComponent) ?? true))
				{
					yield return _ConstructPath(currentNode, targetComponent);
				}
				currentNode.Visited = true;
				HandleRoutes(context, currentNode);
			}
		}
		static PartNetworkSearchResult<T, TPart, TComponent> _ConstructPath(Node finalNode, T finalComponent)
		{
			List<NetworkRoute<TPart, TComponent>> path = new List<NetworkRoute<TPart, TComponent>>();
			Node node = finalNode;
			while (node.SourceRoute != null)
			{
				path.Add(node.SourceRoute);
				node = node.SourceNode;
			}
			return new PartNetworkSearchResult<T, TPart, TComponent>(path, finalComponent);
		}
	}

	private static void HandleRoutes(Context context, Node sourceNode)
	{
		foreach (NetworkRoute<TPart, TComponent> route in sourceNode.NetworkNode.OutboundRoutes)
		{
			Node endNode = GetOrCreateNode(context, route.Endpoint, route, sourceNode, out var created);
			if (!endNode.Visited)
			{
				if (!created)
				{
					context.OpenNodes.Remove(endNode);
					endNode.SourceNode = sourceNode;
					endNode.SourceRoute = route;
				}
				context.OpenNodes.Enqueue(endNode);
			}
		}
	}

	private static Node GetOrCreateNode(Context context, ComponentNode<TPart, TComponent> networkNode, NetworkRoute<TPart, TComponent>? sourceRoute, Node? sourceNode, out bool created)
	{
		created = false;
		if (!context.Nodes.TryGetValue(networkNode, out Node node))
		{
			node = new Node(networkNode, sourceRoute, sourceNode);
			context.Nodes.Add(networkNode, node);
			created = true;
		}
		return node;
	}
}
