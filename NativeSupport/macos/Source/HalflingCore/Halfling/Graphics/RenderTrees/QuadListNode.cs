using System;
using System.Collections;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// A render tree node that renders a list of quads to the screen using a single material,
/// possibly batched with other QuadListNodes that share the same material.
/// All quads in this node are guaranteed to be drawn with a single draw call.
/// For performance reasons, it is best if the quads are reasonably tightly packed in their total rectangular area.
/// </summary>
public class QuadListNode : BaseRenderTreeLeafNode<QuadListNode>, IMaterial, IList<Quad>, ICollection<Quad>, IEnumerable<Quad>, IEnumerable
{
	/// <summary>
	/// Batches together a number of quads to be rendered in one draw call.
	/// </summary>
	private class RenderBatch : IRenderBatch, IDisposable
	{
		private readonly Material _mat;

		private readonly GraphicsList<Quad> _quads;

		private readonly List<Rect> _bounds = new List<Rect>();

		private readonly Rect? _clipper;

		/// <summary>
		/// Creates a new RenderBatch.
		/// </summary>
		public RenderBatch(GraphicsManager gfx, QuadListNode firstNode, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds)
		{
			_quads = new GraphicsList<Quad>(gfx, PerformanceMode.Static);
			_mat = new Material(firstNode._mat);
			int count = firstNode._quads.Count;
			for (int i = 0; i < count; i++)
			{
				Quad quad = firstNode._quads[i];
				RenderBatchUtil.TransformQuad(ref quad, ref renderSettings);
				_quads.Add(quad);
			}
			_bounds.Add(preComputedBounds.Value);
			_clipper = (RenderBatchUtil.NeedsClip(preComputedBounds, renderSettings.Clipper) ? renderSettings.Clipper : ((Rect?)null));
		}

		/// <summary>
		/// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
		/// </summary>
		public void Dispose()
		{
			_quads.Dispose();
		}

		/// <summary>
		/// Draws this render batch to the specified GraphicsManager.
		/// </summary>
		public void Draw(GraphicsManager gfx)
		{
			gfx.Transform = gfx.BaseTransform;
			Rect? clipper = _clipper;
			gfx.Clipper = (clipper.HasValue ? new IntRect?((IntRect)ILSpyHelper_AsRefReadOnly(clipper.GetValueOrDefault())) : ((IntRect?)null));
			gfx.SetToMaterial(_mat);
			_quads.Draw(gfx);
			static ref readonly T ILSpyHelper_AsRefReadOnly<T>(in T temp)
			{
				//ILSpy generated this function to help ensure overload resolution can pick the overload using 'in'
				return ref temp;
			}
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
			if (leafNode is QuadListNode qln && qln._mat.Equals(_mat) && RenderBatchUtil.AreClippersCompatible(_clipper, preComputedBounds, renderSettings.Clipper))
			{
				int count = qln._quads.Count;
				for (int i = 0; i < count; i++)
				{
					Quad quad = qln._quads[i];
					RenderBatchUtil.TransformQuad(ref quad, ref renderSettings);
					_quads.Add(quad);
				}
				_bounds.Add(preComputedBounds.Value);
				return true;
			}
			return false;
		}

		/// <summary>
		/// Returns whether this batch can be rendered after a leaf node with the specified bounding rect,
		/// even if the actual leaf node comes later in the tree.
		/// </summary>
		public bool CanRenderAfter(Rect rect)
		{
			int count = _bounds.Count;
			for (int i = 0; i < count; i++)
			{
				if (_bounds[i].IntersectsWith(in rect))
				{
					return false;
				}
			}
			return true;
		}
	}

	private readonly List<Quad> _quads = new List<Quad>();

	private readonly Material _mat = new Material(null, Color.White);

	/// <summary>
	/// Gets the number of Quads in this QuadListNode.
	/// </summary>
	public int Count => _quads.Count;

	/// <summary>
	/// Returns whether this QuadListNode is read-only. (always false)
	/// </summary>
	bool ICollection<Quad>.IsReadOnly => false;

	/// <summary>
	/// Gets or sets the Quad at the specified index.
	/// </summary>
	public Quad this[int index]
	{
		get
		{
			return _quads[index];
		}
		set
		{
			if (value != _quads[index])
			{
				_quads[index] = value;
				InvokeBatchingInvalidated();
			}
		}
	}

	/// <summary>
	/// Gets or sets the Shader property value.
	/// </summary>
	public Shader? Shader
	{
		get
		{
			return _mat.Shader;
		}
		set
		{
			if (value != _mat.Shader)
			{
				_mat.Shader = value;
				InvokeBatchingInvalidated();
			}
		}
	}

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// </summary>
	public ShaderConstantCollection? ShaderConstants
	{
		get
		{
			return _mat.ShaderConstants;
		}
		set
		{
			if (value != _mat.ShaderConstants)
			{
				if (_mat.ShaderConstants != null)
				{
					_mat.ShaderConstants.ConstantAdded -= OnShaderConstantsChanged;
					_mat.ShaderConstants.ConstantRemoved -= OnShaderConstantsChanged;
					_mat.ShaderConstants.ConstantModified -= OnShaderConstantsChanged;
				}
				_mat.ShaderConstants = value;
				if (_mat.ShaderConstants != null)
				{
					_mat.ShaderConstants.ConstantAdded += OnShaderConstantsChanged;
					_mat.ShaderConstants.ConstantRemoved += OnShaderConstantsChanged;
					_mat.ShaderConstants.ConstantModified += OnShaderConstantsChanged;
				}
				OnShaderConstantsChanged(null, null);
			}
		}
	}

	/// <summary>
	/// Gets or sets the Texture property value.
	/// </summary>
	public Texture? Texture
	{
		get
		{
			return _mat.Texture;
		}
		set
		{
			if (value != _mat.Texture)
			{
				_mat.Texture = value;
				InvokeBatchingInvalidated();
			}
		}
	}

	/// <summary>
	/// Gets or sets the Color property value.
	/// </summary>
	public Color Color
	{
		get
		{
			return _mat.Color;
		}
		set
		{
			if (!value.Equals(_mat.Color))
			{
				_mat.Color = value;
				InvokeBatchingInvalidated();
			}
		}
	}

	/// <summary>
	/// Gets or sets the TargetBlendMode property value.
	/// </summary>
	public TargetBlendMode TargetBlendMode
	{
		get
		{
			return _mat.TargetBlendMode;
		}
		set
		{
			if (value != _mat.TargetBlendMode)
			{
				_mat.TargetBlendMode = value;
				InvokeBatchingInvalidated();
			}
		}
	}

	/// <summary>
	/// Creates a new empty QuadListNode with default material values.
	/// </summary>
	public QuadListNode()
	{
	}

	/// <summary>
	/// Creates a new QuadListNode with the specified initial collection of Quads and default material values.
	/// </summary>
	public QuadListNode(IEnumerable<Quad> quads)
	{
		AddRange(quads);
	}

	/// <summary>
	/// Creates a new empty QuadListNode with the specified initial material values.
	/// </summary>
	public QuadListNode(IMaterial? material)
	{
		SetTo(material);
	}

	/// <summary>
	/// Creates a new empty QuadListNode with the specified initial collection of Quads and material values.
	/// </summary>
	public QuadListNode(IEnumerable<Quad> quads, IMaterial? material)
	{
		SetTo(material);
		AddRange(quads);
	}

	/// <summary>
	/// Sets the properties of this QuadListNode to match those of the specified material.
	/// </summary>
	public void SetTo(IMaterial? material)
	{
		if (material != null)
		{
			Shader = material.Shader;
			ShaderConstants?.Clear();
			ShaderConstantCollection shaderConstants = material.ShaderConstants;
			if (shaderConstants != null && shaderConstants.Count > 0)
			{
				if (ShaderConstants == null)
				{
					shaderConstants = (ShaderConstants = new ShaderConstantCollection());
				}
				ShaderConstants.AddRange(material.ShaderConstants);
			}
			Texture = material.Texture;
			Color = material.Color;
			TargetBlendMode = material.TargetBlendMode;
		}
		else
		{
			Shader = null;
			ShaderConstants?.Clear();
			Texture = null;
			Color = Color.White;
			TargetBlendMode = TargetBlendMode.AlphaBlend;
		}
	}

	/// <summary>
	/// Adds the specified Quad to this QuadListNode.
	/// </summary>
	public void Add(Quad quad)
	{
		_quads.Add(quad);
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Adds the specified collection of Quads to this QuadListNode.
	/// </summary>
	public void AddRange(IEnumerable<Quad> quads)
	{
		_quads.AddRange(quads);
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Inserts the specified Quad into the specified index of this QuadListNode.
	/// </summary>
	public void Insert(int index, Quad quad)
	{
		_quads.Insert(index, quad);
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Removes the Quad at the specifid index.
	/// </summary>
	public void RemoveAt(int index)
	{
		_quads.RemoveAt(index);
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Removes the first occurrence specified Quad from this QuadListNode.
	/// </summary>
	public bool Remove(Quad quad)
	{
		if (_quads.Remove(quad))
		{
			InvokeBatchingInvalidated();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all Quads from this QuadListNode.
	/// </summary>
	public void Clear()
	{
		_quads.Clear();
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Returns the index of the specified Quad, or -1 if the specified Quad is not in this QuadListNode.
	/// </summary>
	public int IndexOf(Quad quad)
	{
		return _quads.IndexOf(quad);
	}

	/// <summary>
	/// Returns whether this QuadListNode contains the specified Quad.
	/// </summary>
	public bool Contains(Quad quad)
	{
		return _quads.Contains(quad);
	}

	/// <summary>
	/// Returns an enumerator that iterates through the quads in this QuadListNode.
	/// </summary>
	public IEnumerator<Quad> GetEnumerator()
	{
		return _quads.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the quads in this QuadListNode.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Copies the Quads in this QuadListNode to the specified array.
	/// </summary>
	public void CopyTo(Quad[] array, int arrayIndex)
	{
		_quads.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Returns a new clone of this QuadListNode.
	/// </summary>
	public override QuadListNode Clone()
	{
		return new QuadListNode(_quads, this);
	}

	/// <summary>
	/// Renders this node dynamically without any batching.
	/// </summary>
	protected override void DrawDynamic(GraphicsManager gfx, Color vertexColorScale)
	{
		gfx.SetToMaterial(_mat);
		int count = _quads.Count;
		for (int i = 0; i < count; i++)
		{
			Quad quad = _quads[i];
			quad.V1.Color *= vertexColorScale;
			quad.V2.Color *= vertexColorScale;
			quad.V3.Color *= vertexColorScale;
			quad.V4.Color *= vertexColorScale;
			gfx.Draw(in quad);
		}
	}

	/// <summary>
	/// Returns the bounding rectangle of this leaf node given the specified render settings.
	/// Returns null if there are no computable bounds and it should be assumed that this
	/// leaf node renders to the entire screen.
	/// </summary>
	protected override Rect? GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings)
	{
		Rect? bounds = null;
		int count = _quads.Count;
		for (int i = 0; i < count; i++)
		{
			Quad quad = _quads[i];
			Vector3 v1 = renderSettings.Transform.TransformPoint(in quad.V1.Location);
			Vector3 v2 = renderSettings.Transform.TransformPoint(in quad.V2.Location);
			Vector3 v3 = renderSettings.Transform.TransformPoint(in quad.V3.Location);
			Vector3 v4 = renderSettings.Transform.TransformPoint(in quad.V4.Location);
			Rect quadBounds = Rect.BoundPoints((Vector2)v1, (Vector2)v2, (Vector2)v3, (Vector2)v4);
			bounds = (bounds.HasValue ? Rect.BoundRects(bounds.Value, in quadBounds) : quadBounds);
		}
		return bounds ?? new Rect(float.MinValue, float.MinValue, 0f, 0f);
	}

	/// <summary>
	/// Creates and returns a new render batch containing just this leaf node and using
	/// the specified render settings.
	/// </summary>
	/// <param name="preComputedBounds">The bounds of this leaf node, pre-computed so that they do not have to be computed again.</param>
	protected override IRenderBatch CreateRenderBatch(GraphicsManager gfx, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds)
	{
		return new RenderBatch(gfx, this, renderSettings, preComputedBounds);
	}

	/// <summary>
	/// Called when a shader constant has been changed.
	/// </summary>
	private void OnShaderConstantsChanged(object? sender, ShaderConstantEventArgs? e)
	{
		InvokeBatchingInvalidated();
	}
}
