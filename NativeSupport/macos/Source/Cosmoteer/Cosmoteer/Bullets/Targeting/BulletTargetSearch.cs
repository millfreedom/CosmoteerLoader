using System;
using Cosmoteer.Crew;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts.Weapons;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Targeting;

/// <summary>
/// Searches for new targets for the attached bullet.
/// </summary>
internal class BulletTargetSearch : BulletComponent
{
	[Serialize]
	private Time _intervalRemaining;

	/// <summary>
	/// Gets the rules for this BulletTargetSearch component.
	/// </summary>
	public BulletTargetSearchRules Rules { get; }

	/// <summary>
	/// Creates a new BulletTargetSearch component.
	/// </summary>
	public BulletTargetSearch(Bullet bullet, BulletTargetSearchRules rules)
		: base(bullet)
	{
		Rules = rules;
		_intervalRemaining = rules.Interval.GetValue(bullet, bullet.EffectScale);
		FixedUpdateBucket = -3;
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
		if (Bullet.Target != null && Bullet.Target.ExistsInSim(Sim))
		{
			return;
		}
		_intervalRemaining -= fixedUpdater.Interval;
		if (_intervalRemaining <= 0f)
		{
			float searchRange = Rules.Range.GetValue(Bullet, Bullet.EffectScale);
			WeaponTargetType[] targetTypesByPriority = Rules.TargetTypesByPriority;
			for (int i = 0; i < targetTypesByPriority.Length && !(targetTypesByPriority[i] switch
			{
				WeaponTargetType.ShipParts => SearchForPartTarget(searchRange), 
				WeaponTargetType.ShipCenters => SearchForShipTarget(searchRange), 
				WeaponTargetType.Bullets => SearchForBulletTarget(searchRange), 
				WeaponTargetType.Crew => SearchForCrewTarget(searchRange), 
				_ => throw new ArgumentOutOfRangeException(), 
			}); i++)
			{
			}
			_intervalRemaining = Rules.Interval.GetValue(Bullet, Bullet.EffectScale);
		}
	}

	/// <summary>
	/// Searches for a part to target within the specified range.
	/// </summary>
	private bool SearchForPartTarget(float range)
	{
		Ship closestShip = FindClosestShip(range);
		if (closestShip != null)
		{
			Bullet.Target = closestShip.Parts[Sim.Rand.Int32(0, closestShip.Parts.Count - 1)];
			Bullet.TargetShip = closestShip;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Searches for a ship to target within the specified range.
	/// </summary>
	private bool SearchForShipTarget(float range)
	{
		Ship closestShip = FindClosestShip(range);
		if (closestShip != null)
		{
			Bullet.Target = closestShip;
			Bullet.TargetShip = closestShip;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the ship closest to the bullet.
	/// </summary>
	private Ship? FindClosestShip(float range)
	{
		if (Bullet.SourceShip == null)
		{
			return null;
		}
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		Circle search = new Circle(Bullet.Physics.Location, range);
		Sim.Ships.DetFindIntersectingWith(search, ships, approximate: false, false, (Ship s) => s.DefaultToAttackFrom(Bullet.SourceShip));
		Ship closestShip = null;
		float closestDist = float.MaxValue;
		foreach (Ship ship in ships)
		{
			float dist = ship.DetWorldBoundingCircle.DistanceTo(in search.Center);
			if (dist < closestDist)
			{
				closestShip = ship;
				closestDist = dist;
			}
		}
		return closestShip;
	}

	/// <summary>
	/// Searches for a bullet to target within the specified range.
	/// </summary>
	private bool SearchForBulletTarget(float range)
	{
		using TempList<Geo<BulletTargetable, Vector2>> bullets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		Circle search = new Circle(Bullet.Physics.Location, range);
		Sim.Bullets.TargetableBullets.FindIntersectsWith(search, bullets);
		Bullet closestBullet = null;
		float closestSqrDist = float.MaxValue;
		foreach (Geo<BulletTargetable, Vector2> geo in bullets)
		{
			BulletTargetable bt = geo.Object;
			if ((Bullet.SourceShip == null || bt.Bullet.ShouldBeTargetedBy(Bullet.SourceShip)) && (Rules.BulletTargetCategories == null || bt.MatchesCategories(Rules.BulletTargetCategories)))
			{
				float sqrDist = geo.Position.DistanceSquaredTo(in search.Center);
				if (sqrDist < closestSqrDist)
				{
					closestBullet = bt.Bullet;
					closestSqrDist = sqrDist;
				}
			}
		}
		if (closestBullet != null)
		{
			Bullet.Target = closestBullet;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Searches for a crew to target within the specified range.
	/// </summary>
	private bool SearchForCrewTarget(float range)
	{
		if (Bullet.SourceShip == null)
		{
			return false;
		}
		using TempList<SpaceCrew> crew = TempList<SpaceCrew>.Alloc();
		Circle search = new Circle(Bullet.Physics.Location, range);
		Sim.Crew.FindSpaceCrewIntersectingWith(search, crew);
		SpaceCrew closestCrew = null;
		float closestSqrDist = float.MaxValue;
		foreach (SpaceCrew sc in crew)
		{
			if (sc.ShouldBeTargetedBy(Bullet.SourceShip))
			{
				float sqrDist = sc.DetWorldLocation.DistanceSquaredTo(in search.Center);
				if (sqrDist < closestSqrDist)
				{
					closestCrew = sc;
					closestSqrDist = sqrDist;
				}
			}
		}
		if (closestCrew != null)
		{
			Bullet.Target = closestCrew;
			return true;
		}
		return false;
	}
}
