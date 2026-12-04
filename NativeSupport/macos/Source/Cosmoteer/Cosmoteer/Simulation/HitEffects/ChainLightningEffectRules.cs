using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Simulation.HitEffects;

[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "ChainLightning")]
internal class ChainLightningEffectRules : HitEffectRules
{
	private struct EffectData
	{
		public required int MaxChainLength { get; init; }

		public required float Radius { get; init; }

		public required float Falloff { get; init; }

		public required float Delay { get; init; }
	}

	private record struct StrikeSource(ITarget Source, SpatialData CachedSourceSpatialData, int ChainIndex, int StrikeCount, Direction LocalDirection);

	private readonly record struct SpatialData(Halfling.Geometry.Vector2 WorldLocation, Halfling.Geometry.Vector2 WorldVelocity, Direction WorldDirection);

	private interface ITarget
	{
		Category ObstructingPartCategories => Category.Cat2;

		SpatialData? TryGetSpatialData();

		SpatialData GetSpatialData();

		void PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData);

		MultiMediaEffectNode CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData);

		bool IsValidTarget();

		bool IsSameTarget(Fixture fixture, Halfling.Geometry.Vector2 hitPoint);
	}

	private class PartTarget : ITarget
	{
		private readonly Part _part;

		private readonly Ship _ship;

		private readonly SimRoot _sim;

		private readonly IntVector2 _cell;

		private readonly BaseCollider? _collider;

		public Part Part => _part;

		public Category ObstructingPartCategories => _part.Rules.HealthType switch
		{
			HealthType.Operational => Category.Cat2, 
			HealthType.Structural => Category.Cat2 | Category.Cat3, 
			_ => throw new ArgumentOutOfRangeException(), 
		};

		public PartTarget(Part part, IntVector2 cell, BaseCollider? hitCollider = null)
		{
			_part = part;
			_ship = _part.Ship;
			_sim = _ship.Sim;
			_cell = cell;
			_collider = hitCollider;
		}

		public PartTarget(HitPartTargetData data)
		{
			_part = data.Part;
			_ship = _part.Ship;
			_sim = _ship.Sim;
			_cell = data.Cell;
			_collider = data.Collider;
		}

		public SpatialData? TryGetSpatialData()
		{
			if (_ship.Sim == null)
			{
				return null;
			}
			return GetSpatialData();
		}

		public SpatialData GetSpatialData()
		{
			Halfling.Geometry.Vector2 worldLocation = _ship.DetTransformPointToWorld((Halfling.Geometry.Vector2)_cell + Halfling.Geometry.Vector2.Half);
			Halfling.Geometry.Vector2 worldVelocity = _ship.Physics.Body?.GetLinearVelocityFromWorldPoint(worldLocation) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
			return new SpatialData(worldLocation, worldVelocity, _ship.DetTransformRotationToWorld(_part.Direction));
		}

		public void PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			effectParams.WorldPoint = spatialData.WorldLocation;
			effectParams.WorldVelocity = spatialData.WorldVelocity;
			effectParams.FrameOfReference = spatialData.WorldVelocity;
			effectParams.HitShip = _ship;
			effectParams.HitPart = _part;
			effectParams.HitCollider = _collider;
		}

		public MultiMediaEffectNode CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			Halfling.Geometry.Vector2 visualHitPoint = _ship.ConvertWorldPointFromDeterministic(spatialData.WorldLocation);
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(effects, _sim, visualHitPoint);
			node.Parameters.WorldVelocity = spatialData.WorldVelocity;
			node.Parameters.FrameOfReference = spatialData.WorldVelocity;
			node.Parameters.HitShip = _ship;
			node.Parameters.HitPart = _part;
			return node;
		}

		public bool IsValidTarget()
		{
			if (_part.Ship?.Sim != null)
			{
				return _part.IsAlive;
			}
			return false;
		}

		public bool IsSameTarget(Fixture fixture, Halfling.Geometry.Vector2 hitPoint)
		{
			if (fixture.Body?.UserData != _ship)
			{
				return false;
			}
			Halfling.Geometry.Vector2 localHitPoint = _ship.DetTransformPointFromWorld(hitPoint);
			Part hitPart = _ship.Physics.GetLocalContactPart(fixture, localHitPoint, out BaseCollider _);
			if (hitPart != _part)
			{
				return false;
			}
			return _part.PhysicalRect.ClampAndRoundPoint(localHitPoint) == _cell;
		}

		public bool IsSameTarget(HitPartTargetData data)
		{
			if (data.Part == _part && data.Cell == _cell)
			{
				return data.Collider == _collider;
			}
			return false;
		}

		public static HitPartTargetData GetTargetData(Fixture fixture, Halfling.Geometry.Vector2 hitPoint)
		{
			if (!(fixture.Body?.UserData is Ship ship))
			{
				throw new InvalidOperationException("Cannot get part target data for non-ship fixture.");
			}
			Halfling.Geometry.Vector2 localHitPoint = ship.DetTransformPointFromWorld(hitPoint);
			Part hitPart = ship.Physics.GetLocalContactPart(fixture, localHitPoint, out BaseCollider hitCollider);
			if (hitPart == null)
			{
				throw new InvalidOperationException("Fixture body is a ship, but is not attached to a part.");
			}
			IntVector2 cell = hitPart.PhysicalRect.ClampAndRoundPoint(localHitPoint);
			return new HitPartTargetData(hitPart, cell, hitCollider);
		}

		void ITarget.PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			PopulateEffectParams(effectParams, in spatialData);
		}

		MultiMediaEffectNode ITarget.CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			return CreateMediaEffects(effects, in spatialData);
		}
	}

	private readonly record struct HitPartTargetData(Part Part, IntVector2 Cell, BaseCollider? Collider);

	private class ShieldTarget : ITarget
	{
		private readonly ArcShield _shield;

		private readonly Ship _ship;

		private readonly Halfling.Geometry.Vector2 _localPoint;

		private readonly Direction _shipDirection;

		public ShieldTarget(ArcShield shield, Halfling.Geometry.Vector2 localPoint)
		{
			_shield = shield;
			_ship = _shield.Ship;
			_localPoint = localPoint;
			_shipDirection = _shield.ShipDirection;
		}

		public SpatialData? TryGetSpatialData()
		{
			if (_ship.Sim == null)
			{
				return null;
			}
			return GetSpatialData();
		}

		public SpatialData GetSpatialData()
		{
			Halfling.Geometry.Vector2 worldPoint = _ship.DetTransformPointToWorld(_localPoint);
			System.Numerics.Vector2 worldVelocity = _ship.Physics.Body?.GetLinearVelocityFromWorldPoint(worldPoint) ?? ((System.Numerics.Vector2)Halfling.Geometry.Vector2.Zero);
			Direction direction = ((_shield.Ship != null) ? _shield.DetWorldDirection : _ship.DetTransformRotationToWorld(_shipDirection));
			return new SpatialData(worldPoint, worldVelocity, direction);
		}

		public void PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			effectParams.WorldPoint = spatialData.WorldLocation;
			effectParams.WorldVelocity = spatialData.WorldVelocity;
			effectParams.FrameOfReference = spatialData.WorldVelocity;
			effectParams.HitShip = _ship;
			effectParams.HitShield = _shield;
		}

		public MultiMediaEffectNode CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			Halfling.Geometry.Vector2 visualHitPoint = _ship.ConvertWorldPointFromDeterministic(spatialData.WorldLocation);
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(effects, _ship.Sim, visualHitPoint);
			node.Parameters.WorldVelocity = spatialData.WorldVelocity;
			node.Parameters.FrameOfReference = spatialData.WorldVelocity;
			node.Parameters.HitShip = _ship;
			node.Parameters.HitShield = _shield;
			return node;
		}

		public bool IsValidTarget()
		{
			if (_shield.Ship?.Sim != null)
			{
				return _shield.DamageFraction < 1f;
			}
			return false;
		}

		public bool IsSameTarget(Fixture fixture, Halfling.Geometry.Vector2 hitPoint)
		{
			if (fixture.UserData == _shield)
			{
				return hitPoint.DistanceSquaredTo(_ship.DetTransformPointToWorld(_localPoint)) <= 1f;
			}
			return false;
		}

		void ITarget.PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			PopulateEffectParams(effectParams, in spatialData);
		}

		MultiMediaEffectNode ITarget.CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			return CreateMediaEffects(effects, in spatialData);
		}
	}

	private class BulletTarget : ITarget
	{
		private readonly BulletTargetable _bulletTarget;

		public BulletTarget(BulletTargetable bulletTarget)
		{
			_bulletTarget = bulletTarget;
		}

		public SpatialData? TryGetSpatialData()
		{
			if (_bulletTarget.Sim == null)
			{
				return null;
			}
			return GetSpatialData();
		}

		public SpatialData GetSpatialData()
		{
			return new SpatialData(_bulletTarget.Bullet.Physics.Location, _bulletTarget.Bullet.Physics.LinearVelocity, _bulletTarget.Bullet.Physics.Rotation);
		}

		public void PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			effectParams.WorldPoint = spatialData.WorldLocation;
			effectParams.WorldVelocity = spatialData.WorldVelocity;
			effectParams.FrameOfReference = spatialData.WorldVelocity;
			effectParams.HitBullet = _bulletTarget;
		}

		public MultiMediaEffectNode CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(effects, _bulletTarget.Sim, _bulletTarget.Bullet.Location);
			node.Parameters.WorldVelocity = spatialData.WorldVelocity;
			node.Parameters.FrameOfReference = spatialData.WorldVelocity;
			node.Parameters.HitBullet = _bulletTarget;
			return node;
		}

		public bool IsValidTarget()
		{
			if (_bulletTarget.Sim != null)
			{
				return _bulletTarget.Health > 0;
			}
			return false;
		}

		public bool IsSameTarget(Fixture fixture, Halfling.Geometry.Vector2 hitPoint)
		{
			return fixture.Body == _bulletTarget.Bullet.Physics.Body;
		}

		void ITarget.PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			PopulateEffectParams(effectParams, in spatialData);
		}

		MultiMediaEffectNode ITarget.CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			return CreateMediaEffects(effects, in spatialData);
		}
	}

	private class CrewTarget : ITarget
	{
		private readonly SpaceCrew _crew;

		public CrewTarget(SpaceCrew crew)
		{
			_crew = crew;
		}

		public SpatialData? TryGetSpatialData()
		{
			if (_crew.Sim == null)
			{
				return null;
			}
			return GetSpatialData();
		}

		public SpatialData GetSpatialData()
		{
			return new SpatialData(_crew.DetWorldLocation, _crew.Physics.LinearVelocity, _crew.Physics.Rotation);
		}

		public void PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			effectParams.WorldPoint = spatialData.WorldLocation;
			effectParams.WorldVelocity = spatialData.WorldVelocity;
			effectParams.FrameOfReference = spatialData.WorldVelocity;
			effectParams.HitCrew = _crew;
		}

		public MultiMediaEffectNode CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(effects, _crew.Sim, _crew.WorldLocation);
			node.Parameters.WorldVelocity = spatialData.WorldVelocity;
			node.Parameters.FrameOfReference = spatialData.WorldVelocity;
			node.Parameters.HitCrew = _crew;
			return node;
		}

		public bool IsValidTarget()
		{
			return _crew.Sim != null;
		}

		public bool IsSameTarget(Fixture fixture, Halfling.Geometry.Vector2 hitPoint)
		{
			return _crew.Physics.Body == fixture.Body;
		}

		void ITarget.PopulateEffectParams(HitEffectParams effectParams, in SpatialData spatialData)
		{
			PopulateEffectParams(effectParams, in spatialData);
		}

		MultiMediaEffectNode ITarget.CreateMediaEffects(MultiMediaEffectRules effects, in SpatialData spatialData)
		{
			return CreateMediaEffects(effects, in spatialData);
		}
	}

	[Serialize]
	[PortableHash]
	public Range<ModifiableInt> MaxChainLength = null;

	[Serialize]
	[PortableHash]
	public ModifiableFloat InitialRadius;

	[Serialize]
	[PortableHash]
	public ModifiableFloat ChainRadius;

	[Serialize]
	[PortableHash]
	public MultiHitEffectRules HitEffects;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat InitialChance = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableInt> InitialStrikes = new Range<ModifiableInt>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat InitialStrikeRandomOffsetRadius = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle MaxInitialAngle = (float)Math.PI;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RaycastInitialTargets;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ChainChance = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<ModifiableInt> ChainStrikes = new Range<ModifiableInt>(1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ChainEffectFalloff = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableAngle MaxChainAngle = (float)Math.PI;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ChainDelay = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool PreventSameTargetForSplitStrikes = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public PartRectType RectType;

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? HitFilter;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public EffectFilter InitialFilter = new EffectFilter(EffectFilter.Defaults.Enemy);

	[Serialize(Optional = true)]
	[PortableHash]
	public EffectFilter? ChainFilter;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? MediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ChainMediaEffects;

	public override async void DoEffect(HitEffectParams effectParams)
	{
		float initialRadius;
		int initialStrikes;
		if (!_ValidateHit() || effectParams.Sim.Rand.Single() > InitialChance.GetValue(effectParams) || (initialRadius = InitialRadius.GetValue(effectParams)) <= 0f || (initialStrikes = InitialStrikes.Evaluate(effectParams, effectParams.Sim.Rand)) <= 0 || !TryGetEffectData(effectParams, out var effectData))
		{
			return;
		}
		using (effectParams.Retain())
		{
			using TempList<ITarget> targets = TempList<ITarget>.Alloc();
			using TempQueue<StrikeSource> strikeQueue = TempQueue<StrikeSource>.Alloc();
			DoInitialStrikes(targets, strikeQueue, initialRadius, initialStrikes, effectParams, effectData.Value);
			if (strikeQueue.Count == 0)
			{
				return;
			}
			while (strikeQueue.Count > 0)
			{
				await DoDelay(effectData.Value.Delay, Halfling.Geometry.Vector2.Zero, null, effectParams.Sim);
				int strikeGroupCount = strikeQueue.Count;
				for (int i = 0; i < strikeGroupCount; i++)
				{
					StrikeSource strikeSource = strikeQueue.Dequeue();
					targets.Clear();
					DoChainStrikes(targets, strikeQueue, effectData.Value, in strikeSource, effectParams);
				}
			}
		}
		bool _ValidateHit()
		{
			if (HitFilter != null)
			{
				return HitFilter.ValidateHitShipAndPart(effectParams.HitShip, effectParams.HitPart, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip, effectParams.Flags, isDetachedPartValid: true);
			}
			return true;
		}
	}

	private void DoInitialStrikes(List<ITarget> targets, Queue<StrikeSource> strikeQueue, float radius, float strikes, HitEffectParams effectParams, in EffectData data)
	{
		Angle maxInitialAngle = MaxInitialAngle.GetValue(effectParams);
		FindPotentialTargets(targets, effectParams.WorldPoint, radius, effectParams.WorldDirection, maxInitialAngle, effectParams, InitialFilter);
		if (targets.Count == 0)
		{
			return;
		}
		float chainChance = ChainChance.GetValue(effectParams);
		Range<int> chainStrikesRange = new Range<int>(ChainStrikes.Min.GetValue(effectParams), ChainStrikes.Max.GetValue(effectParams));
		Circle randomOriginCircle = new Circle(effectParams.WorldPoint, InitialStrikeRandomOffsetRadius.GetValue(effectParams));
		int i;
		for (i = 0; (float)i < strikes; i++)
		{
			if (targets.Count == 0)
			{
				break;
			}
			Halfling.Geometry.Vector2 origin = ((randomOriginCircle.Radius <= 0f) ? effectParams.WorldPoint : effectParams.Sim.Rand.PointInside(randomOriginCircle));
			ITarget target = _GetTarget(origin, out var targetIndex, out var spatialData);
			MediaEffectRules[] array = MediaEffects?.Effects;
			if (array != null && array.Length > 0)
			{
				using MultiMediaEffectNode mediaNode = target.CreateMediaEffects(MediaEffects, in spatialData);
				mediaNode.Parameters.SourceLocation = origin;
				mediaNode.Parameters.SourceShip = effectParams.SourceShip;
				mediaNode.Parameters.TargetShip = effectParams.TargetShip;
				mediaNode.Parameters.Intensity = effectParams.EffectScale;
				mediaNode.PlayOneShot();
			}
			HitEffectRules[] array2 = HitEffects?.Effects;
			if (array2 != null && array2.Length > 0)
			{
				HitEffectParams strikeParams = HitEffectParams.AllocClone(effectParams);
				target.PopulateEffectParams(strikeParams, in spatialData);
				HitEffects.DoEffect(strikeParams);
			}
			if (targetIndex >= 0 && _ShouldRemoveTarget())
			{
				targets.RemoveAtSwap(targetIndex);
			}
			if (data.MaxChainLength > 1 && !(effectParams.Sim.Rand.Single() > chainChance))
			{
				int chainStrikes = effectParams.Sim.Rand.Int32(chainStrikesRange);
				if (chainStrikes > 0)
				{
					Direction localStrikeDirection = (spatialData.WorldLocation - origin).Direction - (float)spatialData.WorldDirection;
					strikeQueue.Enqueue(new StrikeSource(target, spatialData, 1, chainStrikes, localStrikeDirection));
				}
			}
			bool _ShouldRemoveTarget()
			{
				if ((float)i < strikes)
				{
					if (!PreventSameTargetForSplitStrikes)
					{
						return !target.IsValidTarget();
					}
					return true;
				}
				return false;
			}
		}
		ITarget _GetTarget(Halfling.Geometry.Vector2 v, out int reference, out SpatialData reference2)
		{
			reference = ((targets.Count != 1) ? effectParams.Sim.Rand.Int32(0, targets.Count - 1) : 0);
			ITarget initialTarget = targets[reference];
			SpatialData initialSpatialData = initialTarget.GetSpatialData();
			reference2 = initialSpatialData;
			if (!RaycastInitialTargets)
			{
				return initialTarget;
			}
			Category collisionCategories = initialTarget.ObstructingPartCategories;
			if (InitialFilter.Shields)
			{
				collisionCategories |= Category.Cat9;
			}
			var (fixture, hitData) = effectParams.Sim.PhysicsWorld.RayCastFirst(v, reference2.WorldLocation, out var hitPoint, out var _, _ValidateFixture, collisionCategories);
			if (fixture == null)
			{
				return initialTarget;
			}
			if (hitData is ArcShield hitShield)
			{
				if (initialTarget.IsSameTarget(fixture, hitPoint))
				{
					return initialTarget;
				}
				reference = -1;
				return new ShieldTarget(hitShield, hitShield.Ship.DetTransformPointFromWorld(hitPoint));
			}
			if (hitData is HitPartTargetData hitPartTargetData)
			{
				if (initialTarget is PartTarget partTarget && partTarget.IsSameTarget(hitPartTargetData))
				{
					return initialTarget;
				}
				reference = -1;
				return new PartTarget(hitPartTargetData);
			}
			return initialTarget;
			(bool, object?) _ValidateFixture(Fixture f, Halfling.Geometry.Vector2 p)
			{
				object userData = f.UserData;
				if (userData is ArcShield shield)
				{
					if (shield.Ship == null)
					{
						return (false, shield);
					}
					ArcShield shield2 = shield;
					Halfling.Geometry.Vector2 offset = initialSpatialData.WorldLocation - v;
					Halfling.Geometry.Vector2 shipVelocity = (shield2.Ship?.Physics.Body?.GetLinearVelocityFromWorldPoint(p)).GetValueOrDefault();
					return (shield2.ValidateShieldHit(p, offset + shipVelocity), shield2);
				}
				if (userData is Ship ship)
				{
					Halfling.Geometry.Vector2 localPoint = ship.DetTransformPointFromWorld(p);
					Part hitPart = ship.Physics.GetLocalContactPart(f, localPoint, out BaseCollider hitCollider);
					if (hitPart == null)
					{
						return (false, null);
					}
					return (true, new HitPartTargetData(hitPart, hitPart.PhysicalRect.ClampAndRoundPoint(localPoint), hitCollider));
				}
				return (false, null);
			}
		}
	}

	private void DoChainStrikes(List<ITarget> targets, Queue<StrikeSource> strikeQueue, in EffectData data, in StrikeSource strikeSource, HitEffectParams effectParams)
	{
		SpatialData spatialSource = strikeSource.Source.TryGetSpatialData() ?? strikeSource.CachedSourceSpatialData;
		Direction sourceWorldStrikeDirection = strikeSource.LocalDirection + (float)spatialSource.WorldDirection;
		float effectScale = (data.Falloff.Equals(0f) ? effectParams.EffectScale : (effectParams.EffectScale * Mathx.Pow(Mathx.InverseLerp(data.MaxChainLength, 0f, strikeSource.ChainIndex), data.Falloff)));
		Angle maxChainAngle = MaxChainAngle.GetValue(effectParams.Buffs, effectParams.Statuses, null, effectScale);
		EffectFilter filter = ChainFilter ?? InitialFilter;
		FindPotentialTargets(targets, spatialSource.WorldLocation, data.Radius, sourceWorldStrikeDirection, maxChainAngle, effectParams, filter);
		if (targets.Count == 0)
		{
			return;
		}
		float chainChance = ChainChance.GetValue(effectParams.Buffs, effectParams.Statuses, null, effectScale);
		Range<int> chainStrikesRange = new Range<int>(ChainStrikes.Min.GetValue(effectParams.Buffs, effectParams.Statuses, null, effectScale), ChainStrikes.Max.GetValue(effectParams.Buffs, effectParams.Statuses, null, effectScale));
		for (int i = 0; i < strikeSource.StrikeCount; i++)
		{
			if (targets.Count == 0)
			{
				break;
			}
			int targetIndex = ((targets.Count != 1) ? effectParams.Sim.Rand.Int32(0, targets.Count - 1) : 0);
			ITarget target = targets[targetIndex];
			SpatialData spatialData = target.GetSpatialData();
			MediaEffectRules[] array = ChainMediaEffects?.Effects;
			if (array != null && array.Length > 0)
			{
				if (target is PartTarget pt && pt.Part.Location == new IntVector2(-6, 15))
				{
					Debugger.Break();
				}
				using MultiMediaEffectNode mediaNode = target.CreateMediaEffects(ChainMediaEffects, in spatialData);
				mediaNode.Parameters.SourceLocation = spatialSource.WorldLocation;
				mediaNode.Parameters.SourceShip = effectParams.SourceShip;
				mediaNode.Parameters.TargetShip = effectParams.TargetShip;
				mediaNode.Parameters.Intensity = effectScale;
				mediaNode.PlayOneShot();
			}
			HitEffectRules[] array2 = HitEffects?.Effects;
			if (array2 != null && array2.Length > 0)
			{
				HitEffectParams strikeParams = HitEffectParams.AllocClone(effectParams);
				strikeParams.HitShip = null;
				strikeParams.HitShield = null;
				strikeParams.HitPart = null;
				strikeParams.HitCollider = null;
				strikeParams.HitBullet = null;
				strikeParams.HitCrew = null;
				strikeParams.EffectScale = effectScale;
				target.PopulateEffectParams(strikeParams, in spatialData);
				HitEffects.DoEffect(strikeParams);
			}
			if (i < strikeSource.StrikeCount && (PreventSameTargetForSplitStrikes || !target.IsValidTarget()))
			{
				targets.RemoveAtSwap(targetIndex);
			}
			int nextStrikeIndex = strikeSource.ChainIndex + 1;
			if (data.MaxChainLength > nextStrikeIndex && !(effectParams.Sim.Rand.Single() > chainChance))
			{
				int chainStrikes = effectParams.Sim.Rand.Int32(chainStrikesRange);
				if (chainStrikes > 0)
				{
					Direction localStrikeDirection = (spatialData.WorldLocation - spatialSource.WorldLocation).Direction - (float)spatialData.WorldDirection;
					strikeQueue.Enqueue(new StrikeSource(target, spatialData, nextStrikeIndex, chainStrikes, localStrikeDirection));
				}
			}
		}
	}

	private void FindPotentialTargets(List<ITarget> targets, Halfling.Geometry.Vector2 worldPoint, float radius, Direction worldDirection, Angle maxAngle, HitEffectParams effectParams, EffectFilter filter)
	{
		if (filter.Ships)
		{
			FindPartTargets(targets, worldPoint, radius, worldDirection, maxAngle, effectParams, filter);
		}
		if (filter.Shields)
		{
			FindShieldTargets(targets, worldPoint, radius, worldDirection, maxAngle, effectParams, filter);
		}
		if (filter.Bullets)
		{
			FindBulletTargets(targets, worldPoint, radius, worldDirection, maxAngle, effectParams, filter);
		}
		if (filter.Crew)
		{
			FindCrewTargets(targets, worldPoint, radius, worldDirection, maxAngle, effectParams, filter);
		}
	}

	private void FindPartTargets(List<ITarget> targets, Halfling.Geometry.Vector2 worldPoint, float radius, Direction worldDirection, Angle maxAngle, HitEffectParams effectParams, EffectFilter filter)
	{
		Circle worldCircle = new Circle(in worldPoint, radius);
		using TempList<Ship> ships = TempList<Ship>.Alloc();
		effectParams.Sim.Ships.DetFindIntersectingWith(worldCircle, ships);
		foreach (Ship ship in ships)
		{
			if (filter.ValidateHitShip(ship, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
			{
				FindShipPartTargets(targets, worldPoint, radius, worldDirection, maxAngle, effectParams, filter, ship);
			}
		}
	}

	private void FindShipPartTargets(List<ITarget> targets, Halfling.Geometry.Vector2 worldPoint, float radius, Direction worldDirection, Angle maxAngle, HitEffectParams effectParams, EffectFilter filter, Ship ship)
	{
		Halfling.Geometry.Vector2 shipLoc = ship.DetTransformPointFromWorld(worldPoint);
		Direction sourceDirection = ship.DetTransformRotationFromWorld(worldDirection);
		radius /= ship.WorldUniformScale;
		int xMin = (int)Mathx.Floor(shipLoc.X - radius);
		int xMax = (int)Mathx.Floor(shipLoc.X + radius);
		int yMin = (int)Mathx.Floor(shipLoc.Y - radius);
		int yMax = (int)Mathx.Floor(shipLoc.Y + radius);
		float sqrRadius = radius.Squared();
		for (int y = yMin; y <= yMax; y++)
		{
			for (int x = xMin; x <= xMax; x++)
			{
				_CheckCell(new IntVector2(x, y));
			}
		}
		void _CheckCell(IntVector2 cell)
		{
			Halfling.Geometry.Vector2 center = (Halfling.Geometry.Vector2)cell + Halfling.Geometry.Vector2.Half;
			float sqrDist = new Rect((Halfling.Geometry.Vector2)cell, in Halfling.Geometry.Vector2.One).DistanceSquaredTo(in shipLoc);
			if (!(sqrDist >= sqrRadius) && IsWithinMaxAngle(shipLoc, center, sourceDirection, maxAngle))
			{
				Part part = ship.Parts[cell, RectType];
				if (part != null && filter.ValidateHitPart(part, effectParams.Flags))
				{
					targets.Add(new PartTarget(part, cell));
				}
			}
		}
	}

	private void FindShieldTargets(List<ITarget> targets, Halfling.Geometry.Vector2 worldPoint, float radius, Direction worldDirection, Angle maxAngle, HitEffectParams effectParams, EffectFilter filter)
	{
		float sqrRadius = radius.Squared();
		AABB bounds = new Circle(in worldPoint, radius).BoundingRect;
		effectParams.Sim.PhysicsWorld.QueryAABB((Fixture fixture) =>
		{
			ArcShield arcShield = (ArcShield)fixture.UserData;
			if (arcShield.Sim != effectParams.Sim)
			{
				return true;
			}
			Sector detWorldSector = arcShield.DetWorldSector;
			Circle circle = detWorldSector.Circle;
			Circle circle2 = new Circle(in circle.Center, circle.Radius - 0.5f);
			if (circle.DistanceSquaredTo(in worldPoint) >= sqrRadius || circle2.Contains(in worldPoint) || !filter.ValidateHitShield(arcShield, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip))
			{
				return true;
			}
			float arcLength = detWorldSector.ArcLength;
			int num = (int)Mathx.Ceiling(arcLength);
			float num2 = (float)detWorldSector.Arc.Width / (float)num;
			Sector shipSector = arcShield.ShipSector;
			for (int i = 0; i < num; i++)
			{
				Angle angle = detWorldSector.Arc.NearEdge + ((float)i + 0.5f) * num2;
				Halfling.Geometry.Vector2 vector = circle.FindPointAtDirection(angle);
				Halfling.Geometry.Vector2 v = circle2.FindPointAtDirection(angle);
				if (arcShield.ValidateShieldHit(vector, (v - worldPoint).Normalize() * 1000000f))
				{
					float num3 = vector.DistanceSquaredTo(in worldPoint);
					if (num3 < sqrRadius && IsWithinMaxAngle(worldPoint, vector, worldDirection, maxAngle))
					{
						Direction direction = shipSector.Arc.NearEdge + ((float)i + 0.5f) * num2;
						targets.Add(new ShieldTarget(arcShield, shipSector.Circle.FindPointAtDirection(direction)));
					}
				}
			}
			return true;
		}, ref bounds, Category.Cat9);
	}

	private void FindBulletTargets(List<ITarget> targets, Halfling.Geometry.Vector2 worldPoint, float radius, Direction worldDirection, Angle maxAngle, HitEffectParams effectParams, EffectFilter filter)
	{
		Circle worldCircle = new Circle(in worldPoint, radius);
		float sqrRadius;
		using (TempList<Geo<BulletTargetable, Halfling.Geometry.Vector2>> bullets = TempList<Geo<BulletTargetable, Halfling.Geometry.Vector2>>.Alloc())
		{
			effectParams.Sim.Bullets.TargetableBullets.FindIntersectsWith(worldCircle, bullets);
			sqrRadius = radius.Squared();
			foreach (var (target, targetLoc) in bullets)
			{
				if (_IsValidTarget(target, targetLoc))
				{
					targets.Add(new BulletTarget(target));
				}
			}
		}
		bool _IsValidTarget(BulletTargetable hitBullet, Halfling.Geometry.Vector2 target2)
		{
			float sqrDist = target2.DistanceSquaredTo(in worldPoint);
			if (sqrDist < sqrRadius && IsWithinMaxAngle(worldPoint, target2, worldDirection, maxAngle))
			{
				return filter.ValidateHitBullet(hitBullet, effectParams.SourceShip);
			}
			return false;
		}
	}

	private void FindCrewTargets(List<ITarget> targets, Halfling.Geometry.Vector2 worldPoint, float radius, Direction worldDirection, Angle maxAngle, HitEffectParams effectParams, EffectFilter filter)
	{
		Circle worldCircle = new Circle(in worldPoint, radius);
		float sqrRadius;
		using (TempList<SpaceCrew> intersectingCrew = TempList<SpaceCrew>.Alloc())
		{
			effectParams.Sim.Crew.DetFindSpaceCrewIntersectingWith(worldCircle, intersectingCrew);
			sqrRadius = radius.Squared();
			foreach (SpaceCrew crew in intersectingCrew)
			{
				if (_IsValidTarget(crew))
				{
					targets.Add(new CrewTarget(crew));
				}
			}
		}
		bool _IsValidTarget(SpaceCrew spaceCrew)
		{
			Halfling.Geometry.Vector2 loc = spaceCrew.DetWorldLocation;
			float sqrDist = loc.DistanceSquaredTo(in worldPoint);
			if (sqrDist < sqrRadius && IsWithinMaxAngle(worldPoint, loc, worldDirection, maxAngle))
			{
				return filter.ValidateHitCrew(spaceCrew, effectParams.SourceShip, effectParams.SourcePlayerIndex, effectParams.TargetShip);
			}
			return false;
		}
	}

	private bool TryGetEffectData(HitEffectParams effectParams, [NotNullWhen(true)] out EffectData? data)
	{
		data = null;
		int maxChainLength = MaxChainLength.Evaluate(effectParams, effectParams.Sim.Rand);
		if (maxChainLength <= 0)
		{
			return false;
		}
		data = new EffectData
		{
			MaxChainLength = maxChainLength,
			Radius = ChainRadius.GetValue(effectParams),
			Falloff = ChainEffectFalloff.GetValue(effectParams),
			Delay = ChainDelay.GetValue(effectParams)
		};
		return true;
	}

	private static bool IsWithinMaxAngle(Halfling.Geometry.Vector2 source, Halfling.Geometry.Vector2 target, Direction forward, Angle maxAngle)
	{
		if ((float)maxAngle >= (float)Math.PI)
		{
			return true;
		}
		Direction targetDirection = source.DirectionTo(in target);
		return Mathx.Abs(forward.AngleTo(targetDirection)) <= (float)maxAngle;
	}
}
