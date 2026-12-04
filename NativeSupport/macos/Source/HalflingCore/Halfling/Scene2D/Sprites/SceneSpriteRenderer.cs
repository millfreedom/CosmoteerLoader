using System;
using System.Collections.Generic;
using Halfling.Geometry;
using Halfling.Graphics;

namespace Halfling.Scene2D.Sprites;

/// <summary>
/// The base class for scene components that render sprites.
/// </summary>
public abstract class SceneSpriteRenderer<T> : SceneComponent, IMaterial where T : unmanaged
{
	protected T _quad;

	/// <summary>
	/// Gets or sets the Shader property value.
	/// </summary>
	public Shader? Shader { get; set; }

	/// <summary>
	/// Gets or sets a collection of constant values for the Shader.
	/// This collection may be null if there is no Shader or there are no constants set.
	/// </summary>
	public ShaderConstantCollection? ShaderConstants { get; set; }

	/// <summary>
	/// Gets or sets the Texture property value.
	/// </summary>
	public Texture? Texture { get; set; }

	/// <summary>
	/// Gets or sets the Color property value.
	/// </summary>
	public Color Color { get; set; }

	/// <summary>
	/// Gets or sets the TargetBlendMode property value.
	/// </summary>
	public TargetBlendMode TargetBlendMode { get; set; } = TargetBlendMode.AlphaBlend;

	/// <summary>
	/// Gets or sets the size of the sprite.
	/// </summary>
	public Vector2 Size
	{
		get;
		set
		{
			if (!value.Equals(in field))
			{
				field = value;
				if (Node != null)
				{
					OnPointsChanged(null, null);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the vertex color of the sprite.
	/// </summary>
	public abstract Color VertexColor { get; set; }

	/// <summary>
	/// Gets or sets the UV coordinates on Texture of the sprite.
	/// </summary>
	public abstract Rect UVRect { get; set; }

	/// <summary>
	/// Gets or sets the ordered bucket in which the sprite is rendered.
	/// </summary>
	public new int RenderBucket
	{
		get
		{
			return base.RenderBucket;
		}
		set
		{
			base.RenderBucket = value;
		}
	}

	/// <summary>
	/// Gets or sets the layer used to determine whether the sprite is rendered.
	/// </summary>
	public new int RenderLayer
	{
		get
		{
			return base.RenderLayer;
		}
		set
		{
			base.RenderLayer = value;
		}
	}

	/// <summary>
	/// Sets the properties of this sprite component to match those of the specified material.
	/// </summary>
	public void CopyFrom(IMaterial? material)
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
	/// Sets the properties of this sprite component to match those of the specified sprite.
	/// </summary>
	public void CopyFrom(ISprite? sprite)
	{
		CopyFrom((IMaterial?)sprite);
		if (sprite != null)
		{
			VertexColor = sprite.VertexColor;
			Size = sprite.Size;
			UVRect = sprite.UVRect;
		}
		else
		{
			VertexColor = Color.Zero;
			Size = Vector2.Zero;
			UVRect = Rect.Zero;
		}
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		App.Graphics.SetToMaterial(this);
		App.Graphics.Draw(in _quad);
	}

	/// <summary>
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentActivated()
	{
		Node.WorldTransformChanged += OnPointsChanged;
		OnPointsChanged(null, null);
	}

	/// <summary>
	/// Called when this SceneComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDeactivated()
	{
		Node.WorldTransformChanged -= OnPointsChanged;
	}

	/// <summary>
	/// Called when the position of the four quad points has changed.
	/// </summary>
	private void OnPointsChanged(object? sender, EventArgs? e)
	{
		SetNeedsReBound();
	}

	/// <summary>
	/// Returns the world-relative bounding rect containing the renderable portions of this node.
	/// </summary>
	protected sealed override Rect? GetRenderBounds(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		Vector2 size = Size;
		float halfWidth = size.X / 2f;
		float halfHeight = size.Y / 2f;
		Matrix m = Node.WorldTransform;
		Vector2 p1 = m.TransformPoint(new Vector2(0f - halfWidth, 0f - halfHeight));
		Vector2 p2 = m.TransformPoint(new Vector2(halfWidth, 0f - halfHeight));
		Vector2 p3 = m.TransformPoint(new Vector2(0f - halfWidth, halfHeight));
		Vector2 p4 = m.TransformPoint(new Vector2(halfWidth, halfHeight));
		SetQuadVertices(in p1, in p2, in p3, in p4);
		return Rect.BoundPoints(in p1, in p2, in p3, in p4);
	}

	/// <summary>
	/// Sets the vertices of the quad to the four specified points.
	/// </summary>
	protected abstract void SetQuadVertices(in Vector2 p1, in Vector2 p2, in Vector2 p3, in Vector2 p4);
}
/// <summary>
/// A renderable component that displays a single Sprite quad.
/// </summary>
public class SceneSpriteRenderer : SceneSpriteRenderer<Quad>, ISprite, IMaterial
{
	/// <summary>
	/// Gets or sets the vertex color of the sprite.
	/// </summary>
	public override Color VertexColor
	{
		get
		{
			return _quad.V1.Color;
		}
		set
		{
			_quad.SetColor(value);
		}
	}

	/// <summary>
	/// Gets or sets the UV coordinates on Texture of the sprite.
	/// </summary>
	public override Rect UVRect
	{
		get
		{
			Vector2 tl = _quad.V1.TextureUV;
			Vector2 br = _quad.V4.TextureUV;
			return Rect.FromEdges(tl.X, tl.Y, br.X, br.Y);
		}
		set
		{
			_quad.SetUVs(value);
		}
	}

	/// <summary>
	/// Creates a new sprite component.
	/// </summary>
	public SceneSpriteRenderer()
	{
	}

	/// <summary>
	/// Creates a new sprite component initialized to the specified sprite object.
	/// </summary>
	public SceneSpriteRenderer(ISprite sprite)
	{
		CopyFrom(sprite);
	}

	/// <summary>
	/// Sets the vertices of the quad to the four specified points.
	/// </summary>
	protected sealed override void SetQuadVertices(in Vector2 p1, in Vector2 p2, in Vector2 p3, in Vector2 p4)
	{
		_quad.V1.Location = p1;
		_quad.V2.Location = p2;
		_quad.V3.Location = p3;
		_quad.V4.Location = p4;
	}

	/// <summary>
	/// Called by SceneComponent.Clone to create a new component that is a copy of the current instance.
	/// SceneComponent.Clone will perform any remaining data-copying tasks on the newly-created component.
	/// </summary>
	/// <param name="clones">A dictionary containing all existing clones. This object will check to see if it exists in the dictionary before returning a newly-created clone.</param>
	protected override SceneComponent GetClone(IDictionary<object, object> clones)
	{
		return new SceneSpriteRenderer(this);
	}
}
