using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Performance;

namespace Halfling.Pathfinding;

/// <summary>
/// Uses a flood grid to make impossible path checks return null in constant time. Possible paths
/// will be computed by the wrapped pathfinder.
/// </summary>
public class FloodedGridPathfinderWrapper : IPathfinder<IntVector2>
{
	private readonly IPathfinder<IntVector2> _pathfinder;

	private readonly Fast2DArray<ushort> _flood;

	/// <summary>
	/// Gets whether the last Find* call reached the max number of iterations allowed before finding the end cell
	/// or exhausting the map.
	/// </summary>
	public bool DidReachMaxIterations { get; private set; }

	/// <summary>
	/// Creates a new FloodedGridPathfinder.
	/// </summary>
	/// <param name="floodGrid">The grid of flood groups created from passability and adjacency grids using GridTools.CreateFloodGrid().</param>
	/// <param name="pathfinder">The pathfinder object to wrap.</param>
	public FloodedGridPathfinderWrapper(Fast2DArray<ushort> floodGrid, IPathfinder<IntVector2> pathfinder)
	{
		_flood = floodGrid;
		_pathfinder = pathfinder;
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
		DidReachMaxIterations = false;
		if (!CheckPathExists(start, end))
		{
			return float.PositiveInfinity;
		}
		float dist = _pathfinder.FindShortestPath(start, end, path, maxIterations);
		DidReachMaxIterations = _pathfinder.DidReachMaxIterations;
		return dist;
	}

	/// <summary>
	/// Finds the shortest paths between the specified starting cell and all other cells.
	/// </summary>
	/// <param name="start">The starting cell of the search.</param>
	/// <param name="filter">If not null, only those cells matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending cells and their distances from the starting cell. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	IEnumerable<(IntVector2 End, float Distance)> IPathfinder<IntVector2>.FindAllShortestPaths(IntVector2 start, Predicate<IntVector2>? filter, int maxIterations)
	{
		DidReachMaxIterations = false;
		foreach (var item in _pathfinder.FindAllShortestPaths(start, filter, maxIterations))
		{
			yield return item;
		}
		DidReachMaxIterations = _pathfinder.DidReachMaxIterations;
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
		DidReachMaxIterations = false;
		foreach (var item in _pathfinder.FindAllShortestPaths(start, optimizeTowards, filter, maxIterations))
		{
			yield return item;
		}
		DidReachMaxIterations = _pathfinder.DidReachMaxIterations;
	}

	/// <summary>
	/// Returns whether a path between the specified start and end points exists.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="end">The ending node of the search.</param>
	public bool CheckPathExists(IntVector2 start, IntVector2 end)
	{
		if (!(start == end))
		{
			if (_flood[start.X, start.Y] != 0)
			{
				return _flood[start.X, start.Y] == _flood[end.X, end.Y];
			}
			return false;
		}
		return true;
	}
}
