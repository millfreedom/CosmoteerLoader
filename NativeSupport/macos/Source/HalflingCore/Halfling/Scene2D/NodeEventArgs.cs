using System;

namespace Halfling.Scene2D;

/// <summary>
/// Stores data for an event about a SceneNode.
/// </summary>
public class NodeEventArgs : EventArgs
{
	/// <summary>
	/// Gets the node that is the object of the event.
	/// </summary>
	public SceneNode Node { get; }

	/// <summary>
	/// Creates a new NodeEventArgs.
	/// </summary>
	public NodeEventArgs(SceneNode node)
	{
		Node = node;
	}
}
