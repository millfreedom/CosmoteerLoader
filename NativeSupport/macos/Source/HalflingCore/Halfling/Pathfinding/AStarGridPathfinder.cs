using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Geometry;
using Halfling.Performance;
using Halfling.Pooling;

namespace Halfling.Pathfinding;

/// <summary>
/// Finds shortest paths on a 2-dimensional grid using the A* algorithm.
/// </summary>
public class AStarGridPathfinder : IPathfinder<IntVector2>
{
	/// <summary>
	/// A node stored in the open priority queue.
	/// </summary>
	private class OpenNode
	{
		public IntVector2 Point;

		public float TotalEstimatedCost;

		public int HeapIndex;

		/// <summary>
		/// Returns whether node1 is less than node2.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool CompareLessThan(OpenNode node1, OpenNode node2)
		{
			return node1.TotalEstimatedCost < node2.TotalEstimatedCost;
		}

		/// <summary>
		/// Returns whether node1 is greater than node2.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool CompareGreaterThan(OpenNode node1, OpenNode node2)
		{
			return node1.TotalEstimatedCost > node2.TotalEstimatedCost;
		}
	}

	/// <summary>
	/// Compares OpenNode objects.
	/// </summary>
	private class OpenNodeComparer : IComparer<OpenNode?>
	{
		public static readonly OpenNodeComparer Instance = new OpenNodeComparer();

		private OpenNodeComparer()
		{
		}

		public int Compare(OpenNode? n1, OpenNode? n2)
		{
			return n1.TotalEstimatedCost.CompareTo(n2.TotalEstimatedCost);
		}
	}

	/// <summary>
	/// A version of MinQueue optimized for AStarGridPathfinder.
	/// </summary>
	private class OpenNodeQueue
	{
		public delegate float CellDistanceUpdater(AStarGridPathfinder pathfinder, IntRect start, IntRect end, IntVector2 cell);

		private readonly AStarGridPathfinder _pathfinder;

		private readonly Fast2DArray<OpenNode?> _nodesByPoint;

		private const int INIT_ARRAY_SIZE = 64;

		private OpenNode?[] _heap = new OpenNode[64];

		private int _heapCount;

		private const int OPEN_NODES_TO_ALLOC = 64;

		private readonly Queue<OpenNode> _unusedOpenNodes = new Queue<OpenNode>();

		/// <summary>
		/// Gets the number of objects contained in this OpenNodeQueue.
		/// </summary>
		public int Count => _heapCount;

		/// <summary>
		/// Creates an OpenNodeQueue for a grid of the specified size.
		/// </summary>
		public OpenNodeQueue(AStarGridPathfinder pathfinder, int width, int height)
		{
			_pathfinder = pathfinder;
			_nodesByPoint = new Fast2DArray<OpenNode>(width, height);
		}

		/// <summary>
		/// Returns whether this OpenNodeQueue contains a node for the specified point.
		/// </summary>
		public bool ContainsPoint(IntVector2 point)
		{
			return _nodesByPoint[point.X + _pathfinder.XOffset, point.Y + _pathfinder.YOffset] != null;
		}

		/// <summary>
		/// Adds the specified object into this OpenNodeQueue.
		/// </summary>
		public void Enqueue(IntVector2 point, float totalEstimatedCost)
		{
			OpenNode node = AllocOpenNode(point, totalEstimatedCost);
			AddToHeapArray(node);
			_nodesByPoint[point.X + _pathfinder.XOffset, point.Y + _pathfinder.YOffset] = node;
		}

		/// <summary>
		/// Removes and returns the smallest object in this OpenNodeQueue.
		/// </summary>
		public IntVector2 Dequeue(out float totalEstimatedCost)
		{
			OpenNode node = _heap[0];
			totalEstimatedCost = node.TotalEstimatedCost;
			RemoveAtIndex(0);
			_nodesByPoint[node.Point.X + _pathfinder.XOffset, node.Point.Y + _pathfinder.YOffset] = null;
			ReleaseOpenNode(node);
			return node.Point;
		}

		/// <summary>
		/// Updates the total estimated distance for the specified point.
		/// </summary>
		public void UpdateDistance(IntVector2 point, float totalEstimatedDistance)
		{
			OpenNode node = _nodesByPoint[point.X + _pathfinder.XOffset, point.Y + _pathfinder.YOffset];
			RemoveAtIndex(node.HeapIndex);
			node.TotalEstimatedCost = totalEstimatedDistance;
			AddToHeapArray(node);
		}

		/// <summary>
		/// Updates the distance of every node in this OpenNodeQueue.
		/// </summary>
		public void UpdateAllDistances(AStarGridPathfinder pathfinder, IntRect start, IntRect end, CellDistanceUpdater distanceFunc)
		{
			for (int i = 0; i < _heapCount; i++)
			{
				OpenNode node = _heap[i];
				node.TotalEstimatedCost = distanceFunc(pathfinder, start, end, node.Point);
			}
			Array.Sort(_heap, 0, _heapCount, OpenNodeComparer.Instance);
			for (int j = 0; j < _heapCount; j++)
			{
				_heap[j].HeapIndex = j;
			}
		}

		/// <summary>
		/// Removes all nodes from this OpenNodeQueue.
		/// </summary>
		public void Clear()
		{
			for (int i = 0; i < _heapCount; i++)
			{
				OpenNode node = _heap[i];
				_nodesByPoint[node.Point.X + _pathfinder.XOffset, node.Point.Y + _pathfinder.YOffset] = null;
				ReleaseOpenNode(node);
			}
			Array.Clear(_heap, 0, _heapCount);
			_heapCount = 0;
		}

		/// <summary>
		/// Removes the item at the specified index. Does NOT release the open node.
		/// </summary>
		private void RemoveAtIndex(int i)
		{
			_heapCount--;
			_heap[i] = _heap[_heapCount];
			_heap[i].HeapIndex = i;
			_heap[_heapCount] = null;
			while (true)
			{
				int oldIndex = i;
				int childIndex2 = 2 * (i + 1);
				int childIndex3 = childIndex2 - 1;
				if (childIndex2 < _heapCount)
				{
					if (OpenNode.CompareGreaterThan(_heap[i], _heap[childIndex3]))
					{
						i = childIndex3;
					}
					if (OpenNode.CompareGreaterThan(_heap[i], _heap[childIndex2]))
					{
						i = childIndex2;
					}
				}
				else if (childIndex3 < _heapCount && OpenNode.CompareGreaterThan(_heap[i], _heap[childIndex3]))
				{
					i = childIndex3;
				}
				if (i != oldIndex)
				{
					SwapNodes(ref _heap[i], ref _heap[oldIndex]);
					continue;
				}
				break;
			}
		}

		/// <summary>
		/// Adds the specified OpenNode to the heap array, resizing the heap array if necessary.
		/// </summary>
		private void AddToHeapArray(OpenNode node)
		{
			if (_heapCount == _heap.Length)
			{
				OpenNode[] newArray = new OpenNode[_heapCount * 2];
				_heap.CopyTo(newArray, 0);
				_heap = newArray;
			}
			node.HeapIndex = _heapCount;
			_heap[_heapCount] = node;
			int i = _heapCount;
			while (i > 0)
			{
				int parentIndex = (i - 1) / 2;
				OpenNode parent = _heap[parentIndex];
				if (!OpenNode.CompareLessThan(node, parent))
				{
					break;
				}
				SwapNodes(ref _heap[i], ref _heap[parentIndex]);
				i = parentIndex;
			}
			_heapCount++;
		}

		/// <summary>
		/// Allocates an OpenNode initialized with the specified point and cost.
		/// </summary>
		private OpenNode AllocOpenNode(IntVector2 point, float totalEstimatedCost)
		{
			if (_unusedOpenNodes.Count == 0)
			{
				for (int i = 0; i < 64; i++)
				{
					_unusedOpenNodes.Enqueue(new OpenNode());
				}
			}
			OpenNode ret = _unusedOpenNodes.Dequeue();
			ret.Point = point;
			ret.TotalEstimatedCost = totalEstimatedCost;
			return ret;
		}

		/// <summary>
		/// Puts the specified OpenNode back into the unused queue.
		/// </summary>
		private void ReleaseOpenNode(OpenNode openNode)
		{
			_unusedOpenNodes.Enqueue(openNode);
		}

		/// <summary>
		/// Swaps the specified OpenNode references, and then swaps their indices back.
		/// </summary>
		private static void SwapNodes(ref OpenNode n1, ref OpenNode n2)
		{
			Util.Swap(ref n1, ref n2);
			Util.Swap(ref n1.HeapIndex, ref n2.HeapIndex);
		}
	}

	protected Fast2DArray<AdjacencyFlags>? _adjacency;

	protected Fast3DArray<float>? _costs;

	protected bool _diagonalsAllowed;

	private readonly FastClear2DArray<bool> _closed;

	private readonly OpenNodeQueue _openQueue;

	private readonly FastClear2DArray<float> _distancesFromStart;

	private readonly FastClear2DArray<IntVector2> _cameFrom;

	private IntRect? _prevStart;

	private IntRect? _prevEnd;

	/// <summary>
	/// Gets or sets the cost to travel straight horizontally or vertically from one cell to another.
	/// If using a variable-weight grid, then this is the estimated cost to move straight.
	/// </summary>
	public float StraightCost { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the cost to travel diagonally from one cell to another. The default is 1.41421356.
	/// If using a variable-weight grid, then this is the estimated cost to move diagonally.
	/// </summary>
	public float DiagonalCost { get; set; } = 1.4142135f;

	/// <summary>
	/// Gets or sets the amount by which the heuristic is factored. A value slightly above one will vastly increase performance. The default is 1.00001.
	/// </summary>
	public float HeuristicFactor { get; set; } = 1.00001f;

	/// <summary>
	/// Gets or sets the cross factor used in the heuristic equation. A value slightly above zero will produce very nice-looking paths in open areas. The default is .00001.
	/// </summary>
	public float CrossFactor { get; set; } = 1E-05f;

	/// <summary>
	/// Gets or sets the X offset to add to coordinates when accessing the array. The default is 0.
	/// </summary>
	public int XOffset { get; set; }

	/// <summary>
	/// Gets or sets the Y offset to add to coordinates when accessing the array. The default is 0.
	/// </summary>
	public int YOffset { get; set; }

	/// <summary>
	/// If enabled, state data from the previous Find* call can be used to speed up subsequent Find* calls
	/// so long as the start cell remains constant. The performance gain varies wildly. When enabled
	/// subsequent paths based on cached data may not look as "nice" but will not be any less optimal.
	/// The default is enabled.
	/// </summary>
	public bool EnableCaching { get; set; } = true;

	/// <summary>
	/// Gets whether the last Find* call reached the max number of iterations allowed before finding the end cell
	/// or exhausting the map.
	/// </summary>
	public bool DidReachMaxIterations { get; private set; }

	/// <summary>
	/// Creates a new AStarGridPathfinder.
	/// </summary>
	/// <param name="adjacency">A 2-dimensional grid of adjacency values created from the passability grid using GridTools.CreateAdjacencyGrid().</param>
	/// <param name="diagonalsAllowed">Whether movement between diagonal cells is allowed.</param>
	public AStarGridPathfinder(Fast2DArray<AdjacencyFlags> adjacency, bool diagonalsAllowed)
	{
		if (adjacency == null)
		{
			throw new ArgumentNullException("adjacency");
		}
		_diagonalsAllowed = diagonalsAllowed;
		_adjacency = adjacency;
		_closed = new FastClear2DArray<bool>(adjacency.Width, adjacency.Height);
		_openQueue = new OpenNodeQueue(this, adjacency.Width, adjacency.Height);
		_distancesFromStart = new FastClear2DArray<float>(adjacency.Width, adjacency.Height);
		_cameFrom = new FastClear2DArray<IntVector2>(adjacency.Width, adjacency.Height);
	}

	/// <summary>
	/// Creates a new AStarGridPathfinder.
	/// </summary>
	/// <param name="costs">
	/// A 3-dimensional d,x,y array containing the cost to move from node x,y in direction d.
	/// A value of +Infinity indicates that movement is impossible.
	/// The first dimension should have 8 values if diagonals are allowed or 4 if not.
	/// The order of directions is up, left, right, down, up-left, up-right, down-left, down-right.
	/// </param>
	public AStarGridPathfinder(Fast3DArray<float> costs)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		if (costs.Width != 4 && costs.Width != 8)
		{
			throw new ArgumentException("The first dimension of the specified costs array must have a length of either 4 or 8 depending on whether diagonals are allowed.", "costs");
		}
		_diagonalsAllowed = costs.Width == 8;
		_costs = costs;
		_closed = new FastClear2DArray<bool>(costs.Height, costs.Depth);
		_openQueue = new OpenNodeQueue(this, costs.Height, costs.Depth);
		_distancesFromStart = new FastClear2DArray<float>(costs.Height, costs.Depth);
		_cameFrom = new FastClear2DArray<IntVector2>(costs.Height, costs.Depth);
	}

	/// <summary>
	/// Resets this AStarGridPathfinder to use the specified adjacency array and diagonals setting.
	/// </summary>
	/// <param name="adjacency">A 2-dimensional grid of adjacency values created from the passability grid using GridTools.CreateAdjacencyGrid().</param>
	/// <param name="diagonalsAllowed">Whether movement between diagonal cells is allowed.</param>
	public void Reset(Fast2DArray<AdjacencyFlags> adjacency, bool diagonalsAllowed)
	{
		if (adjacency == null)
		{
			throw new ArgumentNullException("adjacency");
		}
		if (adjacency != _adjacency || diagonalsAllowed != _diagonalsAllowed)
		{
			_costs = null;
			_adjacency = adjacency;
			_diagonalsAllowed = diagonalsAllowed;
			ClearCache();
		}
	}

	/// <summary>
	/// Resets this AStarGridPathfinder to use the specified costs array.
	/// </summary>
	/// <param name="costs">
	/// A 3-dimensional d,x,y array containing the cost to move from node x,y in direction d.
	/// A value of +Infinity indicates that movement is impossible.
	/// The first dimension should have 8 values if diagonals are allowed or 4 if not.
	/// The order of directions is up, left, right, down, up-left, up-right, down-left, down-right.
	/// </param>
	public void Reset(Fast3DArray<float> costs)
	{
		if (costs == null)
		{
			throw new ArgumentNullException("costs");
		}
		if (costs.Width != 4 && costs.Width != 8)
		{
			throw new ArgumentException("The first dimension of the specified costs array must have a length of either 4 or 8 depending on whether diagonals are allowed.", "costs");
		}
		if (costs != _costs)
		{
			_adjacency = null;
			_costs = costs;
			_diagonalsAllowed = costs.Width == 8;
			ClearCache();
		}
	}

	/// <summary>
	/// Finds the shortest path between two cells.
	/// </summary>
	/// <param name="start">The starting cell of the search.</param>
	/// <param name="end">The ending cell of the search.</param>
	/// <param name="path">The collection into which path cells will be added in the order that they should be traversed. May be null if only the distance is desired.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>
	/// The total distance of the shortest path found, or positive infinity if no path could be found.
	/// </returns>
	public float FindShortestPath(IntVector2 start, IntVector2 end, ICollection<IntVector2>? path, int maxIterations = int.MaxValue)
	{
		return FindShortestPath(new IntRect(in start, in IntVector2.One), new IntRect(in end, in IntVector2.One), path, maxIterations);
	}

	/// <summary>
	/// Finds the shortest path between two sets of cells.
	/// </summary>
	/// <param name="start">The starting cells of the search.</param>
	/// <param name="end">The ending cells of the search.</param>
	/// <param name="path">The collection into which path cells will be added in the order that they should be traversed. May be null if only the distance is desired.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>
	/// The total distance of the shortest path found, or positive infinity if no path could be found.
	/// </returns>
	public float FindShortestPath(IntRect start, IntRect end, ICollection<IntVector2>? path, int maxIterations = int.MaxValue)
	{
		(IntVector2, float)? pair = FindCellDistancePair(start, end, maxIterations);
		if (path != null && pair.HasValue)
		{
			ReconstructPath(start, pair.Value.Item1, path);
		}
		return pair?.Item2 ?? float.PositiveInfinity;
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting node and all other nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting node. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	IEnumerable<(IntVector2 End, float Distance)> IPathfinder<IntVector2>.FindAllShortestPaths(IntVector2 start, Predicate<IntVector2>? filter, int maxIterations)
	{
		return FindAllShortestPaths(start, filter, maxIterations);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting cell and all other cells.
	/// </summary>
	/// <param name="start">The starting cell of the search.</param>
	/// <param name="filter">If not null, only those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending cells and their distances from the starting cell. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(IntVector2 End, float Distance)> FindAllShortestPaths(IntVector2 start, Predicate<IntVector2>? filter = null, int maxIterations = int.MaxValue, bool reverse = false)
	{
		return FindAllShortestPaths(new IntRect(in start, in IntVector2.One), filter, maxIterations, reverse);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting cells and all other cells.
	/// </summary>
	/// <param name="start">The starting cells of the search.</param>
	/// <param name="filter">If not null, only those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending cells and their distances from the starting cells. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(IntVector2 End, float Distance)> FindAllShortestPaths(IntRect start, Predicate<IntVector2>? filter = null, int maxIterations = int.MaxValue, bool reverse = false)
	{
		return FindAllNodeDistancePairs(start, filter, maxIterations, reverse);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting node and all other nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="optimizeTowards">Nodes will be returned in an order that tends to favor getting closer to this node.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting node. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	IEnumerable<(IntVector2 End, float Distance)> IPathfinder<IntVector2>.FindAllShortestPaths(IntVector2 start, IntVector2 optimizeTowards, Predicate<IntVector2>? filter, int maxIterations)
	{
		return FindAllShortestPaths(start, optimizeTowards, filter, maxIterations);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting cell and all other cells.
	/// </summary>
	/// <param name="start">The starting cell of the search.</param>
	/// <param name="optimizeTowards">Cells will be returned in an order that tends to favor getting closer to this cell.</param>
	/// <param name="filter">If not null, only those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending cells and their distances from the starting cell. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(IntVector2 End, float Distance)> FindAllShortestPaths(IntVector2 start, IntVector2 optimizeTowards, Predicate<IntVector2>? filter = null, int maxIterations = int.MaxValue, bool reverse = false)
	{
		return FindAllShortestPaths(new IntRect(in start, in IntVector2.One), filter, maxIterations, reverse);
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting cells and all other cells.
	/// </summary>
	/// <param name="start">The starting cells of the search.</param>
	/// <param name="optimizeTowards">Cells will be returned in an order that tends to favor getting closer to these cells.</param>
	/// <param name="filter">If not null, only those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending cells and their distances from the starting cells. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	public IEnumerable<(IntVector2 End, float Distance)> FindAllShortestPaths(IntRect start, IntRect optimizeTowards, Predicate<IntVector2>? filter = null, int maxIterations = int.MaxValue, bool reverse = false)
	{
		return FindAllNodeDistancePairs(start, filter, maxIterations, reverse);
	}

	/// <summary>
	/// Clears the internal cache. This should happen whenever the pathfinding graph changes.
	/// </summary>
	public void ClearCache()
	{
		_closed.Clear();
		_openQueue.Clear();
		_distancesFromStart.Clear();
		_cameFrom.Clear();
		_prevStart = null;
		_prevEnd = null;
	}

	/// <summary>
	/// Finds the shortest path between two cells.
	/// </summary>
	/// <param name="start">The starting cell of the search.</param>
	/// <param name="end">The ending cell of the search.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>A cell/distance pair that can be used to reconstruct a path.</returns>
	protected (IntVector2 Cell, float Distance)? FindCellDistancePair(IntRect start, IntRect end, int maxIterations)
	{
		DidReachMaxIterations = false;
		if (EnableCaching)
		{
			IntRect a = start;
			IntRect? prevStart = _prevStart;
			if (prevStart.HasValue && !(a != prevStart.GetValueOrDefault()))
			{
				IntVector2? foundClosest = null;
				float closestDist = float.MaxValue;
				for (int col = end.Left; col < end.Right; col++)
				{
					for (int row = end.Top; row < end.Bottom; row++)
					{
						IntVector2 p = new IntVector2(col, row);
						if (_closed[p.X + XOffset, p.Y + YOffset])
						{
							float d = _distancesFromStart[p.X + XOffset, p.Y + YOffset];
							if (!foundClosest.HasValue || d < closestDist)
							{
								foundClosest = p;
								closestDist = d;
							}
						}
					}
				}
				if (foundClosest.HasValue)
				{
					return (foundClosest.Value, closestDist);
				}
				prevStart = _prevEnd;
				IntRect b = end;
				if (!prevStart.HasValue || prevStart.GetValueOrDefault() != b)
				{
					_openQueue.UpdateAllDistances(this, start, end, (AStarGridPathfinder aStarGridPathfinder, IntRect s, IntRect e, IntVector2 cell) =>
					{
						float num = aStarGridPathfinder.EstimateDistanceBetween(s, cell, e);
						return num + aStarGridPathfinder._distancesFromStart[cell.X + aStarGridPathfinder.XOffset, cell.Y + aStarGridPathfinder.YOffset];
					});
					_prevEnd = end;
				}
				goto IL_024b;
			}
		}
		_closed.Clear();
		_openQueue.Clear();
		_distancesFromStart.Clear();
		_cameFrom.Clear();
		_prevStart = start;
		_prevEnd = end;
		for (int col2 = start.Left; col2 < start.Right; col2++)
		{
			for (int row2 = start.Top; row2 < start.Bottom; row2++)
			{
				IntVector2 p2 = new IntVector2(col2, row2);
				_openQueue.Enqueue(p2, EstimateDistanceBetween(start, p2, end));
				_distancesFromStart[p2.X + XOffset, p2.Y + YOffset] = 0f;
			}
		}
		goto IL_024b;
		IL_024b:
		for (int i = 0; i < maxIterations; i++)
		{
			if (_openQueue.Count <= 0)
			{
				break;
			}
			IntVector2 cur = _openQueue.Dequeue(out var totalEstimatedCost);
			int x = cur.X + XOffset;
			int y = cur.Y + YOffset;
			_closed[x, y] = true;
			if (_adjacency != null)
			{
				AdjacencyFlags flags = _adjacency[x, y];
				if ((flags & AdjacencyFlags.Top) != 0)
				{
					HandleAdjacentNode(start, cur, 0, -1, end, StraightCost);
				}
				if ((flags & AdjacencyFlags.Left) != 0)
				{
					HandleAdjacentNode(start, cur, -1, 0, end, StraightCost);
				}
				if ((flags & AdjacencyFlags.Right) != 0)
				{
					HandleAdjacentNode(start, cur, 1, 0, end, StraightCost);
				}
				if ((flags & AdjacencyFlags.Bottom) != 0)
				{
					HandleAdjacentNode(start, cur, 0, 1, end, StraightCost);
				}
				if (_diagonalsAllowed)
				{
					if ((flags & AdjacencyFlags.TopLeft) != 0)
					{
						HandleAdjacentNode(start, cur, -1, -1, end, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.TopRight) != 0)
					{
						HandleAdjacentNode(start, cur, 1, -1, end, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.BottomLeft) != 0)
					{
						HandleAdjacentNode(start, cur, -1, 1, end, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.BottomRight) != 0)
					{
						HandleAdjacentNode(start, cur, 1, 1, end, DiagonalCost);
					}
				}
			}
			else
			{
				float upCost = _costs[0, x, y];
				float leftCost = _costs[1, x, y];
				float rightCost = _costs[2, x, y];
				float downCost = _costs[3, x, y];
				if (!float.IsPositiveInfinity(upCost))
				{
					HandleAdjacentNode(start, cur, 0, -1, end, upCost);
				}
				if (!float.IsPositiveInfinity(leftCost))
				{
					HandleAdjacentNode(start, cur, -1, 0, end, leftCost);
				}
				if (!float.IsPositiveInfinity(rightCost))
				{
					HandleAdjacentNode(start, cur, 1, 0, end, rightCost);
				}
				if (!float.IsPositiveInfinity(downCost))
				{
					HandleAdjacentNode(start, cur, 0, 1, end, downCost);
				}
				if (_diagonalsAllowed)
				{
					float upLeftCost = _costs[4, x, y];
					float upRightCost = _costs[5, x, y];
					float downLeftCost = _costs[6, x, y];
					float downRightCost = _costs[7, x, y];
					if (!float.IsPositiveInfinity(upLeftCost))
					{
						HandleAdjacentNode(start, cur, -1, -1, end, upLeftCost);
					}
					if (!float.IsPositiveInfinity(upRightCost))
					{
						HandleAdjacentNode(start, cur, 1, -1, end, upRightCost);
					}
					if (!float.IsPositiveInfinity(downLeftCost))
					{
						HandleAdjacentNode(start, cur, -1, 1, end, downLeftCost);
					}
					if (!float.IsPositiveInfinity(downRightCost))
					{
						HandleAdjacentNode(start, cur, 1, 1, end, downRightCost);
					}
				}
			}
			if (end.Contains(in cur))
			{
				return (cur, totalEstimatedCost);
			}
		}
		DidReachMaxIterations = _openQueue.Count > 0;
		return null;
	}

	/// <summary>
	/// Finds the shortest path from start to all cells.
	/// </summary>
	/// <param name="start">The starting cell of the search.</param>
	/// <param name="filter">If not null, only the paths to those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <param name="reverse">If true, travel distances *from* neigboring cells will be used instead of distances *to* those cells.</param>
	/// <returns>Cell/distance pairs that can be used to reconstruct the paths.</returns>
	protected IEnumerable<(IntVector2 Cell, float Distance)> FindAllNodeDistancePairs(IntRect start, Predicate<IntVector2>? filter, int maxIterations, bool reverse)
	{
		DidReachMaxIterations = false;
		_closed.Clear();
		_openQueue.Clear();
		_distancesFromStart.Clear();
		_cameFrom.Clear();
		_prevStart = (reverse ? ((IntRect?)null) : new IntRect?(start));
		_prevEnd = null;
		for (int row = start.Top; row < start.Bottom; row++)
		{
			for (int col = start.Left; col < start.Right; col++)
			{
				IntVector2 p = new IntVector2(col, row);
				_openQueue.Enqueue(p, 0f);
				_distancesFromStart[p.X + XOffset, p.Y + YOffset] = 0f;
			}
		}
		for (int i = 0; i < maxIterations; i++)
		{
			if (_openQueue.Count <= 0)
			{
				break;
			}
			IntVector2 cur = _openQueue.Dequeue(out var totalEstimatedCost);
			int x = cur.X + XOffset;
			int y = cur.Y + YOffset;
			_closed[x, y] = true;
			if (reverse)
			{
				if (_adjacency != null)
				{
					int width = _adjacency.Width;
					int height = _adjacency.Height;
					if (y > 0 && (_adjacency[x, y - 1] & AdjacencyFlags.Bottom) != 0)
					{
						HandleAdjacentNode(cur, 0, -1, StraightCost);
					}
					if (x > 0 && (_adjacency[x - 1, y] & AdjacencyFlags.Right) != 0)
					{
						HandleAdjacentNode(cur, -1, 0, StraightCost);
					}
					if (x < width - 1 && (_adjacency[x + 1, y] & AdjacencyFlags.Left) != 0)
					{
						HandleAdjacentNode(cur, 1, 0, StraightCost);
					}
					if (y < height - 1 && (_adjacency[x, y + 1] & AdjacencyFlags.Bottom) != 0)
					{
						HandleAdjacentNode(cur, 0, 1, StraightCost);
					}
					if (_diagonalsAllowed)
					{
						if (x > 0 && y > 0 && (_adjacency[x - 1, y - 1] & AdjacencyFlags.BottomRight) != 0)
						{
							HandleAdjacentNode(cur, -1, -1, DiagonalCost);
						}
						if (x < width - 1 && y > 0 && (_adjacency[x + 1, y - 1] & AdjacencyFlags.BottomLeft) != 0)
						{
							HandleAdjacentNode(cur, 1, -1, DiagonalCost);
						}
						if (x > 0 && y < height - 1 && (_adjacency[x - 1, y + 1] & AdjacencyFlags.TopRight) != 0)
						{
							HandleAdjacentNode(cur, -1, 1, DiagonalCost);
						}
						if (x < width - 1 && y < height - 1 && (_adjacency[x + 1, y + 1] & AdjacencyFlags.TopLeft) != 0)
						{
							HandleAdjacentNode(cur, 1, 1, DiagonalCost);
						}
					}
				}
				else
				{
					int width2 = _costs.Height;
					int height2 = _costs.Depth;
					float upCost = ((y > 0) ? _costs[3, x, y - 1] : float.PositiveInfinity);
					float leftCost = ((x > 0) ? _costs[2, x - 1, y] : float.PositiveInfinity);
					float rightCost = ((x < width2 - 1) ? _costs[1, x + 1, y] : float.PositiveInfinity);
					float downCost = ((y < height2 - 1) ? _costs[0, x, y + 1] : float.PositiveInfinity);
					if (!float.IsPositiveInfinity(upCost))
					{
						HandleAdjacentNode(cur, 0, -1, upCost);
					}
					if (!float.IsPositiveInfinity(leftCost))
					{
						HandleAdjacentNode(cur, -1, 0, leftCost);
					}
					if (!float.IsPositiveInfinity(rightCost))
					{
						HandleAdjacentNode(cur, 1, 0, rightCost);
					}
					if (!float.IsPositiveInfinity(downCost))
					{
						HandleAdjacentNode(cur, 0, 1, downCost);
					}
					if (_diagonalsAllowed)
					{
						float upLeftCost = ((x > 0 && y > 0) ? _costs[7, x - 1, y - 1] : float.PositiveInfinity);
						float upRightCost = ((x < width2 - 1 && y > 0) ? _costs[6, x + 1, y - 1] : float.PositiveInfinity);
						float downLeftCost = ((x > 0 && y < height2 - 1) ? _costs[5, x - 1, y + 1] : float.PositiveInfinity);
						float downRightCost = ((x < width2 - 1 && y < height2 - 1) ? _costs[4, x + 1, y + 1] : float.PositiveInfinity);
						if (!float.IsPositiveInfinity(upLeftCost))
						{
							HandleAdjacentNode(cur, -1, -1, upLeftCost);
						}
						if (!float.IsPositiveInfinity(upRightCost))
						{
							HandleAdjacentNode(cur, 1, -1, upRightCost);
						}
						if (!float.IsPositiveInfinity(downLeftCost))
						{
							HandleAdjacentNode(cur, -1, 1, downLeftCost);
						}
						if (!float.IsPositiveInfinity(downRightCost))
						{
							HandleAdjacentNode(cur, 1, 1, downRightCost);
						}
					}
				}
			}
			else if (_adjacency != null)
			{
				AdjacencyFlags flags = _adjacency[x, y];
				if ((flags & AdjacencyFlags.Top) != 0)
				{
					HandleAdjacentNode(cur, 0, -1, StraightCost);
				}
				if ((flags & AdjacencyFlags.Left) != 0)
				{
					HandleAdjacentNode(cur, -1, 0, StraightCost);
				}
				if ((flags & AdjacencyFlags.Right) != 0)
				{
					HandleAdjacentNode(cur, 1, 0, StraightCost);
				}
				if ((flags & AdjacencyFlags.Bottom) != 0)
				{
					HandleAdjacentNode(cur, 0, 1, StraightCost);
				}
				if (_diagonalsAllowed)
				{
					if ((flags & AdjacencyFlags.TopLeft) != 0)
					{
						HandleAdjacentNode(cur, -1, -1, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.TopRight) != 0)
					{
						HandleAdjacentNode(cur, 1, -1, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.BottomLeft) != 0)
					{
						HandleAdjacentNode(cur, -1, 1, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.BottomRight) != 0)
					{
						HandleAdjacentNode(cur, 1, 1, DiagonalCost);
					}
				}
			}
			else
			{
				float upCost2 = _costs[0, x, y];
				float leftCost2 = _costs[1, x, y];
				float rightCost2 = _costs[2, x, y];
				float downCost2 = _costs[3, x, y];
				if (!float.IsPositiveInfinity(upCost2))
				{
					HandleAdjacentNode(cur, 0, -1, upCost2);
				}
				if (!float.IsPositiveInfinity(leftCost2))
				{
					HandleAdjacentNode(cur, -1, 0, leftCost2);
				}
				if (!float.IsPositiveInfinity(rightCost2))
				{
					HandleAdjacentNode(cur, 1, 0, rightCost2);
				}
				if (!float.IsPositiveInfinity(downCost2))
				{
					HandleAdjacentNode(cur, 0, 1, downCost2);
				}
				if (_diagonalsAllowed)
				{
					float upLeftCost2 = _costs[4, x, y];
					float upRightCost2 = _costs[5, x, y];
					float downLeftCost2 = _costs[6, x, y];
					float downRightCost2 = _costs[7, x, y];
					if (!float.IsPositiveInfinity(upLeftCost2))
					{
						HandleAdjacentNode(cur, -1, -1, upLeftCost2);
					}
					if (!float.IsPositiveInfinity(upRightCost2))
					{
						HandleAdjacentNode(cur, 1, -1, upRightCost2);
					}
					if (!float.IsPositiveInfinity(downLeftCost2))
					{
						HandleAdjacentNode(cur, -1, 1, downLeftCost2);
					}
					if (!float.IsPositiveInfinity(downRightCost2))
					{
						HandleAdjacentNode(cur, 1, 1, downRightCost2);
					}
				}
			}
			if (filter == null || filter(cur))
			{
				yield return (Cell: cur, Distance: totalEstimatedCost);
			}
		}
		DidReachMaxIterations = _openQueue.Count > 0;
	}

	/// <summary>
	/// Finds the shortest path from start to all cells.
	/// </summary>
	/// <param name="start">The starting cells of the search.</param>
	/// <param name="optimizeTowards">Cells will be returned in an order that tend to favor getting closer to this cell.</param>
	/// <param name="filter">If not null, only the paths to those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <param name="reverse">If true, travel distances *from* neigboring cells will be used instead of distances *to* those cells.</param>
	/// <returns>Cell/distance pairs that can be used to reconstruct the paths.</returns>
	protected IEnumerable<(IntVector2 Cell, float Distance)> FindAllNodeDistancePairs(IntRect start, IntRect optimizeTowards, Predicate<IntVector2> filter, int maxIterations, bool reverse)
	{
		DidReachMaxIterations = false;
		_closed.Clear();
		_openQueue.Clear();
		_distancesFromStart.Clear();
		_cameFrom.Clear();
		_prevStart = (reverse ? optimizeTowards : start);
		_prevEnd = (reverse ? start : optimizeTowards);
		for (int row = start.Top; row < start.Bottom; row++)
		{
			for (int col = start.Left; col < start.Right; col++)
			{
				IntVector2 p = new IntVector2(col, row);
				_openQueue.Enqueue(p, EstimateDistanceBetween(start, p, optimizeTowards));
				_distancesFromStart[p.X + XOffset, p.Y + YOffset] = 0f;
			}
		}
		for (int i = 0; i < maxIterations; i++)
		{
			if (_openQueue.Count <= 0)
			{
				break;
			}
			IntVector2 cur = _openQueue.Dequeue(out var totalEstimatedCost);
			int x = cur.X + XOffset;
			int y = cur.Y + YOffset;
			_closed[x, y] = true;
			if (reverse)
			{
				if (_adjacency != null)
				{
					int width = _adjacency.Width;
					int height = _adjacency.Height;
					if (y > 0 && (_adjacency[x, y - 1] & AdjacencyFlags.Bottom) != 0)
					{
						HandleAdjacentNode(start, cur, 0, -1, optimizeTowards, StraightCost);
					}
					if (x > 0 && (_adjacency[x - 1, y] & AdjacencyFlags.Right) != 0)
					{
						HandleAdjacentNode(start, cur, -1, 0, optimizeTowards, StraightCost);
					}
					if (x < width - 1 && (_adjacency[x + 1, y] & AdjacencyFlags.Left) != 0)
					{
						HandleAdjacentNode(start, cur, 1, 0, optimizeTowards, StraightCost);
					}
					if (y < height - 1 && (_adjacency[x, y + 1] & AdjacencyFlags.Bottom) != 0)
					{
						HandleAdjacentNode(start, cur, 0, 1, optimizeTowards, StraightCost);
					}
					if (_diagonalsAllowed)
					{
						if (x > 0 && y > 0 && (_adjacency[x - 1, y - 1] & AdjacencyFlags.BottomRight) != 0)
						{
							HandleAdjacentNode(start, cur, -1, -1, optimizeTowards, DiagonalCost);
						}
						if (x < width - 1 && y > 0 && (_adjacency[x + 1, y - 1] & AdjacencyFlags.BottomLeft) != 0)
						{
							HandleAdjacentNode(start, cur, 1, -1, optimizeTowards, DiagonalCost);
						}
						if (x > 0 && y < height - 1 && (_adjacency[x - 1, y + 1] & AdjacencyFlags.TopRight) != 0)
						{
							HandleAdjacentNode(start, cur, -1, 1, optimizeTowards, DiagonalCost);
						}
						if (x < width - 1 && y < height - 1 && (_adjacency[x + 1, y + 1] & AdjacencyFlags.TopLeft) != 0)
						{
							HandleAdjacentNode(start, cur, 1, 1, optimizeTowards, DiagonalCost);
						}
					}
				}
				else
				{
					int width2 = _costs.Height;
					int height2 = _costs.Depth;
					float upCost = ((y > 0) ? _costs[3, x, y - 1] : float.PositiveInfinity);
					float leftCost = ((x > 0) ? _costs[2, x - 1, y] : float.PositiveInfinity);
					float rightCost = ((x < width2 - 1) ? _costs[1, x + 1, y] : float.PositiveInfinity);
					float downCost = ((y < height2 - 1) ? _costs[0, x, y + 1] : float.PositiveInfinity);
					if (!float.IsPositiveInfinity(upCost))
					{
						HandleAdjacentNode(start, cur, 0, -1, optimizeTowards, upCost);
					}
					if (!float.IsPositiveInfinity(leftCost))
					{
						HandleAdjacentNode(start, cur, -1, 0, optimizeTowards, leftCost);
					}
					if (!float.IsPositiveInfinity(rightCost))
					{
						HandleAdjacentNode(start, cur, 1, 0, optimizeTowards, rightCost);
					}
					if (!float.IsPositiveInfinity(downCost))
					{
						HandleAdjacentNode(start, cur, 0, 1, optimizeTowards, downCost);
					}
					if (_diagonalsAllowed)
					{
						float upLeftCost = ((x > 0 && y > 0) ? _costs[7, x - 1, y - 1] : float.PositiveInfinity);
						float upRightCost = ((x < width2 - 1 && y > 0) ? _costs[6, x + 1, y - 1] : float.PositiveInfinity);
						float downLeftCost = ((x > 0 && y < height2 - 1) ? _costs[5, x - 1, y + 1] : float.PositiveInfinity);
						float downRightCost = ((x < width2 - 1 && y < height2 - 1) ? _costs[4, x + 1, y + 1] : float.PositiveInfinity);
						if (!float.IsPositiveInfinity(upLeftCost))
						{
							HandleAdjacentNode(start, cur, -1, -1, optimizeTowards, upLeftCost);
						}
						if (!float.IsPositiveInfinity(upRightCost))
						{
							HandleAdjacentNode(start, cur, 1, -1, optimizeTowards, upRightCost);
						}
						if (!float.IsPositiveInfinity(downLeftCost))
						{
							HandleAdjacentNode(start, cur, -1, 1, optimizeTowards, downLeftCost);
						}
						if (!float.IsPositiveInfinity(downRightCost))
						{
							HandleAdjacentNode(start, cur, 1, 1, optimizeTowards, downRightCost);
						}
					}
				}
			}
			else if (_adjacency != null)
			{
				AdjacencyFlags flags = _adjacency[x, y];
				if ((flags & AdjacencyFlags.Top) != 0)
				{
					HandleAdjacentNode(start, cur, 0, -1, optimizeTowards, StraightCost);
				}
				if ((flags & AdjacencyFlags.Left) != 0)
				{
					HandleAdjacentNode(start, cur, -1, 0, optimizeTowards, StraightCost);
				}
				if ((flags & AdjacencyFlags.Right) != 0)
				{
					HandleAdjacentNode(start, cur, 1, 0, optimizeTowards, StraightCost);
				}
				if ((flags & AdjacencyFlags.Bottom) != 0)
				{
					HandleAdjacentNode(start, cur, 0, 1, optimizeTowards, StraightCost);
				}
				if (_diagonalsAllowed)
				{
					if ((flags & AdjacencyFlags.TopLeft) != 0)
					{
						HandleAdjacentNode(start, cur, -1, -1, optimizeTowards, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.TopRight) != 0)
					{
						HandleAdjacentNode(start, cur, 1, -1, optimizeTowards, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.BottomLeft) != 0)
					{
						HandleAdjacentNode(start, cur, -1, 1, optimizeTowards, DiagonalCost);
					}
					if ((flags & AdjacencyFlags.BottomRight) != 0)
					{
						HandleAdjacentNode(start, cur, 1, 1, optimizeTowards, DiagonalCost);
					}
				}
			}
			else
			{
				float upCost2 = _costs[0, x, y];
				float leftCost2 = _costs[1, x, y];
				float rightCost2 = _costs[2, x, y];
				float downCost2 = _costs[3, x, y];
				if (!float.IsPositiveInfinity(upCost2))
				{
					HandleAdjacentNode(start, cur, 0, -1, optimizeTowards, upCost2);
				}
				if (!float.IsPositiveInfinity(leftCost2))
				{
					HandleAdjacentNode(start, cur, -1, 0, optimizeTowards, leftCost2);
				}
				if (!float.IsPositiveInfinity(rightCost2))
				{
					HandleAdjacentNode(start, cur, 1, 0, optimizeTowards, rightCost2);
				}
				if (!float.IsPositiveInfinity(downCost2))
				{
					HandleAdjacentNode(start, cur, 0, 1, optimizeTowards, downCost2);
				}
				if (_diagonalsAllowed)
				{
					float upLeftCost2 = _costs[4, x, y];
					float upRightCost2 = _costs[5, x, y];
					float downLeftCost2 = _costs[6, x, y];
					float downRightCost2 = _costs[7, x, y];
					if (!float.IsPositiveInfinity(upLeftCost2))
					{
						HandleAdjacentNode(start, cur, -1, -1, optimizeTowards, upLeftCost2);
					}
					if (!float.IsPositiveInfinity(upRightCost2))
					{
						HandleAdjacentNode(start, cur, 1, -1, optimizeTowards, upRightCost2);
					}
					if (!float.IsPositiveInfinity(downLeftCost2))
					{
						HandleAdjacentNode(start, cur, -1, 1, optimizeTowards, downLeftCost2);
					}
					if (!float.IsPositiveInfinity(downRightCost2))
					{
						HandleAdjacentNode(start, cur, 1, 1, optimizeTowards, downRightCost2);
					}
				}
			}
			if (filter == null || filter(cur))
			{
				yield return (Cell: cur, Distance: totalEstimatedCost);
			}
		}
		DidReachMaxIterations = _openQueue.Count > 0;
	}

	/// <summary>
	/// Handles the specified adjacent point.
	/// </summary>
	private void HandleAdjacentNode(IntRect start, IntVector2 cur, int xChange, int yChange, IntRect end, float dist)
	{
		IntVector2 adj = new IntVector2(cur.X + xChange, cur.Y + yChange);
		if (!_closed[adj.X + XOffset, adj.Y + YOffset])
		{
			float distFromStart = _distancesFromStart[cur.X + XOffset, cur.Y + YOffset] + dist;
			if (!_openQueue.ContainsPoint(adj))
			{
				float estDistToEnd = EstimateDistanceBetween(start, adj, end);
				float totalEstDist = estDistToEnd + distFromStart;
				_openQueue.Enqueue(adj, totalEstDist);
				_distancesFromStart[adj.X + XOffset, adj.Y + YOffset] = distFromStart;
				_cameFrom[adj.X + XOffset, adj.Y + YOffset] = cur;
			}
			else if (distFromStart < _distancesFromStart[adj.X + XOffset, adj.Y + YOffset])
			{
				float estDistToEnd2 = EstimateDistanceBetween(start, adj, end);
				float totalEstDist2 = estDistToEnd2 + distFromStart;
				_openQueue.UpdateDistance(adj, totalEstDist2);
				_distancesFromStart[adj.X + XOffset, adj.Y + YOffset] = distFromStart;
				_cameFrom[adj.X + XOffset, adj.Y + YOffset] = cur;
			}
		}
	}

	/// <summary>
	/// Handles the specified adjacent point.
	/// </summary>
	private void HandleAdjacentNode(IntVector2 cur, int xChange, int yChange, float dist)
	{
		IntVector2 adj = new IntVector2(cur.X + xChange, cur.Y + yChange);
		if (!_closed[adj.X + XOffset, adj.Y + YOffset])
		{
			float distFromStart = _distancesFromStart[cur.X + XOffset, cur.Y + YOffset] + dist;
			if (!_openQueue.ContainsPoint(adj))
			{
				_openQueue.Enqueue(adj, distFromStart);
				_distancesFromStart[adj.X + XOffset, adj.Y + YOffset] = distFromStart;
				_cameFrom[adj.X + XOffset, adj.Y + YOffset] = cur;
			}
			else if (distFromStart < _distancesFromStart[adj.X + XOffset, adj.Y + YOffset])
			{
				_openQueue.UpdateDistance(adj, distFromStart);
				_distancesFromStart[adj.X + XOffset, adj.Y + YOffset] = distFromStart;
				_cameFrom[adj.X + XOffset, adj.Y + YOffset] = cur;
			}
		}
	}

	/// <summary>
	/// Returns the estimated distance between the specified cur and end points.
	/// </summary>
	protected float EstimateDistanceBetween(IntRect start, IntVector2 cur, IntRect end)
	{
		float h = GridTools.CalcGridDistanceBetween(cur, end, _diagonalsAllowed, StraightCost, DiagonalCost);
		if (!CrossFactor.Equals(0f))
		{
			int dx1 = ((cur.X < end.Left) ? (cur.X - end.Left) : ((cur.X >= end.Right) ? (cur.X - (end.Right - 1)) : 0));
			int dy1 = ((cur.Y < end.Top) ? (cur.Y - end.Top) : ((cur.Y >= end.Bottom) ? (cur.Y - (end.Bottom - 1)) : 0));
			int dx2 = ((start.Right <= end.Left) ? (start.Right - 1 - end.Left) : ((start.Left >= end.Right) ? (start.Left - (end.Right - 1)) : 0));
			int dy2 = ((start.Bottom <= end.Top) ? (start.Bottom - 1 - end.Top) : ((start.Top >= end.Bottom) ? (start.Top - (end.Bottom - 1)) : 0));
			int cross = Mathx.Abs(dx1 * dy2 - dx2 * dy1);
			return h * HeuristicFactor + (float)cross * CrossFactor;
		}
		return h * HeuristicFactor;
	}

	/// <summary>
	/// Reconstructs a path given the specified information.
	/// </summary>
	private void ReconstructPath(IntRect start, IntVector2 end, ICollection<IntVector2> path)
	{
		using TempList<IntVector2> reversed = TempList<IntVector2>.Alloc();
		reversed.Add(end);
		IntVector2 cur = end;
		while (!start.Contains(in cur))
		{
			cur = _cameFrom[cur.X + XOffset, cur.Y + YOffset];
			reversed.Add(cur);
		}
		for (int i = reversed.Count - 1; i >= 0; i--)
		{
			path.Add(reversed[i]);
		}
	}
}
