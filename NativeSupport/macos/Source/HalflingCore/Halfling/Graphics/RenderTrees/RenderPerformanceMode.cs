namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Specifies how a render node (and possibly its sub-tree as well) should be optimized for performance.
/// </summary>
public enum RenderPerformanceMode
{
	/// <summary>
	/// This node will use whichever RenderPerformanceMode is specified by its parent.
	/// If this node has node parent, then it will be rendered as if it specified the 'Dynamic' option.
	/// This is the default option.
	/// </summary>
	Inherit,
	/// <summary>
	/// This node (and any child nodes that use 'Inherit') will be drawn individually without batching with other nodes.
	/// Use this option when the render tree is likely to change frequently.
	/// </summary>
	Dynamic,
	/// <summary>
	/// This node (and any child nodes that use 'Inherit') will be batched together with other nodes to reduce draw calls.
	/// Use this option when the render tree is unlikely to change frequently.
	/// </summary>
	Static
}
