using System;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Scene2D;
using Halfling.Scene2D.Sprites;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// Extends SceneSpriteRenderer to prevent the bullet from being rendered after it has been destroyed.
/// </summary>
internal class BulletSpriteRenderer : SceneSpriteRenderer<BulletQuad>
{
	private readonly Bullet _bullet;

	/// <summary>
	/// Gets or sets a callback that is called to determine whether the sprite should be rendered.
	/// </summary>
	public Func<bool>? ShouldRender { get; set; }

	/// <summary>
	/// Gets or sets whether this component's Update method will be called by the SceneRoot.
	/// </summary>
	public new bool UpdatingEnabled
	{
		get
		{
			return base.UpdatingEnabled;
		}
		set
		{
			base.UpdatingEnabled = value;
		}
	}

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
	/// Gets or sets the Z height of the sprite. Used for lighting.
	/// </summary>
	public float ZHeight
	{
		get
		{
			return _quad.V1.Center.Z;
		}
		set
		{
			_quad.V1.Center.Z = value;
			_quad.V2.Center.Z = value;
			_quad.V3.Center.Z = value;
			_quad.V4.Center.Z = value;
		}
	}

	/// <summary>
	/// Gets or sets whether this bullet sprite is lit and thus needs to set the appropriate shader constants.
	/// </summary>
	public bool IsLit { get; set; }

	/// <summary>
	/// Gets or sets whether this bullet sprite is a light and thus needs to render to the light buffer.
	/// </summary>
	public bool IsLight { get; set; }

	/// <summary>
	/// Gets or sets whether this bullet sprite should capture the backbuffer.
	/// </summary>
	public bool CaptureBackBuffer { get; set; }

	/// <summary>
	/// Gets or sets the shader to use when rendering the sprite to the diffuse target.
	/// </summary>
	public Shader? DiffuseShader { get; set; }

	/// <summary>
	/// Gets or sets the shader to use when rendering the sprite to the normals target.
	/// </summary>
	public Shader? NormalsShader { get; set; }

	/// <summary>
	/// Creates a new sprite component initialized to the specified sprite object.
	/// </summary>
	public BulletSpriteRenderer(Bullet bullet, ISprite sprite)
		: this(bullet)
	{
		CopyFrom(sprite);
	}

	/// <summary>
	/// Creates a new sprite component.
	/// </summary>
	public BulletSpriteRenderer(Bullet bullet)
	{
		_bullet = bullet;
		UpdatingEnabled = false;
	}

	/// <summary>
	/// Draws this component onto the screen. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's BoundedRenderables or UnboundedRenderables containers.
	/// </summary>
	protected override void Draw(SceneViewport viewport, SceneCamera camera, SceneRoot root, RotRect viewRect)
	{
		if (!_bullet.ShouldRender || (ShouldRender != null && !ShouldRender()))
		{
			return;
		}
		SimRoot sim = (SimRoot)root;
		if (CaptureBackBuffer)
		{
			App.Graphics.SetTexture(ShaderConstantIDs.CapturedBackBuffer, BackBuffer.Capture(RenderBucket, sim.Rendering.IsRenderingMiniview));
		}
		if (IsLit)
		{
			Vector3 lightNormal = sim.Rendering.GetLightNormal(Node.WorldLocation, useStandardLightHeight: true);
			_quad.V1.LightNormal = lightNormal;
			_quad.V2.LightNormal = lightNormal;
			_quad.V3.LightNormal = lightNormal;
			_quad.V4.LightNormal = lightNormal;
		}
		if (IsLight && sim.Rendering.LightBuffer != null)
		{
			using (App.Graphics.PushRenderTarget(sim.Rendering.LightBuffer))
			{
				base.Draw(viewport, camera, root, viewRect);
			}
		}
		else
		{
			base.Draw(viewport, camera, root, viewRect);
		}
		if (IsLit)
		{
			if (DiffuseShader != null && sim.Rendering.DiffuseTarget != null)
			{
				_DrawToTarget(DiffuseShader, sim.Rendering.DiffuseTarget, ShaderConstantIDs.DiffuseTarget);
			}
			if (NormalsShader != null && sim.Rendering.NormalsTarget != null)
			{
				_DrawToTarget(NormalsShader, sim.Rendering.NormalsTarget, ShaderConstantIDs.NormalsTarget);
			}
		}
		void _DrawToTarget(Shader shader, RenderTarget target, ShaderConstantID scid)
		{
			RenderTarget oldRenderTarget = App.Graphics.RenderTarget;
			IntRect? oldViewport = App.Graphics.Viewport;
			StencilBufferMode oldStencil = App.Graphics.StencilBufferMode;
			App.Graphics.SetTexture(scid, null);
			App.Graphics.RenderTarget = target;
			App.Graphics.Viewport = null;
			App.Graphics.StencilBufferMode = StencilBufferMode.Disabled;
			App.Graphics.Shader = shader;
			App.Graphics.Draw(in _quad);
			App.Graphics.RenderTarget = oldRenderTarget;
			App.Graphics.Viewport = oldViewport;
			App.Graphics.StencilBufferMode = oldStencil;
			App.Graphics.SetTexture(scid, target);
		}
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
		Vector2 center = Node.WorldLocation;
		_quad.V1.Center.XY = center;
		_quad.V2.Center.XY = center;
		_quad.V3.Center.XY = center;
		_quad.V4.Center.XY = center;
		Vector4 tangent = new Vector4(Vector2.FromAngle(Node.WorldRotation), 1f, 1f);
		_quad.V1.Tangent = tangent;
		_quad.V2.Tangent = tangent;
		_quad.V3.Tangent = tangent;
		_quad.V4.Tangent = tangent;
	}

	/// <summary>
	/// Updates this component's logic. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's Updateables collection.
	/// </summary>
	protected override void Update(SceneRoot root)
	{
	}
}
