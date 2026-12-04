using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.ObjectText;

/// <summary>
/// The base class for a collection of nodes stored locally in a OTParentNode node.
/// </summary>
public abstract class OTChildCollection : IList<IOTNode>, ICollection<IOTNode>, IEnumerable<IOTNode>, IEnumerable
{
	/// <summary>
	/// Gets the number of nodes in this OTChildCollection.
	/// </summary>
	public abstract int Count { get; }

	/// <summary>
	/// Gets whether this OTChildCollection is read-only. (always false)
	/// </summary>
	bool ICollection<IOTNode>.IsReadOnly => false;

	/// <summary>
	/// Gets or sets the node at the specified index.
	/// </summary>
	IOTNode IList<IOTNode>.this[int index]
	{
		get
		{
			return this[index];
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			ThrowOnNodeIncompatibility(value);
			RemoveAt(index);
			Insert(index, value.GetDefiningText());
		}
	}

	/// <summary>
	/// Gets the node with the specified name or string-formatted index.
	/// </summary>
	public IOTNode this[string name]
	{
		get
		{
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			return GetNodeNamed(name);
		}
	}

	/// <summary>
	/// Gets the node at the specified index.
	/// </summary>
	public IOTNode this[int index] => GetNodeAt(index);

	/// <summary>
	/// Gets the owner of this OTChildCollection.
	/// </summary>
	public OTParentNode Owner { get; }

	/// <summary>
	/// Invoked when the number of child nodes has changed.
	/// </summary>
	public event EventHandler<EventArgs>? CountChanged;

	/// <summary>
	/// Invoked when the order of child nodes has changed.
	/// </summary>
	public event EventHandler<EventArgs>? OrderChanged;

	/// <summary>
	/// Initializes a new OTChildCollection.
	/// </summary>
	internal OTChildCollection(OTParentNode owner)
	{
		if (owner == null)
		{
			throw new ArgumentNullException("owner");
		}
		Owner = owner;
	}

	/// <summary>
	/// Adds a copy of the specified node to the end of this OTChildCollection.
	/// </summary>
	void ICollection<IOTNode>.Add(IOTNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		ThrowOnNodeIncompatibility(node);
		Add(node.GetDefiningText());
	}

	/// <summary>
	/// Adds a new node or new nodes defined by the specified text to the end of this OTChildCollection.
	/// </summary>
	/// <returns>The added node or nodes.</returns>
	public IOTNode[] Add(string text)
	{
		if (text == null)
		{
			throw new ArgumentNullException("text");
		}
		return AddNodeText(text);
	}

	/// <summary>
	/// Inserts a copy of the specified node at the specified index.
	/// </summary>
	void IList<IOTNode>.Insert(int index, IOTNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		ThrowOnNodeIncompatibility(node);
		Insert(index, node.GetDefiningText());
	}

	/// <summary>
	/// Inserts a new node or new nodes defined by the specified text at the specified index.
	/// </summary>
	/// <returns>The inserted node or nodes.</returns>
	public IOTNode[] Insert(int index, string text)
	{
		if (text == null)
		{
			throw new ArgumentNullException("text");
		}
		return InsertNodeText(index, text);
	}

	/// <summary>
	/// Removes the specified node from this OTChildCollection.
	/// </summary>
	/// <returns>Whether the specified node was successfully removed.</returns>
	public abstract bool Remove(IOTNode node);

	/// <summary>
	/// Removes the node with the specified name.
	/// </summary>
	public bool Remove(string name)
	{
		if (name == null)
		{
			throw new ArgumentNullException("name");
		}
		if (Contains(name))
		{
			return Remove(this[name]);
		}
		return false;
	}

	/// <summary>
	/// Removes the node at the specified index.
	/// </summary>
	public abstract void RemoveAt(int index);

	/// <summary>
	/// Replaces the specified old node with a new OTNode or nodes defined by the specified text.
	/// </summary>
	/// <returns>The new node or nodes.</returns>
	public IOTNode[] Replace(IOTNode oldNode, string newText)
	{
		if (oldNode == null)
		{
			throw new ArgumentNullException("oldNode");
		}
		if (newText == null)
		{
			throw new ArgumentNullException("newText");
		}
		return ReplaceWithNodeText(oldNode, newText);
	}

	/// <summary>
	/// Replaces the node with the specified name with a new OTNode or nodes defined by the specified text.
	/// </summary>
	/// <returns>The new node or nodes.</returns>
	public IOTNode[] Replace(string oldName, string newText)
	{
		if (newText == null)
		{
			throw new ArgumentNullException("newText");
		}
		return Replace(this[oldName], newText);
	}

	/// <summary>
	/// Replaces the node at the specified index with a new OTNode or nodes defined by the specified text.
	/// </summary>
	/// <returns>The new node or nodes.</returns>
	public IOTNode[] ReplaceAt(int index, string newText)
	{
		return ReplaceRange(index, 1, newText);
	}

	/// <summary>
	/// Replaces the nodes in the specified range with a new node or nodes defined by the specified text.
	/// </summary>
	/// <returns>The new node or nodes.</returns>
	public IOTNode[] ReplaceRange(int index, int count, string newText)
	{
		if (newText == null)
		{
			throw new ArgumentNullException("newText");
		}
		return ReplaceRangeWithNodeText(index, count, newText);
	}

	/// <summary>
	/// Removes all nodes from this OTChildCollection.
	/// </summary>
	public abstract void Clear();

	/// <summary>
	/// Reverses the order of the nodes in this OTChildCollection.
	/// </summary>
	public abstract void Reverse();

	/// <summary>
	/// Reverses the order of the nodes in the specified range.
	/// </summary>
	public abstract void Reverse(int index, int count);

	/// <summary>
	/// Sorts the nodes in this OTChildCollection using the specified comparison.
	/// </summary>
	public abstract void Sort(Comparison<IOTNode> comparison);

	/// <summary>
	/// Sorts the nodes in this OTChildCollection using the specified comparer.
	/// </summary>
	public abstract void Sort(Comparer<IOTNode> comparer);

	/// <summary>
	/// Returns whether this OTChildCollection contains the specified node.
	/// </summary>
	public abstract bool Contains(IOTNode node);

	/// <summary>
	/// Returns whether this OTChildCollection contains a node with the specified name.
	/// </summary>
	public abstract bool Contains(string name);

	/// <summary>
	/// Returns the name or string-formatted index of the specified node or null if it is not found.
	/// </summary>
	public abstract string? NameOf(IOTNode node);

	/// <summary>
	/// Returns the index of the specified node or -1 if it is not found.
	/// </summary>
	public abstract int IndexOf(IOTNode node);

	/// <summary>
	/// Attempts to get a node with the specified name.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public abstract bool TryGetNode(string name, [MaybeNullWhen(false)] out IOTNode node);

	/// <summary>
	/// Attempts to get a node at the specified index.
	/// </summary>
	/// <param name="node">The found node, or null if no OTNode was found.</param>
	/// <returns>Whether a node with the specified name was found.</returns>
	public abstract bool TryGetNode(int index, [MaybeNullWhen(false)] out IOTNode node);

	/// <summary>
	/// Returns whether the whitespace after the specified child node is considered "terminating" (has a newline).
	/// </summary>
	public abstract bool ChildHasTerminatingWhitespace(IOTNode node);

	/// <summary>
	/// Copies the nodes in this OTChildCollection to an array.
	/// </summary>
	/// <param name="array">The one-dimensional array that is the destination of the nodes copied from this OTParentNode.</param>
	/// <param name="arrayIndex">The zero-based index in the array at which copying begins.</param>
	public abstract void CopyTo(IOTNode[] array, int arrayIndex);

	/// <summary>
	/// Gets an enumerator which iterates through the nodes in this OTChildCollection.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Gets an enumerator which iterates through the nodes in this OTChildCollection.
	/// </summary>
	public IEnumerator<IOTNode> GetEnumerator()
	{
		return GetINodeEnumerator();
	}

	/// <summary>
	/// Throws an exception if the specified node is not compatible with this OTChildCollection.
	/// </summary>
	protected abstract void ThrowOnNodeIncompatibility(IOTNode node);

	/// <summary>
	/// Adds a new node or new nodes defined by the specified text to the end of this OTChildCollection.
	/// </summary>
	/// <returns>The added node or nodes.</returns>
	protected abstract IOTNode[] AddNodeText(string text);

	/// <summary>
	/// Inserts a new node or new nodes defined by the specified text at the specified index.
	/// </summary>
	/// <returns>The inserted node or nodes.</returns>
	protected abstract IOTNode[] InsertNodeText(int index, string text);

	/// <summary>
	/// Replaces the specified old node with a new OTNode or nodes defined by the specified text.
	/// </summary>
	/// <returns>The new node or nodes.</returns>
	protected abstract IOTNode[] ReplaceWithNodeText(IOTNode oldNode, string newText);

	/// <summary>
	/// Replaces the nodes in the specified range with a new node or nodes defined by the specified text.
	/// </summary>
	/// <returns>The new node or nodes.</returns>
	protected abstract IOTNode[] ReplaceRangeWithNodeText(int index, int count, string newText);

	/// <summary>
	/// Gets an enumerator which iterates through the nodes in this OTChildCollection.
	/// </summary>
	protected abstract IEnumerator<IOTNode> GetINodeEnumerator();

	/// <summary>
	/// Gets the node with the specified name.
	/// </summary>
	protected abstract IOTNode GetNodeNamed(string name);

	/// <summary>
	/// Gets the node at the specified index.
	/// </summary>
	protected abstract IOTNode GetNodeAt(int index);

	/// <summary>
	/// Invokes the CountChanged event.
	/// </summary>
	protected void InvokeCountChanged()
	{
		CountChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the OrderChanged event.
	/// </summary>
	protected void InvokeOrderChanged()
	{
		OrderChanged?.Invoke(this, EventArgs.Empty);
	}
}
