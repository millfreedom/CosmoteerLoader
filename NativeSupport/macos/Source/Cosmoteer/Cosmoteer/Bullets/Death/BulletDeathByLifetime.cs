using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Causes the attached bullet to be destroyed after an amount of time.
/// </summary>
internal class BulletDeathByLifetime : BaseBulletDeath
{
	/// <summary>
	/// Gets or sets the amount of lifetime remaining before the bullet is removed.
	/// </summary>
	[Serialize(Alias = "_lifetimeRemaining")]
	public float LifetimeRemaining { get; set; }

	/// <summary>
	/// Creates a new BulletDeathByLifetime component.
	/// </summary>
	public BulletDeathByLifetime(SimRoot sim, Bullet bullet, BulletDeathByLifetimeRules rules)
		: base(bullet, rules)
	{
		if (rules.Lifetime.HasValue)
		{
			LifetimeRemaining = sim.Rand.Single(rules.Lifetime.Value.Min.GetValue(bullet, Bullet.EffectScale), rules.Lifetime.Value.Max.GetValue(bullet, Bullet.EffectScale));
		}
		else
		{
			LifetimeRemaining = bullet.Rules.Range.GetValue(bullet, Bullet.EffectScale) / bullet.Speed;
		}
		FixedUpdateBucket = 5;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		LifetimeRemaining.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		LifetimeRemaining -= fixedUpdater.Interval;
		if (LifetimeRemaining <= 0f)
		{
			Die();
		}
	}
}
