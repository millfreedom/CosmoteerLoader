using System.Collections.Generic;

namespace Halfling.Pathfinding;

/// <summary>
/// Exposes methods that allow a node to provide information about itself.
/// </summary>
public interface ISelfProvidingNode<TNode> where TNode : ISelfProvidingNode<TNode>
{
	/// <summary>
	/// Returns an enumerator that iterates through the nodes adjacent to this node.
	/// </summary>
	IEnumerable<TNode> GetAdjacentNodes();

	/// <summary>
	/// Returns the distance between this node and the specified adjacent node.
	/// </summary>
	float GetDistanceTo(TNode node);

	/// <summary>
	/// Returns the estimated distance between this node and the specified not-necessarily-adjacent node.
	/// </summary>
	float EstimateDistanceTo(TNode node);
}
