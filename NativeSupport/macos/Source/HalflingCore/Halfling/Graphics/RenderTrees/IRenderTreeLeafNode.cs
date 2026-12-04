using System;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Extends the IRenderTreeNode interface to support rendering of actual geometry.
/// </summary>
public interface IRenderTreeLeafNode : IRenderTreeNode, ICloneable<IRenderTreeNode>, ICloneable
{
	/// <summary>
	/// Renders this node dynamically without any batching.
	/// </summary>
	void DrawDynamic(GraphicsManager gfx, Color vertexColorScale);

	/// <summary>
	/// Returns the bounding rectangle of this leaf node given the specified render settings.
	/// Returns null if there are no computable bounds and it should be assumed that this
	/// leaf node renders to the entire screen.
	/// </summary>
	Rect? GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings);

	/// <summary>
	/// Creates and returns a new render batch containing just this leaf node and using
	/// the specified render settings.
	/// </summary>
	/// <param name="preComputedBounds">The bounds of this leaf node, pre-computed so that they do not have to be computed again.</param>
	IRenderBatch CreateRenderBatch(GraphicsManager gfx, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds);
}
