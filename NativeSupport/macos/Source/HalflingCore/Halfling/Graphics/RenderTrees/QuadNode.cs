using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Graphics.RenderTrees;

/// <summary>
/// A render tree node that renders a single quad to the screen,
/// possibly batched with other QuadNodes that share the same material properties.
/// </summary>
public class QuadNode : BaseRenderTreeLeafNode<QuadNode>, IMaterial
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
		public RenderBatch(GraphicsManager gfx, QuadNode firstNode, RenderTreeRoot.InternalRenderSettings renderSettings, Rect? preComputedBounds)
		{
			_quads = new GraphicsList<Quad>(gfx, PerformanceMode.Static);
			_mat = new Material(firstNode._mat);
			Quad quad = firstNode._quad;
			RenderBatchUtil.TransformQuad(ref quad, ref renderSettings);
			_quads.Add(quad);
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
			if (leafNode is QuadNode qn && qn._mat.Equals(_mat) && RenderBatchUtil.AreClippersCompatible(_clipper, preComputedBounds, renderSettings.Clipper))
			{
				Quad quad = qn._quad;
				RenderBatchUtil.TransformQuad(ref quad, ref renderSettings);
				_quads.Add(quad);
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

	private Quad _quad;

	private readonly Material _mat = new Material(null, Color.White);

	/// <summary>
	/// Gets or sets the quad to be rendered to the screen.
	/// </summary>
	public Quad Quad
	{
		get
		{
			return _quad;
		}
		set
		{
			if (value != _quad)
			{
				_quad = value;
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
	/// Creates a new QuadNode with default material values.
	/// </summary>
	public QuadNode()
	{
	}

	/// <summary>
	/// Creates a new QuadNode with the specified initial quad and material values.
	/// </summary>
	public QuadNode(Quad quad, IMaterial material)
	{
		Quad = quad;
		SetTo(material);
	}

	/// <summary>
	/// Sets the properties of this QuadNode to match those of the specified material.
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
	/// Returns a reference to the Quad that will be rendered by this QuadNode.
	/// </summary>
	public ref Quad GetQuadRef()
	{
		return ref _quad;
	}

	/// <summary>
	/// Should be called after the Quad returned by GetQuadRef() is modified.
	/// </summary>
	public void QuadRefModified()
	{
		InvokeBatchingInvalidated();
	}

	/// <summary>
	/// Returns a new clone of this QuadNode.
	/// </summary>
	public override QuadNode Clone()
	{
		return new QuadNode(_quad, _mat);
	}

	/// <summary>
	/// Renders this node dynamically without any batching.
	/// </summary>
	protected override void DrawDynamic(GraphicsManager gfx, Color vertexColorScale)
	{
		gfx.SetToMaterial(_mat);
		Quad quad = _quad;
		quad.V1.Color *= vertexColorScale;
		quad.V2.Color *= vertexColorScale;
		quad.V3.Color *= vertexColorScale;
		quad.V4.Color *= vertexColorScale;
		gfx.Draw(in quad);
	}

	/// <summary>
	/// Returns the bounding rectangle of this leaf node given the specified render settings.
	/// Returns null if there are no computable bounds and it should be assumed that this
	/// leaf node renders to the entire screen.
	/// </summary>
	protected override Rect? GetBounds(RenderTreeRoot.InternalRenderSettings renderSettings)
	{
		Vector3 v1 = renderSettings.Transform.TransformPoint(in _quad.V1.Location);
		Vector3 v2 = renderSettings.Transform.TransformPoint(in _quad.V2.Location);
		Vector3 v3 = renderSettings.Transform.TransformPoint(in _quad.V3.Location);
		Vector3 v4 = renderSettings.Transform.TransformPoint(in _quad.V4.Location);
		return Rect.BoundPoints((Vector2)v1, (Vector2)v2, (Vector2)v3, (Vector2)v4);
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
