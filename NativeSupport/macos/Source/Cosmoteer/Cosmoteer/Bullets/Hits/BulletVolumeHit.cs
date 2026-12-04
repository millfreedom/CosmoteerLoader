using System;
using Cosmoteer.Bullets.Physics;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Game;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Scene2D;

namespace Cosmoteer.Bullets.Hits;

internal class BulletVolumeHit : BulletComponent, IBeamAttenuator
{
	private struct IntersectionData
	{
		public Segment Intersection;

		public float Length;

		public float StartT;

		public float EndT;
	}

	private readonly record struct HitTarget(Ship? Ship, Part? Part, BaseCollider? Collider, ArcShield? Shield, BulletTargetable? Bullet, SpaceCrew? Crew);

	private class IntersectionMediaHandler : IEffectAnchor
	{
		private readonly MultiMediaEffectNode _node;

		private readonly float _startT;

		private readonly float _endT;

		private readonly Segment _intersection;

		private readonly int _tick;

		private SimRoot Sim => _node.Sim;

		public float? RoofOpacity => 1f;

		public float IntensityDampenFactor => 0f;

		public IntersectionMediaHandler(MultiMediaEffectNode node, Segment intersection, float startT, float endT)
		{
			_node = node;
			_intersection = intersection;
			_startT = startT;
			_endT = endT;
			_tick = Sim.Tick;
			node.SetAnchor(this);
			Sim.BeforeUpdate += OnBeforeUpdate;
		}

		public bool ExistsInScene(SceneRoot root)
		{
			return true;
		}

		public Vector2 GetWorldLocation(Vector2 locOffset)
		{
			float progress = (Sim.FixedUpdater.TValue - _startT) / (_endT - _startT);
			return Mathx.Lerp(_intersection.Point2, _intersection.Point1, progress);
		}

		public Direction GetWorldRotation(Angle rotOffset)
		{
			return _intersection.Point2.DirectionTo(in _intersection.Point1);
		}

		public Vector2 GetLinearVelocityFromWorldPoint(Vector2 worldPoint)
		{
			return (_intersection.Point1 - _intersection.Point2) / (_endT - _startT);
		}

		private void OnBeforeUpdate(object? sender, UpdateEventArgs e)
		{
			if (_node.IsPlayingContinuously)
			{
				if (ShouldEnd())
				{
					EndEffects();
				}
			}
			else if (ShouldPlay())
			{
				_node.PlayContinuous();
			}
		}

		private void EndEffects()
		{
			_node.Sim.BeforeUpdate -= OnBeforeUpdate;
			_node.EndContinuous();
		}

		private bool ShouldPlay()
		{
			return _node.Sim.FixedUpdater.TValue >= _startT;
		}

		private bool ShouldEnd()
		{
			if (_node.Sim.Tick <= _tick)
			{
				return _node.Sim.FixedUpdater.TValue > _endT;
			}
			return true;
		}
	}

	private readonly IBulletComponentFactor? _factorEffectsWith;

	private ObjectID? p_uniqueID;

	public BulletVolumeHitRules Rules { get; }

	ObjectID IBeamAttenuator.UniqueID
	{
		get
		{
			ObjectID valueOrDefault = p_uniqueID.GetValueOrDefault();
			if (!p_uniqueID.HasValue)
			{
				valueOrDefault = ObjectID.NewRandom(Sim.Rand);
				p_uniqueID = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	public BulletVolumeHit(Bullet bullet, BulletVolumeHitRules rules)
		: base(bullet)
	{
		Rules = rules;
		Bullet.Physics.CreatedBody += OnBodyCreated;
	}

	public int AttenuateBeam(Segment beamSegment, int beamStrength)
	{
		BulletDamagePool attenuationPool = (BulletDamagePool)Bullet.ComponentsByID[Rules.BeamAttenuationDamagePool.Value];
		float poolFactor = _factorEffectsWith?.Factor ?? 1f;
		float effectiveAttenuationPool = (float)attenuationPool.DamageRemaining * poolFactor;
		int attenuatedStrength = (int)Mathx.Max((float)beamStrength - effectiveAttenuationPool, 0f);
		int poolDelta = (int)Mathx.Ceiling((float)(attenuatedStrength - beamStrength) / poolFactor);
		attenuationPool.DamageRemaining += poolDelta;
		return attenuatedStrength;
	}

	private void OnBodyCreated(object? sender, EventArgs e)
	{
		Body body = Bullet.Physics.Body;
		body.OnCollision += OnCollision;
		Category collisionCategories = Category.Cat8;
		if (Rules.BeamAttenuationDamagePool.HasValue)
		{
			collisionCategories |= Category.Cat12;
			object userData = Bullet.Physics.Body.UserData;
			if (userData != null)
			{
				if (userData is BulletData data)
				{
					data.BeamAttenuator = this;
				}
			}
			else
			{
				Bullet.Physics.Body.UserData = new BulletData
				{
					BeamAttenuator = this
				};
			}
		}
		Category collidesWith = Category.Cat7;
		body.IsBullet = true;
		if (!(Bullet.Physics is BulletCirclePhysics))
		{
			throw new InvalidOperationException("Volume hits only support bullets with BulletCirclePhysics");
		}
		for (int i = 0; i < body.FixtureList.Count; i++)
		{
			Fixture f = body.FixtureList[i];
			f.CollisionCategories = collisionCategories;
			f.CollidesWith = collidesWith;
		}
	}

	private bool OnCollision(Fixture sender, Fixture other, Contact contact)
	{
		if (other.Body?.UserData is BulletData bulletData)
		{
			BulletTargetable hitBullet = bulletData.Targetable;
			if (hitBullet != null && Rules.BulletCollisions.ValidateHitBullet(hitBullet, Bullet.SourceShip))
			{
				IntersectionData? intersectionData = CalculateIntersectionData(sender, other, contact);
				if (intersectionData.HasValue)
				{
					IntersectionData data = intersectionData.GetValueOrDefault();
					HitTarget hitTarget = new HitTarget(null, null, null, null, hitBullet, null);
					DoHitEffects(hitTarget, Rules.HitBullet, data);
					return false;
				}
				return false;
			}
		}
		return false;
	}

	private IntersectionData? CalculateIntersectionData(Fixture sender, Fixture other, Contact contact)
	{
		contact.GetWorldManifold(out var _, out var points);
		Vector2 p0 = points[0];
		Vector2 p1 = points[1];
		CircleShape senderFixtureCircle = (CircleShape)sender.Shape;
		Circle senderCircle = new Circle((Vector2)(sender.Body.Position + senderFixtureCircle.Position), senderFixtureCircle.Radius);
		Vector2 startPoint = _GetClosestPoint();
		Vector2 remainingOtherVelocity = (Vector2)other.Body.LinearVelocity * (1f - other.Body.SweepFraction);
		Segment maxSegment = new Segment(in startPoint, startPoint + remainingOtherVelocity * (float)Sim.FixedUpdater.Interval);
		Segment? segment = senderCircle.FindIntersection(in maxSegment);
		IntersectionData data;
		if (segment.HasValue)
		{
			Segment intersection = segment.GetValueOrDefault();
			data = new IntersectionData
			{
				Intersection = intersection,
				Length = intersection.Length,
				StartT = other.Body.SweepFraction
			};
			data.EndT = _GetEndFraction();
			return data;
		}
		return null;
		Vector2 _GetClosestPoint()
		{
			float bodyDistance = ((Vector2)other.Body.Position).DistanceTo(in senderCircle.Center);
			if (bodyDistance < senderCircle.Radius)
			{
				float bodyDistanceFromEdge = senderCircle.Radius - bodyDistance;
				Vector2 toCenter = (senderCircle.Center - p0).Normalize();
				return p0 + 0.5f * bodyDistanceFromEdge * toCenter;
			}
			if (contact.Manifold.PointCount == 1)
			{
				return p0;
			}
			float p0SqrDistance = senderCircle.Center.DistanceSquaredTo(in p0);
			float p1SqrDistance = senderCircle.Center.DistanceSquaredTo(in p1);
			if (!(p0SqrDistance <= p1SqrDistance))
			{
				return p1;
			}
			return p0;
		}
		float _GetEndFraction()
		{
			if (maxSegment.Point2.Equals(in data.Intersection.Point2))
			{
				return 1f;
			}
			float remainingSpeed = remainingOtherVelocity.Length * (float)Sim.FixedUpdater.Interval;
			float intersectionSpeedFraction = data.Length / remainingSpeed;
			return data.StartT + intersectionSpeedFraction * (1f - data.StartT);
		}
	}

	private void DoHitEffects(HitTarget hitTarget, HitRules? hitRules, IntersectionData intersectionData)
	{
		if (hitRules == null)
		{
			return;
		}
		float baseEffectScale = _factorEffectsWith?.Factor ?? 1f;
		Vector2 startLoc = intersectionData.Intersection.Point2;
		Vector2 endLoc = intersectionData.Intersection.Point1;
		Vector2 frameOfReference = (hitRules.FrameOfReference ?? BulletFrameOfReference.HitObject) switch
		{
			BulletFrameOfReference.Grid => Vector2.Zero, 
			BulletFrameOfReference.Inherit => Bullet.Physics.FrameOfReference, 
			BulletFrameOfReference.Bullet => Bullet.Physics.LinearVelocity, 
			BulletFrameOfReference.HitObject => (hitTarget.Bullet == null) ? ((hitTarget.Crew == null) ? ((hitTarget.Ship == null) ? Vector2.Zero : ((Vector2)hitTarget.Ship.Physics.Body.GetLinearVelocityFromWorldPoint(intersectionData.Intersection.Point2))) : hitTarget.Crew.Physics.LinearVelocity) : hitTarget.Bullet.Bullet.Physics.LinearVelocity, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (hitRules.MediaEffects != null)
		{
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(hitRules.MediaEffects, Sim, startLoc, startLoc.DirectionTo(in endLoc));
			node.Parameters.AddBuffs(Bullet.Buffs);
			node.Parameters.FrameOfReference = frameOfReference;
			node.Parameters.Intensity = baseEffectScale * hitRules.MediaEffectsScale.GetValue(Bullet, Bullet.EffectScale);
			if (Rules.FactorMediaIntensityByDistance)
			{
				node.Parameters.Intensity *= intersectionData.Length;
			}
			node.Parameters.SourceShip = Bullet.SourceShip;
			node.Parameters.SourceBullet = Bullet;
			node.Parameters.TargetShip = Bullet.TargetShip;
			node.Parameters.HitShip = hitTarget.Ship;
			node.Parameters.HitPart = hitTarget.Part;
			node.Parameters.HitShield = hitTarget.Shield;
			node.Parameters.HitBullet = hitTarget.Bullet;
			node.Parameters.HitCrew = hitTarget.Crew;
			new IntersectionMediaHandler(node, intersectionData.Intersection, intersectionData.StartT, intersectionData.EndT);
		}
		if (hitRules.HitEffects == null)
		{
			return;
		}
		using HitEffectParams ep = HitEffectParams.Alloc(Sim, endLoc, Bullet.Buffs);
		ep.WorldVelocity = (endLoc - startLoc) / (intersectionData.EndT - intersectionData.StartT);
		ep.FrameOfReference = frameOfReference;
		ep.WorldDirection = startLoc.DirectionTo(in endLoc);
		ep.SourceShip = Bullet.SourceShip;
		ep.SourcePlayerIndex = Bullet.SourceShip?.Metadata.PlayerIndex;
		ep.SourcePart = Bullet.SourcePart;
		ep.SourceShipRelativePoint = Bullet.SourceShipRelativePoint;
		ep.SourceBullet = Bullet;
		ep.CurrentActionSourcePlayer = Sim.CurrentActionSourcePlayer ?? ((Bullet.SourceShip != null) ? new ActionSourcePlayer(Bullet.SourceShip.Metadata.PlayerIndex, Sim.LogicalTime) : null);
		ep.HitShip = hitTarget.Ship;
		ep.HitPart = hitTarget.Part;
		ep.HitCollider = hitTarget.Collider;
		ep.HitShield = hitTarget.Shield;
		ep.HitBullet = hitTarget.Bullet;
		ep.HitCrew = hitTarget.Crew;
		ep.EffectScale = baseEffectScale * hitRules.HitEffectsScale.GetValue(Bullet, Bullet.EffectScale);
		if (Rules.FactorEffectsByDistance)
		{
			ep.EffectScale *= intersectionData.Length;
		}
		ep.Target = Bullet.Target;
		ep.TargetShip = Bullet.TargetShip;
		Sim.EnqueueDeterministic(default, hitRules.HitEffects, ep);
	}
}
