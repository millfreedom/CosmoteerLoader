using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// A render tree leaf node that renders by calling the specified callback delegate.
/// Nodes of this type are never batched with other nodes.
/// </summary>
public class DelegatedRenderNode : BaseDynamicOnlyRenderTreeLeafNode<DelegatedRenderNode>
{
	/// <summary>
	/// Gets or sets the DrawDynamicCallback that will be called when this node should be rendered.
	/// If null, then nothing will be rendered.
	/// </summary>
	public DrawDynamicCallback? Callback { get; set; }

	/// <summary>
	/// Gets or sets the bounding rectangle around the contents that will be drawn in the Callback method.
	/// If null, then non-overlapping nodes cannot be reordered compared to this node;
	/// </summary>
	public Rect? Bounds { get; set; }

	/// <summary>
	/// Creates a new DelegatedRenderNode that calls the specified callback when it is time to render.
	/// </summary>
	/// <param name="callback">The DrawDynamicCallback that will be called when this node should be rendered. If null, then nothing will be rendered.</param>
	public DelegatedRenderNode(DrawDynamicCallback? callback)
	{
		Callback = callback;
	}

	/// <summary>
	/// Returns a new clone of this node.
	/// </summary>
	public override DelegatedRenderNode Clone()
	{
		return new DelegatedRenderNode(Callback);
	}

	/// <summary>
	/// Renders this node dynamically without any batching.
	/// </summary>
	protected override void DrawDynamic(GraphicsManager gfx, Color vertexColorScale)
	{
		Callback?.Invoke(gfx, vertexColorScale);
	}
}
