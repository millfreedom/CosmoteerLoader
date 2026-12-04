using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// A part component that calculates a value based on the contents of tiles in a line that may be obstructed.
/// </summary>
internal class PartTileLineScoreValue : OperationalPartComponent, IPartComponentValue, IComponentValueProvider, ITileLineScorerOwner
{
	private class LineMediaHandler : ICustomEffectShape
	{
		public PartTileLineScoreValue Component { get; }

		public MultiMediaEffectNode? Node { get; private set; }

		public Vector2 EndPoint { get; private set; }

		public TileLineScorer.LineData Data => Component._scorer.Line;

		public PartTileLineScoreValueRules Rules => Component.Rules;

		public PartTileLineScoreValueRules.TileLine LineRules => Rules.Line;

		public LineMediaHandler(PartTileLineScoreValue component)
		{
			Component = component;
		}

		public void UpdateMedia()
		{
			EndPoint = (Vector2)LineRules.Direction.ToVector() * Data.ScoredTiles;
			_ValidateNodeState();
			if (Node != null)
			{
				Node.Parameters.Intensity = Data.ScoredTiles;
			}
			void _ValidateNodeState()
			{
				if (ShouldPlayMedia())
				{
					if (Node == null)
					{
						Component.Sim.EnqueueNonDeterministic(CreateMedia);
					}
				}
				else if (Node != null)
				{
					Component.Sim.EnqueueNonDeterministic(EndMedia);
				}
			}
		}

		public void EndMedia()
		{
			Node?.EndContinuous();
			Node = null;
		}

		private bool ShouldPlayMedia()
		{
			if (Component.IsOperational)
			{
				return Data.ScoredTiles > 0;
			}
			return false;
		}

		[MemberNotNull("Node")]
		private void CreateMedia()
		{
			PartTileLineScoreValueRules.TileLine lineRules = LineRules;
			Vector2 cellCentre = (Vector2)lineRules.Location + new Vector2(0.5f, 0.5f);
			Vector2 direction = LineRules.Direction.ToVector();
			Vector2 lineStart = cellCentre - direction / 2f;
			Vector2 shipLoc = Component.Part.TransformPointFromRules(lineStart);
			Direction shipDirection = Component.Part.TransformDirectionFromRules(direction.Direction);
			Node = MultiMediaEffectNode.Alloc(Rules.CustomShapeMediaEffects, Component.Ship, shipLoc, shipDirection);
			Node.Parameters.SourceShip = Component.Ship;
			Node.Parameters.CustomShape = this;
			Node.Parameters.Intensity = Data.ScoredTiles;
			Node.PlayContinuous();
		}

		bool ICustomEffectShape.IntersectsWith(RotRect rr)
		{
			return Component.Ship.TransformShapeFromWorld(rr).IntersectsWith((Rect)Component._scorer.GetLineExactArea(LineRules, Data));
		}

		bool ICustomEffectShape.IntersectsWith(Circle c)
		{
			return Component.Ship.TransformShapeFromWorld(c).IntersectsWith((Rect)Component._scorer.GetLineExactArea(LineRules, Data));
		}

		Vector2 ICustomEffectShape.FindClosestPoint(Vector2 point)
		{
			return GetNodeRelativeRect().ClampPoint(point);
		}

		Vector2 ICustomEffectShape.GetRandomPoint(Rand rand)
		{
			return rand.PointInside(GetNodeRelativeRect());
		}

		(Vector2 Point, float Value) ICustomEffectShape.GetRandomPointAndValue(Rand rand)
		{
			return (Point: rand.PointInside(GetNodeRelativeRect()), Value: Component._customShapeValueSource?.Value ?? 1f);
		}

		Vector2 ICustomEffectShape.GetEndPoint()
		{
			return EndPoint;
		}

		private Rect GetNodeRelativeRect()
		{
			return new Rect(0f, -0.5f, Data.ScoredTiles, 1f);
		}
	}

	private class LineOcclusionHandler
	{
		private readonly PartTileLineScoreValue _component;

		private IPartComponentValue? _effectScaleFactor;

		/// <summary>
		/// Stores the logical time of the next tick if operational. When non-operational, stores the remaining time until the next tick.
		/// </summary>
		private Time _tickTime;

		private bool _isOperational;

		private MultiMediaEffectNode? _mediaNode;

		public LineOcclusionHandler(PartTileLineScoreValue component)
		{
			_component = component;
		}

		public void OnAttached()
		{
			ID<PartComponentRules>? effectScaleFactor = _component.Rules.EffectScaleFactor;
			if (effectScaleFactor.HasValue)
			{
				ID<PartComponentRules> effectScaleFactorID = effectScaleFactor.GetValueOrDefault();
				_effectScaleFactor = _component.Part.GetComponent<IPartComponentValue>(effectScaleFactorID);
			}
		}

		public void OnDetaching()
		{
			_effectScaleFactor = null;
		}

		public void OnOperational()
		{
			Part part = _component.Part;
			if (float.IsNegativeInfinity(_tickTime))
			{
				_tickTime = part.Sim.LogicalTime + _component.Rules.OcclusionCheckInterval;
			}
			else
			{
				_tickTime += part.Sim.LogicalTime;
			}
			part.Ship.Parts.RegisterFixedUpdateCallback(-4, OnFixedUpdate);
			_isOperational = true;
		}

		public void OnNonOperational()
		{
			_tickTime -= _component.Part.Sim.LogicalTime;
			_component.Part.Ship.Parts.UnregisterFixedUpdateCallback(-4, OnFixedUpdate);
			EndMediaEffects(immediate: false);
			_isOperational = false;
		}

		private void OnFixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
		{
			while (_tickTime <= _component.Sim.LogicalTime)
			{
				HandleOcclusionForLine();
				_tickTime += _component.Rules.OcclusionCheckInterval;
			}
		}

		private void HandleOcclusionForLine()
		{
			PartTileLineScoreValueRules.TileLine lineRules = _component.Rules.Line;
			TileLineScorer.LineData lineData = _component._scorer.Line;
			if (lineData.ScoredTiles == 0 || lineRules.MaxOcclusionDistance <= 0)
			{
				EndMediaEffects(immediate: false);
				return;
			}
			Ship ship = _component.Ship;
			Part part = _component.Part;
			int length = Mathx.Min(lineRules.MaxOcclusionDistance, lineData.ScoredTiles);
			Segment lineSegment = ship.DetTransformShapeToWorld(PartTileLineScoreValueRules.GetShipRelativeSegment(in lineRules, length, part));
			if (!TryGetOccludingObject(lineSegment, out Vector2 hitPoint, out Vector2 hitNormal, out Part hitPart, out BaseCollider hitCollider, out ArcShield hitShield))
			{
				EndMediaEffects(immediate: false);
				return;
			}
			float effectScale = _CalculateEffectScale();
			Direction direction = (lineSegment.Point2 - lineSegment.Point1).Direction;
			if (_component.Rules.OcclusionHitEffects != null)
			{
				DoHitEffects(lineSegment, hitPoint, direction, hitPart.Ship, hitPart, hitCollider, hitShield, effectScale);
			}
			if (_component.Rules.OcclusionContinuousMediaEffects != null)
			{
				float intensity = _component.Rules.MediaIntensity?.GetValue(_component.Part, effectScale) ?? effectScale;
				CreateOrUpdateMediaEffectNode(hitPoint, hitNormal, direction, hitPart.Ship, hitPart, intensity);
			}
			float _CalculateEffectScale()
			{
				float value = _effectScaleFactor?.Value ?? 1f;
				value *= lineData.Score;
				float hitDistance = lineSegment.Point1.DistanceTo(in hitPoint);
				return _component.Rules.ApplyFalloff(value, hitDistance, lineRules.MaxTiles);
			}
		}

		private void CreateOrUpdateMediaEffectNode(Vector2 hitPoint, Vector2 hitNormal, Direction direction, Ship hitShip, Part hitPart, float intensity)
		{
			if (_mediaNode == null)
			{
				_mediaNode = CreateMediaEffectNode(hitPoint, hitNormal, direction, hitShip, hitPart, intensity);
				_mediaNode.PlayContinuous();
				return;
			}
			_mediaNode.Location = hitPoint;
			_mediaNode.Rotation = direction;
			_mediaNode.Parameters.Intensity = intensity;
			_mediaNode.Parameters.HitShip = hitShip;
			_mediaNode.Parameters.HitPart = hitPart;
			_mediaNode.Parameters.HitNormal = hitNormal;
		}

		private void EndMediaEffects(bool immediate)
		{
			if (_mediaNode != null)
			{
				MultiMediaEffectNode node = _mediaNode;
				_component.Sim.EnqueueNonDeterministic(() =>
				{
					node.EndContinuous(immediate);
				});
				_mediaNode = null;
			}
		}

		private MultiMediaEffectNode CreateMediaEffectNode(Vector2 hitPoint, Vector2 hitNormal, Direction direction, Ship hitShip, Part hitPart, float intensity)
		{
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(_component.Rules.OcclusionContinuousMediaEffects, _component.Sim, hitPoint, direction);
			node.Parameters.AddBuffs(_component.Part.Buffs);
			node.Parameters.Intensity = intensity;
			node.Parameters.SourceShip = _component.Ship;
			node.Parameters.HitShip = hitShip;
			node.Parameters.HitPart = hitPart;
			node.Parameters.HitNormal = hitNormal;
			return node;
		}

		private void PlayMediaEffects(Vector2 hitPoint, Vector2 hitNormal, Direction direction, Ship hitShip, Part hitPart, float intensity)
		{
			MultiMediaEffectNode node = MultiMediaEffectNode.Alloc(_component.Rules.OcclusionContinuousMediaEffects, _component.Sim, hitPoint, direction);
			node.Parameters.AddBuffs(_component.Part.Buffs);
			node.Parameters.Intensity = intensity;
			node.Parameters.SourceShip = _component.Ship;
			node.Parameters.HitShip = hitShip;
			node.Parameters.HitPart = hitPart;
			node.Parameters.HitNormal = hitNormal;
			node.PlayOneShot();
		}

		private void DoHitEffects(Segment lineSegment, Vector2 hitPoint, Direction direction, Ship hitShip, Part hitPart, BaseCollider? hitCollider, ArcShield? hitShield, float effectScale)
		{
			Ship ship = _component.Ship;
			Part part = _component.Part;
			using HitEffectParams hitParams = HitEffectParams.Alloc(ship.Sim, hitPoint, part.Buffs, part.Statuses);
			hitParams.EffectScale = effectScale;
			hitParams.WorldDirection = direction;
			hitParams.SourceShip = ship;
			hitParams.SourcePlayerIndex = ship.Metadata.PlayerIndex;
			hitParams.SourcePart = part;
			hitParams.SourceShipRelativePoint = _component.ShipLocation;
			hitParams.CurrentActionSourcePlayer = ship.Sim.CurrentActionSourcePlayer ?? new ActionSourcePlayer(ship.Metadata.PlayerIndex, ship.Sim.LogicalTime);
			hitParams.HitShip = hitShip;
			hitParams.HitPart = hitPart;
			hitParams.HitShield = hitShield;
			hitParams.HitCollider = hitCollider;
			ship.Sim.EnqueueDeterministic(ship.UniqueID, _component.Rules.OcclusionHitEffects, hitParams);
		}

		private bool TryGetOccludingObject(Segment lineSegment, out Vector2 hitPoint, out Vector2 hitNormal, [NotNullWhen(true)] out Part? hitPart, [NotNullWhen(true)] out BaseCollider? hitCollider, out ArcShield? hitShield)
		{
			if (!TryGetOccludingFixture(lineSegment, out Fixture fixture, out hitPoint, out hitNormal))
			{
				hitPart = null;
				hitCollider = null;
				hitShield = null;
				return false;
			}
			Ship hitShip = (Ship)fixture.Body.UserData;
			hitShield = fixture.UserData as ArcShield;
			if (hitShield == null)
			{
				hitPart = hitShip.Physics.GetContactPart(fixture, hitPoint, out hitCollider);
			}
			else
			{
				hitPart = hitShield.Part;
				hitCollider = null;
			}
			return hitPart != null;
		}

		private bool TryGetOccludingFixture(Segment line, [NotNullWhen(true)] out Fixture? fixture, out Vector2 hitPoint, out Vector2 hitNormal)
		{
			Category categories = Category.Cat2 | Category.Cat3;
			if (_component.Rules.OccludedByShields)
			{
				categories |= Category.Cat9;
			}
			fixture = _component.Sim.PhysicsWorld.RayCastFirst(line.Point1, line.Point2, out hitPoint, out hitNormal, categories, 0.5f, _ValidateHit);
			return fixture != null;
			bool _IsOtherShip(Fixture fixture2, Vector2 point)
			{
				if (fixture2.Body != null)
				{
					return fixture2.Body.UserData != _component.Ship;
				}
				return false;
			}
			bool _ValidateHit(Fixture fixture2, Vector2 point)
			{
				if (_IsOtherShip(fixture2, point))
				{
					if (fixture2.UserData is ArcShield shield)
					{
						return shield.ValidateShieldHit(point, line.Point2 - line.Point1);
					}
					return true;
				}
				return false;
			}
		}
	}

	private readonly TileLineScorer _scorer;

	private LineMediaHandler? _mediaHandler;

	private IPartComponentValue? _customShapeValueSource;

	private readonly LineOcclusionHandler? _occlusionHandler;

	public new PartTileLineScoreValueRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<PartTileLineScoreValueRules>(base.Rules);
		}
	}

	public float Value
	{
		get;
		protected set
		{
			if (!value.Equals(field))
			{
				field = value;
				ValueChanged?.Invoke(this, EventArgs.Empty);
			}
		}
	}

	CommonBasePart? ITileLineScorerOwner.Part => Part;

	public event EventHandler<EventArgs>? ValueChanged;

	public PartTileLineScoreValue(PartTileLineScoreValueRules rules)
		: base(rules)
	{
		_scorer = new TileLineScorer(this);
		if (Rules.SupportsOcclusionChecking)
		{
			_occlusionHandler = new LineOcclusionHandler(this);
		}
	}

	void ITileLineScorerOwner.OnScoreUpdated(float newScore)
	{
		Value = newScore;
		_mediaHandler?.UpdateMedia();
	}

	PartInfo? ITileLineScorerOwner.GetPartAt(IntVector2 cell, PartRectType rectType)
	{
		return Ship.Parts[cell, rectType];
	}

	protected override void OnPartAttached()
	{
		ID<PartComponentRules>? customShapeValueSource = Rules.CustomShapeValueSource;
		if (customShapeValueSource.HasValue)
		{
			ID<PartComponentRules> valueSourceID = customShapeValueSource.GetValueOrDefault();
			_customShapeValueSource = Part.GetComponent<IPartComponentValue>(valueSourceID);
		}
		_occlusionHandler?.OnAttached();
		if (Rules.CustomShapeMediaEffects != null)
		{
			_mediaHandler = new LineMediaHandler(this);
		}
		if (Ship.IsActive)
		{
			Initialize();
		}
		else
		{
			Ship.Activated += OnShipActivated;
		}
	}

	private void Initialize()
	{
		Ship.Parts.PartAdded += _scorer.OnPartAddedOrRemoved;
		Ship.Parts.PartRemoved += _scorer.OnPartAddedOrRemoved;
		_scorer.RecalculateScore();
	}

	private void OnShipActivated(object? sender, EventArgs e)
	{
		Ship.Activated -= OnShipActivated;
		Initialize();
	}

	protected override void OnPartDetaching()
	{
		_customShapeValueSource = null;
		_mediaHandler?.EndMedia();
		_occlusionHandler?.OnDetaching();
		Ship.Parts.PartAdded -= _scorer.OnPartAddedOrRemoved;
		Ship.Parts.PartRemoved -= _scorer.OnPartAddedOrRemoved;
	}

	protected override void OnOperational()
	{
		_mediaHandler?.UpdateMedia();
		_occlusionHandler?.OnOperational();
	}

	protected override void OnNonOperational()
	{
		_mediaHandler?.UpdateMedia();
		_occlusionHandler?.OnNonOperational();
	}
}
