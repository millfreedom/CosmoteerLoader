using System.Runtime.CompilerServices;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Death;

/// <summary>
/// Causes the bullet to explode when it is near an enemy ship or bullet.
/// </summary>
internal class BulletDeathByEnemyProximity : BaseBulletDeath, IBulletComponentFactor
{
	[Serialize(Optional = true)]
	private Time _intervalRemaining;

	[Serialize(Optional = true)]
	private float _accumulator;

	/// <summary>
	/// Gets the rules for this BulletDeathByEnemyProximity component.
	/// </summary>
	public new BulletDeathByEnemyProximityRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<BulletDeathByEnemyProximityRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the factor provided by this bullet component.
	/// </summary>
	float IBulletComponentFactor.Factor
	{
		get
		{
			float t = Mathx.InverseLerp(0f, Rules.AccumulateThreshold.GetValue(Bullet, Bullet.EffectScale), _accumulator);
			return Mathx.Lerp(Rules.OutputFactorRange, t);
		}
	}

	/// <summary>
	/// Creates a new BulletDeathByEnemyProximity component.
	/// </summary>
	public BulletDeathByEnemyProximity(Bullet bullet, BulletDeathByEnemyProximityRules rules)
		: base(bullet, rules)
	{
		_intervalRemaining = rules.Interval.GetValue(Bullet, Bullet.EffectScale);
		FixedUpdateBucket = 5;
	}

	/// <summary>
	/// Generates the integrity hash for this bullet component.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		_intervalRemaining.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (Sim.LogicalTime - Bullet.SpawnedAt < Rules.StartDelay.GetValue(Bullet, Bullet.EffectScale))
		{
			return;
		}
		_intervalRemaining -= fixedUpdater.Interval;
		if (_intervalRemaining <= 0f)
		{
			float searchRange = Rules.Range.GetValue(Bullet, Bullet.EffectScale);
			Circle searchArea = new Circle(Bullet.Physics.Location, searchRange);
			if ((Rules.DetectsShips && DetectShips(searchArea)) || (Rules.DetectsBullets && DetectBullets(searchArea)))
			{
				_accumulator += Rules.AccumulateRate.GetValue(Bullet, Bullet.EffectScale);
			}
			else
			{
				_accumulator = Mathx.Max(_accumulator - Rules.DeaccumulateRate.GetValue(Bullet, Bullet.EffectScale), 0f);
			}
			if (_accumulator >= Rules.AccumulateThreshold.GetValue(Bullet, Bullet.EffectScale))
			{
				Die();
			}
			_intervalRemaining = Rules.Interval.GetValue(Bullet, Bullet.EffectScale);
		}
	}

	/// <summary>
	/// Returns whether any enemy ships are detected within the specified range.
	/// </summary>
	private bool DetectShips(Circle searchArea)
	{
		Ship targetShip = Bullet.TargetShip;
		bool? junk = ((targetShip != null && targetShip.IsJunk) ? ((bool?)null) : new bool?(false));
		return Sim.Ships.DetHasIntersectingWith(searchArea, approximate: false, junk, _ValidShip);
		bool _ValidShip(Ship ship)
		{
			if (Bullet.SourceShip == null)
			{
				return false;
			}
			if (ship.IsEnemiesWith(Bullet.SourceShip))
			{
				return true;
			}
			if (Bullet.TargetShip == ship && ship.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip))
			{
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Returns whether any enemy bullets are detected within the specified range.
	/// </summary>
	private bool DetectBullets(Circle searchArea)
	{
		using TempList<Geo<BulletTargetable, Vector2>> bullets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		Sim.Bullets.TargetableBullets.FindIntersectsWith(searchArea);
		for (int i = 0; i < bullets.Count; i++)
		{
			BulletTargetable bt = bullets[i].Object;
			if ((Bullet.SourceShip == null || bt.Bullet.ShouldBeTargetedBy(Bullet.SourceShip)) && (Rules.DetectsBulletCategories == null || bt.MatchesCategories(Rules.DetectsBulletCategories)))
			{
				return true;
			}
		}
		return false;
	}
}
