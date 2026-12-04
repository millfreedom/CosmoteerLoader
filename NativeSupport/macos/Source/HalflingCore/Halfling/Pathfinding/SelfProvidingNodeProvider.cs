using System.Collections.Generic;

namespace Halfling.Pathfinding;

/// <summary>
/// Implements the INodeProvider interface that forwards information requests to the nodes themselves.
/// </summary>
public class SelfProvidingNodeProvider<TNode> : INodeProvider<TNode> where TNode : ISelfProvidingNode<TNode>
{
	public static readonly SelfProvidingNodeProvider<TNode> Instance = new SelfProvidingNodeProvider<TNode>();

	/// <summary>
	/// Private constructor to prevent instantiation.
	/// </summary>
	private SelfProvidingNodeProvider()
	{
	}

	/// <summary>
	/// Returns an enumerator that iterates through the nodes adjacent to the specified node.
	/// </summary>
	public IEnumerable<TNode> GetAdjacentNodes(TNode node)
	{
		return node.GetAdjacentNodes();
	}

	/// <summary>
	/// Returns the distance between the specified adjacent nodes.
	/// </summary>
	public float GetDistanceBetween(TNode node1, TNode node2)
	{
		return node1.GetDistanceTo(node2);
	}

	/// <summary>
	/// Returns the estimated the distance between the specified not-necessarily-adjacent nodes.
	/// </summary>
	public float EstimateDistanceBetween(TNode node1, TNode node2)
	{
		return node1.EstimateDistanceTo(node2);
	}
}
