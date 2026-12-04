using System;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// A convenient base class for implementing the IRenderTreeNode interface.
/// </summary>
public abstract class BaseRenderTreeLeafNode<TSelf> : IRenderTreeLeafNode, IRenderTreeNode, ICloneable<IRenderTreeNode>, ICloneable where TSelf : BaseRenderTreeLeafNode<TSelf>
{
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
			if (value != field)
			{
				field = value;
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
	/// Invoked when some change to this node or its sub-tree has invalidated batching.
	/// </summary>
	public event Action? BatchingInvalidated;

	/// <summary>
	/// Returns a deep clone of this node.
	/// </summary>
	public abstract TSelf Clone();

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
	/// Renders this node dynamically without any batching.
	/// </summary>
	void IRenderTreeLeafNode.DrawDynamic(GraphicsManager gfx, Color vertexColorScale)
	{
		DrawDynamic(gfx, vertexColorScale);
	}

	/// <summary>
	/// Returns the bounding rectangle of this leaf node given the specified render settings.
	/// Returns null if there are no computable bounds and it should be assumed that this
	/// leaf node renders to the entire screen.
	/// </summary>
	Rect? IRenderTreeLeafNode.GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings)
	{
		return GetBounds(renderSettings);
	}

	/// <summary>
	/// Creates and returns a new render batch containing just this leaf node and using
	/// the specified render settings.
	/// </summary>
	/// <param name="preComputedBounds">The bounds of this leaf node, pre-computed so that they do not have to be computed again.</param>
	IRenderBatch IRenderTreeLeafNode.CreateRenderBatch(GraphicsManager gfx, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds)
	{
		return CreateRenderBatch(gfx, renderSettings, preComputedBounds);
	}

	/// <summary>
	/// Renders this node dynamically without any batching.
	/// </summary>
	protected abstract void DrawDynamic(GraphicsManager gfx, Color vertexColorScale);

	/// <summary>
	/// Returns the bounding rectangle of this leaf node given the specified render settings.
	/// Returns null if there are no computable bounds and it should be assumed that this
	/// leaf node renders to the entire screen.
	/// </summary>
	protected abstract Rect? GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings);

	/// <summary>
	/// Creates and returns a new render batch containing just this leaf node and using
	/// the specified render settings.
	/// </summary>
	/// <param name="preComputedBounds">The bounds of this leaf node, pre-computed so that they do not have to be computed again.</param>
	protected abstract IRenderBatch CreateRenderBatch(GraphicsManager gfx, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds);

	/// <summary>
	/// Invokes the BatchingInvalidated event.
	/// </summary>
	protected void InvokeBatchingInvalidated()
	{
		BatchingInvalidated?.Invoke();
	}
}
