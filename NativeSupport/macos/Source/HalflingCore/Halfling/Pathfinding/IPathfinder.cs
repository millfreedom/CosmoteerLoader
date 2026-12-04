using System;
using System.Collections.Generic;

namespace Halfling.Pathfinding;

/// <summary>
/// Finds shortest paths between nodes.
/// </summary>
public interface IPathfinder<TNode>
{
	/// <summary>
	/// Gets whether the last Find* call reached the max number of iterations allowed before finding the end cell
	/// or exhausting the map.
	/// </summary>
	bool DidReachMaxIterations { get; }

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
	float FindShortestPath(TNode start, TNode end, ICollection<TNode>? path, int maxIterations = int.MaxValue);

	/// <summary>
	/// Finds the shortest paths between the specified starting node and all other nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting node. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	IEnumerable<(TNode End, float Distance)> FindAllShortestPaths(TNode start, Predicate<TNode>? filter = null, int maxIterations = int.MaxValue);

	/// <summary>
	/// Finds the shortest paths between the specified starting node and all other nodes.
	/// </summary>
	/// <param name="start">The starting node of the search.</param>
	/// <param name="optimizeTowards">Nodes will be returned in an order that tends to favor getting closer to this node.</param>
	/// <param name="filter">If not null, only those nodes matching this predicate will be returned.</param>
	/// <param name="maxIterations">If set, limits the number of iterations performed.</param>
	/// <returns>Pairs of ending nodes and their distances from the starting node. To get the actual path, call FindShortestPath, which will be very efficient after calling this if caching is enabled.</returns>
	IEnumerable<(TNode End, float Distance)> FindAllShortestPaths(TNode start, TNode optimizeTowards, Predicate<TNode>? filter = null, int maxIterations = int.MaxValue);
}
