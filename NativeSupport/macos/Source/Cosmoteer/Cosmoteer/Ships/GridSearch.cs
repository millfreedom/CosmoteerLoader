using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Pooling;

namespace Cosmoteer.Ships;

/// <summary>
/// A 2D grid search implementation for <see cref="T:Cosmoteer.Ships.Ship" /> cells.
/// </summary>
internal class GridSearch : GridSearchBase<GridSearch.Context>
{
	/// <summary>
	/// Information about a cell found by a <see cref="T:Cosmoteer.Ships.GridSearch" /> operation.
	/// </summary>
	public struct FoundCell(IntVector2 location, float cost, float gridDistance)
	{
		public readonly IntVector2 Location = location;

		public readonly float Cost = cost;

		public readonly float GridDistance = gridDistance;
	}

	public sealed class Context : IDisposable
	{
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
					return x.Location.CompareTo(in y.Location);
				}
				return costComparison;
			}
		}

		public readonly Ship Ship;

		public readonly Parameters SearchParameters;

		public readonly IntRect Bounds;

		public readonly TempMinQueue<Node> OpenNodes = TempMinQueue<Node>.Alloc(NodeComparer.Instance);

		public readonly TempDictionary<IntVector2, Node> Nodes = TempDictionary<IntVector2, Node>.Alloc();

		public Context(IntRect bounds, Ship ship, Parameters searchParameters)
		{
			Ship = ship;
			Bounds = bounds;
			SearchParameters = searchParameters;
		}

		public void Dispose()
		{
			OpenNodes.Dispose();
			Nodes.Dispose();
		}
	}

	public sealed class Node(IntVector2 location, float cost)
	{
		public IntVector2 Location = location;

		public float Cost = cost;

		public float CostFromSource = float.PositiveInfinity;

		public float GridDistance;

		public bool Visited;
	}

	public struct Parameters(float budget, CostProvider costProvider, bool allowDiagonals = false, CellFilter? filter = null)
	{
		public float Budget = budget;

		public CostProvider CostProvider = costProvider;

		public bool AllowDiagonals = allowDiagonals;

		public CellFilter? Filter = filter;
	}

	public delegate float CostProvider(Ship ship, IntVector2 location, IntVector2? previousCell);

	public delegate bool CellFilter(Ship ship, IntVector2 location, IntVector2? previousCell);

	/// <summary>
	/// Enumerate through all cells matching <paramref name="searchParameters" /> within the part bounds of a <paramref name="ship" />.
	/// </summary>
	public IEnumerable<FoundCell> Search(IntVector2 source, Ship ship, Parameters searchParameters)
	{
		IntRect? boundingRect = ship.Parts.BoundingRect;
		if (!boundingRect.HasValue)
		{
			yield break;
		}
		IntRect boundingRect2 = boundingRect.GetValueOrDefault();
		CellFilter? filter = searchParameters.Filter;
		if (filter != null && !filter(ship, source, source))
		{
			yield break;
		}
		using Context context = new Context(boundingRect2, ship, searchParameters);
		Node sourceNode = GetOrCreateNode(context, source, source);
		sourceNode.CostFromSource = 0f;
		context.OpenNodes.Enqueue(sourceNode);
		Node currentNode;
		while (context.OpenNodes.TryDequeue(out currentNode))
		{
			yield return new FoundCell(currentNode.Location, currentNode.CostFromSource, currentNode.GridDistance);
			currentNode.Visited = true;
			if (searchParameters.AllowDiagonals)
			{
				HandleAllNeighbours(context, currentNode.Location);
			}
			else
			{
				HandleOrthogonalNeighbours(context, currentNode.Location);
			}
		}
	}

	public IEnumerable<FoundCell> Search(IntRect source, Ship ship, Parameters searchParameters)
	{
		IntRect? boundingRect = ship.Parts.BoundingRect;
		if (!boundingRect.HasValue)
		{
			yield break;
		}
		IntRect boundingRect2 = boundingRect.GetValueOrDefault();
		using Context context = new Context(boundingRect2, ship, searchParameters);
		foreach (IntVector2 sourceCell in source)
		{
			CellFilter? filter = searchParameters.Filter;
			if (filter == null || filter(ship, sourceCell, sourceCell))
			{
				Node sourceNode = GetOrCreateNode(context, sourceCell, sourceCell);
				sourceNode.CostFromSource = 0f;
				context.OpenNodes.Enqueue(sourceNode);
			}
		}
		Node currentNode;
		while (context.OpenNodes.TryDequeue(out currentNode))
		{
			yield return new FoundCell(currentNode.Location, currentNode.CostFromSource, currentNode.GridDistance);
			currentNode.Visited = true;
			if (searchParameters.AllowDiagonals)
			{
				HandleAllNeighbours(context, currentNode.Location);
			}
			else
			{
				HandleOrthogonalNeighbours(context, currentNode.Location);
			}
		}
	}

	protected override bool IsValid(Context context, IntVector2 location, IntVector2 previousCell)
	{
		if (context.Nodes.TryGetValue(location, out Node node) && node.Visited)
		{
			return false;
		}
		return context.SearchParameters.Filter?.Invoke(context.Ship, location, previousCell) ?? true;
	}

	protected override float GetCellCost(Context context, IntVector2 location, IntVector2? previousCell)
	{
		Node node = GetOrCreateNode(context, location, previousCell);
		if (!context.SearchParameters.AllowDiagonals)
		{
			return node.Cost;
		}
		if (!IsDiagonal(location, previousCell))
		{
			return node.Cost;
		}
		return node.Cost * 1.4142135f;
	}

	protected override float GetCostFromSource(Context context, IntVector2 location, IntVector2? previousCell)
	{
		Node node = GetOrCreateNode(context, location, previousCell);
		return node.CostFromSource;
	}

	protected override bool IsInBounds(Context context, IntVector2 location)
	{
		return context.Bounds.Contains(in location);
	}

	protected override void UpdateCostFromSource(Context context, IntVector2 location, float costFromSource, IntVector2 previousCell)
	{
		Node sourceNode = context.Nodes[previousCell];
		Node node = context.Nodes[location];
		node.CostFromSource = costFromSource;
		node.GridDistance = sourceNode.GridDistance + (IsDiagonal(location, previousCell) ? 1.4142135f : 1f);
		context.OpenNodes.Remove(node);
		if (costFromSource <= context.SearchParameters.Budget)
		{
			CellFilter? filter = context.SearchParameters.Filter;
			if (filter == null || filter(context.Ship, location, previousCell))
			{
				context.OpenNodes.Enqueue(node);
			}
		}
	}

	private static Node GetOrCreateNode(Context context, IntVector2 location, IntVector2? previousCell)
	{
		if (!context.Nodes.TryGetValue(location, out Node node))
		{
			node = _CreateNode();
			context.Nodes.Add(location, node);
		}
		return node;
		Node _CreateNode()
		{
			return new Node(location, context.SearchParameters.CostProvider(context.Ship, location, previousCell));
		}
	}

	private static bool IsDiagonal(IntVector2 loc, IntVector2? previousLoc)
	{
		if (previousLoc.HasValue && loc.X != previousLoc.Value.X)
		{
			return loc.Y != previousLoc.Value.Y;
		}
		return false;
	}
}
