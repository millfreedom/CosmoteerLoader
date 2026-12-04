using System;
using System.Collections.Generic;
using System.ComponentModel;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Statuses;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Applies damage over an area using an algorithm that damages objects nearest the epicenter first.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ExplosiveDamage")]
[ReflectivePortableHashing(Explicit = true)]
internal class ExplosiveDamageEffectRules : BaseExplosiveEffectRules<ExplosiveDamageEffectRules.Proxy, ExplosiveDamageEffectRules.HitInfo>
{
	/// <summary>
	/// A proxy for a part, shield, or bullet that can be damaged by the explosion.
	/// </summary>
	public readonly struct Proxy : IProxy
	{
		private readonly object _obj;

		private readonly IntVector2 _cell;

		private readonly Vector2 _shieldPoint;

		private readonly bool _blocksAllDamage;

		/// <summary>
		/// Gets the distance of the object from the center of the blast.
		/// </summary>
		public float Distance { get; }

		/// <summary>
		/// Gets the range of slices that can contribute effect points to the proxied object.
		/// </summary>
		public Range<int> SliceRange { get; }

		/// <summary>
		/// Gets the number of effect points remaining in the object.
		/// </summary>
		public int RemainingPoints
		{
			get
			{
				object obj = _obj;
				if (!(obj is Part part))
				{
					if (!(obj is ArcShield shield))
					{
						if (!(obj is BulletTargetable bt))
						{
							if (obj is SpaceCrew sc)
							{
								return sc.Health;
							}
							throw new Exception("Internal error.");
						}
						return bt.Health;
					}
					return shield.EffectiveHealth;
				}
				return part.Health;
			}
		}

		/// <summary>
		/// Gets the maximum number of effect points that the proxied object can have.
		/// </summary>
		public int MaxPoints
		{
			get
			{
				object obj = _obj;
				if (!(obj is Part part))
				{
					if (!(obj is ArcShield shield))
					{
						if (!(obj is BulletTargetable bt))
						{
							if (obj is SpaceCrew sc)
							{
								return sc.Rules.Health;
							}
							throw new Exception("Internal error.");
						}
						return bt.Rules.Health.GetValue(bt.Bullet, 1f);
					}
					return shield.MaxEffectiveHealth;
				}
				return part.Rules.MaxHealth;
			}
		}

		/// <summary>
		/// Gets the fraction of the slice's remaining point pool that can be applied to the proxied object.
		/// </summary>
		public float Absorption
		{
			get
			{
				object obj = _obj;
				if (!(obj is Part part))
				{
					if (!(obj is ArcShield shield))
					{
						if (!(obj is BulletTargetable bt))
						{
							if (obj is SpaceCrew)
							{
								return 1f;
							}
							throw new Exception("Internal error.");
						}
						return bt.Rules.ExplosiveDamageAbsorption.GetValue(bt.Bullet, 1f);
					}
					return shield.GetExplosiveDamageAbsorption();
				}
				return part.GetExplosiveDamageAbsorption();
			}
		}

		/// <summary>
		/// Gets the ship that should be the new anchor, if any.
		/// </summary>
		public Ship? AnchorShip
		{
			get
			{
				object obj = _obj;
				if (!(obj is Part part))
				{
					if (!(obj is ArcShield shield))
					{
						if (obj is BulletTargetable || obj is SpaceCrew)
						{
							return null;
						}
						throw new Exception("Internal error.");
					}
					return shield.Ship;
				}
				return part.Ship;
			}
		}

		/// <summary>
		/// Initializes a new Proxy.
		/// </summary>
		public Proxy(object obj, float distance, Range<int> sliceRange, IntVector2 cell = default(IntVector2), Vector2 shieldPoint = default(Vector2), bool blocksAllDamage = false)
		{
			_obj = obj;
			_cell = cell;
			_blocksAllDamage = blocksAllDamage;
			_shieldPoint = shieldPoint;
			Distance = distance;
			SliceRange = sliceRange;
		}

		/// <summary>
		/// Returns the resistance to the effect of the proxied object.
		/// </summary>
		public float GetResistance(in HitInfo hitInfo)
		{
			if (_blocksAllDamage)
			{
				return 1f;
			}
			object obj = _obj;
			if (!(obj is Part part))
			{
				if (!(obj is ArcShield shield))
				{
					if (!(obj is BulletTargetable bt))
					{
						if (obj is SpaceCrew)
						{
							return 0f;
						}
						throw new Exception("Internal error.");
					}
					return bt.GetDamageResistance(hitInfo.DamageType);
				}
				return shield.GetDamageResistance(hitInfo.DamageType);
			}
			return part.GetDamageResistance(hitInfo.DamageType, null);
		}

		/// <summary>
		/// Inflicts damage on the proxied object.
		/// </summary>
		public void OnHit(SimRoot sim, int amount, in EffectInfo effectInfo, HitEffectParams effectParams, in HitInfo hitInfo)
		{
			object obj = _obj;
			if (!(obj is Part part))
			{
				if (!(obj is ArcShield shield))
				{
					if (!(obj is BulletTargetable bt))
					{
						if (!(obj is SpaceCrew sc))
						{
							throw new Exception("Internal error.");
						}
						if (hitInfo.CrewKillChance >= 1f || sim.Rand.Single(0f, Mathx.BitDecrement(1f)) < hitInfo.CrewKillChance)
						{
							sc.OnHit(amount);
						}
					}
					else
					{
						bt.OnHit(amount, hitInfo.DamageType);
					}
				}
				else
				{
					if (!hitInfo.ImpulsePerDamage.Equals(0f) && shield.Ship != null)
					{
						ApplyImpulse(shield.Ship, _shieldPoint, effectInfo.WorldLoc, amount, hitInfo.ImpulsePerDamage);
					}
					shield.OnHit(_shieldPoint, amount, hitInfo.DamageType);
				}
			}
			else
			{
				if (!hitInfo.ImpulsePerDamage.Equals(0f) && part.Ship != null)
				{
					ApplyImpulse(part.Ship, part.Ship.DetTransformPointToWorld((Vector2)_cell + Vector2.Half), effectInfo.WorldLoc, amount, hitInfo.ImpulsePerDamage);
				}
				bool spawnUnderlying = hitInfo.SpawnUnderlying && (effectParams.Flags & HitEffectFlags.DontSpawnUnderlying) == 0;
				part.OnHit(amount, hitInfo.DamageType, null, spawnUnderlying);
				_TryApplyStatus(in hitInfo, part, _cell);
			}
			void _TryApplyStatus(in HitInfo reference, Part part2, IntVector2 cell)
			{
				if (!(reference.StatusChancePerDamage <= 0f) && part2.Ship != null && reference.StatusType != null)
				{
					float chance = reference.StatusChancePerDamage * (float)amount;
					if (!(sim.Rand.Single() > chance))
					{
						float baseStatusValue = Mathx.Lerp(reference.StatusValue, sim.Rand.Single());
						float value = reference.StatusType.ConvertValueToRaw(reference.StatusValueIsPerDamage ? (baseStatusValue * (float)amount) : baseStatusValue, reference.StatusValueType);
						float duration = (reference.StatusDurationIsPerDamage ? (reference.StatusDuration * (float)amount) : reference.StatusDuration);
						switch (reference.StatusType.Layer)
						{
						case StatusLayer.Tile:
							part2.Ship.Statuses.ApplyStatus(reference.StatusType, cell, duration, value, null, null, null);
							break;
						case StatusLayer.Part:
							part2.Ship.Statuses.ApplyStatus(reference.StatusType, part2, duration, value, null, null, null);
							break;
						default:
							throw new InvalidEnumArgumentException("Layer");
						}
					}
				}
			}
		}

		/// <summary>
		/// Applies the explosive impulse to the ship.
		/// </summary>
		private static void ApplyImpulse(Ship ship, Vector2 worldPoint, Vector2 explosionCenter, int damage, float impulsePerDamage)
		{
			Body body = ship.Physics.Body;
			if (body != null)
			{
				float impulseAmount = (float)damage * impulsePerDamage;
				body.ApplyLinearImpulse((worldPoint - explosionCenter).Normalize() * impulseAmount, worldPoint);
			}
		}

		float IProxy.GetResistance(in HitInfo hitInfo)
		{
			return GetResistance(in hitInfo);
		}

		void IProxy.OnHit(SimRoot sim, int amount, in EffectInfo effectInfo, HitEffectParams effectParams, in HitInfo hitInfo)
		{
			OnHit(sim, amount, in effectInfo, effectParams, in hitInfo);
		}
	}

	/// <summary>
	/// Stores information that will be passed to the proxy's OnHit() method.
	/// </summary>
	public struct HitInfo
	{
		public StatusType? StatusType;

		public float StatusChancePerDamage;

		public Range<float> StatusValue;

		public StatusValueType StatusValueType;

		public bool StatusValueIsPerDamage;

		public float StatusDuration;

		public bool StatusDurationIsPerDamage;

		public float ImpulsePerDamage;

		public float CrewKillChance;

		public ID<DamageType> DamageType;

		public bool SpawnUnderlying;
	}

	[Serialize]
	[PortableHash]
	public ModifiableInt TotalDamage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<DamageType> DamageType = Cosmoteer.DamageType.Explosive;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SpawnUnderlying = true;

	[PortableHash]
	public StatusType? StatusType;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat StatusChancePerNDamage = 0f;

	/// <summary>
	/// The range to randomly sample from when applying the status.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableFloat> StatusValue = new Range<ModifiableFloat>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public StatusValueType StatusValueType;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool StatusValueIsPerNDamage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat StatusDuration = -1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool StatusDurationIsPerNDamage;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ImpulsePerNDamage = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public int NDamage = 1;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy)
	{
		Bullets = false
	};

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat CrewKillChance = 1f;

	[GenericConstructor]
	protected ExplosiveDamageEffectRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this);
		ID<StatusType>? iD = reader.ReadOptionalFromPath<ID<StatusType>?>("StatusType", null);
		if (iD.HasValue)
		{
			ID<StatusType> statusTypeID = iD.GetValueOrDefault();
			Cosmoteer.Ships.Statuses.StatusType.ResolveStatusType(statusTypeID, (StatusType statusType) =>
			{
				StatusType = statusType;
			});
		}
	}

	/// <summary>
	/// Returns the total amount of the effect, not taking into consideration the effect scale.
	/// </summary>
	protected override int GetTotalAmount(HitEffectParams effectParams)
	{
		float factor;
		if (effectParams.HitShip != null)
		{
			factor = effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, effectParams.HitShip);
		}
		else if (effectParams.HitBullet != null)
		{
			factor = effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, effectParams.HitBullet);
		}
		else
		{
			factor = ((effectParams.HitCrew == null) ? 1f : effectParams.Sim.Mode.GetDamageFactor(effectParams.SourceShip, effectParams.HitCrew));
		}
		return (int)((float)TotalDamage.GetValue(effectParams) * factor);
	}

	/// <summary>
	/// Returns an object that will be passed to the proxy's OnHit() method.
	/// </summary>
	protected override HitInfo GetHitInfo(HitEffectParams effectParams)
	{
		HitInfo hitInfo = default;
		hitInfo.StatusType = StatusType;
		hitInfo.ImpulsePerDamage = ImpulsePerNDamage.GetValue(effectParams) / (float)NDamage;
		hitInfo.CrewKillChance = CrewKillChance.GetValue(effectParams);
		hitInfo.DamageType = DamageType;
		hitInfo.SpawnUnderlying = SpawnUnderlying;
		hitInfo.StatusValueType = StatusValueType;
		if (StatusType != null)
		{
			hitInfo.StatusChancePerDamage = StatusChancePerNDamage.GetValue(effectParams) / (float)NDamage;
			Range<float> statusValueRange = StatusValue.GetModifiedRange<ModifiableFloat, float>(effectParams);
			hitInfo.StatusValue = (StatusValueIsPerNDamage ? new Range<float>(statusValueRange.Min / (float)NDamage, statusValueRange.Max / (float)NDamage) : statusValueRange);
			hitInfo.StatusValueIsPerDamage = StatusValueIsPerNDamage;
			float statusDuration = StatusDuration.GetValue(effectParams);
			hitInfo.StatusDuration = (StatusDurationIsPerNDamage ? (statusDuration / (float)NDamage) : statusDuration);
			hitInfo.StatusDurationIsPerDamage = StatusDurationIsPerNDamage;
		}
		else
		{
			hitInfo.StatusChancePerDamage = 0f;
			hitInfo.StatusValue = 0f;
			hitInfo.StatusValueIsPerDamage = false;
			hitInfo.StatusDuration = 0f;
			hitInfo.StatusDurationIsPerDamage = false;
		}
		return hitInfo;
	}

	/// <summary>
	/// Fills the specified list with all of the objects that could potentially be effected by the explosion.
	/// </summary>
	protected override void FindAffectedObjects(List<Proxy> objects, EffectInfo effectInfo, float maxRadius, HitEffectParams effectParams)
	{
		if (Filter.Ships)
		{
			FindDamageableParts(objects, effectParams.Sim, effectInfo, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, maxRadius);
		}
		if (Filter.Shields)
		{
			FindDamageableShields(objects, effectParams.Sim, effectInfo, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, maxRadius);
		}
		if (Filter.Bullets)
		{
			FindDamageableBullets(objects, effectParams.Sim, effectInfo, effectParams.SourceShip, maxRadius);
		}
		if (Filter.Crew)
		{
			FindDamageableCrew(objects, effectParams.Sim, effectInfo, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, maxRadius);
		}
	}

	/// <summary>
	/// Finds all of the ship parts that could be damaged by the effect.
	/// </summary>
	private void FindDamageableParts(List<Proxy> objects, SimRoot sim, EffectInfo effectInfo, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, float maxRadius)
	{
		Circle worldCircle = new Circle(in effectInfo.WorldLoc, maxRadius);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		sim.Ships.DetFindIntersectingWith(worldCircle, ships);
		foreach (Ship ship in ships)
		{
			if (Filter.ValidateHitShip(ship, sourceShip, sourcePlayerIndex, targetShip))
			{
				FindDamageablePartsOnShip(objects, ship, sourceShip, sourcePlayerIndex, targetShip, flags, effectInfo, maxRadius);
			}
		}
	}

	/// <summary>
	/// Finds all of the parts on the specified ship that could be damaged by the effect.
	/// </summary>
	private void FindDamageablePartsOnShip(List<Proxy> objects, Ship ship, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, EffectInfo effectInfo, float maxRadius)
	{
		Vector2 shipLoc = ship.DetTransformPointFromWorld(effectInfo.WorldLoc);
		maxRadius /= ship.WorldUniformScale;
		int xMin = (int)Mathx.Floor(shipLoc.X - maxRadius);
		int xMax = (int)Mathx.Floor(shipLoc.X + maxRadius);
		int yMin = (int)Mathx.Floor(shipLoc.Y - maxRadius);
		int yMax = (int)Mathx.Floor(shipLoc.Y + maxRadius);
		float sqrMaxRadius = maxRadius.Squared();
		for (int y = yMin; y <= yMax; y++)
		{
			for (int x = xMin; x <= xMax; x++)
			{
				IntVector2 cell = new IntVector2(x, y);
				float sqrDist = ((Vector2)cell + Vector2.Half).DistanceSquaredTo(in shipLoc);
				if (!(sqrDist < sqrMaxRadius))
				{
					continue;
				}
				Part part = ship.Parts[cell, PartRectType.Physical];
				if (part != null)
				{
					bool valid = Filter.ValidateHitShipAndPart(ship, part, sourceShip, sourcePlayerIndex, targetShip, flags);
					if (valid || part.Rules.HealthType != HealthType.Structural)
					{
						RotRect rr = ship.DetTransformShapeToWorld(new RotRect((Vector2)cell, in Vector2.One, Direction.Zero));
						float distance = rr.DistanceTo(in effectInfo.WorldLoc);
						Range<int> sliceRange = GetSliceRange(rr, effectInfo);
						IntVector2 cell2 = cell;
						bool blocksAllDamage = !valid;
						Proxy proxy = new Proxy(part, distance, sliceRange, cell2, default, blocksAllDamage);
						objects.Add(proxy);
					}
				}
			}
		}
	}

	/// <summary>
	/// Finds all of the shields that could be damaged by the effect.
	/// </summary>
	private void FindDamageableShields(List<Proxy> objects, SimRoot sim, EffectInfo effectInfo, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, float maxRadius)
	{
		float sqrMaxRadius = maxRadius.Squared();
		AABB aabb = new Circle(in effectInfo.WorldLoc, maxRadius).BoundingRect;
		sim.PhysicsWorld.QueryAABB((Fixture fixture) =>
		{
			ArcShield arcShield = (ArcShield)fixture.UserData;
			if (arcShield.Sim != sim)
			{
				return true;
			}
			Sector detWorldSector = arcShield.DetWorldSector;
			Circle circle = arcShield.DetWorldSector.Circle;
			Circle circle2 = new Circle(in circle.Center, circle.Radius - 0.5f);
			if (circle.DistanceTo(in effectInfo.WorldLoc) >= maxRadius)
			{
				return true;
			}
			if (circle2.Contains(in effectInfo.WorldLoc))
			{
				return true;
			}
			if (!Filter.ValidateHitShield(arcShield, sourceShip, sourcePlayerIndex, targetShip))
			{
				return true;
			}
			float arcLength = detWorldSector.ArcLength;
			int num = (int)Mathx.Ceiling(arcLength);
			float num2 = (float)detWorldSector.Arc.Width / (float)num;
			for (int i = 0; i < num; i++)
			{
				Angle angle = detWorldSector.Arc.NearEdge + ((float)i + 0.5f) * num2;
				Vector2 vector = circle.FindPointAtDirection(angle);
				Vector2 v = circle2.FindPointAtDirection(angle);
				if (arcShield.ValidateShieldHit(vector, (v - effectInfo.WorldLoc).Normalize() * 1000000f))
				{
					float num3 = vector.DistanceSquaredTo(in effectInfo.WorldLoc);
					if (num3 < sqrMaxRadius)
					{
						Angle angle2 = detWorldSector.Arc.NearEdge + (float)i * num2;
						Angle angle3 = detWorldSector.Arc.NearEdge + (float)(i + 1) * num2;
						Vector2 point = circle2.FindPointAtDirection(angle2);
						Vector2 point2 = circle2.FindPointAtDirection(angle3);
						float distance = Mathx.Sqrt(num3);
						Range<int> sliceRange = GetSliceRange(new Segment(in point, in point2), effectInfo);
						Vector2 shieldPoint = vector;
						Proxy item = new Proxy(arcShield, distance, sliceRange, default, shieldPoint);
						objects.Add(item);
					}
				}
			}
			return true;
		}, ref aabb, Category.Cat9);
	}

	/// <summary>
	/// Finds all of the bullets that could be damaged by the effect.
	/// </summary>
	private void FindDamageableBullets(List<Proxy> objects, SimRoot sim, EffectInfo effectInfo, Ship? sourceShip, float maxRadius)
	{
		Circle worldCircle = new Circle(in effectInfo.WorldLoc, maxRadius);
		using TempList<Geo<BulletTargetable, Vector2>> targets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		sim.Bullets.TargetableBullets.FindIntersectsWith(worldCircle, targets);
		float sqrMaxRadius = maxRadius.Squared();
		foreach (Geo<BulletTargetable, Vector2> item in targets)
		{
			item.Deconstruct(out var obj, out var pos);
			BulletTargetable target = obj;
			Vector2 targetLoc = pos;
			float sqrDist = targetLoc.DistanceSquaredTo(in effectInfo.WorldLoc);
			if (sqrDist < sqrMaxRadius && Filter.ValidateHitBullet(target, sourceShip))
			{
				float distance = effectInfo.WorldLoc.DistanceTo(in targetLoc);
				Range<int> sliceRange = GetSliceRange(targetLoc, effectInfo);
				pos = default;
				Proxy proxy = new Proxy(target, distance, sliceRange, default, pos);
				objects.Add(proxy);
			}
		}
	}

	/// <summary>
	/// Finds all of the crew that could be damaged by the effect.
	/// </summary>
	private void FindDamageableCrew(List<Proxy> objects, SimRoot sim, EffectInfo effectInfo, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, float maxRadius)
	{
		Circle worldCircle = new Circle(in effectInfo.WorldLoc, maxRadius);
		using TempList<SpaceCrew> targets = TempList<SpaceCrew>.Alloc();
		sim.Crew.DetFindSpaceCrewIntersectingWith(worldCircle, targets);
		float sqrMaxRadius = maxRadius.Squared();
		foreach (SpaceCrew target in targets)
		{
			Vector2 targetLoc = target.DetWorldLocation;
			float sqrDist = targetLoc.DistanceSquaredTo(in effectInfo.WorldLoc);
			if (sqrDist < sqrMaxRadius && Filter.ValidateHitCrew(target, sourceShip, sourcePlayerIndex, targetShip))
			{
				Proxy proxy = new Proxy(target, effectInfo.WorldLoc.DistanceTo(in targetLoc), GetSliceRange(targetLoc, effectInfo));
				objects.Add(proxy);
			}
		}
	}
}
