using System;
using System.Collections.Generic;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Extends the IRenderTreeNode interface to support retrieving of child nodes.
/// </summary>
public interface IRenderTreeInternalNode : IRenderTreeNode, ICloneable<IRenderTreeNode>, ICloneable
{
	/// <summary>
	/// Gets how this node (and possibly its sub-tree as well) should be optimized for performance.
	/// </summary>
	RenderPerformanceMode PerformanceMode { get; }

	/// <summary>
	/// Outputs the render settings of this node to be inherited by all child nodes.
	/// </summary>
	void GetRenderSettings(out RenderTreeRoot.InternalRenderSettings renderSettings);

	/// <summary>
	/// Returns a list of the children of this internal node.
	/// The returned list should not be modified.
	/// </summary>
	List<IRenderTreeNode> GetChildren();
}
