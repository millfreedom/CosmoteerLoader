using System;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Extends the BaseRenderTreeLeafNode class such that it is always rendered without batching.
/// </summary>
public abstract class BaseDynamicOnlyRenderTreeLeafNode<TSelf> : BaseRenderTreeLeafNode<TSelf> where TSelf : BaseDynamicOnlyRenderTreeLeafNode<TSelf>
{
	/// <summary>
	/// Implements the IRenderBatch interface by simply calling the leaf node's DrawDynamic method.
	/// </summary>
	private class RenderBatch : IRenderBatch, IDisposable
	{
		private readonly IRenderTreeLeafNode _renderedNode;

		private readonly RenderTreeRoot.InternalRenderSettings _renderSettings;

		private readonly Rect? _bounds;

		/// <summary>
		/// Creates a new RenderBatch that renders the specified leaf node.
		/// </summary>
		public RenderBatch(IRenderTreeLeafNode renderedNode, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? bounds)
		{
			_renderedNode = renderedNode;
			_renderSettings = renderSettings;
			_bounds = bounds;
		}

		/// <summary>
		/// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
		/// </summary>
		public void Dispose()
		{
		}

		/// <summary>
		/// Draws this render batch to the specified GraphicsManager.
		/// </summary>
		public void Draw(GraphicsManager gfx)
		{
			_renderSettings.ApplyTo(gfx);
			_renderedNode.DrawDynamic(gfx, _renderSettings.ColorScale);
		}

		/// <summary>
		/// Attempts to add the specified leaf node to this batch,
		/// returning true if it was successfully added. This method
		/// will only succeed if this batch knows how to add the specified
		/// leaf node and the render settings are compatible with this batch.
		/// </summary>
		/// <param name="preComputedBounds">The bounds of the leaf node, pre-computed so that they do not have to be computed again.</param>
		public bool TryAddToBatch(IRenderTreeLeafNode leafNode, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds)
		{
			return false;
		}

		/// <summary>
		/// Returns whether this batch can be rendered after a leaf node with the specified bounding rect,
		/// even if the actual leaf node comes later in the tree.
		/// </summary>
		public bool CanRenderAfter(Rect rect)
		{
			if (_bounds.HasValue)
			{
				return !_bounds.Value.IntersectsWith(in rect);
			}
			return false;
		}
	}

	/// <summary>
	/// Returns the bounding rectangle of this leaf node given the specified render settings.
	/// Returns null if there are no computable bounds and it should be assumed that this
	/// leaf node renders to the entire screen.
	/// </summary>
	protected override Rect? GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings)
	{
		return null;
	}

	/// <summary>
	/// Creates and returns a new render batch containing just this leaf node and using
	/// the specified render settings.
	/// </summary>
	/// <param name="preComputedBounds">The bounds of this leaf node, pre-computed so that they do not have to be computed again.</param>
	protected override IRenderBatch CreateRenderBatch(GraphicsManager gfx, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds)
	{
		return new RenderBatch(this, renderSettings, preComputedBounds);
	}
}
