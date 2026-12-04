using System;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// The interface that all render tree nodes (both leaves and internal nodes) must implement.
/// </summary>
public interface IRenderTreeNode : ICloneable<IRenderTreeNode>, ICloneable
{
	/// <summary>
	/// Gets or sets the name of this node. This property has no effect within the render tree framework,
	/// but may be useful for debugging.
	/// </summary>
	string? Name { get; set; }

	/// <summary>
	/// Gets or sets whether this node is enabled and thus will be rendered.
	/// </summary>
	bool IsEnabled { get; set; }

	/// <summary>
	/// Gets or sets the parent internal node that contains this render tree node.
	/// If this node already has a parent then it may not be set to another OTParentNode
	/// before first being set to null.
	/// </summary>
	IRenderTreeInternalNode? Parent { get; set; }

	/// <summary>
	/// Invoked when some change to this node or its sub-tree has invalidated batching.
	/// </summary>
	event Action BatchingInvalidated;
}
