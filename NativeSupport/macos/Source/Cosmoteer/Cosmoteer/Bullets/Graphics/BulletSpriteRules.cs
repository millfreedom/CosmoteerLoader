using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// Stores rules for a BulletSprite component.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Sprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletSpriteRules : BulletComponentRules
{
	[Serialize]
	public Sprite Sprite;

	[Serialize(Optional = true)]
	public Texture? NormalsTexture;

	[Serialize(Optional = true)]
	public Shader? NormalsShader;

	[Serialize(Optional = true)]
	public Shader? DiffuseShader;

	[Serialize(Optional = true)]
	public bool IsLight;

	[Serialize(Optional = true)]
	public Vector2 Offset;

	[Serialize(Optional = true)]
	public Direction RotOffset;

	[Serialize(Optional = true)]
	public Angle Spin;

	[Serialize(Optional = true)]
	public float Z;

	[Serialize(Optional = true)]
	public ID<MediaEffectBucketsRules> RenderBucket = new ID<MediaEffectBucketsRules>("default_bullet");

	[Serialize(Optional = true)]
	public ID<BulletComponentRules>? ReduceScaleWith;

	[Serialize(Optional = true)]
	public float ReduceScaleExponent = 1f;

	[Serialize(Optional = true)]
	public Vector2? LerpScaleFrom;

	[Serialize(Optional = true)]
	public Time LerpTime;

	[Serialize(Optional = true)]
	public Time StartTime = Time.Zero;

	[Serialize(Optional = true)]
	public Time EndTime = Time.PositiveInfinity;

	[Serialize(Optional = true)]
	public bool CaptureBackBuffer;

	/// <summary>
	/// Reads a BulletSpriteRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected BulletSpriteRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (NormalsTexture != null)
		{
			Sprite sprite = Sprite;
			if (sprite.Shader == null)
			{
				Shader shader = (sprite.Shader = GameApp.Rules.LitSpriteShader);
			}
			sprite = Sprite;
			if (sprite.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (sprite.ShaderConstants = new ShaderConstantCollection());
			}
			Sprite.ShaderConstants.Add(ShaderConstantIDs.NormalsTexture, ShaderConstantType.Texture, NormalsTexture);
		}
	}

	/// <summary>
	/// Adds the necessary components to the specified bullet.
	/// Any components of type IBulletComponent should be added to the specified dictionary using the specified ID.
	/// </summary>
	public override void AddComponents(SimRoot sim, Bullet b, Dictionary<ID<BulletComponentRules>, IBulletComponent> components, BulletParams bp)
	{
		SceneNode node;
		if (Offset != Vector2.Zero || RotOffset != Direction.Zero || ReduceScaleWith.HasValue || LerpScaleFrom.HasValue || Spin != Angle.Zero)
		{
			node = new SceneNode();
			node.Location = Offset;
			node.Rotation = RotOffset;
			node.Parent = b;
			if (ReduceScaleWith.HasValue || LerpScaleFrom.HasValue)
			{
				IBulletComponentFactor penetratingHit = (ReduceScaleWith.HasValue ? ((IBulletComponentFactor)b.ComponentsByID[ReduceScaleWith.Value]) : null);
				node.Components.Add(new BulletSpriteScaler(penetratingHit, ReduceScaleExponent, LerpScaleFrom, LerpTime, Offset));
			}
		}
		else
		{
			node = b;
		}
		BulletSpriteRenderer bsr = new BulletSpriteRenderer(b, Sprite);
		bsr.ZHeight = Z;
		bsr.RenderBucket = RenderBucket.ToRenderBucket();
		bsr.IsLit = NormalsTexture != null;
		bsr.IsLight = IsLight;
		bsr.CaptureBackBuffer = CaptureBackBuffer;
		bsr.DiffuseShader = DiffuseShader;
		bsr.NormalsShader = NormalsShader ?? GameApp.Rules.SpriteNormalsShader;
		node.Components.Add(bsr);
		if (Spin != Angle.Zero)
		{
			_RegisterAfterUpdate(bsr, node, this);
		}
		if (StartTime > Time.Zero || EndTime < Time.PositiveInfinity)
		{
			_RegisterShouldRender(b, bsr, this);
		}
		static void _RegisterAfterUpdate(BulletSpriteRenderer bulletSpriteRenderer, SceneNode sceneNode, BulletSpriteRules rules)
		{
			bulletSpriteRenderer.UpdatingEnabled = true;
			bulletSpriteRenderer.AfterUpdate += (object? sender, UpdateEventArgs e) =>
			{
				sceneNode.Rotation += (float)rules.Spin * (float)e.Root.Clock.DeltaTime;
			};
		}
		static void _RegisterShouldRender(Bullet bullet, BulletSpriteRenderer bulletSpriteRenderer, BulletSpriteRules rules)
		{
			bulletSpriteRenderer.ShouldRender = (Func<bool>)Delegate.Combine(bulletSpriteRenderer.ShouldRender, (Func<bool>)(() =>
			{
				Time time = bullet.Sim.LogicalTime - bullet.SpawnedAt;
				return time >= rules.StartTime && time < rules.EndTime;
			}));
		}
	}
}
