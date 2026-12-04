using System;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies an instantaneous impulse over an area away from the effect point.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaImpulse")]
[ReflectivePortableHashing(Explicit = true)]
internal class AreaImpulseEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public ModifiableFloat Impulse;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Falloff = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InvertFalloff;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime Delay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool UseEffectDirection;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PushShipCenterOfMassOnly;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.All)
	{
		Bullets = false
	};

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override async void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		float impulse = Impulse.GetValue(effectParams);
		float radius = Radius.GetValue(effectParams);
		if (impulse.Equals(0f) || radius <= 0f)
		{
			return;
		}
		using (effectParams.Retain())
		{
			Circle worldCircle = new Circle(await DoDelay(Delay.GetValue(effectParams), effectParams.WorldPoint, effectParams.HitShip, effectParams.Sim), radius);
			await effectParams.Sim.UntilAfterFixedUpdate();
			float falloff = Falloff.GetValue(effectParams);
			Direction direction = (UseEffectDirection ? effectParams.WorldDirection : default(Direction));
			using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
			{
				if (Filter.Shields)
				{
					PushShields(effectParams.Sim, worldCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, impulse, falloff, direction);
				}
				if (Filter.Ships)
				{
					PushShips(effectParams.Sim, worldCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, impulse, falloff, direction);
				}
				if (Filter.Bullets)
				{
					PushBullets(effectParams.Sim, worldCircle, effectParams.SourceShip, impulse, falloff, direction);
				}
				if (Filter.Crew)
				{
					PushCrew(effectParams.Sim, worldCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, impulse, falloff, direction);
				}
				if (Filter.Nuggets)
				{
					PushNuggets(effectParams.Sim, worldCircle, impulse, falloff, direction);
				}
			}
		}
	}

	/// <summary>
	/// Pushes all ships in range of the effect.
	/// </summary>
	private void PushShips(SimRoot sim, Circle worldCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, float impulsePerTile, float falloff, Direction direction)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		sim.Ships.DetFindIntersectingWith(worldCircle, ships);
		foreach (Ship ship in ships)
		{
			if (Filter.ValidateHitShip(ship, sourceShip, sourcePlayerIndex, targetShip))
			{
				Circle shipCircle = ship.DetTransformShapeFromWorld(worldCircle);
				PushShip(ship, shipCircle, sourceShip, sourcePlayerIndex, targetShip, flags, impulsePerTile, falloff, direction);
			}
		}
	}

	/// <summary>
	/// Inflicts damage against parts with a certain kind of health.
	/// </summary>
	private void PushShip(Ship ship, Circle shipCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, float impulsePerTile, float falloff, Direction direction)
	{
		if (PushShipCenterOfMassOnly)
		{
			Part closestPart = ship.Parts.FindClosestToLocalPoint(shipCircle.Center);
			if (closestPart != null)
			{
				float sqrDist = ((Rect)closestPart.Rect).DistanceSquaredTo(in shipCircle.Center);
				if (!(sqrDist >= shipCircle.Radius.Squared()))
				{
					float distance = Mathx.Sqrt(sqrDist);
					float t = ApplyFalloff(shipCircle.Radius, distance, falloff);
					float force = impulsePerTile * t;
					Vector2 worldImpulse = (UseEffectDirection ? Vector2.FromAngle(direction) : ship.DetTransformVectorToWorld((Vector2)ship.Physics.Body.LocalCenter - shipCircle.Center).Normalize()) * force;
					ship.Physics.Body.ApplyLinearImpulse(worldImpulse);
				}
			}
			return;
		}
		int xMin = (int)Mathx.Floor(shipCircle.Center.X - shipCircle.Radius);
		int xMax = (int)Mathx.Floor(shipCircle.Center.X + shipCircle.Radius);
		int yMin = (int)Mathx.Floor(shipCircle.Center.Y - shipCircle.Radius);
		int yMax = (int)Mathx.Floor(shipCircle.Center.Y + shipCircle.Radius);
		float sqrRadius = shipCircle.Radius.Squared();
		for (int y = yMin; y <= yMax; y++)
		{
			for (int x = xMin; x <= xMax; x++)
			{
				Vector2 cellCenter = new Vector2((float)x + 0.5f, (float)y + 0.5f);
				float sqrDist2 = cellCenter.DistanceSquaredTo(in shipCircle.Center);
				if (sqrDist2 < sqrRadius)
				{
					Part p = ship.Parts[x, y, PartRectType.Physical];
					if (p != null && Filter.ValidateHitShipAndPart(ship, p, sourceShip, sourcePlayerIndex, targetShip, flags))
					{
						float dist = Mathx.Sqrt(sqrDist2);
						float t2 = ApplyFalloff(shipCircle.Radius, dist, falloff);
						float force2 = impulsePerTile * t2;
						Vector2 worldImpulse2 = (UseEffectDirection ? Vector2.FromAngle(direction) : ship.DetTransformVectorToWorld(cellCenter - shipCircle.Center).Normalize()) * force2;
						Vector2 worldLoc = ship.DetTransformPointToWorld(cellCenter);
						ship.Physics.Body.ApplyLinearImpulse(worldImpulse2, worldLoc);
					}
				}
			}
		}
	}

	/// <summary>
	/// Pushes shields in range of the effect.
	/// </summary>
	private void PushShields(SimRoot sim, Circle worldCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, float impulsePerMeter, float falloff, Direction direction)
	{
		AABB aabb = worldCircle.BoundingRect;
		TempList<(ArcShield Shield, float Dist)> shieldsToPush = TempList<(ArcShield, float)>.Alloc();
		try
		{
			sim.PhysicsWorld.QueryAABB((Fixture fixture) =>
			{
				ArcShield arcShield = (ArcShield)fixture.UserData;
				if (arcShield.Sim != sim)
				{
					return true;
				}
				Vector2 v = arcShield.DetWorldSector.Circle.Center;
				float num = v.DistanceTo(in worldCircle.Center);
				if (num >= worldCircle.Radius)
				{
					return true;
				}
				if (!Filter.ValidateHitShield(arcShield, sourceShip, sourcePlayerIndex, targetShip))
				{
					return true;
				}
				if (!arcShield.ValidateShieldHit(worldCircle.Center, worldCircle.Center - v))
				{
					return true;
				}
				shieldsToPush.Add((arcShield, num));
				return true;
			}, ref aabb, Category.Cat9);
			float sqrRadius = worldCircle.Radius.Squared();
			for (int i = 0; i < shieldsToPush.Count; i++)
			{
				ArcShield shield = shieldsToPush[i].Shield;
				Sector sector = shield.DetWorldSector;
				float arcLength = sector.ArcLength;
				int points = (int)Mathx.Ceiling(arcLength);
				float arcPerPoint = (float)sector.Arc.Width / (float)points;
				float distPerPoint = arcLength / (float)points;
				for (int j = 0; j < points; j++)
				{
					Angle a = sector.Arc.NearEdge + (float)j * arcPerPoint + arcPerPoint / 2f;
					Vector2 shieldPoint = sector.Circle.FindPointAtDirection(a);
					float sqrDist = shieldPoint.DistanceSquaredTo(in worldCircle.Center);
					if (sqrDist < sqrRadius)
					{
						float dist = Mathx.Sqrt(sqrDist);
						float t = ApplyFalloff(worldCircle.Radius, dist, falloff);
						float force = impulsePerMeter * t * distPerPoint;
						Vector2 worldImpulse = (UseEffectDirection ? Vector2.FromAngle(direction) : (shieldPoint - worldCircle.Center).Normalize()) * force;
						shield.Ship.Physics.Body.ApplyLinearImpulse(worldImpulse, shieldPoint);
					}
				}
			}
		}
		finally
		{
			if (shieldsToPush != null)
			{
				((IDisposable)shieldsToPush).Dispose();
			}
		}
	}

	/// <summary>
	/// Pushes bullets in range of the effect.
	/// </summary>
	private void PushBullets(SimRoot sim, Circle worldCircle, Ship? sourceShip, float impulse, float falloff, Direction direction)
	{
		using TempList<Geo<BulletTargetable, Vector2>> targets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		sim.Bullets.TargetableBullets.FindIntersectsWith(worldCircle, targets);
		float sqrMaxRadius = worldCircle.Radius.Squared();
		foreach (Geo<BulletTargetable, Vector2> item in targets)
		{
			item.Deconstruct(out var obj, out var pos);
			BulletTargetable target = obj;
			Vector2 targetLoc = pos;
			float sqrDist = targetLoc.DistanceSquaredTo(in worldCircle.Center);
			if (sqrDist < sqrMaxRadius && Filter.ValidateHitBullet(target, sourceShip))
			{
				float dist = worldCircle.Center.DistanceTo(in targetLoc);
				float t = ApplyFalloff(worldCircle.Radius, dist, falloff);
				float force = impulse * t;
				Vector2 vector;
				if (!UseEffectDirection)
				{
					pos = targetLoc - worldCircle.Center;
					vector = pos.Normalize();
				}
				else
				{
					vector = Vector2.FromAngle(direction);
				}
				Vector2 nrml = vector;
				Vector2 worldImpulse = nrml * force;
				target.Bullet.Physics.Body.ApplyLinearImpulse(worldImpulse);
			}
		}
	}

	/// <summary>
	/// Pushes crew in range of the effect.
	/// </summary>
	private void PushCrew(SimRoot sim, Circle worldCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, float impulse, float falloff, Direction direction)
	{
		using TempList<SpaceCrew> targets = TempList<SpaceCrew>.Alloc();
		sim.Crew.DetFindSpaceCrewIntersectingWith(worldCircle, targets);
		float sqrMaxRadius = worldCircle.Radius.Squared();
		foreach (SpaceCrew target in targets)
		{
			Vector2 targetLoc = target.DetWorldLocation;
			float sqrDist = targetLoc.DistanceSquaredTo(in worldCircle.Center);
			if (sqrDist < sqrMaxRadius && Filter.ValidateHitCrew(target, sourceShip, sourcePlayerIndex, targetShip))
			{
				float dist = worldCircle.Center.DistanceTo(in targetLoc);
				float t = ApplyFalloff(worldCircle.Radius, dist, falloff);
				float force = impulse * t;
				Vector2 worldImpulse = (UseEffectDirection ? Vector2.FromAngle(direction) : (targetLoc - worldCircle.Center).Normalize()) * force;
				target.Physics.Body.ApplyLinearImpulse(worldImpulse);
			}
		}
	}

	/// <summary>
	/// Pushes resource nuggets in range of the effect.
	/// </summary>
	private void PushNuggets(SimRoot sim, Circle worldCircle, float impulse, float falloff, Direction direction)
	{
		using TempList<Nugget> targets = TempList<Nugget>.Alloc();
		sim.Nuggets.FindIntersectingWith(worldCircle, targets);
		float sqrMaxRadius = worldCircle.Radius.Squared();
		foreach (Nugget target in targets)
		{
			Vector2 targetLoc = target.DetWorldLocation;
			float sqrDist = targetLoc.DistanceSquaredTo(in worldCircle.Center);
			if (sqrDist < sqrMaxRadius && Filter.ValidateHitNugget(target))
			{
				float dist = worldCircle.Center.DistanceTo(in targetLoc);
				float t = ApplyFalloff(worldCircle.Radius, dist, falloff);
				float force = impulse * t;
				Vector2 worldImpulse = (UseEffectDirection ? Vector2.FromAngle(direction) : (targetLoc - worldCircle.Center).Normalize()) * force;
				target.LinearVelocity += worldImpulse;
			}
		}
	}

	private float ApplyFalloff(float maxDistance, float distance, float falloff)
	{
		return Mathx.Pow(InvertFalloff ? Mathx.InverseLerp(0f, maxDistance, distance) : Mathx.InverseLerp(maxDistance, 0f, distance), falloff);
	}
}
