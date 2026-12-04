using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// A non-leaf node in a render tree that has some number of child nodes which can inherit render settings from this node.
/// </summary>
public class InternalNode : IRenderTreeInternalNode, IRenderTreeNode, ICloneable<IRenderTreeNode>, ICloneable, IList<IRenderTreeNode>, ICollection<IRenderTreeNode>, IEnumerable<IRenderTreeNode>, IEnumerable
{
	private readonly List<IRenderTreeNode> _children = new List<IRenderTreeNode>();

	private Action? e_batchingInvalidated;

	/// <summary>
	/// Gets or sets the name of this node. This property has no effect within the render tree framework,
	/// but may be useful for debugging.
	/// </summary>
	public string? Name { get; set; }

	/// <summary>
	/// Gets or sets whether this node is enabled and thus its children will be rendered.
	/// </summary>
	public bool IsEnabled
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (e_batchingInvalidated == null)
			{
				return;
			}
			if (PerformanceMode != RenderPerformanceMode.Dynamic)
			{
				if (value)
				{
					RegisterChildren();
				}
				else
				{
					UnregisterChildren();
				}
			}
			if (_children.Count > 0 || PerformanceMode == RenderPerformanceMode.Dynamic)
			{
				InvokeBatchingInvalidated();
			}
		}
	} = true;

	/// <summary>
	/// Gets or sets the parent internal node that contains this render tree node.
	/// If this node already has a parent then it may not be set to another OTParentNode
	/// before first being set to null.
	/// </summary>
	IRenderTreeInternalNode? IRenderTreeNode.Parent
	{
		get
		{
			return Parent;
		}
		set
		{
			Parent = value;
		}
	}

	/// <summary>
	/// Gets the parent internal node that contains this render tree node.
	/// </summary>
	public IRenderTreeInternalNode? Parent
	{
		get;
		private set
		{
			if (field != null && value != null)
			{
				throw new InvalidOperationException("Attempting to set parent of a render tree node that already has a OTParentNode.");
			}
			field = value;
		}
	}

	/// <summary>
	/// Gets how this node (and possibly its sub-tree as well) should be optimized for performance.
	/// </summary>
	public RenderPerformanceMode PerformanceMode
	{
		get;
		set
		{
			if (value == field)
			{
				return;
			}
			field = value;
			if (IsEnabled && e_batchingInvalidated != null)
			{
				if (value != RenderPerformanceMode.Dynamic)
				{
					RegisterChildren();
				}
				else
				{
					UnregisterChildren();
				}
				InvokeBatchingInvalidated();
			}
		}
	}

	/// <summary>
	/// Gets the number of nodes in this InternalNode. This is the number of direct sub-nodes in the render tree.
	/// </summary>
	public int Count => _children.Count;

	/// <summary>
	/// Gets or sets the sub-node at the specified index.
	/// </summary>
	public IRenderTreeNode this[int index]
	{
		get
		{
			return _children[index];
		}
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			IRenderTreeNode oldNode = _children[index];
			if (value != oldNode)
			{
				_children[index] = value;
				if (IsEnabled && e_batchingInvalidated != null && PerformanceMode != RenderPerformanceMode.Dynamic)
				{
					oldNode.BatchingInvalidated -= InvokeBatchingInvalidated;
					value.BatchingInvalidated += InvokeBatchingInvalidated;
					InvokeBatchingInvalidated();
				}
			}
		}
	}

	/// <summary>
	/// Gets a value indicating whether the <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only.
	/// </summary>
	/// <returns>
	/// true if the <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only; otherwise, false.
	/// </returns>
	bool ICollection<IRenderTreeNode>.IsReadOnly => false;

	/// <summary>
	/// Gets or sets the pixel region outside of which pixels will not be rendered.
	/// If both a parent and a descendent specify a clipper, then the actual clipped region
	/// will be the intersection of the clippers.
	/// </summary>
	/// <remarks>
	/// This is typed as Rect instead of IntRect (even though GraphicsManager takes an IntRect clipper) because
	/// the clipper may get scaled and we want to be able to specify clippers that are (unscaled) sub-pixel in size.
	/// </remarks>
	public Rect? Clipper
	{
		get;
		set
		{
			if (!value.Equals(field))
			{
				field = value;
				if (IsEnabled && _children.Count > 0 && PerformanceMode != RenderPerformanceMode.Dynamic)
				{
					InvokeBatchingInvalidated();
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the transformation matrix that will be applied to rendered geometry.
	/// If both a parent and a descendent specify a non-identity transform, then the actual
	/// transform will be the product of the transforms.
	/// </summary>
	public Matrix Transform
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				if (IsEnabled && _children.Count > 0 && PerformanceMode != RenderPerformanceMode.Dynamic)
				{
					InvokeBatchingInvalidated();
				}
			}
		}
	} = Matrix.Identity;

	/// <summary>
	/// Gets or sets the per-channel scale factor that rendered pixels should be scaled by.
	/// If both a parent and a descendent specify a non-white color scale, then the actual
	/// scale will be the component-wise multiplication of the colors.
	/// </summary>
	public Color ColorScale
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				if (IsEnabled && _children.Count > 0 && PerformanceMode != RenderPerformanceMode.Dynamic)
				{
					InvokeBatchingInvalidated();
				}
			}
		}
	} = Color.White;

	/// <summary>
	/// Invoked when some change to this node or its sub-tree has invalidated batching.
	/// </summary>
	public event Action BatchingInvalidated
	{
		add
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (e_batchingInvalidated == null && IsEnabled && PerformanceMode != RenderPerformanceMode.Dynamic)
			{
				RegisterChildren();
			}
			e_batchingInvalidated = (Action)Delegate.Combine(e_batchingInvalidated, value);
		}
		remove
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			e_batchingInvalidated = (Action)Delegate.Remove(e_batchingInvalidated, value);
			if (e_batchingInvalidated == null && IsEnabled && PerformanceMode != RenderPerformanceMode.Dynamic)
			{
				UnregisterChildren();
			}
		}
	}

	/// <summary>
	/// Creates a new empty InternalNode.
	/// </summary>
	public InternalNode()
	{
	}

	/// <summary>
	/// Creates a new InternalNode initialized with the specified nodes.
	/// </summary>
	public InternalNode(IEnumerable<IRenderTreeNode> nodes)
		: this()
	{
		AddRange(nodes);
	}

	/// <summary>
	/// Adds the specified node as a child of this InternalNode to be rendered.
	/// </summary>
	public void Add(IRenderTreeNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		_children.Add(node);
		if (IsEnabled && e_batchingInvalidated != null && PerformanceMode != RenderPerformanceMode.Dynamic)
		{
			node.BatchingInvalidated += InvokeBatchingInvalidated;
			InvokeBatchingInvalidated();
		}
	}

	/// <summary>
	/// Adds the specified nodes as children of this InternalNode to be rendered.
	/// </summary>
	public void AddRange(IEnumerable<IRenderTreeNode> nodes)
	{
		if (nodes == null)
		{
			throw new ArgumentNullException("nodes");
		}
		_children.AddRange(nodes);
		if (!IsEnabled || e_batchingInvalidated == null || PerformanceMode == RenderPerformanceMode.Dynamic)
		{
			return;
		}
		foreach (IRenderTreeNode node in nodes)
		{
			node.BatchingInvalidated += InvokeBatchingInvalidated;
		}
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Inserts the specified node at the specified index.
	/// </summary>
	public void Insert(int index, IRenderTreeNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		_children.Insert(index, node);
		if (IsEnabled && e_batchingInvalidated != null && PerformanceMode != RenderPerformanceMode.Dynamic)
		{
			node.BatchingInvalidated += InvokeBatchingInvalidated;
			InvokeBatchingInvalidated();
		}
	}

	/// <summary>
	/// Removes the specified node from this InternalNode.
	/// </summary>
	/// <returns>Whether the specified node existed and was removed.</returns>
	public bool Remove(IRenderTreeNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		int index = _children.IndexOf(node);
		if (index >= 0)
		{
			RemoveAt(index);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the node at the specified index.
	/// </summary>
	public void RemoveAt(int index)
	{
		IRenderTreeNode node = _children[index];
		_children.RemoveAt(index);
		if (IsEnabled && e_batchingInvalidated != null && PerformanceMode != RenderPerformanceMode.Dynamic)
		{
			node.BatchingInvalidated -= InvokeBatchingInvalidated;
			InvokeBatchingInvalidated();
		}
	}

	/// <summary>
	/// Removes all of the nodes in this InternalNode.
	/// </summary>
	public void Clear()
	{
		if (IsEnabled && e_batchingInvalidated != null && PerformanceMode != RenderPerformanceMode.Dynamic)
		{
			int count = _children.Count;
			for (int i = 0; i < count; i++)
			{
				_children[i].BatchingInvalidated -= InvokeBatchingInvalidated;
			}
			_children.Clear();
			InvokeBatchingInvalidated();
		}
		else
		{
			_children.Clear();
		}
	}

	/// <summary>
	/// Returns whether this InternalNode contains as a child the specified node.
	/// </summary>
	public bool Contains(IRenderTreeNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		return _children.Contains(node);
	}

	/// <summary>
	/// Returns the index of the specified node, or -1 if the specified node is not a child of this node.
	/// </summary>
	public int IndexOf(IRenderTreeNode node)
	{
		if (node == null)
		{
			throw new ArgumentNullException("node");
		}
		return _children.IndexOf(node);
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the child nodes of this InternalNode.
	/// </summary>
	public IEnumerator<IRenderTreeNode> GetEnumerator()
	{
		return _children.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the child nodes of this InternalNode.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return _children.GetEnumerator();
	}

	/// <summary>
	/// Copies the child nodes of this InternalNode to the specified array.
	/// </summary>
	void ICollection<IRenderTreeNode>.CopyTo(IRenderTreeNode[] array, int arrayIndex)
	{
		_children.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Returns a deep clone of this InternalNode, including clones of all contained nodes.
	/// </summary>
	public InternalNode Clone()
	{
		InternalNode ret = new InternalNode();
		for (int i = 0; i < _children.Count; i++)
		{
			ret.Add(_children[i].Clone());
		}
		return ret;
	}

	/// <summary>
	/// Returns a deep clone of this node.
	/// </summary>
	object ICloneable.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Returns a deep clone of this node.
	/// </summary>
	IRenderTreeNode ICloneable<IRenderTreeNode>.Clone()
	{
		return Clone();
	}

	/// <summary>
	/// Outputs the render settings of this node to be inherited by all child nodes.
	/// </summary>
	void IRenderTreeInternalNode.GetRenderSettings(out RenderTreeRoot.InternalRenderSettings renderSettings)
	{
		renderSettings.Clipper = Clipper;
		renderSettings.Transform = Transform;
		renderSettings.ColorScale = ColorScale;
	}

	/// <summary>
	/// Returns a list of the children of this internal node.
	/// The returned list should not be modified.
	/// </summary>
	List<IRenderTreeNode> IRenderTreeInternalNode.GetChildren()
	{
		return _children;
	}

	/// <summary>
	/// Registers to receive the BatchingInvalidated event on all children.
	/// </summary>
	private void RegisterChildren()
	{
		int count = _children.Count;
		for (int i = 0; i < count; i++)
		{
			_children[i].BatchingInvalidated += InvokeBatchingInvalidated;
		}
	}

	/// <summary>
	/// Unregisters to no longer receive the BatchingInvalidated event on all children.
	/// </summary>
	private void UnregisterChildren()
	{
		int count = _children.Count;
		for (int i = 0; i < count; i++)
		{
			_children[i].BatchingInvalidated -= InvokeBatchingInvalidated;
		}
	}

	/// <summary>
	/// Invokes the BatchingInvalidated event.
	/// </summary>
	protected void InvokeBatchingInvalidated()
	{
		e_batchingInvalidated?.Invoke();
	}
}
