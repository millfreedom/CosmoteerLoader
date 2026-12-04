using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Causes the attached bullet to be destroyed after it reaches a certain speed.
/// </summary>
internal class BulletDeathBySpeed : BaseBulletDeath
{
	/// <summary>
	/// Gets the rules for this BulletDeathBySpeed component.
	/// </summary>
	public new BulletDeathBySpeedRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletDeathBySpeedRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new BulletDeathBySpeed component.
	/// </summary>
	public BulletDeathBySpeed(Bullet bullet, BulletDeathBySpeedRules rules)
		: base(bullet, rules)
	{
		FixedUpdateBucket = 5;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		float sqrSpeed = ((!Rules.RelativeToFrameOfReference) ? Bullet.Physics.LinearVelocity.LengthSquared : (Bullet.Physics.LinearVelocity - Bullet.Physics.FrameOfReference).LengthSquared);
		if (Rules.MinSpeed != null)
		{
			float minSpeed = Rules.MinSpeed.GetValue(Bullet, Bullet.EffectScale);
			if (sqrSpeed < minSpeed.Squared())
			{
				Die();
			}
		}
		if (Rules.MaxSpeed != null)
		{
			float maxSpeed = Rules.MaxSpeed.GetValue(Bullet, Bullet.EffectScale);
			if (sqrSpeed > maxSpeed.Squared())
			{
				Die();
			}
		}
	}
}
