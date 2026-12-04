using System;
using System.Collections.Generic;

namespace Halfling.Pathfinding;

/// <summary>
/// Exposes methods that return information about nodes.
/// </summary>
public interface INodeProvider<TNode>
{
	/// <summary>
	/// Returns an enumerator that iterates through the nodes adjacent to the specified node.
	/// </summary>
	IEnumerable<TNode> GetAdjacentNodes(TNode node);

	/// <summary>
	/// Returns the distance between the specified adjacent nodes.
	/// </summary>
	float GetDistanceBetween(TNode node1, TNode node2);

	/// <summary>
	/// Returns the estimated the distance between the specified not-necessarily-adjacent nodes.
	/// </summary>
	float EstimateDistanceBetween(TNode node1, TNode node2);

	/// <summary>
	/// Outputs the iteration group and the iteration limit for that group.
	/// </summary>
	void GetGroupAndIterationLimit(TNode? fromNode, IReadOnlyDictionary<TNode, int> nodeGroups, TNode toNode, out int toGroup, out int groupIterationLimit)
	{
		throw new NotSupportedException("The INodeProvider doesn't implement GetGroupAndIterationLimit.");
	}
}
