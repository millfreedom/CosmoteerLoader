using System.Collections.Generic;
using Halfling.Pooling;

namespace Halfling.Collections;

/// <summary>
/// A standalone node forming part of a data tree of <typeparamref name="T" />.
/// </summary>
public sealed class TreeNode<T>(TreeNode<T>? parent, T data)
{
	public T Data = data;

	private readonly List<TreeNode<T>> _children = new List<TreeNode<T>>();

	public TreeNode<T>? Parent { get; private set; } = parent;

	public IReadOnlyList<TreeNode<T>> Children => _children;

	/// <summary>
	/// Traverses up the tree and returns its root.
	/// </summary>
	public TreeNode<T> GetRoot()
	{
		TreeNode<T> current = this;
		while (current.Parent != null)
		{
			current = current.Parent;
		}
		return current;
	}

	/// <summary>
	/// Fills <paramref name="results" /> with all children of this node with no depth limit.
	/// </summary>
	public void GetChildren(ICollection<TreeNode<T>> results)
	{
		if (Children.Count != 0)
		{
			TempQueue<TreeNode<T>> toExplore = TempQueue<TreeNode<T>>.Alloc();
			toExplore.AddRange(Children);
			TreeNode<T> child;
			while (toExplore.TryDequeue(out child))
			{
				results.Add(child);
				toExplore.AddRange(child.Children);
			}
		}
	}

	/// <summary>
	/// Rearranges the tree to replace the root with this node.
	/// The current parent chain from this node is flipped to a child branch. 
	/// </summary>
	/// <param name="treeChildren">The list to fill with the final set of all children in the tree.</param>
	public void MakeRoot(ICollection<TreeNode<T>>? treeChildren)
	{
		if (Parent == null)
		{
			return;
		}
		if (treeChildren != null)
		{
			GetChildren(treeChildren);
		}
		TreeNode<T> last = null;
		TreeNode<T> current = this;
		while (current != null)
		{
			TreeNode<T> next = current.Parent;
			current.SetParent(last);
			if (next != null)
			{
				treeChildren?.Add(next);
			}
			last = current;
			current = next;
		}
	}

	/// <summary>
	/// Attach this node as a child of <paramref name="parent" />, removing it from its previous parent if applicable.
	/// </summary>
	public void SetParent(TreeNode<T>? parent)
	{
		Parent?._children.Remove(this);
		Parent = parent;
		Parent?._children.Add(this);
	}

	/// <summary>
	/// Add a new child to this node with the specified <paramref name="data" />.
	/// </summary>
	/// <returns>The newly created child node.</returns>
	public TreeNode<T> AddChild(T data)
	{
		TreeNode<T> child = new TreeNode<T>(this, data);
		_children.Add(child);
		return child;
	}

	/// <summary>
	/// Attach <paramref name="child" /> as a child node of this node.
	/// </summary>
	public void AddChild(TreeNode<T> child)
	{
		child.SetParent(this);
	}

	/// <summary>
	/// Detach <paramref name="child" /> from this node.
	/// </summary>
	public void RemoveChild(TreeNode<T> child)
	{
		if (_children.Remove(child))
		{
			child.Parent = null;
		}
	}
}
