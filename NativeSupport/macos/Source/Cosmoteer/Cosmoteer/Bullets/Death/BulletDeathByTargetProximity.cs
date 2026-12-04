using System.Runtime.CompilerServices;
using Halfling;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Causes the attached bullet to be destroyed once it reaches a certain distance to its target.
/// </summary>
internal class BulletDeathByTargetProximity : BaseBulletDeath
{
	/// <summary>
	/// Gets the rules for this BulletDeathByTargetProximity component.
	/// </summary>
	public new BulletDeathByTargetProximityRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletDeathByTargetProximityRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new BulletDeathByTargetProximity component.
	/// </summary>
	public BulletDeathByTargetProximity(Bullet bullet, BulletDeathByTargetProximityRules rules)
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
		if (Bullet.Target != null)
		{
			Vector2 targetLoc = Bullet.Target.DetWorldCenter;
			float proximity = Rules.Proximity.GetValue(Bullet, Bullet.EffectScale);
			if (Bullet.Physics.Location.DistanceSquaredTo(in targetLoc) < proximity.Squared())
			{
				Die();
			}
		}
	}
}
