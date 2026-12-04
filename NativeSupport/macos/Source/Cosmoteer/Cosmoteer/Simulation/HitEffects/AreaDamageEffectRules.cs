using System;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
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
/// Applies damage over an area.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "AreaDamage")]
[ReflectivePortableHashing(Explicit = true)]
internal class AreaDamageEffectRules : HitEffectRules
{
	[Serialize]
	[PortableHash]
	public ModifiableInt Damage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DamagePerTileHealth = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<DamageType> DamageType = Cosmoteer.DamageType.Default;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SpawnUnderlying = true;

	[Serialize]
	[PortableHash]
	public ModifiableFloat Radius;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType RectType = PartRectType.Physical;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat Falloff = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableTime Delay = 0f;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy)
	{
		Bullets = false
	};

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat CrewKillChance = 1f;

	/// <summary>
	/// Applies this hit effect to the game simulation.
	/// </summary>
	public override async void DoEffect(HitEffectParams effectParams)
	{
		if (effectParams == null)
		{
			throw new ArgumentNullException("effectParams");
		}
		int damage = Damage.GetValue(effectParams);
		float scaledDamagePerTileHealth = DamagePerTileHealth.GetValue(effectParams);
		float radius = Radius.GetValue(effectParams);
		if ((damage == 0 && scaledDamagePerTileHealth == 0f) || radius <= 0f)
		{
			return;
		}
		using (effectParams.Retain())
		{
			Circle worldCircle = new Circle(await DoDelay(Delay.GetValue(effectParams), effectParams.WorldPoint, effectParams.HitShip, effectParams.Sim), radius);
			using (effectParams.Sim.PushCurrentActionSourcePlayer(effectParams))
			{
				float falloff = Falloff.GetValue(effectParams);
				if (Filter.Shields)
				{
					DamageShields(effectParams.Sim, worldCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, damage, falloff);
				}
				if (Filter.Ships)
				{
					bool spawnUnderlying = SpawnUnderlying && (effectParams.Flags & HitEffectFlags.DontSpawnUnderlying) == 0;
					DamageShips(effectParams.Sim, worldCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, damage, scaledDamagePerTileHealth, falloff, spawnUnderlying);
				}
				if (Filter.Bullets)
				{
					DamageBullets(effectParams.Sim, worldCircle, effectParams.SourceShip, damage, falloff);
				}
				if (Filter.Crew)
				{
					DamageCrew(effectParams.Sim, worldCircle, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, damage, falloff, CrewKillChance.GetValue(effectParams));
				}
			}
		}
	}

	/// <summary>
	/// Damages ships in the blast.
	/// </summary>
	private void DamageShips(SimRoot sim, Circle worldCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, int damage, float damagePerTileHealth, float falloff, bool spawnUnderlying)
	{
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		sim.Ships.DetFindIntersectingWith(worldCircle, ships);
		foreach (Ship ship in ships)
		{
			if (Filter.ValidateHitShip(ship, sourceShip, sourcePlayerIndex, targetShip))
			{
				Circle shipCircle = ship.DetTransformShapeFromWorld(worldCircle);
				DamageShip(sim, ship, shipCircle, sourceShip, sourcePlayerIndex, targetShip, flags, damage, damagePerTileHealth, falloff, spawnUnderlying);
			}
		}
	}

	/// <summary>
	/// Inflicts damage against parts with a certain kind of health.
	/// </summary>
	private void DamageShip(SimRoot sim, Ship ship, Circle shipCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, int damagePerTile, float scaledDamagePerTileHealth, float falloff, bool spawnUnderlying)
	{
		int xMin = (int)Mathx.Floor(shipCircle.Center.X - shipCircle.Radius);
		int xMax = (int)Mathx.Floor(shipCircle.Center.X + shipCircle.Radius);
		int yMin = (int)Mathx.Floor(shipCircle.Center.Y - shipCircle.Radius);
		int yMax = (int)Mathx.Floor(shipCircle.Center.Y + shipCircle.Radius);
		shipCircle.Radius *= ship.Rules.ShipScale;
		float sqrRadius = shipCircle.Radius.Squared();
		using TempList<(IntVector2, float)> cellsToDamage = TempList<(IntVector2, float)>.Alloc();
		for (int y = yMin; y <= yMax; y++)
		{
			for (int x = xMin; x <= xMax; x++)
			{
				float sqrDist = new Vector2((float)x + 0.5f, (float)y + 0.5f).DistanceSquaredTo(in shipCircle.Center);
				if (sqrDist < sqrRadius)
				{
					cellsToDamage.Add((new IntVector2(x, y), sqrDist));
				}
			}
		}
		cellsToDamage.Sort(((IntVector2 Cell, float SqrDist) a, (IntVector2 Cell, float SqrDist) b) => a.SqrDist.CompareTo(b.SqrDist));
		for (int i = 0; i < cellsToDamage.Count; i++)
		{
			IntVector2 cell = cellsToDamage[i].Item1;
			Part part = ship.Parts[cell, RectType];
			if (part != null && Filter.ValidateHitShipAndPart(ship, part, sourceShip, sourcePlayerIndex, targetShip, flags))
			{
				float dist = Mathx.Sqrt(cellsToDamage[i].Item2);
				float t = Mathx.Pow(Mathx.InverseLerp(shipCircle.Radius, 0f, dist), falloff);
				int dmg = (int)(scaledDamagePerTileHealth * part.Rules.HealthPerTile + (float)damagePerTile * t * sim.Mode.GetDamageFactor(sourceShip, ship));
				if (dmg != 0)
				{
					part.OnHit(dmg, DamageType, null, spawnUnderlying);
				}
			}
		}
	}

	/// <summary>
	/// Damages shields in the blast.
	/// </summary>
	private void DamageShields(SimRoot sim, Circle worldCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, int damagePerMeter, float falloff)
	{
		AABB aabb = worldCircle.BoundingRect;
		TempList<(ArcShield Shield, float Dist)> shieldsToDamage = TempList<(ArcShield, float)>.Alloc();
		try
		{
			sim.PhysicsWorld.QueryAABB((Fixture fixture) =>
			{
				ArcShield arcShield = (ArcShield)fixture.UserData;
				if (arcShield.Sim != sim)
				{
					return true;
				}
				Circle circle = arcShield.DetWorldSector.Circle;
				float num = circle.DistanceTo(in worldCircle.Center);
				if (num >= worldCircle.Radius)
				{
					return true;
				}
				if (!Filter.ValidateHitShield(arcShield, sourceShip, sourcePlayerIndex, targetShip))
				{
					return true;
				}
				if (!arcShield.ValidateShieldHit(worldCircle.Center, null))
				{
					return true;
				}
				shieldsToDamage.Add((arcShield, num));
				return true;
			}, ref aabb, Category.Cat9);
			shieldsToDamage.Sort(((ArcShield Shield, float Dist) tuple, (ArcShield Shield, float Dist) b) => tuple.Dist.CompareTo(b.Dist));
			float sqrRadius = worldCircle.Radius.Squared();
			for (int i = 0; i < shieldsToDamage.Count; i++)
			{
				ArcShield shield = shieldsToDamage[i].Shield;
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
						float t = Mathx.Pow(Mathx.InverseLerp(worldCircle.Radius, 0f, dist), falloff);
						int dmg = (int)((float)damagePerMeter * t * distPerPoint * sim.Mode.GetDamageFactor(sourceShip, shield.Ship));
						if (dmg != 0)
						{
							shield.OnHit(shieldPoint, dmg, DamageType);
						}
					}
				}
			}
		}
		finally
		{
			if (shieldsToDamage != null)
			{
				((IDisposable)shieldsToDamage).Dispose();
			}
		}
	}

	/// <summary>
	/// Damages bullets in the blast.
	/// </summary>
	private void DamageBullets(SimRoot sim, Circle worldCircle, Ship? sourceShip, int damage, float falloff)
	{
		using TempList<Geo<BulletTargetable, Vector2>> targets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		sim.Bullets.TargetableBullets.FindIntersectsWith(worldCircle, targets);
		float sqrRadius = worldCircle.Radius.Squared();
		foreach (Geo<BulletTargetable, Vector2> item in targets)
		{
			var (target, targetLoc) = item;
			float sqrDist = targetLoc.DistanceSquaredTo(in worldCircle.Center);
			if (sqrDist < sqrRadius && Filter.ValidateHitBullet(target, sourceShip))
			{
				float dist = worldCircle.Center.DistanceTo(in targetLoc);
				float t = Mathx.Pow(Mathx.InverseLerp(worldCircle.Radius, 0f, dist), falloff);
				int dmg = (int)((float)damage * t * sim.Mode.GetDamageFactor(sourceShip, target));
				if (dmg != 0)
				{
					target.OnHit(dmg, DamageType);
				}
			}
		}
	}

	/// <summary>
	/// Damages crew in the blast.
	/// </summary>
	private void DamageCrew(SimRoot sim, Circle worldCircle, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, int damage, float falloff, float crewKillChance)
	{
		using TempList<SpaceCrew> targets = TempList<SpaceCrew>.Alloc();
		sim.Crew.DetFindSpaceCrewIntersectingWith(worldCircle, targets);
		float sqrRadius = worldCircle.Radius.Squared();
		foreach (SpaceCrew target in targets)
		{
			Vector2 targetLoc = target.DetWorldLocation;
			float sqrDist = targetLoc.DistanceSquaredTo(in worldCircle.Center);
			if (sqrDist < sqrRadius && Filter.ValidateHitCrew(target, sourceShip, sourcePlayerIndex, targetShip) && (crewKillChance >= 1f || sim.Rand.Single(0f, Mathx.BitDecrement(1f)) < crewKillChance))
			{
				float dist = worldCircle.Center.DistanceTo(in targetLoc);
				float t = Mathx.Pow(Mathx.InverseLerp(worldCircle.Radius, 0f, dist), falloff);
				int dmg = (int)((float)damage * t * sim.Mode.GetDamageFactor(sourceShip, target));
				if (dmg != 0)
				{
					target.OnHit(dmg);
				}
			}
		}
	}
}
