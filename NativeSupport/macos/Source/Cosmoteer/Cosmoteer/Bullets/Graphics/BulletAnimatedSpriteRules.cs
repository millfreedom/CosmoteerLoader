using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Scene2D;
using Halfling.Scene2D.Sprites;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Graphics;

/// <summary>
/// Renders an animated sprite on the bullet.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AnimatedSprite")]
[ReflectivePortableHashing(Explicit = true)]
internal class BulletAnimatedSpriteRules : BulletComponentRules
{
	[Serialize]
	public IAnimatedSprite Animation;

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
	public ID<BulletComponentRules>? LerpIntervalWith;

	[Serialize(Optional = true)]
	public Range<float> IntervalLerp;

	[Serialize(Optional = true)]
	public Time StartTime = Time.Zero;

	[Serialize(Optional = true)]
	public Time EndTime = Time.PositiveInfinity;

	[Serialize(Optional = true)]
	public Time AnimationOffset = Time.Zero;

	[Serialize(Optional = true)]
	public bool CaptureBackBuffer;

	/// <summary>
	/// Reads a BulletSpriteRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected BulletAnimatedSpriteRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (NormalsTexture == null)
		{
			return;
		}
		ISprite[] frames = Animation.Frames;
		foreach (ISprite s in frames)
		{
			Sprite sprite = (Sprite)s;
			Sprite sprite2 = sprite;
			if (sprite2.Shader == null)
			{
				Shader shader = (sprite2.Shader = GameApp.Rules.LitSpriteShader);
			}
			sprite2 = sprite;
			if (sprite2.ShaderConstants == null)
			{
				ShaderConstantCollection shaderConstantCollection = (sprite2.ShaderConstants = new ShaderConstantCollection());
			}
			sprite.ShaderConstants.Add(ShaderConstantIDs.NormalsTexture, ShaderConstantType.Texture, NormalsTexture);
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
				IBulletComponentFactor reduceScaleWith = (ReduceScaleWith.HasValue ? ((IBulletComponentFactor)b.ComponentsByID[ReduceScaleWith.Value]) : null);
				node.Components.Add(new BulletSpriteScaler(reduceScaleWith, ReduceScaleExponent, LerpScaleFrom, LerpTime, Offset));
			}
		}
		else
		{
			node = b;
		}
		BulletSpriteRenderer bsr = new BulletSpriteRenderer(b);
		bsr.ZHeight = Z;
		bsr.RenderBucket = RenderBucket.ToRenderBucket();
		bsr.IsLit = NormalsTexture != null;
		bsr.IsLight = IsLight;
		bsr.CaptureBackBuffer = CaptureBackBuffer;
		bsr.DiffuseShader = DiffuseShader;
		bsr.NormalsShader = NormalsShader ?? GameApp.Rules.SpriteNormalsShader;
		node.Components.Add(bsr);
		SceneSpriteAnimator<BulletQuad> ssa = new SceneSpriteAnimator<BulletQuad>(Animation, bsr);
		ssa.UpdateBucket = 17;
		ssa.FrameTime = AnimationOffset;
		node.Components.Add(ssa);
		if (LerpIntervalWith.HasValue)
		{
			IBulletComponentFactor lerpIntervalWith = (IBulletComponentFactor)b.ComponentsByID[LerpIntervalWith.Value];
			ssa.BeforeUpdate += delegate
			{
				float num = ssa.FrameTime / ssa.Interval;
				ssa.Interval = Mathx.Lerp(IntervalLerp, lerpIntervalWith.Factor);
				ssa.FrameTime = num * (float)ssa.Interval;
			};
		}
		if (Spin != Angle.Zero)
		{
			bsr.UpdatingEnabled = true;
			bsr.AfterUpdate += (object? sender, UpdateEventArgs e) =>
			{
				node.Rotation += (float)Spin * (float)e.Root.Clock.DeltaTime;
			};
		}
		if (StartTime > Time.Zero || EndTime < Time.PositiveInfinity)
		{
			bsr.ShouldRender = (Func<bool>)Delegate.Combine(bsr.ShouldRender, (Func<bool>)(() =>
			{
				Time time = b.Sim.LogicalTime - b.SpawnedAt;
				bool flag = time >= StartTime && time < EndTime;
				ssa.Running = flag;
				return flag;
			}));
			ssa.Running = StartTime <= 0f && EndTime > 0f;
		}
	}
}
