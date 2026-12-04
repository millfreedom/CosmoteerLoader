using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Halfling.Collections;
using Halfling.Pooling;

namespace Halfling.Pathfinding;

/// <summary>
/// Finds shortest paths between nodes using the A* algorithm.
/// </summary>
public class AStarPathfinder<TNode> : IPathfinder<TNode> where TNode : notnull
{
	/// <summary>
	/// A node stored in the open priority queue.
	/// </summary>
	private readonly struct OpenNode
	{
		public readonly TNode Node;

		public readonly float TotalEstimatedCost;

		/// <summary>
		/// Creates a new OpenNode.
		/// </summary>
		public OpenNode(TNode node, float totalEstimatedCost)
		{
			Node = node;
			TotalEstimatedCost = totalEstimatedCost;
		}
	}

	/// <summary>
	/// Compares OpenNodes for highest priority.
	/// </summary>
	private class OpenNodeComparer : IComparer<OpenNode>
	{
		public int Compare(OpenNode node1, OpenNode node2)
		{
			return Mathx.Sign(node1.TotalEstimatedCost - node2.TotalEstimatedCost);
		}
	}

	private static readonly OpenNodeComparer _comparer = new OpenNodeComparer();

	protected readonly INodeProvider<TNode> _nodeProvider;

	private readonly HashSet<TNode> _closed = new HashSet<TNode>();

	private readonly MinQueue<OpenNode> _openQueue = new MinQueue<OpenNode>(_comparer);

	private readonly HashSet<TNode> _open = new HashSet<TNode>();

	private readonly Dictionary<TNode, float> _distancesFromStart = new Dictionary<TNode, float>();

	private readonly Dictionary<TNode, TNode> _cameFrom = new Dictionary<TNode, TNode>();

	private readonly List<TNode> _prevStart = new List<TNode>();

	private bool _hasPrevStart;

	private TNode? _prevEnd;

	private bool _hasPrevEnd;

	/// <summary>
	/// Gets or sets the amount by which the heuristic is factored. A value slightly above one will vastly increase performance. The default is 1.00001.
	/// </summary>
	public float HeuristicFactor { get; set; } = 1.00001f;

	/// <summary>
	/// If enabled, state data from the previous Find* call can be used to speed up subsequent Find* calls
	/// so long as the start cell remains constant. The performance gain varies wildly. When enabled
	/// subsequent paths based on cached data may not look as "nice" but will not be any less optimal.
	/// The default is enabled.
	/// </summary>
	public bool EnableCaching { get; set; } = true;

	/// <summary>
	/// If enabled, pathfind search iterations may be limited independently for each group of nodes.
	/// The INodeProvider must implement GetGroupAndIterationLimit to define the groups and limits.
	/// </summary>
	public bool EnableGroupIterationLimits { get; set; }

	/// <summary>
	/// Gets whether the last Find* call reached the max number of iterations allowed before finding the end node
	/// or exhausting the graph.
	/// </summary>
	public bool DidReachMaxIterations { get; private set; }

	/// <summary>
	/// Creates a new AStarPathfinder.
	/// </summary>
	/// <param name="nodeProvider">A object that provides information about the nodes in the graph.</param>
	public AStarPathfinder(INodeProvider<TNode> nodeProvider)
	{
		if (nodeProvider == null)
		{
			throw new ArgumentNullException("nodeProvider");
		}
		_nodeProvider = nodeProvider;
	}

	/// <summary>
	/// Finds the shortest path between two nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="end">The ending node of the search.</param>
	/// <param name="path">The collection into which path nodes will be added in the order that they should be traversed. May be null if only the distance is desired.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>
	/// The total distance of the shortest path found, or positive infinity if no path could be found.
	/// </returns>
	public float FindShortestPath(TNode start, TNode end, ICollection<TNode>? path, int maxIterations = int.MaxValue)
	{
		if (start == null)
		{
			throw new ArgumentNullException("start");
		}
		if (end == null)
		{
			throw new ArgumentNullException("end");
		}
		float dist = FindNodeDistance(Enumerable.Repeat(start, 1), end, maxIterations);
		if (path != null && !float.IsPositiveInfinity(dist))
		{
			ReconstructPath(_cameFrom, end, path);
		}
		return dist;
	}

	/// <summary>
	/// Finds the shortest path between two nodes.
	/// </summary>
	/// <param name="start">The starting nodes of the search.</param>
	/// <param name="end">The ending node of the search.</param>
	/// <param name="path">The collection into which path nodes will be added in the order that they should be traversed. May be null if only the distance is desired.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>
	/// The total distance of the shortest path found, or positive infinity if no path could be found.
	/// </returns>
	public float FindShortestPath(IEnumerable<TNode> start, TNode end, ICollection<TNode>? path, int maxIterations = int.MaxValue)
	{
		if (start == null)
		{
			throw new ArgumentNullException("start");
		}
		if (end == null)
		{
			throw new ArgumentNullException("end");
		}
		float dist = FindNodeDistance(start, end, maxIterations);
		if (path != null && !float.IsPositiveInfinity(dist))
		{
			ReconstructPath(_cameFrom, end, path);
		}
		return dist;
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting node and all other nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting node. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(TNode End, float Distance)> FindAllShortestPaths(TNode start, Predicate<TNode>? filter = null, int maxIterations = int.MaxValue)
	{
		if (start == null)
		{
			throw new ArgumentNullException("start");
		}
		return FindAllNodeDistancePairs(Enumerable.Repeat(start, 1), filter, maxIterations);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting nodes and all other nodes.
	/// </summary>
	/// <param name="start">The starting nodes of the search.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting nodes. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(TNode End, float Distance)> FindAllShortestPaths(IEnumerable<TNode> start, Predicate<TNode>? filter = null, int maxIterations = int.MaxValue)
	{
		if (start == null)
		{
			throw new ArgumentNullException("start");
		}
		return FindAllNodeDistancePairs(start, filter, maxIterations);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting node and all other nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="optimizeTowards">Nodes will be returned in an order that tend to favor getting closer to this node.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting node. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(TNode End, float Distance)> FindAllShortestPaths(TNode start, TNode optimizeTowards, Predicate<TNode>? filter = null, int maxIterations = int.MaxValue)
	{
		if (start == null)
		{
			throw new ArgumentNullException("start");
		}
		if (optimizeTowards == null)
		{
			throw new ArgumentNullException("optimizeTowards");
		}
		return FindAllNodeDistancePairs(Enumerable.Repeat(start, 1), optimizeTowards, filter, maxIterations);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting nodes and all other nodes.
	/// </summary>
	/// <param name="start">The starting nodes of the search.</param>
	/// <param name="optimizeTowards">Nodes will be returned in an order that tend to favor getting closer to this node.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting nodes. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(TNode End, float Distance)> FindAllShortestPaths(IEnumerable<TNode> start, TNode optimizeTowards, Predicate<TNode>? filter = null, int maxIterations = int.MaxValue)
	{
		if (start == null)
		{
			throw new ArgumentNullException("start");
		}
		if (optimizeTowards == null)
		{
			throw new ArgumentNullException("optimizeTowards");
		}
		return FindAllNodeDistancePairs(start, optimizeTowards, filter, maxIterations);
	}

	/// <summary>
	/// Clears the internal cache. This should happen whenever the pathfinding graph changes.
	/// </summary>
	public void ClearCache()
	{
		_closed.Clear();
		_openQueue.Clear();
		_open.Clear();
		_distancesFromStart.Clear();
		_cameFrom.Clear();
		_prevStart.Clear();
		_hasPrevStart = false;
		_prevEnd = default;
		_hasPrevEnd = false;
	}

	/// <summary>
	/// Finds the shortest path between two nodes.
	/// </summary>
	/// <param name="start">The starting nodes of the search.</param>
	/// <param name="end">The ending node of the search.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>The distance from start to end that can be used to reconstruct the path, or null if no path was found.</returns>
	protected float FindNodeDistance(IEnumerable<TNode> start, TNode end, int maxIterations)
	{
		DidReachMaxIterations = false;
		if (!EnableCaching || !_hasPrevStart || !start.SequenceEqual(_prevStart))
		{
			_closed.Clear();
			_openQueue.Clear();
			_open.Clear();
			_distancesFromStart.Clear();
			_cameFrom.Clear();
			_prevStart.Clear();
			_hasPrevStart = true;
			_prevEnd = end;
			_hasPrevEnd = true;
			foreach (TNode node in start)
			{
				_prevStart.Add(node);
				_openQueue.Enqueue(new OpenNode(node, EstimateDistanceBetween(node, end)));
				_open.Add(node);
				_distancesFromStart[node] = 0f;
			}
		}
		else
		{
			if (_closed.Contains(end))
			{
				return _distancesFromStart[end];
			}
			if (!_hasPrevEnd || !EqualityComparer<TNode>.Default.Equals(_prevEnd, end))
			{
				_openQueue.Clear();
				foreach (TNode node2 in _open)
				{
					float estDistToEnd = EstimateDistanceBetween(node2, end);
					float totalEstDist = estDistToEnd + _distancesFromStart[node2];
					OpenNode onode = new OpenNode(node2, totalEstDist);
					_openQueue.Enqueue(onode);
				}
				_prevEnd = end;
				_hasPrevEnd = true;
			}
		}
		Unsafe.SkipInit<TempDictionary<TNode, int>>(out var iterationGroups);
		Unsafe.SkipInit<TempDictionary<int, int>>(out var groupIterations);
		if (EnableGroupIterationLimits)
		{
			iterationGroups = TempDictionary<TNode, int>.Alloc();
			groupIterations = TempDictionary<int, int>.Alloc();
		}
		try
		{
			for (int i = 0; i < maxIterations; i++)
			{
				if (_openQueue.Count <= 0)
				{
					break;
				}
				OpenNode best = _openQueue.Dequeue();
				TNode cur = best.Node;
				_open.Remove(cur);
				_closed.Add(cur);
				bool addAdjacents = true;
				if (EnableGroupIterationLimits)
				{
					_cameFrom.TryGetValue(cur, out var fromNode);
					_nodeProvider.GetGroupAndIterationLimit(fromNode, iterationGroups, cur, out var toGroup, out var groupIterationLimit);
					iterationGroups[cur] = toGroup;
					groupIterations.TryGetValue(toGroup, out var iters);
					iters = (groupIterations[toGroup] = iters + 1);
					if (iters >= groupIterationLimit)
					{
						addAdjacents = false;
					}
				}
				if (addAdjacents)
				{
					foreach (TNode adj in _nodeProvider.GetAdjacentNodes(cur))
					{
						if (_closed.Contains(adj))
						{
							continue;
						}
						float distFromStart = _distancesFromStart[cur] + _nodeProvider.GetDistanceBetween(cur, adj);
						if (!_open.Contains(adj))
						{
							float estDistToEnd2 = EstimateDistanceBetween(adj, end);
							float totalEstDist2 = estDistToEnd2 + distFromStart;
							OpenNode node3 = new OpenNode(adj, totalEstDist2);
							_openQueue.Enqueue(node3);
							_open.Add(adj);
							_distancesFromStart[adj] = distFromStart;
							_cameFrom[adj] = cur;
						}
						else if (distFromStart < _distancesFromStart[adj])
						{
							float estDistToEnd3 = EstimateDistanceBetween(adj, end);
							float totalEstDist3 = estDistToEnd3 + distFromStart;
							TNode match = adj;
							_openQueue.RemoveWhere((OpenNode oNode) => oNode.Node.Equals(match));
							OpenNode node4 = new OpenNode(adj, totalEstDist3);
							_openQueue.Enqueue(node4);
							_distancesFromStart[adj] = distFromStart;
							_cameFrom[adj] = cur;
						}
					}
				}
				if (cur.Equals(end))
				{
					return best.TotalEstimatedCost;
				}
			}
			DidReachMaxIterations = _openQueue.Count > 0;
			return float.PositiveInfinity;
		}
		finally
		{
			if (EnableGroupIterationLimits)
			{
				iterationGroups.Dispose();
				groupIterations.Dispose();
			}
		}
	}

	/// <summary>
	/// Finds the shortest path from start to all nodes.
	/// </summary>
	/// <param name="start">The starting nodes of the search.</param>
	/// <param name="filter">If not null, only the paths to those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Node/distance pairs that can be used to reconstruct the paths.</returns>
	protected IEnumerable<(TNode Node, float Distance)> FindAllNodeDistancePairs(IEnumerable<TNode> start, Predicate<TNode>? filter, int maxIterations)
	{
		DidReachMaxIterations = false;
		if (!EnableCaching || !_hasPrevStart || !start.SequenceEqual(_prevStart))
		{
			_closed.Clear();
			_openQueue.Clear();
			_open.Clear();
			_distancesFromStart.Clear();
			_cameFrom.Clear();
			_prevStart.Clear();
			_hasPrevStart = true;
			_hasPrevEnd = false;
			foreach (TNode node in start)
			{
				_prevStart.Add(node);
				_openQueue.Enqueue(new OpenNode(node, 0f));
				_open.Add(node);
				_distancesFromStart[node] = 0f;
			}
		}
		else
		{
			foreach (TNode node2 in _closed)
			{
				if (filter == null || filter(node2))
				{
					yield return (Node: node2, Distance: _distancesFromStart[node2]);
				}
			}
			if (_hasPrevEnd)
			{
				_openQueue.Clear();
				foreach (TNode node3 in _open)
				{
					OpenNode onode = new OpenNode(node3, _distancesFromStart[node3]);
					_openQueue.Enqueue(onode);
				}
				_hasPrevEnd = false;
			}
		}
		for (int i = 0; i < maxIterations; i++)
		{
			if (_openQueue.Count <= 0)
			{
				break;
			}
			OpenNode best = _openQueue.Dequeue();
			TNode cur = best.Node;
			_open.Remove(cur);
			_closed.Add(cur);
			foreach (TNode adj in _nodeProvider.GetAdjacentNodes(cur))
			{
				if (_closed.Contains(adj))
				{
					continue;
				}
				float distFromStart = _distancesFromStart[cur] + _nodeProvider.GetDistanceBetween(cur, adj);
				if (!_open.Contains(adj))
				{
					OpenNode node4 = new OpenNode(adj, distFromStart);
					_openQueue.Enqueue(node4);
					_open.Add(adj);
					_distancesFromStart[adj] = distFromStart;
					_cameFrom[adj] = cur;
				}
				else if (distFromStart < _distancesFromStart[adj])
				{
					TNode match = adj;
					_openQueue.RemoveWhere((OpenNode oNode) => oNode.Node.Equals(match));
					OpenNode node5 = new OpenNode(adj, distFromStart);
					_openQueue.Enqueue(node5);
					_distancesFromStart[adj] = distFromStart;
					_cameFrom[adj] = cur;
				}
			}
			if (filter == null || filter(cur))
			{
				yield return (Node: cur, Distance: best.TotalEstimatedCost);
			}
		}
		DidReachMaxIterations = _openQueue.Count > 0;
	}

	/// <summary>
	/// Finds the shortest path from start to all nodes.
	/// </summary>
	/// <param name="start">The starting nodes of the search.</param>
	/// <param name="optimizeTowards">Nodes will be returned in an order that tends to favor getting closer to this node.</param>
	/// <param name="filter">If not null, only the paths to those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Node/distance pairs that can be used to reconstruct the paths.</returns>
	protected IEnumerable<(TNode Node, float Distance)> FindAllNodeDistancePairs(IEnumerable<TNode> start, TNode optimizeTowards, Predicate<TNode>? filter, int maxIterations)
	{
		DidReachMaxIterations = false;
		if (!EnableCaching || !_hasPrevStart || !_hasPrevEnd || !start.SequenceEqual(_prevStart) || !optimizeTowards.Equals(_prevEnd))
		{
			_closed.Clear();
			_openQueue.Clear();
			_open.Clear();
			_distancesFromStart.Clear();
			_cameFrom.Clear();
			_prevStart.Clear();
			_hasPrevStart = true;
			_prevEnd = optimizeTowards;
			_hasPrevEnd = true;
			foreach (TNode node in start)
			{
				_prevStart.Add(node);
				_openQueue.Enqueue(new OpenNode(node, EstimateDistanceBetween(node, optimizeTowards)));
				_open.Add(node);
				_distancesFromStart[node] = 0f;
			}
		}
		else
		{
			foreach (TNode node2 in _closed)
			{
				if (filter == null || filter(node2))
				{
					yield return (Node: node2, Distance: _distancesFromStart[node2]);
				}
			}
			if (_hasPrevEnd)
			{
				ref TNode? prevEnd = ref _prevEnd;
				object obj = optimizeTowards;
				if (prevEnd.Equals(obj))
				{
					goto IL_0297;
				}
			}
			_openQueue.Clear();
			foreach (TNode node3 in _open)
			{
				float estDistToEnd = EstimateDistanceBetween(node3, optimizeTowards);
				float totalEstDist = estDistToEnd + _distancesFromStart[node3];
				OpenNode onode = new OpenNode(node3, totalEstDist);
				_openQueue.Enqueue(onode);
			}
			_prevEnd = optimizeTowards;
			_hasPrevEnd = true;
		}
		goto IL_0297;
		IL_0297:
		for (int i = 0; i < maxIterations; i++)
		{
			if (_openQueue.Count <= 0)
			{
				break;
			}
			OpenNode best = _openQueue.Dequeue();
			TNode cur = best.Node;
			_open.Remove(cur);
			_closed.Add(cur);
			foreach (TNode adj in _nodeProvider.GetAdjacentNodes(cur))
			{
				if (_closed.Contains(adj))
				{
					continue;
				}
				float distFromStart = _distancesFromStart[cur] + _nodeProvider.GetDistanceBetween(cur, adj);
				if (!_open.Contains(adj))
				{
					float estDistToEnd2 = EstimateDistanceBetween(adj, optimizeTowards);
					float totalEstDist2 = estDistToEnd2 + distFromStart;
					OpenNode node4 = new OpenNode(adj, totalEstDist2);
					_openQueue.Enqueue(node4);
					_open.Add(adj);
					_distancesFromStart[adj] = distFromStart;
					_cameFrom[adj] = cur;
				}
				else if (distFromStart < _distancesFromStart[adj])
				{
					float estDistToEnd3 = EstimateDistanceBetween(adj, optimizeTowards);
					float totalEstDist3 = estDistToEnd3 + distFromStart;
					TNode match = adj;
					_openQueue.RemoveWhere((OpenNode oNode) => oNode.Node.Equals(match));
					OpenNode node5 = new OpenNode(adj, totalEstDist3);
					_openQueue.Enqueue(node5);
					_distancesFromStart[adj] = distFromStart;
					_cameFrom[adj] = cur;
				}
			}
			if (filter == null || filter(cur))
			{
				yield return (Node: cur, Distance: best.TotalEstimatedCost);
			}
		}
		DidReachMaxIterations = _openQueue.Count > 0;
	}

	/// <summary>
	/// Returns the estimated distance between the specified nodes.
	/// </summary>
	protected float EstimateDistanceBetween(TNode n1, TNode n2)
	{
		return _nodeProvider.EstimateDistanceBetween(n1, n2) * HeuristicFactor;
	}

	/// <summary>
	/// Reconstructs a path given the specified information.
	/// </summary>
	private static void ReconstructPath(IDictionary<TNode, TNode> cameFrom, TNode end, ICollection<TNode> path)
	{
		using TempList<TNode> reversed = TempList<TNode>.Alloc();
		reversed.Add(end);
		TNode newEnd;
		while (cameFrom.TryGetValue(end, out newEnd))
		{
			end = newEnd;
			reversed.Add(end);
		}
		for (int i = reversed.Count - 1; i >= 0; i--)
		{
			path.Add(reversed[i]);
		}
	}
}
