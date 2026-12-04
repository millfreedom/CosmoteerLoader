using System;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Bullets.Hits;

/// <summary>
/// Allows a bullet to hit the perimeter of an enemy ship.
/// </summary>
internal class BulletSimpleHit : BulletComponent, IBulletComponentFactor
{
	private readonly IBulletComponentFactor? _factorEffectsWith;

	[Serialize(Optional = true)]
	private Time _timeSpawned;

	/// <summary>
	/// Gets the rules for this BulletSimpleHit component.
	/// </summary>
	public BulletSimpleHitRules Rules { get; }

	/// <summary>
	/// Gets the factor provided by this bullet component.
	/// </summary>
	float IBulletComponentFactor.Factor => _factorEffectsWith?.Factor ?? 1f;

	/// <summary>
	/// Creates a new BulletSimpleHit component.
	/// </summary>
	public BulletSimpleHit(Bullet b, BulletSimpleHitRules rules)
		: base(b)
	{
		Rules = rules;
		if (rules.FactorEffectsWith.HasValue)
		{
			_factorEffectsWith = (IBulletComponentFactor)b.ComponentsByID[rules.FactorEffectsWith.Value];
		}
		Bullet.Physics.CreatedBody += OnBodyCreated;
	}

	/// <summary>
	/// Called when the bullet's physics body is created.
	/// </summary>
	private void OnBodyCreated(object? sender, EventArgs e)
	{
		_timeSpawned = Sim.LogicalTime;
		Body body = Bullet.Physics.Body;
		body.OnCollision += OnCollision;
		Category collisionCategories = Category.None;
		Category collidesWith = Category.Cat2 | Category.Cat9;
		if (Rules.HitsFriendlyStructure || !Rules.IgnoreStructureUnlessTargeted)
		{
			goto IL_0080;
		}
		if (Bullet.Target is Part part)
		{
			PartRules rules = part.Rules;
			if (rules != null && rules.HealthType == HealthType.Structural)
			{
				goto IL_0080;
			}
		}
		goto IL_0084;
		IL_0080:
		collidesWith |= Category.Cat3;
		goto IL_0084;
		IL_0084:
		if (Rules.BulletCollisions.AffectsBullets)
		{
			collisionCategories |= Category.Cat8;
			collidesWith |= Category.Cat7;
			body.IsBullet = true;
		}
		if (Rules.BulletCollisions.AffectsCrew)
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
			Vector2 worldCollisionPoint = GetWorldCollisionPoint(ourFixture, theirFixture);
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
			if ((theirFixture.CollisionCategories & Category.Cat3) != 0 && (Bullet.SourceShip == null || (!ship.CanBeDamagedBy(Bullet.SourceShip, Bullet.TargetShip) && !Rules.HitsFriendlyStructure)))
			{
				return false;
			}
			bool bounce = false;
			if (part == null)
			{
				part = ship.Physics.GetContactPart(theirFixture, worldCollisionPoint, out hitCollider);
			}
			if (part != null)
			{
				OnHitPart(part, hitCollider, worldCollisionPoint, out bounce);
			}
			else if (theirFixture.UserData is ArcShield shield && Bullet.SourceShip != null && Rules.ShieldCollisions.ValidateHitShield(shield, Bullet.SourceShip, null, Bullet.TargetShip) && shield.ValidateShieldHit((Bullet.Lifetime > Time.Zero) ? worldCollisionPoint : ((Vector2)Bullet.Physics.Body.WorldCenter), ourFixture.Body.LinearVelocity))
			{
				OnHitShield(shield, worldCollisionPoint, out bounce);
			}
			return bounce;
		}
		if (theirFixture.Body.UserData is BulletData bulletData)
		{
			BulletTargetable bt = bulletData.Targetable;
			if (bt != null && Rules.BulletCollisions.ValidateHitBullet(bt, Bullet.SourceShip))
			{
				Vector2 worldCollisionPoint2 = GetWorldCollisionPoint(ourFixture, theirFixture);
				OnHitBullet(bt, worldCollisionPoint2, out var bounce2);
				return bounce2;
			}
		}
		if (theirFixture.Body.UserData is SpaceCrew sc && Rules.CrewCollisions.ValidateHitCrew(sc, Bullet.SourceShip, null, Bullet.TargetShip))
		{
			Vector2 worldCollisionPoint3 = GetWorldCollisionPoint(ourFixture, theirFixture);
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
	/// Called when this bullet hits the specified shield.
	/// </summary>
	private void OnHitShield(ArcShield shield, Vector2 worldPoint, out bool bounce)
	{
		DoHitEffect(shield.Ship, shield.Part, null, shield, null, null, Rules.HitShield, worldPoint, out bounce);
		if (!bounce)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Called when this bullet hits the specified part.
	/// </summary>
	private void OnHitPart(Part part, BaseCollider? hitCollider, Vector2 worldPoint, out bool bounce)
	{
		if (part.Rules.HealthType == HealthType.Operational)
		{
			DoHitEffect(part.Ship, part, hitCollider, null, null, null, Rules.HitOperational, worldPoint, out bounce);
		}
		else
		{
			DoHitEffect(part.Ship, part, hitCollider, null, null, null, Rules.HitStructural, worldPoint, out bounce);
		}
		if (!bounce)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Called when this bullet hits the specified bullet.
	/// </summary>
	private void OnHitBullet(BulletTargetable bullet, Vector2 worldPoint, out bool bounce)
	{
		DoHitEffect(null, null, null, null, bullet, null, Rules.HitBullet, worldPoint, out bounce);
		if (!bounce && !Rules.PenetratesBullets)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Called when this bullet hits the specified crew.
	/// </summary>
	private void OnHitCrew(SpaceCrew sc, Vector2 worldPoint, out bool bounce)
	{
		DoHitEffect(null, null, null, null, null, sc, Rules.HitCrew, worldPoint, out bounce);
		if (!bounce && !Rules.PenetratesCrew)
		{
			Bullet.MarkForDestruction(worldPoint, setBarrier: true);
		}
	}

	/// <summary>
	/// Applies bullet hit effects.
	/// </summary>
	private void DoHitEffect(Ship? hitShip, Part? hitPart, BaseCollider? hitCollider, ArcShield? hitShield, BulletTargetable? hitBullet, SpaceCrew? hitCrew, HitRules? hitRules, Vector2 worldPoint, out bool bounce)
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
		float baseEffectScale = _factorEffectsWith?.Factor ?? 1f;
		Vector2 frameOfReference = (hitRules.FrameOfReference ?? BulletFrameOfReference.HitObject) switch
		{
			BulletFrameOfReference.Grid => Vector2.Zero, 
			BulletFrameOfReference.Inherit => Bullet.Physics.FrameOfReference, 
			BulletFrameOfReference.Bullet => Bullet.Physics.LinearVelocity, 
			BulletFrameOfReference.HitObject => hitBullet?.Bullet.Physics.LinearVelocity ?? hitCrew?.Physics.LinearVelocity ?? ((hitShip == null) ? Vector2.Zero : ((Vector2)hitShip.Physics.Body.GetLinearVelocityFromWorldPoint(worldPoint))), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		Vector2 offsetWorldPoint = worldPoint;
		if (hitRules.Offset != Vector2.Zero)
		{
			offsetWorldPoint += hitRules.Offset.RotateAroundOrigin(Bullet.Physics.Rotation);
		}
		if (hitRules.MediaEffects != null)
		{
			MultiMediaEffectNode fx = MultiMediaEffectNode.Alloc(loc: (hitBullet != null) ? (offsetWorldPoint - (((ITarget)hitBullet.Bullet).DetWorldCenter - hitBullet.Bullet.WorldLocation)) : ((hitCrew != null) ? (offsetWorldPoint - (hitCrew.DetWorldLocation - hitCrew.WorldLocation)) : (hitShip?.ConvertWorldPointFromDeterministic(offsetWorldPoint) ?? offsetWorldPoint)), rules: hitRules.MediaEffects, parent: Sim, rot: Bullet.Physics.Rotation, scale: Bullet.WorldUniformScale);
			fx.Parameters.AddBuffs(Bullet.Buffs);
			fx.Parameters.WorldVelocity = Bullet.Physics.LinearVelocity;
			fx.Parameters.FrameOfReference = frameOfReference;
			fx.Parameters.IsPenetrating = false;
			fx.Parameters.Intensity = baseEffectScale * hitRules.MediaEffectsScale.GetValue(Bullet, Bullet.EffectScale);
			fx.Parameters.SourceShip = Bullet.SourceShip;
			fx.Parameters.SourceBullet = Bullet;
			fx.Parameters.TargetShip = Bullet.TargetShip;
			fx.Parameters.HitShip = hitShip;
			fx.Parameters.HitPart = hitPart;
			fx.Parameters.HitShield = hitShield;
			fx.Parameters.HitBullet = hitBullet;
			fx.Parameters.HitCrew = hitCrew;
			fx.PlayOneShot();
		}
		if (hitRules.HitEffects != null)
		{
			using HitEffectParams ep = HitEffectParams.Alloc(Sim, offsetWorldPoint, Bullet.Buffs);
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
			ep.EffectScale = baseEffectScale * hitRules.HitEffectsScale.GetValue(Bullet, Bullet.EffectScale);
			ep.Target = Bullet.Target;
			ep.TargetShip = Bullet.TargetShip;
			Sim.EnqueueDeterministic(default, hitRules.HitEffects, ep);
		}
		bounce = hitRules.Bounce;
	}
}
