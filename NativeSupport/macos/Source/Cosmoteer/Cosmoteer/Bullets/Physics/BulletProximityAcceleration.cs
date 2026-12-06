using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Physics;

/// <summary>
/// Causes a bullet to accelerate towards enemy ships and bullets.
/// </summary>
internal class BulletProximityAcceleration : BulletComponent
{
	/// <summary>
	/// Gets the rules for this BulletProximityAcceleration component.
	/// </summary>
	public BulletProximityAccelerationRules Rules { get; }

	/// <summary>
	/// Creates a new BulletProximityAcceleration component.
	/// </summary>
	public BulletProximityAcceleration(Bullet bullet, BulletProximityAccelerationRules rules)
		: base(bullet)
	{
		Rules = rules;
		FixedUpdateBucket = -1;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		float searchRange = Rules.Range.GetValue(Bullet, Bullet.EffectScale);
		Circle searchArea = new Circle(Bullet.Physics.Location, searchRange);
		Vector2 total = Vector2.Zero;
		if (Rules.AccelerateTowardsShips)
		{
			total += GetShipsTotal(searchArea);
		}
		if (Rules.AccelerateTowardsBullets)
		{
			total += GetBulletsTotal(searchArea);
		}
		if (total != Vector2.Zero)
		{
			Vector2 accel = total.Normalize() * Mathx.Min(total.Length, 1f) * Rules.Acceleration.GetValue(Bullet, Bullet.EffectScale);
			Bullet.Physics.Body.ApplyForce(accel * Bullet.Physics.Body.Mass);
		}
	}

	/// <summary>
	/// Returns the total vector towards ships in the specified search area.
	/// </summary>
	private Vector2 GetShipsTotal(Circle searchArea)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		Sim.Ships.DetFindIntersectingWith(searchArea, ships);
		Vector2 total = Vector2.Zero;
		for (int i = 0; i < ships.Count; i++)
		{
			Ship ship = ships[i];
			if (Bullet.SourceShip != null && ship.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip))
			{
				if (!Rules.AccelerateTowardsEnemies)
				{
					continue;
				}
			}
			else if (!Rules.AccelerateTowardsFriendlies)
			{
				continue;
			}
			using TempList<Part> parts = TempList<Part>.Alloc();
			Vector2 localCenter = ship.DetTransformPointFromWorld(searchArea.Center);
			ship.Parts.DetFindIntersectsWithWorldShape(searchArea, parts);
			for (int j = 0; j < parts.Count; j++)
			{
				Part part = parts[j];
				Vector2 delta = ship.DetTransformPointToWorld(((Rect)part.PhysicalRect).ClampPoint(localCenter)) - searchArea.Center;
				float mass = (float)part.PhysicalRect.Area * part.Rules.Density;
				total += delta.Normalize() * Mathx.Pow(Mathx.InverseLerp(searchArea.Radius, 0f, delta.Length), Rules.Falloff) * mass;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the total vector towards bullets in the specified search area.
	/// </summary>
	private Vector2 GetBulletsTotal(Circle searchArea)
	{
		using TempList<Geo<BulletTargetable, Vector2>> bullets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		Sim.Bullets.TargetableBullets.FindIntersectsWith(searchArea, bullets);
		Vector2 total = Vector2.Zero;
		for (int i = 0; i < bullets.Count; i++)
		{
			BulletTargetable bt = bullets[i].Object;
			if (Rules.AccelerateTowardsBulletCategories != null && !bt.MatchesCategories(Rules.AccelerateTowardsBulletCategories))
			{
				continue;
			}
			if (Bullet.SourceShip == null || bt.Bullet.ShouldBeTargetedBy(Bullet.SourceShip))
			{
				if (!Rules.AccelerateTowardsEnemies)
				{
					continue;
				}
			}
			else if (!Rules.AccelerateTowardsFriendlies)
			{
				continue;
			}
			Vector2 delta = bt.Bullet.Physics.Location - searchArea.Center;
			total += delta.Normalize() * Mathx.Pow(Mathx.InverseLerp(searchArea.Radius, 0f, delta.Length), Rules.Falloff);
		}
		return total;
	}
}
