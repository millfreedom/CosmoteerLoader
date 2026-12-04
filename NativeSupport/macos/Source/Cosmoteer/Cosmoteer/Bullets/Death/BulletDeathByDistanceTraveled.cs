using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Causes the attached bullet to be destroyed after it travels a certain distance.
/// </summary>
internal class BulletDeathByDistanceTraveled : BaseBulletDeath
{
	[Serialize]
	private Vector2 _lastBulletLoc;

	/// <summary>
	/// Gets or sets the amount of distance remaining before the bullet is removed.
	/// </summary>
	[Serialize(Alias = "_distanceRemaining")]
	public float DistanceRemaining { get; set; }

	/// <summary>
	/// Creates a new BulletDeathByDistanceTraveled component.
	/// </summary>
	public BulletDeathByDistanceTraveled(SimRoot sim, Bullet bullet, BulletDeathByDistanceTraveledRules rules)
		: base(bullet, rules)
	{
		if (rules.Distance.HasValue)
		{
			DistanceRemaining = sim.Rand.Single(rules.Distance.Value.Min.GetValue(bullet, bullet.EffectScale), rules.Distance.Value.Max.GetValue(bullet, bullet.EffectScale));
		}
		else
		{
			DistanceRemaining = bullet.Rules.Range.GetValue(bullet, bullet.EffectScale);
		}
		_lastBulletLoc = bullet.Location;
		FixedUpdateBucket = 5;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		DistanceRemaining.GetIntegrityHash(iHash);
		_lastBulletLoc.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Vector2 newLoc = Bullet.Physics.Location;
		DistanceRemaining -= _lastBulletLoc.DistanceTo(newLoc - (Vector2)Bullet.Physics.Body.LinearDragSolver.BasisVelocity * fixedUpdater.Interval);
		_lastBulletLoc = newLoc;
		if (DistanceRemaining <= 0f)
		{
			Die();
		}
	}
}
