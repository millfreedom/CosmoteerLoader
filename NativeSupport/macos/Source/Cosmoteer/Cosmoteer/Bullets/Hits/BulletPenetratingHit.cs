using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.CompilerServices;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Allows a bullet to hit and penetrate into an enemy ship.
/// </summary>
internal class BulletPenetratingHit : BulletComponent, IBulletComponentFactor
{
	private readonly record struct QueuedEffectData
	{
		public HitRules HitRules { get; init; }

		public float BaseEffectScale { get; init; }

		public MultiMediaEffectNode? MediaNode { get; init; }

		public HitEffectParams? HitParams { get; init; }

		public readonly Halfling.Geometry.Vector2? HitShipRelativePoint;

		public QueuedEffectData(HitRules HitRules, float BaseEffectScale, MultiMediaEffectNode? MediaNode, HitEffectParams? HitParams)
		{
			this.HitRules = HitRules;
			this.BaseEffectScale = BaseEffectScale;
			this.MediaNode = MediaNode;
			this.HitParams = HitParams;
			HitShipRelativePoint = HitParams?.HitShip?.DetTransformPointFromWorld(HitParams.WorldPoint);
		}

		[CompilerGenerated]
		public void Deconstruct(out HitRules HitRules, out float BaseEffectScale, out MultiMediaEffectNode? MediaNode, out HitEffectParams? HitParams)
		{
			HitRules = this.HitRules;
			BaseEffectScale = this.BaseEffectScale;
			MediaNode = this.MediaNode;
			HitParams = this.HitParams;
		}
	}

	private readonly IBulletComponentFactor? _factorEffectsWith;

	[Serialize]
	private Ship? _hitShip;

	[Serialize(Optional = true)]
	private Part? _hitShieldPart;

	[Serialize(Optional = true)]
	private Part? _prevHitPart;

	[Serialize(Optional = true)]
	private Halfling.Geometry.Vector2? _prevLocOnHitShip;

	[Serialize(Optional = true)]
	private bool _alreadyHitOperational;

	[Serialize(Optional = true)]
	private bool _alreadyHitStructural;

	[Serialize(Optional = true)]
	private int _structuralHitCount;

	[Serialize]
	private float _penetrationRemaining;

	[Serialize(Optional = true)]
	private Time _timeSpawned;

	private Halfling.Geometry.Vector2? _contactPoint;

	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	private Dictionary<IntVector2, float>? _destroyedPartPenResistance;

	/// <summary>
	/// Whether enqueued hit effects should be aborted, generally due to a non-penetration death (e.g. <see cref="T:Cosmoteer.Bullets.Death.BulletDeathByDamagePool" />).
	/// </summary>
	private bool _abortHitEffects;

	/// <summary>
	/// Gets the rules for this BulletPenetratingHit component.
	/// </summary>
	public BulletPenetratingHitRules Rules { get; }

	/// <summary>
	/// Gets the factor provided by this bullet component.
	/// </summary>
	float IBulletComponentFactor.Factor
	{
		get
		{
			float basePenetration = Rules.Penetration.GetValue(Bullet, Bullet.EffectScale);
			float factor = ((basePenetration > 0f) ? Mathx.Max(_penetrationRemaining / basePenetration, 0f) : 1f);
			if (_factorEffectsWith != null)
			{
				factor *= _factorEffectsWith.Factor;
			}
			return factor;
		}
	}

	/// <summary>
	/// Creates a new BulletPenetratingHit component.
	/// </summary>
	public BulletPenetratingHit(Bullet b, BulletPenetratingHitRules rules)
		: base(b)
	{
		Rules = rules;
		_penetrationRemaining = Mathx.Max(rules.Penetration.GetValue(b, b.EffectScale), float.Epsilon);
		FixedUpdateBucket = 3;
		if (rules.FactorEffectsWith.HasValue)
		{
			_factorEffectsWith = (IBulletComponentFactor)b.ComponentsByID[rules.FactorEffectsWith.Value];
		}
		Bullet.Physics.CreatedBody += OnBodyCreated;
		b.Unparenting += delegate
		{
			if (_hitShip != null)
			{
				_hitShip.Unparenting -= OnHitShipRemoving;
				_hitShip = null;
				_destroyedPartPenResistance?.Clear();
				_structuralHitCount = 0;
			}
		};
	}

	/// <summary>
	/// Reads the state of this bullet component from the specified GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		if (_hitShip != null)
		{
			_hitShip.Unparenting += OnHitShipRemoving;
		}
	}

	/// <summary>
	/// Called when the physics body is created.
	/// </summary>
	private void OnBodyCreated(object? sender, EventArgs e)
	{
		_timeSpawned = Sim.LogicalTime;
		Body body = Bullet.Physics.Body;
		body.OnCollision += OnCollision;
		Category collisionCategories = Category.None;
		Category collidesWith = Category.Cat2 | Category.Cat3 | Category.Cat9;
		if (Rules.BulletCollisions.AffectsBullets)
		{
			collisionCategories |= Category.Cat8;
			collidesWith |= Category.Cat7;
			body.IsBullet = true;
		}
		if (Rules.CrewCollisions.AffectsCrew)
		{
			collidesWith |= Category.Cat10;
			body.IsBullet = true;
		}
		for (int i = 0; i < body.FixtureList.Count; i++)
		{
			Fixture f = body.FixtureList[i];
			f.CollisionCategories |= collisionCategories;
			f.CollidesWith |= collidesWith;
		}
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		if (_contactPoint.HasValue)
		{
			if (Bullet.IsMarkedForDestruction)
			{
				Bullet.Physics.Location = _contactPoint.Value;
			}
			_contactPoint = null;
		}
		if (!Bullet.IsMarkedForDestruction)
		{
			HandlePenetrationDamage();
		}
	}

	/// <summary>
	/// Handles penetration damage up to the current location.
	/// </summary>
	/// <returns>True if the bullet is still alive.</returns>
	private bool HandlePenetrationDamage()
	{
		if (_hitShip == null)
		{
			return true;
		}
		Halfling.Geometry.Vector2 newLocOnHitShip = _hitShip.DetTransformPointFromWorld(Bullet.Physics.Body.WorldCenter);
		Segment bulletPath;
		if (_prevLocOnHitShip.HasValue)
		{
			bulletPath = new Segment(_prevLocOnHitShip.Value, in newLocOnHitShip);
			using TempList<IntVector2> cells = TempList<IntVector2>.Alloc();
			bulletPath.Raytrace(cells);
			int i;
			for (i = 0; i < cells.Count; i++)
			{
				IntVector2 cell = cells[i];
				Part part = _hitShip.Parts[cell];
				if (part != null && _IsOverPart(part, cell, out var _))
				{
					if (part == _prevHitPart)
					{
						i++;
					}
					break;
				}
			}
			for (; i < cells.Count; i++)
			{
				if (!(_penetrationRemaining > 0f))
				{
					break;
				}
				IntVector2 cell2 = cells[i];
				Part part2 = _hitShip.Parts[cell2];
				Halfling.Geometry.Vector2? hitNormal2 = null;
				if (part2 != null && !_IsOverPart(part2, cell2, out hitNormal2))
				{
					part2 = null;
				}
				Halfling.Geometry.Vector2 shipPoint = bulletPath.FindClosestPoint((Halfling.Geometry.Vector2)cell2 + Halfling.Geometry.Vector2.Half);
				Halfling.Geometry.Vector2 worldPoint = _hitShip.DetTransformPointToWorld(shipPoint);
				if (part2 != null)
				{
					float prevPenetration = _penetrationRemaining;
					if (!Rules.PenetratesOperational && part2.Rules.HealthType == HealthType.Operational)
					{
						_penetrationRemaining = 0f;
					}
					else if (!Rules.PenetratesStructural && part2.Rules.HealthType == HealthType.Structural)
					{
						_penetrationRemaining = 0f;
					}
					else
					{
						float penFactor = ((part2.Rules.HealthType == HealthType.Operational) ? Rules.OperationalPenetrationFactor : Rules.StructuralPenetrationFactor);
						Dictionary<ID<PartCategory>, float> penFactors = Rules.PartCategoryPenetrationFactors;
						if (penFactors != null)
						{
							foreach (ID<PartCategory> partCategory in part2.Rules.TypeCategories)
							{
								if (penFactors.TryGetValue(partCategory, out var categoryPenFactor))
								{
									penFactor *= categoryPenFactor;
								}
							}
						}
						if (part2 != _prevHitPart && (_prevHitPart == null || _prevHitPart.IsWalledAgainst(part2, cell2, checkDoors: false)))
						{
							_penetrationRemaining -= part2.GetInitialPenetrationResistance(null) * penFactor;
						}
						else
						{
							_penetrationRemaining -= part2.GetContinuingPenetrationResistance() * penFactor;
						}
					}
					if (_penetrationRemaining <= 0f)
					{
						OnFinishedPenetratingPart(_hitShip, part2, worldPoint, hitNormal2, prevPenetration);
					}
					else
					{
						OnPenetratingPart(_hitShip, part2, worldPoint, hitNormal2, prevPenetration);
					}
				}
				if (_destroyedPartPenResistance != null && _destroyedPartPenResistance.TryGetValue(cell2, out var resist))
				{
					_penetrationRemaining -= resist;
					_destroyedPartPenResistance.Remove(cell2);
				}
				if (_penetrationRemaining <= 0f)
				{
					Bullet.MarkForDestruction(worldPoint, setBarrier: true);
				}
				_prevHitPart = part2;
			}
			if (_prevHitPart == null || !_prevHitPart.ExistsInSim(Sim))
			{
				_hitShip.Unparenting -= OnHitShipRemoving;
				_hitShip = null;
				_prevHitPart = null;
				_destroyedPartPenResistance?.Clear();
			}
		}
		_prevLocOnHitShip = newLocOnHitShip;
		return !Bullet.IsMarkedForDestruction;
		Halfling.Geometry.Vector2 _CalculateCellHitNormal(IntVector2 v)
		{
			AABB aabb = new AABB((Halfling.Geometry.Vector2)v, (Halfling.Geometry.Vector2)v + Halfling.Geometry.Vector2.One);
			RayCastInput input = new RayCastInput
			{
				Point1 = bulletPath.Point1,
				Point2 = bulletPath.Point2,
				MaxFraction = 1f,
				Radius = 0f
			};
			bool hit = aabb.RayCast(out var output, ref input);
			return _hitShip.TransformOffsetToWorld(output.Normal);
		}
		bool _IsOverPart(Part part3, IntVector2 p, out Halfling.Geometry.Vector2? reference)
		{
			if (part3.Rules.GenerateRectCollider && (part3.Rules.RectColliderRectType == PartRectType.Normal || part3.GetRect(part3.Rules.RectColliderRectType).Contains(in p)))
			{
				reference = (Rules.CalculateWorldHitNormals ? _CalculateCellHitNormal(p) : default(Halfling.Geometry.Vector2));
				return true;
			}
			IReadOnlyList<Fixture> customFixtures = part3.Ship.Physics.GetCustomFixtures(part3);
			if (customFixtures != null)
			{
				RayCastInput input = default;
				for (int j = 0; j < customFixtures.Count; j++)
				{
					Fixture f = customFixtures[j];
					if (f.Body != null)
					{
						input.Point1 = bulletPath.Point1;
						input.Point2 = bulletPath.Point2;
						input.MaxFraction = 1f;
						input.Radius = 0f;
						Transform identity = Transform.Identity;
						if (f.Shape.RayCast(out var output, ref input, ref identity, 0))
						{
							reference = (Rules.CalculateWorldHitNormals ? _hitShip.TransformOffsetToWorld(output.Normal) : default(Halfling.Geometry.Vector2));
							return true;
						}
					}
				}
			}
			reference = null;
			return false;
		}
	}

	/// <summary>
	/// Called when this bullet collides with another object.
	/// </summary>
	/// <returns>Whether the physics collisions should be handled.</returns>
	private bool OnCollision(Fixture ourFixture, Fixture theirFixture, Contact contact)
	{
		if (Bullet.IsMarkedForDestruction)
		{
			return false;
		}
		if (theirFixture.Body.UserData is Ship ship)
		{
			if (!Rules.FriendlyShipLowCollisions && (theirFixture.CollisionCategories & Category.Cat4) != 0 && Bullet.SourceShip != null && !ship.CanBeDamagedBy(Bullet.SourceShip, _GetNonSourceShipTarget(), HealthType.Structural))
			{
				return false;
			}
			if (!Rules.FriendlyShipHighCollisions && (theirFixture.CollisionCategories & Category.Cat5) != 0 && Bullet.SourceShip != null && !ship.CanBeDamagedBy(Bullet.SourceShip, _GetNonSourceShipTarget(), HealthType.Structural))
			{
				return false;
			}
			if (!Rules.NonFriendlyShipLowCollisions && (theirFixture.CollisionCategories & Category.Cat4) != 0 && (Bullet.SourceShip == null || ship.CanBeDamagedBy(Bullet.SourceShip, _GetNonSourceShipTarget(), HealthType.Structural)))
			{
				return false;
			}
			if (!Rules.NonFriendlyShipHighCollisions && (theirFixture.CollisionCategories & Category.Cat5) != 0 && (Bullet.SourceShip == null || ship.CanBeDamagedBy(Bullet.SourceShip, _GetNonSourceShipTarget(), HealthType.Structural)))
			{
				return false;
			}
			Part part = null;
			BaseCollider hitCollider = null;
			Halfling.Geometry.Vector2 worldCollisionPoint = GetWorldCollisionPoint(ourFixture, theirFixture);
			Time? sourcePartCollisionDelay = Rules.SourcePartCollisionDelay;
			if (sourcePartCollisionDelay.HasValue)
			{
				Time spcd = sourcePartCollisionDelay.GetValueOrDefault();
				if (Sim.LogicalTime <= _timeSpawned + spcd)
				{
					part = ship.Physics.GetContactPart(theirFixture, worldCollisionPoint, out hitCollider);
					if (part != null && part == Bullet.SourcePart)
					{
						return false;
					}
				}
			}
			bool bounce = false;
			if (part == null)
			{
				part = ship.Physics.GetContactPart(theirFixture, worldCollisionPoint, out hitCollider);
			}
			FixedArray2<System.Numerics.Vector2> points;
			if (part != null)
			{
				if ((ship != _hitShip || (_prevHitPart != null && part.Rules.HealthType == HealthType.Operational && _prevHitPart.Rules.HealthType == HealthType.Structural)) && HandlePenetrationDamage())
				{
					_contactPoint = worldCollisionPoint;
					if (Rules.PenetrationSpeed != null && part.Rules.HealthType == HealthType.Operational)
					{
						Halfling.Geometry.Vector2 ourVel = Bullet.Physics.LinearVelocity;
						Halfling.Geometry.Vector2 theirVel = ship.Physics.Body.GetLinearVelocityFromWorldPoint(worldCollisionPoint);
						Halfling.Geometry.Vector2 relVel = ourVel - theirVel;
						Halfling.Geometry.Vector2 velNormal = ((relVel != Halfling.Geometry.Vector2.Zero) ? relVel.Normalize() : Halfling.Geometry.Vector2.Zero);
						Bullet.Physics.LinearVelocity = theirVel + velNormal * Rules.PenetrationSpeed.GetValue(Bullet, Bullet.EffectScale);
					}
					Halfling.Geometry.Vector2? hitNormal = null;
					if (Rules.CalculateWorldHitNormals)
					{
						contact.GetWorldManifold(out var manifoldNormal, out points);
						hitNormal = manifoldNormal;
					}
					OnHitPart(ship, part, hitCollider, worldCollisionPoint, hitNormal, out bounce);
					if (_hitShip != null)
					{
						_hitShip.Unparenting -= OnHitShipRemoving;
					}
					_hitShip = ship;
					_hitShip.Unparenting += OnHitShipRemoving;
					_prevHitPart = part;
					_prevLocOnHitShip = _hitShip.DetTransformPointFromWorld(worldCollisionPoint);
				}
			}
			else if (theirFixture.UserData is ArcShield shield && shield.Part != _hitShieldPart && Bullet.SourceShip != null && Rules.ShieldCollisions.ValidateHitShield(shield, Bullet.SourceShip, null, Bullet.TargetShip) && shield.ValidateShieldHit((Bullet.Lifetime > Time.Zero) ? worldCollisionPoint : ((Halfling.Geometry.Vector2)Bullet.Physics.Body.WorldCenter), ourFixture.Body.LinearVelocity))
			{
				_hitShieldPart = shield.Part;
				Part partUnderBullet = _hitShip?.Physics.GetPartUnderWorldPoint(worldCollisionPoint);
				if ((partUnderBullet == null || partUnderBullet.Rules.HealthType == HealthType.Structural) && HandlePenetrationDamage())
				{
					_contactPoint = worldCollisionPoint;
					Halfling.Geometry.Vector2? hitNormal2 = null;
					if (Rules.CalculateWorldHitNormals)
					{
						contact.GetWorldManifold(out var manifoldNormal2, out points);
						hitNormal2 = manifoldNormal2;
					}
					OnHitShield(ship, shield, worldCollisionPoint, hitNormal2, out bounce);
				}
			}
			return bounce;
		}
		if (theirFixture.Body.UserData is BulletData bulletData)
		{
			BulletTargetable bt = bulletData.Targetable;
			if (bt != null && Rules.BulletCollisions.ValidateHitBullet(bt, Bullet.SourceShip))
			{
				Halfling.Geometry.Vector2 worldCollisionPoint2 = GetWorldCollisionPoint(ourFixture, theirFixture);
				OnHitBullet(bt, worldCollisionPoint2, out var bounce2);
				return bounce2;
			}
		}
		if (theirFixture.Body.UserData is SpaceCrew sc && Rules.CrewCollisions.ValidateHitCrew(sc, Bullet.SourceShip, null, Bullet.TargetShip))
		{
			Halfling.Geometry.Vector2 worldCollisionPoint3 = GetWorldCollisionPoint(ourFixture, theirFixture);
			OnHitCrew(sc, worldCollisionPoint3, out var bounce3);
			return bounce3;
		}
		return false;
		Ship? _GetNonSourceShipTarget()
		{
			Ship ret = Bullet.TargetShip;
			if (ret == Bullet.SourceShip)
			{
				return null;
			}
			return ret;
		}
	}

	/// <summary>
	/// Called when the hit ship is being removed from the game.
	/// </summary>
	private void OnHitShipRemoving(object? sender, NodeEventArgs e)
	{
		_hitShip.Unparenting -= OnHitShipRemoving;
		_hitShip = null;
		_prevLocOnHitShip = null;
		_destroyedPartPenResistance?.Clear();
	}

	/// <summary>
	/// Called when this bullet hits the specified shield.
	/// </summary>
	/// <returns>True if the collision should be handled.</returns>
	private void OnHitShield(Ship ship, ArcShield shield, Halfling.Geometry.Vector2 worldPoint, Halfling.Geometry.Vector2? hitNormal, out bool bounce)
	{
		float prevPenetration = _penetrationRemaining;
		if (!Rules.PenetratesShields)
		{
			_penetrationRemaining = 0f;
		}
		else
		{
			_penetrationRemaining -= shield.GetPenetrationResistance() * Rules.ShieldPenetrationFactor;
		}
		DoHitEffect(ship, shield.Part, null, shield, null, null, Rules.HitShield, worldPoint, hitNormal, isPenetrating: false, prevPenetration, 0, out bounce);
		if (_penetrationRemaining <= 0f)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Called when this bullet hits the specified part.
	/// </summary>
	private void OnHitPart(Ship ship, Part part, BaseCollider? hitCollider, Halfling.Geometry.Vector2 worldPoint, Halfling.Geometry.Vector2? hitNormal, out bool bounce)
	{
		float prevPenetration = _penetrationRemaining;
		if (!Rules.PenetratesOperational && part.Rules.HealthType == HealthType.Operational)
		{
			_penetrationRemaining = 0f;
		}
		else if (!Rules.PenetratesStructural && part.Rules.HealthType == HealthType.Structural)
		{
			_penetrationRemaining = 0f;
		}
		else
		{
			float penFactor = ((part.Rules.HealthType == HealthType.Operational) ? Rules.OperationalPenetrationFactor : Rules.StructuralPenetrationFactor);
			Dictionary<ID<PartCategory>, float> penFactors = Rules.PartCategoryPenetrationFactors;
			if (penFactors != null)
			{
				foreach (ID<PartCategory> partCategory in part.Rules.TypeCategories)
				{
					if (penFactors.TryGetValue(partCategory, out var categoryPenFactor))
					{
						penFactor *= categoryPenFactor;
					}
				}
			}
			_penetrationRemaining -= part.GetInitialPenetrationResistance(hitCollider) * penFactor;
		}
		if (part.Rules.HealthType == HealthType.Operational)
		{
			if (!_alreadyHitOperational)
			{
				DoHitEffect(ship, part, hitCollider, null, null, null, Rules.HitOperational, worldPoint, hitNormal, isPenetrating: false, prevPenetration, 0, out bounce);
				_alreadyHitOperational = true;
				_alreadyHitStructural = true;
			}
			else
			{
				DoHitEffect(ship, part, hitCollider, null, null, null, Rules.PenetratingOperational, worldPoint, hitNormal, isPenetrating: false, prevPenetration, 0, out bounce);
			}
		}
		else if (Rules.HitsFriendlyStructure || Bullet.SourceShip == null || ship.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip, part.Rules.HealthType))
		{
			if (_prevHitPart == null || part != _prevHitPart)
			{
				_structuralHitCount++;
			}
			if (!_alreadyHitStructural)
			{
				DoHitEffect(ship, part, hitCollider, null, null, null, Rules.HitStructural, worldPoint, hitNormal, isPenetrating: false, prevPenetration, _structuralHitCount, out bounce);
				_alreadyHitStructural = true;
			}
			else
			{
				DoHitEffect(ship, part, hitCollider, null, null, null, Rules.PenetratingStructural, worldPoint, hitNormal, isPenetrating: false, prevPenetration, _structuralHitCount, out bounce);
			}
		}
		else
		{
			bounce = false;
		}
		if (_penetrationRemaining <= 0f)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
		else
		{
			HandleDestroyedPartPenetrationResistance(ship, part, worldPoint);
		}
	}

	/// <summary>
	/// Called when this bullet is penetrating a part.
	/// </summary>
	private void OnPenetratingPart(Ship ship, Part part, Halfling.Geometry.Vector2 worldPoint, Halfling.Geometry.Vector2? hitNormal, float penetrationRemaining)
	{
		bool bounce;
		if (part.Rules.HealthType == HealthType.Operational)
		{
			if (!_alreadyHitOperational)
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.HitOperational, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, 0, out bounce);
				_alreadyHitOperational = true;
				_alreadyHitStructural = true;
			}
			else
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.PenetratingOperational, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, 0, out bounce);
			}
		}
		else if (Rules.HitsFriendlyStructure || Bullet.SourceShip == null || ship.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip, part.Rules.HealthType))
		{
			if (_prevHitPart == null || part != _prevHitPart)
			{
				_structuralHitCount++;
			}
			if (!_alreadyHitStructural)
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.HitStructural, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, _structuralHitCount, out bounce);
				_alreadyHitStructural = true;
			}
			else
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.PenetratingStructural, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, _structuralHitCount, out bounce);
			}
		}
		HandleDestroyedPartPenetrationResistance(ship, part, worldPoint);
	}

	/// <summary>
	/// Called when this bullet has finished penetrating and finally explodes inside a part.
	/// </summary>
	private void OnFinishedPenetratingPart(Ship ship, Part part, Halfling.Geometry.Vector2 worldPoint, Halfling.Geometry.Vector2? hitNormal, float penetrationRemaining)
	{
		bool bounce;
		if (part.Rules.HealthType == HealthType.Operational)
		{
			if (!_alreadyHitOperational)
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.HitOperational, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, 0, out bounce);
				_alreadyHitOperational = true;
			}
			else
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.FinishedPenetratingOperational, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, 0, out bounce);
			}
		}
		else
		{
			if (_prevHitPart == null || part != _prevHitPart)
			{
				_structuralHitCount++;
			}
			if (!_alreadyHitStructural)
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.HitStructural, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, _structuralHitCount, out bounce);
				_alreadyHitStructural = true;
			}
			else
			{
				DoHitEffect(ship, part, null, null, null, null, Rules.FinishedPenetratingStructural, worldPoint, hitNormal, isPenetrating: true, penetrationRemaining, _structuralHitCount, out bounce);
			}
		}
		HandleDestroyedPartPenetrationResistance(ship, part, worldPoint);
	}

	/// <summary>
	/// Called when this bullet hits the specified bullet.
	/// </summary>
	private void OnHitBullet(BulletTargetable bullet, Halfling.Geometry.Vector2 worldPoint, out bool bounce)
	{
		DoHitEffect(null, null, null, null, bullet, null, Rules.HitBullet, worldPoint, null, Rules.PenetratesBullets, _penetrationRemaining, 0, out bounce);
		if (!bounce && !Rules.PenetratesBullets)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Called when this bullet hits the specified crew.
	/// </summary>
	private void OnHitCrew(SpaceCrew sc, Halfling.Geometry.Vector2 worldPoint, out bool bounce)
	{
		DoHitEffect(null, null, null, null, null, sc, Rules.HitCrew, worldPoint, null, Rules.PenetratesBullets, _penetrationRemaining, 0, out bounce);
		if (!bounce && !Rules.PenetratesCrew)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Applies bullet hit effects.
	/// </summary>
	private void DoHitEffect(Ship? hitShip, Part? hitPart, BaseCollider? hitCollider, ArcShield? hitShield, BulletTargetable? hitBullet, SpaceCrew? hitCrew, HitRules? hitRules, Halfling.Geometry.Vector2 worldPoint, Halfling.Geometry.Vector2? hitNormal, bool isPenetrating, float penetrationRemaining, int structuralHitNumber, out bool bounce)
	{
		if (hitShip != null && Rules.HitFriendly != null && Bullet.SourceShip != null && !hitShip.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip, (hitShield == null) ? ((HealthType?)null) : hitPart?.Rules.HealthType))
		{
			hitRules = Rules.HitFriendly;
		}
		if (hitRules == null)
		{
			bounce = false;
			return;
		}
		float baseEffectScale = 1f;
		if (hitRules.ReduceEffectsByPenetration)
		{
			float maxPenetration = Rules.Penetration.GetValue(Bullet, Bullet.EffectScale);
			baseEffectScale *= penetrationRemaining / maxPenetration;
		}
		if (structuralHitNumber > 0 && hitPart != null && hitPart.Rules.HealthType == HealthType.Structural)
		{
			float? structuralDamageScale = hitRules.GetStructuralDamageScale(structuralHitNumber);
			if (!structuralDamageScale.HasValue)
			{
				bounce = false;
				return;
			}
			baseEffectScale *= structuralDamageScale.Value;
		}
		Halfling.Geometry.Vector2 frameOfReference = (hitRules.FrameOfReference ?? BulletFrameOfReference.HitObject) switch
		{
			BulletFrameOfReference.Grid => Halfling.Geometry.Vector2.Zero, 
			BulletFrameOfReference.Inherit => Bullet.Physics.FrameOfReference, 
			BulletFrameOfReference.Bullet => Bullet.Physics.LinearVelocity, 
			BulletFrameOfReference.HitObject => hitBullet?.Bullet.Physics.LinearVelocity ?? hitCrew?.Physics.LinearVelocity ?? ((hitShip == null) ? Halfling.Geometry.Vector2.Zero : ((Halfling.Geometry.Vector2)hitShip.Physics.Body.GetLinearVelocityFromWorldPoint(worldPoint))), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		Halfling.Geometry.Vector2 offsetWorldPoint = worldPoint;
		if (hitRules.Offset != Halfling.Geometry.Vector2.Zero)
		{
			offsetWorldPoint += hitRules.Offset.RotateAroundOrigin(Bullet.Physics.Rotation);
		}
		MultiMediaEffectNode fx = null;
		if (hitRules.MediaEffects != null)
		{
			fx = MultiMediaEffectNode.Alloc(loc: (hitBullet != null) ? (offsetWorldPoint - (((ITarget)hitBullet.Bullet).DetWorldCenter - hitBullet.Bullet.WorldLocation)) : ((hitCrew != null) ? (offsetWorldPoint - (hitCrew.DetWorldLocation - hitCrew.WorldLocation)) : (hitShip?.ConvertWorldPointFromDeterministic(offsetWorldPoint) ?? offsetWorldPoint)), rules: hitRules.MediaEffects, parent: Sim, rot: Bullet.Physics.Rotation, scale: Bullet.WorldUniformScale);
			fx.Parameters.AddBuffs(Bullet.Buffs);
			fx.Parameters.WorldVelocity = Bullet.Physics.LinearVelocity;
			fx.Parameters.FrameOfReference = frameOfReference;
			fx.Parameters.HitNormal = hitNormal;
			fx.Parameters.IsPenetrating = isPenetrating;
			fx.Parameters.SourceShip = Bullet.SourceShip;
			fx.Parameters.SourceBullet = Bullet;
			fx.Parameters.TargetShip = Bullet.TargetShip;
			fx.Parameters.HitShip = hitShip;
			fx.Parameters.HitPart = hitPart;
			fx.Parameters.HitShield = hitShield;
			fx.Parameters.HitBullet = hitBullet;
			fx.Parameters.HitCrew = hitCrew;
		}
		HitEffectParams ep = null;
		if (hitRules.HitEffects != null)
		{
			ep = HitEffectParams.Alloc(Sim, offsetWorldPoint, Bullet.Buffs);
			ep.WorldVelocity = Bullet.Physics.LinearVelocity;
			ep.FrameOfReference = frameOfReference;
			ep.WorldDirection = Bullet.Physics.Rotation;
			ep.SourceShip = Bullet.SourceShip;
			ep.SourcePlayerIndex = Bullet.SourceShip?.Metadata.PlayerIndex;
			ep.SourcePart = Bullet.SourcePart;
			ep.SourceShipRelativePoint = Bullet.SourceShipRelativePoint;
			ep.SourceBullet = Bullet;
			ep.CurrentActionSourcePlayer = Sim.CurrentActionSourcePlayer ?? ((Bullet.SourceShip != null) ? new ActionSourcePlayer(Bullet.SourceShip.Metadata.PlayerIndex, Sim.LogicalTime) : null);
			ep.HitShip = hitShip;
			ep.HitPart = hitPart;
			ep.HitCollider = hitCollider;
			ep.HitShield = hitShield;
			ep.HitBullet = hitBullet;
			ep.HitCrew = hitCrew;
			ep.Target = Bullet.Target;
			ep.TargetShip = Bullet.TargetShip;
		}
		QueuedEffectData effectData = new QueuedEffectData(hitRules, baseEffectScale, fx, ep);
		Sim.EnqueueDeterministic(default, effectData, DoQueuedHitEffect);
		bounce = hitRules.Bounce;
		if (!bounce && hitShip != null && !Rules.PenetratesFriendlies && Bullet.SourceShip != null && !hitShip.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip, (hitShield == null) ? ((HealthType?)null) : hitPart?.Rules.HealthType))
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	private void DoQueuedHitEffect(object? data)
	{
		DoQueuedHitEffect(Unsafe.Unbox<QueuedEffectData>(data));
	}

	private void DoQueuedHitEffect(QueuedEffectData data)
	{
		if (_abortHitEffects)
		{
			return;
		}
		Halfling.Geometry.Vector2? hitShipRelativePoint = data.HitShipRelativePoint;
		if (hitShipRelativePoint.HasValue)
		{
			Halfling.Geometry.Vector2 hitShipPoint = hitShipRelativePoint.GetValueOrDefault();
			data.HitParams.WorldPoint = data.HitParams.HitShip.DetTransformPointToWorld(hitShipPoint);
		}
		float baseEffectScale = data.BaseEffectScale;
		if (_factorEffectsWith != null)
		{
			baseEffectScale *= _factorEffectsWith.Factor;
		}
		if (data.MediaNode != null)
		{
			data.MediaNode.Parameters.Intensity = baseEffectScale * data.HitRules.MediaEffectsScale.GetValue(Bullet, Bullet.EffectScale);
			data.MediaNode.PlayOneShot();
		}
		if (data.HitParams != null)
		{
			int destructionMarks = Bullet.MarkedForDestructionCounter;
			DamagePoolBulletSplitData? splitData = data.HitRules.DamagePoolBulletSplitting?.GetData(Bullet);
			data.HitParams.EffectScale = baseEffectScale * data.HitRules.HitEffectsScale.GetValue(Bullet, Bullet.EffectScale);
			data.HitRules.HitEffects.DoEffect(data.HitParams);
			if (splitData.HasValue)
			{
				data.HitRules.DamagePoolBulletSplitting.DoEffect(data.HitParams, splitData.Value);
			}
			data.HitParams.Release();
			if (Bullet.MarkedForDestructionCounter > destructionMarks)
			{
				_abortHitEffects = true;
			}
		}
	}

	/// <summary>
	/// Records any future penetration resistance for the specified part, if it is destroyed by the bullet.
	/// </summary>
	private void HandleDestroyedPartPenetrationResistance(Ship ship, Part part, Halfling.Geometry.Vector2 worldPoint)
	{
		if (!part.IsDestroyed || (!Rules.PenetratesOperational && part.Rules.HealthType == HealthType.Operational) || (!Rules.PenetratesStructural && part.Rules.HealthType == HealthType.Structural))
		{
			return;
		}
		IntVector2 curCell = Ship.GetCellFromShipLoc(ship.DetTransformPointFromWorld(worldPoint));
		curCell = part.Rect.ClampPoint(curCell);
		float penFactor = ((part.Rules.HealthType == HealthType.Operational) ? Rules.OperationalPenetrationFactor : Rules.StructuralPenetrationFactor);
		Dictionary<ID<PartCategory>, float> penFactors = Rules.PartCategoryPenetrationFactors;
		if (penFactors != null)
		{
			foreach (ID<PartCategory> partCategory in part.Rules.TypeCategories)
			{
				if (penFactors.TryGetValue(partCategory, out var categoryPenFactor))
				{
					penFactor *= categoryPenFactor;
				}
			}
		}
		float penResist = part.GetContinuingPenetrationResistance() * penFactor;
		foreach (IntVector2 item in part.PhysicalRect)
		{
			IntVector2 cell = item;
			if (cell != curCell)
			{
				if (_destroyedPartPenResistance == null)
				{
					_destroyedPartPenResistance = new Dictionary<IntVector2, float>();
				}
				_destroyedPartPenResistance[cell] = penResist;
			}
		}
	}
}
