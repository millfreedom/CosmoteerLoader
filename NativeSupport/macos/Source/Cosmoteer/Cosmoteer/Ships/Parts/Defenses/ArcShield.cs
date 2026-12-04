using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Quick;
using Halfling.Physics2D.Collision;
using Halfling.Physics2D.Collision.Shapes;
using Halfling.Physics2D.Common;
using Halfling.Physics2D.Dynamics;
using Halfling.Physics2D.Dynamics.Contacts;
using Halfling.Pooling;
using Halfling.Scene2D;
using Halfling.Scene2D.Physics;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Defenses;

/// <summary>
/// Projects a defensive arc of energy that blocks incoming fire.
/// </summary>
internal class ArcShield : OperationalChainablePartComponent, IPartComponentTrigger, IComponentTriggerProvider
{
	public const float SHIELD_RADIUS_THRESHOLD = 0.5f;

	private static readonly ConditionalWeakTable<Ship, List<ArcShield>> s_shipShields = new ConditionalWeakTable<Ship, List<ArcShield>>();

	private Fixture? _fixture;

	private readonly Dictionary<Fixture, (Arc Arc, int Tick, bool Changed)>? _othersBlockedArcs;

	private readonly Dictionary<Fixture, Arc>? _selfBlockedArcs;

	private bool _fixedUpdateRegistered;

	private readonly List<MultiMediaEffectNode>? _shieldEffects;

	private byte _needsRefreshShieldEffects;

	private Angle? _cachedArcAngle;

	private float? _cachedArcRadius;

	/// <summary>
	/// Gets the rules for this ArcShield.
	/// </summary>
	public new ArcShieldRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<ArcShieldRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets the resource storage from which this shield drains when hit, or null if it does drain a storage.
	/// </summary>
	public IResourceStorage? ResourceStorage { get; private set; }

	/// <summary>
	/// Gets the effective number of hit points that this shield has.
	/// </summary>
	public int EffectiveHealth
	{
		get
		{
			if (ResourceStorage == null)
			{
				return int.MaxValue;
			}
			return (int)Mathx.Ceiling((float)ResourceStorage.Resources / Rules.ResourceDrainPerDamage.GetValue(Part, 1f));
		}
	}

	/// <summary>
	/// Gets the maximum effective number of hit points that this shield can have.
	/// </summary>
	public int MaxEffectiveHealth
	{
		get
		{
			if (ResourceStorage == null)
			{
				return int.MaxValue;
			}
			return (int)Mathx.Ceiling((float)ResourceStorage.MaxResources / Rules.ResourceDrainPerDamage.GetValue(Part, 1f));
		}
	}

	/// <summary>
	/// Gets the amount of damage applied to this shield as a fraction of its maximum health.
	/// </summary>
	public float DamageFraction
	{
		get
		{
			if (ResourceStorage != null)
			{
				return 1f - (float)ResourceStorage.Resources / (float)ResourceStorage.MaxResources;
			}
			return 0f;
		}
	}

	/// <summary>
	/// Gets the world-relative radius of this shield.
	/// </summary>
	public float WorldRadius => ArcRadius * Ship.WorldUniformScale;

	/// <summary>
	/// Gets the world-relative arc that this shield covers.
	/// </summary>
	public Arc DetWorldArc => new Arc(DetWorldDirection - (float)ArcAngle / 2f, ArcAngle);

	/// <summary>
	/// Gets the world-relative sector that this shield covers.
	/// </summary>
	public Sector DetWorldSector => new Sector(new Circle(DetWorldLocation, WorldRadius), DetWorldArc);

	/// <summary>
	/// Gets the ship-relative arc that this shield covers.
	/// </summary>
	public Arc ShipArc => new Arc(ShipDirection - (float)ArcAngle / 2f, ArcAngle);

	/// <summary>
	/// Gets the ship-relative sector that this shield covers.
	/// </summary>
	public Sector ShipSector => new Sector(new Circle(ShipLocation, ArcRadius), ShipArc);

	/// <summary>
	/// Gets the current unobstructed angle of the shield arc.
	/// </summary>
	private Angle ArcAngle
	{
		get
		{
			Angle valueOrDefault = _cachedArcAngle.GetValueOrDefault();
			if (!_cachedArcAngle.HasValue)
			{
				valueOrDefault = Rules.Arc.GetValue(Part, 1f);
				_cachedArcAngle = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	private float ArcRadius
	{
		get
		{
			float valueOrDefault = _cachedArcRadius.GetValueOrDefault();
			if (!_cachedArcRadius.HasValue)
			{
				valueOrDefault = Rules.Radius.GetValue(Part, 1f);
				_cachedArcRadius = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	public event EventHandler<TriggerEventArgs>? Triggered;

	public event EventHandler<ArcEffectUpdateArgs>? ArcEffectsUpdated;

	/// <summary>
	/// Creates a new ArcShield.
	/// </summary>
	public ArcShield(ArcShieldRules rules)
		: base(rules)
	{
		if (rules.BlockedByOperationalParts || rules.BlockedByStructuralParts)
		{
			_othersBlockedArcs = new Dictionary<Fixture, (Arc, int, bool)>();
			_selfBlockedArcs = new Dictionary<Fixture, Arc>();
		}
		if (rules.ShieldMediaEffects != null)
		{
			_shieldEffects = new List<MultiMediaEffectNode>();
		}
	}

	/// <summary>
	/// Returns whether a bullet colliding with our fixture should actually be handled and treated as a shield collision.
	/// </summary>
	public bool ValidateShieldHit(Vector2 bulletLoc, Vector2? bulletVel)
	{
		if (Ship?.Sim == null)
		{
			return false;
		}
		Vector2 centerToBullet = bulletLoc - DetWorldLocation;
		if (!(WorldRadius - centerToBullet.Length <= 0.5f))
		{
			return false;
		}
		if (bulletVel.HasValue && (bulletVel.GetValueOrDefault() - (Vector2)Ship.Physics.Body.GetLinearVelocityFromWorldPoint(bulletLoc)).Dot(in centerToBullet) >= 0f)
		{
			return false;
		}
		Arc arc = DetWorldArc;
		float t = (float)arc.NearEdge.PositiveAngleTo(centerToBullet.Direction) / (float)arc.Width;
		if ((t < 0f || t > 1f) ? true : false)
		{
			return false;
		}
		if (CheckBlocked(bulletLoc))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when a bullet has hit this shield.
	/// </summary>
	public void OnHit(Vector2 bulletLoc, int damage, ID<DamageType>? damageType = null)
	{
		Ship ship = Ship;
		if (ship != null)
		{
			float resistance = ((!damageType.HasValue) ? 0f : GetDamageResistance(damageType.Value));
			int damageAfterResistance = (int)Mathx.Ceiling((float)damage * (1f - resistance));
			ResourceStorage?.AddResources(-(int)((float)damageAfterResistance * Rules.ResourceDrainPerDamage.GetValue(Part, 1f)));
			Vector2 centerToBullet = ship.DetTransformPointFromWorld(bulletLoc) - ShipLocation;
			Direction rotOffset = centerToBullet.Direction - (float)ShipDirection;
			float intensity = ((IPartComponentValue)ResourceStorage)?.Value ?? 1f;
			PlayOneShotMediaEffects(Rules.HitMediaEffects, intensity, anchored: false, parentToShip: true, centerToBullet, rotOffset);
			Triggered?.Invoke(this, damageAfterResistance);
			ship.Sim?.Mode.OnShieldDamaged(ship, this, damageAfterResistance);
		}
	}

	/// <summary>
	/// Returns how much penetration this shield should subtract.
	/// </summary>
	public float GetPenetrationResistance()
	{
		return Mathx.Lerp(Rules.PenetrationResistance.Min.GetValue(Part, 1f), Rules.PenetrationResistance.Max.GetValue(Part, 1f), DamageFraction);
	}

	/// <summary>
	/// Returns the fraction of remaining explosive damage that can be applied to this shield.
	/// </summary>
	public float GetExplosiveDamageAbsorption()
	{
		return Mathx.Lerp(Rules.ExplosiveDamageAbsorption.Min.GetValue(Part, 1f), Rules.ExplosiveDamageAbsorption.Max.GetValue(Part, 1f), DamageFraction);
	}

	/// <summary>
	/// Returns the damage resistance of this shield.
	/// </summary>
	public float GetDamageResistance(ID<DamageType> damageType)
	{
		if (Rules.DamageResistances.TryGetValue(damageType, out Range<ModifiableFloat> value))
		{
			return Mathx.Lerp(value.Min.GetValue(Part, 1f), value.Max.GetValue(Part, 1f), DamageFraction);
		}
		return 0f;
	}

	/// <summary>
	/// Draws a coverage arc using the current world transform assuming this ship is at 0,0 with 0 rotation.
	/// </summary>
	public void DrawCoverageArc(Color colorScale)
	{
		if (Rules.CoverageArcSprite != null)
		{
			Rules.DrawCoverageArc(ShipLocation, ShipDirection, colorScale);
		}
	}

	/// <summary>
	/// Will be called to display any additional expanded debugging UI for this component in the part debugger.
	/// </summary>
	public override void DoExpandedDebugGui(QuickGui gui)
	{
		base.DoExpandedDebugGui(gui);
		gui.Label($"<white>Arc:</white> {_cachedArcAngle}");
		gui.Label($"<white>Shield Health:</white> {EffectiveHealth}/{MaxEffectiveHealth}");
		PartDebugger.DoExpandableComponentGui(gui, (PartComponent)ResourceStorage, "DrainResourcesFrom");
	}

	/// <summary>
	/// Returns all of the ArcShield objects attached to the specified ship.
	/// </summary>
	public static IEnumerable<ArcShield> GetAllOnShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_shipShields.TryGetValue(ship, out List<ArcShield> shipShields))
		{
			return shipShields;
		}
		return Enumerable.Empty<ArcShield>();
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart3(Part part)
	{
		if (Rules.DrainResourcesFrom.HasValue)
		{
			ResourceStorage = part.GetComponent<IResourceStorage>(Rules.DrainResourcesFrom.Value);
			if (_shieldEffects != null)
			{
				((IPartComponentValue)ResourceStorage).ValueChanged += OnShieldIntensityChanged;
			}
		}
		if (Rules.Arc.IsModifiable || Rules.Radius.IsModifiable)
		{
			part.BuffAdded += OnBuffsChanged;
			part.BuffUpdated += OnBuffsChanged;
			part.BuffRemoved += OnBuffsChanged;
			part.StatusInfoValueChanged += OnStatusesChanged;
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart3(Part part)
	{
		if (ResourceStorage != null)
		{
			if (_shieldEffects != null)
			{
				((IPartComponentValue)ResourceStorage).ValueChanged -= OnShieldIntensityChanged;
			}
			ResourceStorage = null;
		}
		if (Rules.Arc.IsModifiable || Rules.Radius.IsModifiable)
		{
			part.BuffAdded -= OnBuffsChanged;
			part.BuffUpdated -= OnBuffsChanged;
			part.BuffRemoved -= OnBuffsChanged;
			part.StatusInfoValueChanged -= OnStatusesChanged;
		}
	}

	private void OnBuffsChanged(BuffType buffType, float buffValue)
	{
		if (Rules.Arc.IsModifiedBy(buffType))
		{
			RecalculateArcAngle();
		}
		if (Rules.Radius.IsModifiedBy(buffType))
		{
			RecalculateArcRadius();
		}
	}

	private void OnStatusesChanged(object? sender, StatusLocationEventArgs e)
	{
		if (Rules.Arc.IsModifiedBy(e.LocationInfo.StatusType))
		{
			RecalculateArcAngle();
		}
		if (Rules.Radius.IsModifiedBy(e.LocationInfo.StatusType))
		{
			RecalculateArcRadius();
		}
	}

	private void RecalculateArcAngle()
	{
		if (!IsOperational)
		{
			_cachedArcAngle = null;
			return;
		}
		Angle newArcAngle = Rules.Arc.GetValue(Part, 1f);
		if (!(_cachedArcAngle == newArcAngle))
		{
			_cachedArcAngle = newArcAngle;
			SetNeedsRefreshShieldEffects(animated: true);
		}
	}

	private void RecalculateArcRadius()
	{
		if (!IsOperational)
		{
			_cachedArcRadius = null;
			return;
		}
		float newArcRadius = Rules.Radius.GetValue(Part, 1f);
		if (!_cachedArcRadius.Equals(newArcRadius))
		{
			_cachedArcRadius = newArcRadius;
			SetNeedsRefreshShieldEffects(animated: true);
			if (_fixture != null)
			{
				Body body = _fixture.Body;
				body?.Remove(_fixture);
				CircleShape shape = (CircleShape)_fixture.Shape;
				shape.Radius = newArcRadius;
				body?.Add(_fixture);
			}
		}
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational()
	{
		CircleShape shape = new CircleShape(WorldRadius, 0f);
		shape.Position = ShipLocation * Ship.WorldUniformScale;
		Fixture fixture = new Fixture(shape);
		fixture.UserData = this;
		fixture.CollisionCategories = Category.Cat9;
		fixture.CollidesWith = Category.Cat6;
		if (Rules.BlockedByOperationalParts)
		{
			fixture.CollidesWith |= Category.Cat2;
		}
		if (Rules.BlockedByStructuralParts)
		{
			fixture.CollidesWith |= Category.Cat3;
		}
		if (Rules.BlockedByOperationalParts || Rules.BlockedByStructuralParts)
		{
			fixture.OnCollision = (OnCollisionEventHandler)Delegate.Combine(fixture.OnCollision, new OnCollisionEventHandler(OnCollision));
			Ship.Physics.FixtureAdded += OnSelfFixtureAdded;
			Ship.Physics.FixtureRemoved += OnSelfFixtureRemoved;
		}
		Sim.EnqueueDeterministic(Ship.UniqueID, fixture, (object? data) =>
		{
			Fixture fixture2 = (Fixture)data;
			ArcShield arcShield = (ArcShield)fixture2.UserData;
			if (arcShield.Ship != null)
			{
				arcShield.Ship?.Physics.Body?.Add(fixture2);
				if (arcShield.Rules.BlockedByOperationalParts || arcShield.Rules.BlockedByStructuralParts)
				{
					arcShield.AddAllSelfBlockingFixtures();
				}
				arcShield.SetNeedsRefreshShieldEffects(animated: true);
			}
		});
		_fixture = fixture;
		ShipInViewMonitor.Subscribe(Ship, OnShipInViewChanged);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational()
	{
		ShipInViewMonitor.Unsubscribe(Ship, OnShipInViewChanged);
		Fixture fixture = _fixture;
		if (fixture != null)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, fixture, (object? data) =>
			{
				Fixture fixture2 = (Fixture)data;
				ArcShield arcShield = (ArcShield)fixture2.UserData;
				fixture2.OnCollision = (OnCollisionEventHandler)Delegate.Remove(fixture2.OnCollision, new OnCollisionEventHandler(arcShield.OnCollision));
				fixture2.Body?.Remove(fixture2);
			});
			_fixture = null;
		}
		if (_shieldEffects != null)
		{
			Sim.EnqueueNonDeterministic(() =>
			{
				foreach (MultiMediaEffectNode current in _shieldEffects)
				{
					current.EndContinuous();
				}
				_shieldEffects.Clear();
			});
		}
		if (_fixedUpdateRegistered)
		{
			Ship.Parts.UnregisterFixedUpdateCallback(1, OnUpdateShieldArcs);
			_fixedUpdateRegistered = false;
		}
		if (Rules.BlockedByOperationalParts || Rules.BlockedByStructuralParts)
		{
			Ship.Physics.FixtureAdded -= OnSelfFixtureAdded;
			Ship.Physics.FixtureRemoved -= OnSelfFixtureRemoved;
		}
		_othersBlockedArcs?.Clear();
		_selfBlockedArcs?.Clear();
		_cachedArcAngle = null;
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached()
	{
		List<ArcShield> shipShields = s_shipShields.GetValue(Ship, (Ship _) => new List<ArcShield>());
		shipShields.Add(this);
	}

	/// <summary>
	/// Called when this component's part is about to be detached from its ship.
	/// </summary>
	protected sealed override void OnPartDetaching()
	{
		if (!s_shipShields.TryGetValue(Ship, out List<ArcShield> shipShields) || !shipShields.Remove(this))
		{
			throw new InvalidOperationException("Wasn't associated with a ship.");
		}
	}

	/// <summary>
	/// Called when something collides with this shield.
	/// </summary>
	private bool OnCollision(Fixture ourFixture, Fixture theirFixture, Contact contact)
	{
		if (Ship == null || ourFixture != _fixture)
		{
			return false;
		}
		if ((theirFixture.CollisionCategories & Category.Cat6) != 0)
		{
			return true;
		}
		if ((Rules.BlockedByOperationalParts && (theirFixture.CollisionCategories & Category.Cat2) != 0) || (Rules.BlockedByStructuralParts && (theirFixture.CollisionCategories & Category.Cat3) != 0))
		{
			Arc? blockedArc = GetBlockedArc(theirFixture);
			if (blockedArc.HasValue)
			{
				Arc arc = blockedArc.GetValueOrDefault();
				int tick = Sim.Tick;
				if (_othersBlockedArcs.TryGetValue(theirFixture, out (Arc, int, bool) old))
				{
					_othersBlockedArcs[theirFixture] = (arc, tick, arc != old.Item1);
				}
				else
				{
					_othersBlockedArcs.Add(theirFixture, (arc, tick, true));
				}
				if (!_fixedUpdateRegistered)
				{
					Ship.Parts.RegisterFixedUpdateCallback(1, OnUpdateShieldArcs);
					_fixedUpdateRegistered = true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Called when a Fixture has been added to this shield's ship's physics Body.
	/// </summary>
	private void OnSelfFixtureAdded(object? sender, Fixture f)
	{
		if (((Rules.BlockedByOperationalParts && (f.CollisionCategories & Category.Cat2) != 0) || (Rules.BlockedByStructuralParts && (f.CollisionCategories & Category.Cat3) != 0)) && Ship.Physics.GetLocalContactPart(f, ShipLocation, out BaseCollider _) != Part)
		{
			Arc? blockedArc = GetBlockedArc(f);
			if (blockedArc.HasValue)
			{
				Arc arc = blockedArc.GetValueOrDefault();
				_selfBlockedArcs[f] = arc;
				SetNeedsRefreshShieldEffects(animated: false);
			}
		}
	}

	/// <summary>
	/// Called when a Fixture has been removed from this shield's ship's physics Body.
	/// </summary>
	private void OnSelfFixtureRemoved(object? sender, Fixture f)
	{
		if (_selfBlockedArcs.Remove(f))
		{
			SetNeedsRefreshShieldEffects(animated: false);
		}
	}

	/// <summary>
	/// Adds all fixtures on the ship that should block the shield arc.
	/// </summary>
	private void AddAllSelfBlockingFixtures()
	{
		AABB aabb = ShipSector.BoundingRect;
		Ship.Physics.Body?.FixtureTree.Query(_QueryCallback, ref aabb, Category.All, Category.All, out var _, this);
		static bool _QueryCallback(AABB aABB, Category categories, int proxyID, object userData)
		{
			ArcShield shield = (ArcShield)userData;
			Fixture f = shield.Ship.Physics.Body.FixtureTree.GetUserData(proxyID).Fixture;
			shield.OnSelfFixtureAdded(null, f);
			return true;
		}
	}

	/// <summary>
	/// Returns the arc of this shield that should be blocked by the specified fixture, or null if it will not block.
	/// </summary>
	private Arc? GetBlockedArc(Fixture theirFixture)
	{
		Arc? ret = null;
		Ship theirShip = (Ship)theirFixture.Body.UserData;
		Circle shieldCircle = new Circle(ShipLocation, Rules.Radius.GetValue(Part, 1f));
		Shape shape = theirFixture.Shape;
		if (!(shape is CircleShape circleShape))
		{
			if (!(shape is PolygonShape polygonShape))
			{
				throw new Exception($"Cannot process shield collision with shape of type {theirFixture.Shape.GetType()}.");
			}
			ret = null;
			Ship? ship = Ship;
			ScenePhysicsWrapper physicsWrapper = theirShip.Physics.PhysicsWrapper;
			Vertices vertices = polygonShape.Vertices;
			Vector2 prevPoint = ship.DetTransformPointFromWorld(physicsWrapper.TransformPointToWorld(vertices[vertices.Count - 1]));
			for (int i = 0; i < polygonShape.Vertices.Count; i++)
			{
				Vector2 localPoint = Ship.DetTransformPointFromWorld(theirShip.Physics.PhysicsWrapper.TransformPointToWorld(polygonShape.Vertices[i]));
				if ((localPoint - shieldCircle.Center).Dot((prevPoint - shieldCircle.Center).Perp()) < 0f)
				{
					Segment? segment = shieldCircle.FindIntersection(new Segment(in prevPoint, in localPoint));
					if (segment.HasValue)
					{
						Segment intersection = segment.GetValueOrDefault();
						Arc a = Arc.FromEdges(shieldCircle.Center.DirectionTo(in intersection.Point1), shieldCircle.Center.DirectionTo(in intersection.Point2));
						ret = ((!ret.HasValue) ? new Arc?(a) : new Arc?(Arc.BoundArcs(ret.GetValueOrDefault(), in a)));
					}
				}
				prevPoint = localPoint;
			}
		}
		else
		{
			Circle theirCircle = Ship.DetTransformShapeFromWorld(new Circle(theirShip.Physics.PhysicsWrapper.TransformPointToWorld(circleShape.Position), circleShape.Radius));
			Segment? segment = shieldCircle.FindPerimeterIntersection(in theirCircle);
			if (segment.HasValue)
			{
				Segment intersection2 = segment.GetValueOrDefault();
				ret = Arc.FromEdges(shieldCircle.Center.DirectionTo(in intersection2.Point1), shieldCircle.Center.DirectionTo(in intersection2.Point2));
			}
			else if (theirCircle.IntersectsWith(in shieldCircle))
			{
				ret = Arc.FromCircleTangents(in shieldCircle.Center, in theirCircle) ?? Arc.ThreeSixty;
			}
		}
		if (ret.HasValue && ret.GetValueOrDefault().IntersectsWith(ShipArc))
		{
			return ret;
		}
		return null;
	}

	/// <summary>
	/// Called every frame to update the shield arcs.
	/// </summary>
	private void OnUpdateShieldArcs(FixedUpdater fixedUpdater, SceneRoot root)
	{
		int tick = Sim.Tick;
		using TempList<Fixture> toRemove = TempList<Fixture>.Alloc();
		bool changed = false;
		foreach (KeyValuePair<Fixture, (Arc, int, bool)> othersBlockedArc in _othersBlockedArcs)
		{
			othersBlockedArc.Deconstruct(out var key, out var value);
			(Arc, int, bool) tuple = value;
			Fixture f = key;
			int t = tuple.Item2;
			bool c = tuple.Item3;
			changed |= c;
			if (t != tick)
			{
				toRemove.Add(f);
				changed = true;
			}
		}
		for (int i = 0; i < toRemove.Count; i++)
		{
			_othersBlockedArcs.Remove(toRemove[i]);
		}
		if (changed)
		{
			SetNeedsRefreshShieldEffects(animated: false);
		}
		if (_othersBlockedArcs.Count == 0)
		{
			Ship.Parts.UnregisterFixedUpdateCallback(1, OnUpdateShieldArcs);
			_fixedUpdateRegistered = false;
		}
	}

	/// <summary>
	/// Signals that the shield media effects need to be refreshed.
	/// </summary>
	private void SetNeedsRefreshShieldEffects(bool animated)
	{
		if (_shieldEffects == null || Sim == null)
		{
			return;
		}
		byte prev = _needsRefreshShieldEffects;
		_needsRefreshShieldEffects = (byte)Mathx.Max(_needsRefreshShieldEffects, (!animated) ? 1 : 2);
		if (prev > 0)
		{
			return;
		}
		Sim.EnqueueNonDeterministic(() =>
		{
			TempList<Arc> arcs;
			if (Ship != null && Part != null)
			{
				bool flag = _needsRefreshShieldEffects == 1;
				_needsRefreshShieldEffects = 0;
				if (IsOperational && Ship.IsInView)
				{
					arcs = TempList<Arc>.Alloc();
					try
					{
						arcs.Add(ShipArc);
						if (_othersBlockedArcs != null)
						{
							foreach (var value2 in _othersBlockedArcs.Values)
							{
								Arc item = value2.Arc;
								_ProcessBlockedArc(item);
							}
						}
						if (_selfBlockedArcs != null)
						{
							foreach (Arc current in _selfBlockedArcs.Values)
							{
								_ProcessBlockedArc(current);
							}
						}
						float value = Rules.Radius.GetValue(Part, 1f);
						using TempList<ArcEffectUpdateData> tempList = TempList<ArcEffectUpdateData>.Alloc();
						for (int i = 0; i < arcs.Count; i++)
						{
							Arc arc = arcs[i];
							Direction center = arc.Center;
							Vector2 v = new Vector2(value, 0f).RotateAroundOrigin(arc.Center);
							Vector2 vector = ShipLocation + v;
							MultiMediaEffectNode multiMediaEffectNode;
							if (i >= _shieldEffects.Count)
							{
								multiMediaEffectNode = MultiMediaEffectNode.Alloc(Rules.ShieldMediaEffects, Ship, vector, center, Ship.WorldUniformScale);
								_shieldEffects.Add(multiMediaEffectNode);
							}
							else
							{
								multiMediaEffectNode = _shieldEffects[i];
								multiMediaEffectNode.Location = vector;
								multiMediaEffectNode.Rotation = center;
							}
							multiMediaEffectNode.Parameters.SetBuffs(Part.Buffs);
							multiMediaEffectNode.Parameters.Intensity = ((IPartComponentValue)ResourceStorage)?.Value ?? 1f;
							multiMediaEffectNode.Parameters.ArcFactor = (float)arc.Width / (float)ArcAngle;
							if (!multiMediaEffectNode.IsPlayingContinuously)
							{
								multiMediaEffectNode.PlayContinuous(flag);
							}
							tempList.Add(new ArcEffectUpdateData(v, center, multiMediaEffectNode.Parameters.ArcFactor));
						}
						for (int j = arcs.Count; j < _shieldEffects.Count; j++)
						{
							_shieldEffects[j].EndContinuous(immediate: true);
						}
						_shieldEffects.RemoveRange(arcs.Count, _shieldEffects.Count - arcs.Count);
						ArcEffectsUpdated?.Invoke(this, new ArcEffectUpdateArgs(tempList, flag, Sim.Clock.Time));
						return;
					}
					finally
					{
						if (arcs != null)
						{
							((IDisposable)arcs).Dispose();
						}
					}
				}
				foreach (MultiMediaEffectNode current2 in _shieldEffects)
				{
					current2.EndContinuous(!Ship.IsInView);
				}
				_shieldEffects.Clear();
			}
			void _ProcessBlockedArc(Arc blocked)
			{
				using TempList<Arc> newArcs = TempList<Arc>.Alloc();
				for (int k = 0; k < arcs.Count; k++)
				{
					Arc a = arcs[k];
					if (a.IntersectsWith(in blocked))
					{
						if (a.Contains(blocked.NearEdge))
						{
							Arc newArc = Arc.FromEdges(a.NearEdge, blocked.NearEdge);
							if ((float)newArc.Width > (float)Angle.Zero)
							{
								newArcs.Add(newArc);
							}
						}
						if (a.Contains(blocked.FarEdge))
						{
							Arc newArc2 = Arc.FromEdges(blocked.FarEdge, a.FarEdge);
							if ((float)newArc2.Width > (float)Angle.Zero)
							{
								newArcs.Add(newArc2);
							}
						}
					}
					else
					{
						newArcs.Add(a);
					}
				}
				arcs.Clear();
				arcs.AddRange(newArcs);
			}
		}, force: true);
	}

	/// <summary>
	/// Returns whether the specified local point is within a blocked shield arc.
	/// </summary>
	private bool CheckBlocked(Vector2 worldPoint)
	{
		if (_othersBlockedArcs != null)
		{
			Vector2 localPoint = Ship.DetTransformPointFromWorld(worldPoint);
			Direction d = ShipLocation.DirectionTo(in localPoint);
			foreach (var value in _othersBlockedArcs.Values)
			{
				Arc arc = value.Arc;
				if (arc.Contains(d))
				{
					return true;
				}
			}
		}
		if (_selfBlockedArcs != null)
		{
			Vector2 localPoint2 = Ship.DetTransformPointFromWorld(worldPoint);
			Direction d2 = ShipLocation.DirectionTo(in localPoint2);
			foreach (Arc value2 in _selfBlockedArcs.Values)
			{
				if (value2.Contains(d2))
				{
					return true;
				}
			}
		}
		return false;
	}

	/// <summary>
	/// Called when this part component's location has changed.
	/// </summary>
	protected sealed override void OnLocationChanged()
	{
		if (_fixture != null)
		{
			CircleShape shape = (CircleShape)_fixture.Shape;
			Vector2 oldPos = shape.Position;
			Vector2 newPos = ShipLocation;
			shape.Position = newPos;
			if (Ship?.Physics.Body != null)
			{
				Ship.Physics.Body.FixtureTree?.MoveProxy(_fixture.Proxies[0].ProxyId, ref _fixture.Proxies[0].AABB, newPos - oldPos);
				SetNeedsRefreshShieldEffects(animated: true);
			}
		}
	}

	protected override void OnRotationChanged()
	{
		SetNeedsRefreshShieldEffects(animated: true);
	}

	/// <summary>
	/// Called when the shield's intensity has changed.
	/// </summary>
	private void OnShieldIntensityChanged(object? sender, EventArgs e)
	{
		float intensity = ((IPartComponentValue)ResourceStorage).Value;
		for (int i = 0; i < _shieldEffects.Count; i++)
		{
			_shieldEffects[i].Parameters.Intensity = intensity;
		}
	}

	/// <summary>
	/// Called when the attached ship enters or exits the player's view.
	/// </summary>
	private void OnShipInViewChanged(Ship arg1, bool arg2)
	{
		SetNeedsRefreshShieldEffects(animated: false);
	}
}
