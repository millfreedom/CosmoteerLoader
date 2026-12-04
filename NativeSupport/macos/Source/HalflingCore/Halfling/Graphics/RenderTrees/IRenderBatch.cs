using System;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Exposes methods required by an object that batches together multiple render tree leaf nodes into a single draw call.
/// </summary>
public interface IRenderBatch : IDisposable
{
	/// <summary>
	/// Draws this render batch to the specified GraphicsManager.
	/// </summary>
	void Draw(GraphicsManager gfx);

	/// <summary>
	/// Attempts to add the specified leaf node to this batch,
	/// returning true if it was successfully added. This method
	/// will only succeed if this batch knows how to add the specified
	/// leaf node and the render settings are compatible with this batch.
	/// </summary>
	/// <param name="preComputedBounds">The bounds of the leaf node, pre-computed so that they do not have to be computed again.</param>
	bool TryAddToBatch(IRenderTreeLeafNode leafNode, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds);

	/// <summary>
	/// Returns whether this batch can be rendered after a leaf node with the specified bounding rect,
	/// even if the actual leaf node comes later in the tree.
	/// </summary>
	bool CanRenderAfter(Rect rect);
}
