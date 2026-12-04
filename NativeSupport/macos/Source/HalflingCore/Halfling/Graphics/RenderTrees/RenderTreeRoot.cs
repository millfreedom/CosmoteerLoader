using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// Manages the rendering and batching of a tree of render nodes.
/// </summary>
public class RenderTreeRoot : InternalNode, IDisposable
{
	/// <summary>
	/// Manages the static batching of a sub-tree of nodes.
	/// </summary>
	private class StaticSubTree : IDisposable
	{
		private readonly RenderTreeRoot _rtr;

		private readonly IRenderTreeInternalNode _subTreeRoot;

		private readonly List<IRenderBatch> _batches = new List<IRenderBatch>();

		private bool _isDirty = true;

		private InternalRenderSettings _prevRenderSettings;

		/// <summary>
		/// A number that can be used to mark sub-trees as rendered for the purposes of cleaning up those that are not rendered.
		/// </summary>
		public int MarkNumber { get; set; }

		/// <summary>
		/// Creates a new StaticSubTree that statically batches the sub-tree with the specified root node.
		/// </summary>
		public StaticSubTree(RenderTreeRoot rtr, IRenderTreeInternalNode subTreeRoot)
		{
			_rtr = rtr;
			_subTreeRoot = subTreeRoot;
			_subTreeRoot.BatchingInvalidated += Invalidate;
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this StaticSubTree.
		/// </summary>
		public void Dispose()
		{
			Invalidate();
			_subTreeRoot.BatchingInvalidated -= Invalidate;
		}

		/// <summary>
		/// Renders this sub-tree with the specified render settings.
		/// </summary>
		public void Draw(GraphicsManager gfx, InternalRenderSettings renderSettings)
		{
			if (!renderSettings.Equals(_prevRenderSettings))
			{
				_prevRenderSettings = renderSettings;
				Invalidate();
			}
			if (_isDirty)
			{
				CreateBatches(gfx, _subTreeRoot, ref renderSettings);
				_isDirty = false;
			}
			int count = _batches.Count;
			for (int i = 0; i < count; i++)
			{
				_batches[i].Draw(gfx);
			}
		}

		/// <summary>
		/// Creates the static batches for the specified node and its sub-tree.
		/// </summary>
		private void CreateBatches(GraphicsManager gfx, IRenderTreeNode node, ref InternalRenderSettings curRenderSettings)
		{
			if (!node.IsEnabled)
			{
				return;
			}
			if (node is IRenderTreeInternalNode internalNode)
			{
				if (internalNode.PerformanceMode == RenderPerformanceMode.Dynamic)
				{
					DynamicSubTreeBatch batch = new DynamicSubTreeBatch(_rtr, internalNode, curRenderSettings);
					_batches.Add(batch);
					return;
				}
				List<IRenderTreeNode> children = internalNode.GetChildren();
				int count = children.Count;
				if (count > 0)
				{
					InternalRenderSettings oldSettings = curRenderSettings;
					internalNode.GetRenderSettings(out var newSettings);
					PushRenderSettings(ref newSettings, ref curRenderSettings);
					for (int i = 0; i < count; i++)
					{
						CreateBatches(gfx, children[i], ref curRenderSettings);
					}
					curRenderSettings = oldSettings;
				}
			}
			else
			{
				IRenderTreeLeafNode leafNode = (IRenderTreeLeafNode)node;
				Rect? bounds = leafNode.GetBounds(curRenderSettings);
				if (!TryAddToExistingBatch(leafNode, ref curRenderSettings, bounds))
				{
					IRenderBatch batch2 = leafNode.CreateRenderBatch(gfx, curRenderSettings, bounds);
					_batches.Add(batch2);
				}
			}
		}

		/// <summary>
		/// Attempts to add the specified leaf node to an existing batch, returning whether it was successfully added
		/// to one or not.
		/// </summary>
		private bool TryAddToExistingBatch(IRenderTreeLeafNode leafNode, ref InternalRenderSettings curRenderSettings, Rect? preComputedBounds)
		{
			int batchCount = _batches.Count;
			if (batchCount >= 1)
			{
				for (int i = batchCount - 1; i >= 0; i--)
				{
					IRenderBatch batch = _batches[i];
					if (batch.TryAddToBatch(leafNode, curRenderSettings, preComputedBounds))
					{
						return true;
					}
					if (!preComputedBounds.HasValue || !batch.CanRenderAfter(preComputedBounds.Value))
					{
						return false;
					}
				}
			}
			return false;
		}

		/// <summary>
		/// Invalidates the current batching, forcing it to be re-computed.
		/// </summary>
		private void Invalidate()
		{
			int count = _batches.Count;
			for (int i = 0; i < count; i++)
			{
				_batches[i].Dispose();
			}
			_batches.Clear();
			_isDirty = true;
		}
	}

	/// <summary>
	/// A render batch that simply renders a sub-tree dynamically.
	/// </summary>
	private class DynamicSubTreeBatch : IRenderBatch, IDisposable
	{
		private readonly RenderTreeRoot _rtr;

		private readonly IRenderTreeInternalNode _subTreeRoot;

		private InternalRenderSettings _curRenderSettings;

		/// <summary>
		/// Creates a new DynamicSubTreeBatch that renders the specified sub-tree dynamically.
		/// </summary>
		public DynamicSubTreeBatch(RenderTreeRoot rtr, IRenderTreeInternalNode subTreeRoot, InternalRenderSettings curRenderSettings)
		{
			_rtr = rtr;
			_subTreeRoot = subTreeRoot;
			_curRenderSettings = curRenderSettings;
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
			bool renderSettingsDirty = true;
			_rtr.DrawNode(gfx, _subTreeRoot, ref _curRenderSettings, ref renderSettingsDirty);
		}

		/// <summary>
		/// Attempts to add the specified leaf node to this batch,
		/// returning true if it was successfully added. This method
		/// will only succeed if this batch knows how to add the specified
		/// leaf node and the render settings are compatible with this batch.
		/// </summary>
		/// <param name="preComputedBounds">The bounds of the leaf node, pre-computed so that they do not have to be computed again.</param>
		public bool TryAddToBatch(IRenderTreeLeafNode leafNode, InternalRenderSettings renderSettings, Rect? preComputedBounds)
		{
			return false;
		}

		/// <summary>
		/// Returns whether this batch can be rendered after a leaf node with the specified bounding rect,
		/// even if the actual leaf node comes later in the tree.
		/// </summary>
		public bool CanRenderAfter(Rect rect)
		{
			return false;
		}
	}

	/// <summary>
	/// Contains render settings that are returned by an IRenderTreeInternalNode.
	/// </summary>
	public struct InternalRenderSettings : IEquatable<InternalRenderSettings>
	{
		public Rect? Clipper;

		public Matrix Transform;

		public Color ColorScale;

		/// <summary>
		/// Returns whether this InternalRenderSettings object is equal to the specified other InternalRenderSettings object.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly bool Equals(InternalRenderSettings other)
		{
			if (Clipper.Equals(other.Clipper) && Transform.Equals(in other.Transform))
			{
				return ColorScale.Equals(in other.ColorScale);
			}
			return false;
		}

		/// <summary>
		/// Returns whether this InternalRenderSettings object is equal to the specified object.
		/// </summary>
		public override readonly bool Equals(object? obj)
		{
			if (obj is InternalRenderSettings settings)
			{
				return Equals(settings);
			}
			return false;
		}

		/// <summary>
		/// Returns the hash code for this InternalRenderSettings object.
		/// </summary>
		public override readonly int GetHashCode()
		{
			int hash = 17;
			hash = hash * 23 + Clipper.GetHashCode();
			hash = hash * 23 + Transform.GetHashCode();
			return hash * 23 + ColorScale.GetHashCode();
		}

		/// <summary>
		/// Applies these render settings to the specified GraphicsManager.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public readonly void ApplyTo(GraphicsManager gfx)
		{
			Rect? clipper = Clipper;
			if (clipper.HasValue)
			{
				Rect c = clipper.GetValueOrDefault();
				int l = (int)Mathx.Floor(c.Left);
				int t = (int)Mathx.Floor(c.Top);
				int r = (int)Mathx.Ceiling(c.Right);
				int b = (int)Mathx.Ceiling(c.Bottom);
				gfx.Clipper = IntRect.FromEdges(l, t, r, b);
			}
			else
			{
				gfx.Clipper = null;
			}
			gfx.Transform = gfx.BaseTransform * Transform;
		}

		/// <summary>
		/// Returns whether the specified InternalRenderSettings objects are equal.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator ==(InternalRenderSettings left, InternalRenderSettings right)
		{
			return left.Equals(right);
		}

		/// <summary>
		/// Returns whether the specified InternalRenderSettings objects are not equal.
		/// </summary>
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static bool operator !=(InternalRenderSettings left, InternalRenderSettings right)
		{
			return !left.Equals(right);
		}
	}

	private readonly Dictionary<IRenderTreeInternalNode, StaticSubTree> _staticSubTrees = new Dictionary<IRenderTreeInternalNode, StaticSubTree>();

	private int _curMarkNum = int.MinValue;

	private bool _disposed;

	/// <summary>
	/// Releases the unmanaged resources allocated by this RenderTreeRoot.
	/// </summary>
	public void Dispose()
	{
		foreach (StaticSubTree sst in _staticSubTrees.Values)
		{
			sst.Dispose();
		}
		_disposed = true;
	}

	/// <summary>
	/// Draws the entire render tree to the screen.
	/// </summary>
	public void Draw(GraphicsManager gfx)
	{
		if (gfx == null)
		{
			throw new ArgumentNullException("gfx");
		}
		using (gfx.PushTransform())
		{
			using (gfx.PushClipper())
			{
				InternalRenderSettings internalRenderSettings = default;
				IntRect? clipper = gfx.Clipper;
				internalRenderSettings.Clipper = (clipper.HasValue ? new Rect?(clipper.GetValueOrDefault()) : ((Rect?)null));
				internalRenderSettings.Transform = Matrix.Identity;
				internalRenderSettings.ColorScale = Color.White;
				InternalRenderSettings curRenderSettings = internalRenderSettings;
				bool renderSettingsDirty = false;
				DrawNode(gfx, this, ref curRenderSettings, ref renderSettingsDirty);
			}
		}
		List<IRenderTreeInternalNode> toRemove = null;
		foreach (var (internalNode, sst) in _staticSubTrees)
		{
			if (sst.MarkNumber != _curMarkNum)
			{
				if (toRemove == null)
				{
					toRemove = new List<IRenderTreeInternalNode>();
				}
				toRemove.Add(internalNode);
			}
		}
		if (toRemove != null)
		{
			foreach (IRenderTreeInternalNode internalNode2 in toRemove)
			{
				DestroyStaticSubTree(internalNode2);
			}
		}
		_curMarkNum++;
	}

	/// <summary>
	/// Draws the specified node and all child nodes.
	/// </summary>
	private void DrawNode(GraphicsManager gfx, IRenderTreeNode node, ref InternalRenderSettings curRenderSettings, ref bool renderSettingsDirty)
	{
		if (!node.IsEnabled)
		{
			return;
		}
		if (node is IRenderTreeInternalNode internalNode)
		{
			if (internalNode.PerformanceMode == RenderPerformanceMode.Static)
			{
				if (!_staticSubTrees.TryGetValue(internalNode, out StaticSubTree sst))
				{
					sst = CreateStaticSubTree(internalNode);
				}
				sst.Draw(gfx, curRenderSettings);
				sst.MarkNumber = _curMarkNum;
				renderSettingsDirty = true;
				return;
			}
			List<IRenderTreeNode> children = internalNode.GetChildren();
			int count = children.Count;
			if (count > 0)
			{
				InternalRenderSettings oldSettings = curRenderSettings;
				internalNode.GetRenderSettings(out var newSettings);
				PushRenderSettings(ref newSettings, ref curRenderSettings);
				renderSettingsDirty = true;
				for (int i = 0; i < count; i++)
				{
					DrawNode(gfx, children[i], ref curRenderSettings, ref renderSettingsDirty);
				}
				curRenderSettings = oldSettings;
				renderSettingsDirty = true;
			}
		}
		else
		{
			IRenderTreeLeafNode leafNode = (IRenderTreeLeafNode)node;
			if (renderSettingsDirty)
			{
				curRenderSettings.ApplyTo(gfx);
				renderSettingsDirty = false;
			}
			leafNode.DrawDynamic(gfx, curRenderSettings.ColorScale);
		}
	}

	/// <summary>
	/// Creates a new StaticSubTree for the sub-tree with the specified root node.
	/// </summary>
	private StaticSubTree CreateStaticSubTree(IRenderTreeInternalNode subTreeRoot)
	{
		StaticSubTree sst = new StaticSubTree(this, subTreeRoot);
		_staticSubTrees.Add(subTreeRoot, sst);
		return sst;
	}

	/// <summary>
	/// Destroys the StaticSubTree associated with the sub-tree of the specified root node.
	/// </summary>
	private void DestroyStaticSubTree(IRenderTreeInternalNode subTreeRoot)
	{
		StaticSubTree sst = _staticSubTrees[subTreeRoot];
		_staticSubTrees.Remove(subTreeRoot);
		sst.Dispose();
	}

	/// <summary>
	/// Pushes the specified render settings onto the specified render settings.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	private static void PushRenderSettings(ref InternalRenderSettings newSettings, ref InternalRenderSettings ontoSettings)
	{
		ref Matrix transform = ref ontoSettings.Transform;
		transform *= newSettings.Transform;
		if (newSettings.Clipper.HasValue)
		{
			Rect transformedClipper = ontoSettings.Transform.TransformRect(newSettings.Clipper.Value);
			if (ontoSettings.Clipper.HasValue)
			{
				ontoSettings.Clipper = ontoSettings.Clipper.Value.FindIntersection(in transformedClipper).GetValueOrDefault(Rect.Zero);
			}
			else
			{
				ontoSettings.Clipper = transformedClipper;
			}
		}
		ontoSettings.ColorScale *= newSettings.ColorScale;
	}
}
