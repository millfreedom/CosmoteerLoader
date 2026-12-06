using System;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// The base class for bullet components that cause self-death.
/// </summary>
internal abstract class BaseBulletDeath : BulletComponent
{
	/// <summary>
	/// Gets the rules for the BaseBulletDeath component.
	/// </summary>
	public BaseBulletDeathRules Rules { get; }

	/// <summary>
	/// Initializes a new BaseBulletDeath component.
	/// </summary>
	protected BaseBulletDeath(Bullet b, BaseBulletDeathRules rules)
		: base(b)
	{
		Rules = rules;
	}

	/// <summary>
	/// Kills the bullet.
	/// </summary>
	protected virtual void Die(Vector2 offset = default(Vector2), bool increaseCounter = false)
	{
		if (Bullet.IsMarkedForDestruction)
		{
			return;
		}
		if (Rules.OnDeath != null)
		{
			Vector2 loc = (Vector2)Bullet.Physics.Body.WorldCenter + offset;
			Vector2? vector = Rules.OnDeath?.Offset;
			if (vector.HasValue)
			{
				Vector2 hitOffset = vector.GetValueOrDefault();
				if (hitOffset != Vector2.Zero)
				{
					loc += hitOffset.RotateAroundOrigin(Bullet.Physics.Body.Rotation);
				}
			}
			Vector2 frameOfReference = (Rules.OnDeath?.FrameOfReference ?? BulletFrameOfReference.Inherit) switch
			{
				BulletFrameOfReference.Grid => Vector2.Zero, 
				BulletFrameOfReference.Inherit => Bullet.Physics.FrameOfReference, 
				BulletFrameOfReference.Bullet => Bullet.Physics.LinearVelocity, 
				BulletFrameOfReference.HitObject => throw new NotSupportedException("Cannot use HitObject as the frame of reference for bullet death components."), 
				_ => throw new ArgumentOutOfRangeException(), 
			};
			float baseEffectScale = ((!Rules.FactorEffectsWith.HasValue) ? 1f : ((IBulletComponentFactor)Bullet.ComponentsByID[Rules.FactorEffectsWith.Value]).Factor);
			if (Rules.OnDeath?.MediaEffects != null)
			{
				MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(Rules.OnDeath.MediaEffects, Sim, loc, Bullet.Physics.Rotation, Bullet.WorldUniformScale);
				fx.Parameters.AddBuffs(Bullet.Buffs);
				fx.Parameters.WorldVelocity = Bullet.Physics.LinearVelocity;
				fx.Parameters.FrameOfReference = frameOfReference;
				fx.Parameters.IsPenetrating = false;
				fx.Parameters.Intensity = baseEffectScale * Rules.OnDeath.MediaEffectsScale.GetValue(Bullet, Bullet.EffectScale);
				fx.Parameters.SourceShip = Bullet.SourceShip;
				fx.Parameters.SourceBullet = Bullet;
				fx.Parameters.TargetShip = Bullet.TargetShip;
				fx.PlayOneShot();
			}
			if (Rules.OnDeath?.HitEffects != null)
			{
				using HitEffectParams ep = HitEffectParams.Alloc(Sim, loc, Bullet.Buffs);
				ep.SourceShip = Bullet.SourceShip;
				ep.SourcePlayerIndex = Bullet.SourceShip?.Metadata.PlayerIndex;
				ep.SourcePart = Bullet.SourcePart;
				ep.SourceShipRelativePoint = Bullet.SourceShipRelativePoint;
				ep.SourceBullet = Bullet;
				ep.CurrentActionSourcePlayer = Sim.CurrentActionSourcePlayer ?? ((Bullet.SourceShip != null) ? new ActionSourcePlayer(Bullet.SourceShip.Metadata.PlayerIndex, Sim.LogicalTime) : null);
				ep.WorldVelocity = Bullet.Physics.LinearVelocity;
				ep.FrameOfReference = frameOfReference;
				ep.WorldDirection = Bullet.Physics.Rotation;
				ep.EffectScale = baseEffectScale * Rules.OnDeath.HitEffectsScale.GetValue(Bullet, Bullet.EffectScale);
				ep.Target = Bullet.Target;
				ep.TargetShip = Bullet.TargetShip;
				Rules.OnDeath.HitEffects.DoEffect(ep);
			}
		}
		Bullet.MarkForDestruction((Vector2)Bullet.Physics.Body.WorldCenter + offset, SetsBarrierOnDeath(), increaseCounter);
	}

	/// <summary>
	/// Gets whether a particle barrier to be set when the bullet is killed by this component.
	/// </summary>
	protected virtual bool SetsBarrierOnDeath()
	{
		return false;
	}
}
