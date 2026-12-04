using System;

namespace Halfling.ObjectText;

/// <summary>
/// A node which does not store any information but simply acts as a placeholder.
/// </summary>
public abstract class OTVoidNode : OTNode
{
	/// <summary>
	/// Gets whether this node has any terminating whitespace which means it doesn't require a terminator.
	/// </summary>
	public bool HasTerminatingWhitespace
	{
		get
		{
			if (Parent != null)
			{
				return Parent.LocalChildren.ChildHasTerminatingWhitespace(this);
			}
			throw new InvalidOperationException("The specified OTFieldNode does not have a parent.");
		}
	}

	/// <summary>
	/// Initializes a new OTVoidNode.
	/// </summary>
	internal OTVoidNode(OTParentNode parent, LineCharPosition filePos)
		: base(parent, filePos)
	{
	}

	/// <summary>
	/// Replaces the specified old node with a new OTVoidNode OTNode.
	/// </summary>
	public static OTVoidNode Replace(IOTNode oldNode)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		if (!(oldNode is OTVoidNode))
		{
			if (oldNode is IOTGroupedNode)
			{
				return (OTVoidNode)oldNode.Parent.LocalChildren.Replace(oldNode, oldNode.Name + ";")[0];
			}
			if (oldNode is IOTListedNode)
			{
				return (OTVoidNode)oldNode.Parent.LocalChildren.Replace(oldNode, "?")[0];
			}
			throw new Exception("Internal error: Unable to determine type of oldNode.");
		}
		return (OTVoidNode)oldNode;
	}
}
