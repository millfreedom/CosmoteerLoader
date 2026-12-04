using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

/// <summary>
/// Drains resources from parts in an area using an algorithm that drains objects nearest the epicenter first.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ExplosiveResourceDrain")]
[ReflectivePortableHashing(Explicit = true)]
internal class ExplosiveResourceDrainEffectRules : BaseExplosiveEffectRules<ExplosiveResourceDrainEffectRules.Proxy, ExplosiveResourceDrainEffectRules>
{
	/// <summary>
	/// A proxy for an ResourceStorage that can be drained by the explosion.
	/// </summary>
	public readonly struct Proxy : IProxy
	{
		private readonly object _obj;

		/// <summary>
		/// Gets the distance of the object.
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
				if (!(obj is IResourceStorage storage))
				{
					if (obj is ExplosiveResourceDrainSink sink)
					{
						return sink.AvailableDrainSink;
					}
					throw new Exception("Internal error.");
				}
				return storage.Resources;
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
				if (!(obj is IResourceStorage storage))
				{
					if (obj is ExplosiveResourceDrainSink sink)
					{
						return sink.Rules.AbsorbsResourceDrain.GetValue(sink.Part, 1f);
					}
					throw new Exception("Internal error.");
				}
				return storage.MaxResources;
			}
		}

		/// <summary>
		/// Gets the fraction of the slice's remaining point pool that can be applied to the proxied object.
		/// </summary>
		public float Absorption => 1f;

		/// <summary>
		/// Gets the ship that should be the new anchor, if any.
		/// </summary>
		public Ship? AnchorShip => ((PartComponent)_obj).Ship;

		/// <summary>
		/// Initializes a new Proxy for the specified ResourceStorage.
		/// </summary>
		public Proxy(object obj, float distance, Range<int> sliceRange)
		{
			_obj = obj;
			Distance = distance;
			SliceRange = sliceRange;
		}

		/// <summary>
		/// Returns the resistance to the effect of the proxied object.
		/// </summary>
		public float GetResistance(in ExplosiveResourceDrainEffectRules hitInfo)
		{
			if (!(_obj is ISimpleResourceStorage storage))
			{
				return 0f;
			}
			return storage.DrainResistance;
		}

		/// <summary>
		/// Applies the effect in the specified amount to the proxied object.
		/// </summary>
		public void OnHit(SimRoot sim, int amount, in EffectInfo effectInfo, HitEffectParams effectParams, in ExplosiveResourceDrainEffectRules effectRules)
		{
			object obj = _obj;
			if (!(obj is IResourceStorage storage))
			{
				if (!(obj is ExplosiveResourceDrainSink sink))
				{
					throw new Exception("Internal error.");
				}
				sink.RecordDrain(amount);
			}
			else
			{
				amount = (int)Mathx.Ceiling((float)amount * (1f - storage.DrainResistance));
				storage.AddResources(-amount);
			}
			if (effectRules.MediaEffectsOnDrain != null)
			{
				Part part = ((PartComponent)_obj).Part;
				Ship ship = part.Ship;
				Vector2 partCenter = ship.TransformPointToWorld(((Rect)part.Rect).Center);
				Direction partRot = ship.TransformRotationToWorld(part.Direction);
				MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(effectRules.MediaEffectsOnDrain, sim, partCenter, partRot, ship.WorldUniformScale);
				fx.Parameters.AddBuffs(effectParams.Buffs);
				fx.Parameters.FrameOfReference = ship.Physics.Body.GetLinearVelocityFromWorldPoint(partCenter);
				fx.Parameters.WorldVelocity = fx.Parameters.FrameOfReference;
				fx.Parameters.HitShip = ship;
				fx.Parameters.RoofOpacitySource = MediaEffectParams.ShipType.HitShip;
				fx.Parameters.SourceLocation = effectInfo.WorldLoc;
				fx.Parameters.SourceShip = effectParams.SourceShip;
				fx.Parameters.Intensity = (float)Mathx.Abs(amount) * effectRules.MediaEffectsOnDrainFactor;
				fx.Parameters.HitPart = part;
				fx.PlayOneShot();
			}
		}

		float IProxy.GetResistance(in ExplosiveResourceDrainEffectRules hitInfo)
		{
			return GetResistance(in hitInfo);
		}

		void IProxy.OnHit(SimRoot sim, int amount, in EffectInfo effectInfo, HitEffectParams effectParams, in ExplosiveResourceDrainEffectRules hitInfo)
		{
			OnHit(sim, amount, in effectInfo, effectParams, in hitInfo);
		}
	}

	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize]
	[PortableHash]
	public ModifiableInt TotalDrain;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly EffectFilter Filter = new EffectFilter(EffectFilter.Defaults.Enemy)
	{
		Shields = false
	};

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffectsOnDrain;

	[Serialize(Optional = true)]
	public float MediaEffectsOnDrainFactor = 1f;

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
		return (int)((float)TotalDrain.GetValue(effectParams) * factor);
	}

	/// <summary>
	/// Returns an object that will be passed to the proxy's OnHit() method.
	/// </summary>
	protected override ExplosiveResourceDrainEffectRules GetHitInfo(HitEffectParams effectParams)
	{
		return this;
	}

	/// <summary>
	/// Fills the specified list with all of the objects that could potentially be effected by the explosion.
	/// </summary>
	protected override void FindAffectedObjects(List<Proxy> objects, EffectInfo effectInfo, float maxRadius, HitEffectParams effectParams)
	{
		if (Filter.Ships)
		{
			FindDrainableStorages(objects, effectParams.Sim, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, effectInfo, maxRadius);
		}
		if (Filter.Shields)
		{
			FindDrainableShields(objects, effectParams.Sim, effectInfo, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, maxRadius);
		}
	}

	/// <summary>
	/// Fills the specified list with all of the resource storages that could potentially be drained by this effect.
	/// </summary>
	private void FindDrainableStorages(List<Proxy> objects, SimRoot sim, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, EffectInfo effectInfo, float maxRadius)
	{
		Circle worldCircle = new Circle(in effectInfo.WorldLoc, maxRadius);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		sim.Ships.DetFindIntersectingWith(worldCircle, ships);
		foreach (Ship ship in ships)
		{
			if (Filter.ValidateHitShip(ship, sourceShip, sourcePlayerIndex, targetShip))
			{
				FindDrainableStoragesOnShip(objects, ship, effectInfo, sourceShip, sourcePlayerIndex, targetShip, flags, maxRadius);
			}
		}
	}

	/// <summary>
	/// Fills the specified list with all of the resource storages on the specified ship that could potentially be drained by this effect.
	/// </summary>
	private void FindDrainableStoragesOnShip(List<Proxy> objects, Ship ship, EffectInfo effectInfo, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, HitEffectFlags flags, float maxRadius)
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
				Part part = ship.Parts[x, y, PartRectType.Physical];
				if (part == null || !Filter.ValidateHitShipAndPart(ship, part, sourceShip, sourcePlayerIndex, targetShip, flags))
				{
					continue;
				}
				foreach (ISimpleResourceStorage storage in BaseResourceStorage.GetAllSimpleStoragesOfTypeOnPart(ResourceType, part))
				{
					if (storage.IsDrainable)
					{
						RotRect rr = ship.DetTransformShapeToWorld(new RotRect((Vector2)cell, in Vector2.One, Direction.Zero));
						Proxy proxy = new Proxy(storage, rr.DistanceTo(in effectInfo.WorldLoc), GetSliceRange(rr, effectInfo));
						objects.Add(proxy);
					}
				}
				foreach (ExplosiveResourceDrainSink sink in ExplosiveResourceDrainSink.GetAllOfTypeOnPart(ResourceType, part))
				{
					RotRect rr2 = ship.DetTransformShapeToWorld(new RotRect((Vector2)cell, in Vector2.One, Direction.Zero));
					Proxy proxy2 = new Proxy(sink, rr2.DistanceTo(in effectInfo.WorldLoc), GetSliceRange(rr2, effectInfo));
					objects.Add(proxy2);
				}
			}
		}
	}

	/// <summary>
	/// Fills the specified list with all of the shield resource storages that could potentially be drained by this effect.
	/// </summary>
	private void FindDrainableShields(List<Proxy> objects, SimRoot sim, EffectInfo effectInfo, Ship? sourceShip, int? sourcePlayerIndex, Ship? targetShip, float maxRadius)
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
			if (arcShield.ResourceStorage == null || arcShield.ResourceStorage.ResourceType != ResourceType)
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
				Vector2 bulletLoc = circle.FindPointAtDirection(angle);
				Vector2 v = circle2.FindPointAtDirection(angle);
				if (arcShield.ValidateShieldHit(bulletLoc, (v - effectInfo.WorldLoc).Normalize() * 1000000f))
				{
					float num3 = bulletLoc.DistanceSquaredTo(in effectInfo.WorldLoc);
					if (num3 < sqrMaxRadius)
					{
						Angle angle2 = detWorldSector.Arc.NearEdge + (float)i * num2;
						Angle angle3 = detWorldSector.Arc.NearEdge + (float)(i + 1) * num2;
						Vector2 point = circle2.FindPointAtDirection(angle2);
						Vector2 point2 = circle2.FindPointAtDirection(angle3);
						Proxy item = new Proxy(arcShield.ResourceStorage, Mathx.Sqrt(num3), GetSliceRange(new Segment(in point, in point2), effectInfo));
						objects.Add(item);
					}
				}
			}
			return true;
		}, ref aabb, Category.Cat9);
	}
}
