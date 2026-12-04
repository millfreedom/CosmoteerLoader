using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Causes a bullet to estimate the distance to the target's predicted location and then die once reaching that distance.
/// </summary>
internal class BulletDeathByPredictedTargetDistance : BaseBulletDeath
{
	[Serialize]
	private Vector2 _lastBulletLoc;

	/// <summary>
	/// Gets the rules for this BulletDeathByPredicatedTargetDistance component.
	/// </summary>
	public new BulletDeathByPredictedTargetDistanceRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletDeathByPredictedTargetDistanceRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets or sets the amount of distance remaining before the bullet is removed.
	/// </summary>
	[Serialize(Alias = "_distanceRemaining")]
	public float DistanceRemaining { get; set; }

	/// <summary>
	/// Creates a new BulletDeathByPredictedTargetDistance component.
	/// </summary>
	public BulletDeathByPredictedTargetDistance(Bullet bullet, BulletDeathByPredictedTargetDistanceRules rules)
		: base(bullet, rules)
	{
		DistanceRemaining = float.NaN;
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
	/// Called when this SceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		if (!float.IsNaN(DistanceRemaining))
		{
			return;
		}
		ITarget target = Bullet.Target;
		if (target != null && target.ExistsInSim(Sim))
		{
			float speed = Bullet.Speed;
			if (Algorithms.TryComputeImpactTime(target, Bullet.Location, Bullet.Physics.FrameOfReference, speed, out var timeToImpact))
			{
				float impactDistance = Bullet.Physics.LinearVelocity.Length * timeToImpact;
				DistanceRemaining = impactDistance + Sim.Rand.Single(Rules.RandomOffset.Min.GetValue(Bullet, Bullet.EffectScale), Rules.RandomOffset.Max.GetValue(Bullet, Bullet.EffectScale));
			}
		}
		if (float.IsNaN(DistanceRemaining))
		{
			DistanceRemaining = float.MaxValue;
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		Vector2 newLoc = Bullet.Physics.Location;
		Vector2 delta = newLoc - _lastBulletLoc;
		DistanceRemaining -= delta.Length;
		_lastBulletLoc = newLoc;
		if (DistanceRemaining <= 0f)
		{
			Die(delta.Normalize() * DistanceRemaining);
		}
	}
}
