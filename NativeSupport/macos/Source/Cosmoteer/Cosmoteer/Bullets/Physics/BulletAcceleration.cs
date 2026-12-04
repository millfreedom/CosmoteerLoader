using System;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Causes the attached bullet to accelerate forward.
/// </summary>
internal class BulletAcceleration : BulletComponent
{
	/// <summary>
	/// Gets the rules for this BulletAcceleration component.
	/// </summary>
	public BulletAccelerationRules Rules { get; }

	/// <summary>
	/// Creates a new BulletAcceleration component.
	/// </summary>
	public BulletAcceleration(Bullet bullet, BulletAccelerationRules rules)
		: base(bullet)
	{
		Rules = rules;
		FixedUpdateBucket = -2;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		float t = Mathx.InverseLerp(Rules.AccelerationOverTime.Min.GetValue(Bullet, Bullet.EffectScale), Rules.AccelerationOverTime.Max.GetValue(Bullet, Bullet.EffectScale), Bullet.Lifetime);
		float acceleration = Mathx.Lerp(Rules.Acceleration.Min.GetValue(Bullet, Bullet.EffectScale), Rules.Acceleration.Max.GetValue(Bullet, Bullet.EffectScale), t);
		if (!acceleration.Equals(0f))
		{
			Vector2 dirNrml;
			switch (Rules.Direction)
			{
			case AccelerationDirection.Bullet:
				dirNrml = Vector2.FromAngle(Bullet.Physics.Rotation);
				break;
			case AccelerationDirection.Target:
			{
				ITarget target = Bullet.Target;
				dirNrml = ((target == null || !target.ExistsInSim(Sim)) ? Vector2.Zero : (target.DetWorldCenter - Bullet.Physics.Location).Normalize());
				break;
			}
			case AccelerationDirection.Velocity:
				dirNrml = Bullet.Physics.LinearVelocity.Normalize();
				break;
			case AccelerationDirection.FrameOfReferenceVelocity:
				dirNrml = (Bullet.Physics.LinearVelocity - Bullet.Physics.FrameOfReference).Normalize();
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			if (dirNrml != Vector2.Zero)
			{
				Vector2 force = dirNrml * acceleration * Bullet.Physics.Body.Mass;
				Bullet.Physics.Body.ApplyForce(force);
			}
		}
	}
}
