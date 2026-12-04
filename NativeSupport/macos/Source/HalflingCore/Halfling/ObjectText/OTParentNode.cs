using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.ObjectText;

/// <summary>
/// A node which stores a number of child nodes.
/// </summary>
public abstract class OTParentNode : OTNode, IEnumerable<IOTNode>, IEnumerable
{
	/// <summary>
	/// Represents a child node along with its inheritance context.
	/// </summary>
	public readonly record struct ChildWithContext<TNode>(TNode Child, OTContext? Context) where TNode : IOTNode;

	/// <summary>
	/// Gets the number of nodes in this OTParentNode including inherited nodes.
	/// </summary>
	public int Count => GetCount();

	/// <summary>
	/// Gets the node with the specified name or string-formatted index including inherited nodes.
	/// </summary>
	public IOTNode this[string name, OTContext? currentContext = null]
	{
		get
		{
			if (TryGetNode(name, out IOTNode ret, currentContext))
			{
				return ret;
			}
			throw new KeyNotFoundException("The specified OTParentNode does not contain an OTNode by the specified name.");
		}
	}

	/// <summary>
	/// Gets the node at the specified index including inherited nodes.
	/// </summary>
	public IOTNode this[int index, OTContext? currentContext = null]
	{
		get
		{
			if (TryGetNode(index, out IOTNode ret, currentContext))
			{
				return ret;
			}
			throw new ArgumentOutOfRangeException("index");
		}
	}

	/// <summary>
	/// Gets the collection of nodes contained locally in this OTParentNode excluding inherited nodes.
	/// </summary>
	public OTChildCollection LocalChildren => GetLocalChildrenCollection();

	/// <summary>
	/// Gets all of the names used by nodes including inherited nodes in this OTParentNode.
	/// </summary>
	public abstract IEnumerable<string> Names { get; }

	/// <summary>
	/// Initializes a new OTParentNode.
	/// </summary>
	internal OTParentNode(OTParentNode? parent, LineCharPosition filePos)
		: base(parent, filePos)
	{
	}

	/// <summary>
	/// Gets the text that defines this OTParentNode's body.
	/// </summary>
	public abstract string GetBodyText();

	/// <summary>
	/// Gets the number of nodes in this OTParentNode including inherited nodes.
	/// </summary>
	public abstract int GetCount(OTContext? currentContext = null);

	/// <summary>
	/// Returns whether this OTParentNode contains the specified node including inherited nodes.
	/// </summary>
	public abstract bool Contains(IOTNode node, OTContext? currentContext = null);

	/// <summary>
	/// Returns whether this OTParentNode contains a node with the specified name including inherited nodes.
	/// </summary>
	public abstract bool Contains(string name, OTContext? currentContext = null);

	/// <summary>
	/// Returns the name or string-formatted index of the specified node including inherited nodes or null if it is not found.
	/// </summary>
	public abstract string? NameOf(IOTNode node, OTContext? currentContext = null);

	/// <summary>
	/// Returns the index of the specified node including inherited nodes or -1 if it is not found.
	/// </summary>
	public abstract int IndexOf(IOTNode node, OTContext? currentContext = null);

	/// <summary>
	/// Attempts to get a node with the specified name including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public abstract bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null);

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public abstract bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node, OTContext? currentContext = null);

	/// <summary>
	/// Attempts to get a node with the specified name including inherited nodes, along with its inheritance context.
	/// </summary>
	/// <param name="name">The name of the child node to find.</param>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance.</param>
	/// <param name="childInfo">The found node and its inheritance context, or default if no node was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public abstract bool TryGetNode(string name, OTContext? currentContext, out ChildWithContext<IOTNode> childInfo);

	/// <summary>
	/// Attempts to get a node at the specified index including inherited nodes, along with its inheritance context.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance.</param>
	/// <param name="childInfo">The found node and its inheritance context, or default if no node was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public abstract bool TryGetNode(int index, OTContext? currentContext, out ChildWithContext<IOTNode> childInfo);

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	public IEnumerable<IOTNode> GetChildren(OTContext? currentContext = null)
	{
		return GetChildrenImpl(currentContext);
	}

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	public IEnumerable<ChildWithContext<IOTNode>> GetChildrenWithContext(OTContext? currentContext)
	{
		return GetChildrenWithContextImpl(currentContext);
	}

	/// <summary>
	/// Copies the nodes including inherited nodes in this OTParentNode to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTParentNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public abstract void CopyTo(IOTNode[] array, int arrayIndex, OTContext? currentContext = null);

	/// <summary>
	/// Gets an enumerator which iterates through the nodes including inherited nodes in this OTParentNode.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Gets an enumerator which iterates through the nodes including inherited nodes in this OTParentNode.
	/// </summary>
	public abstract IEnumerator<IOTNode> GetEnumerator();

	/// <summary>
	/// Gets the collection of nodes contained locally in this OTParentNode excluding inherited nodes.
	/// </summary>
	protected abstract OTChildCollection GetLocalChildrenCollection();

	/// <summary>
	/// Enumerates all children including inherited nodes.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	protected abstract IEnumerable<IOTNode> GetChildrenImpl(OTContext? currentContext);

	/// <summary>
	/// Enumerates all children including inherited nodes, along with their inheritance contexts.
	/// </summary>
	/// <param name="currentContext">The current inheritance context, which will be merged with any newly discovered inheritance for each child.</param>
	/// <returns>An enumeration of children with their inheritance contexts.</returns>
	protected abstract IEnumerable<ChildWithContext<IOTNode>> GetChildrenWithContextImpl(OTContext? currentContext);
}
