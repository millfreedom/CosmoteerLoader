using System;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A weapon that is fixed in a particular direction.
/// </summary>
internal class FixedWeapon : Weapon
{
	public const float DEFAULT_RAYCAST_RADIUS = 0.001f;

	private IPartComponentToggle? _autoTargetToggle;

	private IPartComponentToggle? _cachedChainFireToggle;

	private Time _getEnemyInSightsCooldown;

	/// <summary>
	/// Gets the rules for this FixedWeapon.
	/// </summary>
	public new FixedWeaponRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<FixedWeaponRules>(base.Rules);
		}
	}

	/// <summary>
	/// Creates a new FixedWeapon.
	/// </summary>
	public FixedWeapon(FixedWeaponRules rules)
		: base(rules)
	{
	}

	/// <summary>
	/// Returns this weapon's effective range.
	/// </summary>
	public override float GetEffectiveRange(WeaponCoverageMode coverageMode, bool allowStretchedRange = false, float? radiusForIdealRange = null)
	{
		if (Rules.MatchWeaponCoverageStrictFire)
		{
			Arc? arc = GetWeaponCoverage(coverageMode)?.Arc;
			if (arc.HasValue)
			{
				Arc coverageArc = arc.GetValueOrDefault();
				if ((coverageArc.Width == 0f) ? ((float)coverageArc.Center.AngularDistanceTo(Direction.Zero) > 0f) : (!coverageArc.Contains(Direction.Zero)))
				{
					return 0f;
				}
			}
		}
		if (radiusForIdealRange.HasValue)
		{
			return ClampRangeToWeaponCoverage(GetTargetingEmitter().GetStandardIdealRange(radiusForIdealRange.Value), coverageMode);
		}
		if (allowStretchedRange)
		{
			float? stretchRange = GetTargetingEmitter().GetStretchRange();
			if (stretchRange.HasValue)
			{
				return stretchRange.GetValueOrDefault();
			}
		}
		return ClampRangeToWeaponCoverage(GetStandardRange(), coverageMode);
	}

	/// <summary>
	/// Returns whether the ship-relative point is within firing coverage of this weapon.
	/// </summary>
	public override bool IsInCoverage(Vector2 localPoint, WeaponCoverageMode coverageMode, bool checkLOS, float? radiusForIdealRange)
	{
		IEmitter emitter = GetTargetingEmitter();
		Vector2 center = ShipLocation;
		if (!new Sector(in center, GetEffectiveRange(coverageMode, allowStretchedRange: false, radiusForIdealRange) / Ship.WorldUniformScale, ShipDirection - (float)Math.PI / 4f, (float)Math.PI / 2f).Contains(in localPoint))
		{
			return false;
		}
		if (checkLOS)
		{
			Segment worldFireSegment = GetWorldFireSegment(radiusForIdealRange, allowStretchedRange: false, coverageMode);
			if (!worldFireSegment.IsValid)
			{
				return false;
			}
			float radius = emitter.GetEmittedRadius() ?? 0.001f;
			Vector2 hitNormal;
			return (Ship)(Sim.PhysicsWorld.RayCastFirst(worldFireSegment.Point1, worldFireSegment.Point2, out center, out hitNormal, Category.Cat1, radius, _raycastForTarget)?.Body.UserData) != Ship;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the ship-relative circle is within firing coverage of this weapon.
	/// </summary>
	public override bool IsInCoverage(Circle localCircle, WeaponCoverageMode coverageMode, bool checkLOS, float? radiusForIdealRange)
	{
		Segment localFireSegment = GetLocalFireSegment(radiusForIdealRange, allowStretchedRange: false, coverageMode);
		if (!localFireSegment.IsValid || !localCircle.IntersectsWith(in localFireSegment))
		{
			return false;
		}
		if (checkLOS)
		{
			Segment worldFireSegment = GetWorldFireSegment(radiusForIdealRange, allowStretchedRange: false, coverageMode);
			if (!worldFireSegment.IsValid)
			{
				return false;
			}
			float radius = GetTargetingEmitter().GetEmittedRadius() ?? 0.001f;
			Vector2 hitPoint;
			Vector2 hitNormal;
			return (Ship)(Sim.PhysicsWorld.RayCastFirst(worldFireSegment.Point1, worldFireSegment.Point2, out hitPoint, out hitNormal, Category.Cat1, radius, _raycastForTarget)?.Body.UserData) != Ship;
		}
		return true;
	}

	/// <summary>
	/// Draws this weapon's coverage area to the screen given the specified ship location and rotation.
	/// </summary>
	public override void DrawCoverageArea(Vector2 shipLoc, Direction shipRot, Color colorFactor)
	{
		Vector2 centerOffset = Ship.LocalCenter;
		float shipScale = Ship.WorldUniformScale;
		Segment fireSegment = GetLocalFireSegment(null, allowStretchedRange: false, WeaponCoverageMode.Displayed);
		if (fireSegment.IsValid)
		{
			float length = ClipCoverageLineLength(GetWorldFireSegment(null, allowStretchedRange: false, WeaponCoverageMode.Displayed)) / shipScale;
			fireSegment.Point2 = fireSegment.Point1 + (fireSegment.Point2 - fireSegment.Point1).Normalize() * length;
			fireSegment.Point1 = (fireSegment.Point1 - centerOffset).RotateAroundOrigin(shipRot) * shipScale + shipLoc;
			fireSegment.Point2 = (fireSegment.Point2 - centerOffset).RotateAroundOrigin(shipRot) * shipScale + shipLoc;
			DrawCoverageLine(fireSegment, colorFactor, 1f);
		}
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart4(Part part)
	{
		ID<PartComponentRules>? toggle = Rules.AutoTarget.Toggle;
		if (toggle.HasValue)
		{
			ID<PartComponentRules> id = toggle.GetValueOrDefault();
			_autoTargetToggle = part.GetComponent<IPartComponentToggle>(id);
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart4(Part part)
	{
		_autoTargetToggle = null;
	}

	/// <summary>
	/// Called when this component becomes operational.
	/// </summary>
	protected sealed override void OnOperational2()
	{
		_getEnemyInSightsCooldown = Rand.Time(Time.Zero, Rules.TargetSearchInterval);
	}

	/// <summary>
	/// Returns whether this weapon wants to fire if it can.
	/// </summary>
	protected override bool WantsToFire(bool alreadyWantsToFire)
	{
		if (base.WantsToFire(alreadyWantsToFire))
		{
			return true;
		}
		if (IsUnderDirectControl)
		{
			if (!IsDirectControlBindingPressed)
			{
				return IsEnemyInSights(onlyIfChained: true, updateCaching: true, alreadyWantsToFire);
			}
			return true;
		}
		return IsEnemyInSights(onlyIfChained: false, updateCaching: true, alreadyWantsToFire);
	}

	/// <summary>
	/// Returns whether there is currently an enemy ship within this weapon's sights.
	/// </summary>
	private bool IsEnemyInSights(bool onlyIfChained, bool updateCaching, bool alreadyWantsToFire)
	{
		Vector2 worldPoint;
		if (_autoTargetToggle == null || _autoTargetToggle.IsToggleOn)
		{
			return GetEnemyPartInSights(out worldPoint, autoExplicitSelfTarget: true, onlyIfChained, updateCaching, alreadyWantsToFire) != null;
		}
		ITarget curTarget = ExplicitTargets.CurConfirmedTarget?.Target;
		if (curTarget != null)
		{
			Part partInSights = GetEnemyPartInSights(out worldPoint, autoExplicitSelfTarget: true, onlyIfChained, updateCaching, alreadyWantsToFire);
			if (partInSights != null && (partInSights.Ship == curTarget.Ship || partInSights.Ship.IsEnemiesWith(Ship)))
			{
				if (!(curTarget is Part partTarget))
				{
					return true;
				}
				Segment fireSegment = GetDelayedWorldFireSegment(GetWorldFireSegment(null, allowStretchedRange: false));
				if (!fireSegment.IsValid)
				{
					return false;
				}
				GetTargetingEmitter().TryGetAimLocation(partTarget, considerDelay: true, out var worldAimLoc);
				return HasSpecificPartInSights(partTarget, fireSegment, worldAimLoc);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the enemy part, if any, that is currently within this weapon's sights.
	/// Outputs the exact point that is in its sights.
	/// </summary>
	private Part? GetEnemyPartInSights(out Vector2 worldPoint, bool autoExplicitSelfTarget, bool onlyIfChained, bool updateCaching, bool alreadyWantsToFire)
	{
		if (onlyIfChained && !Rules.ChainFireToggleComponent.HasValue)
		{
			worldPoint = default;
			return null;
		}
		_getEnemyInSightsCooldown -= Sim.FixedUpdater.Interval;
		if (_getEnemyInSightsCooldown > Time.Zero)
		{
			if (!alreadyWantsToFire)
			{
				IPartComponentToggle? cachedChainFireToggle = _cachedChainFireToggle;
				bool num;
				if (cachedChainFireToggle == null)
				{
					if (Ship.Weapons.HasNearbyEnemy)
					{
						goto IL_00c2;
					}
					num = ExplicitTargets.HasConfirmed;
				}
				else
				{
					num = cachedChainFireToggle.IsToggleOn;
				}
				if (!num)
				{
					worldPoint = default;
					return null;
				}
			}
		}
		else
		{
			_getEnemyInSightsCooldown += Rules.TargetSearchInterval;
		}
		goto IL_00c2;
		IL_00c2:
		if (updateCaching)
		{
			_cachedChainFireToggle = null;
		}
		ITarget explicitTarget = ExplicitTargets.CurConfirmedTarget?.Target;
		Vector2 hitNormal;
		BaseCollider hitCollider;
		if (Rules.TargetingArc == null)
		{
			Segment worldFireSegment = GetWorldFireSegment(null, allowStretchedRange: false);
			if (!worldFireSegment.IsValid)
			{
				worldPoint = default;
				return null;
			}
			float radius = GetTargetingEmitter().GetEmittedRadius() ?? 0.001f;
			Fixture fixture = Sim.PhysicsWorld.RayCastFirst(worldFireSegment.Point1, worldFireSegment.Point2, out worldPoint, out hitNormal, Category.Cat1, radius, _raycastForTarget);
			if (fixture != null)
			{
				Ship ship = (Ship)fixture.Body.UserData;
				if (autoExplicitSelfTarget && Rules.AutoExplicitTargetPartsFilter != null)
				{
					Part part = ship.Physics.GetContactPart(fixture, worldPoint, out hitCollider);
					if (part != null && Rules.ShouldAutoExplicitSelfTarget(Ship, part) && part != explicitTarget)
					{
						Sim.EnqueueDeterministic(Ship.UniqueID, () =>
						{
							WeaponTarget target = new WeaponTarget(this, part, Ship.Weapons.AllocGlobalTargetID(), true);
							ExplicitTargets.EnqueueTarget(target, append: false, confirmed: true);
						});
					}
				}
				if (!onlyIfChained && _ValidateShip(ship))
				{
					Part part2 = ship.Physics.GetContactPart(fixture, worldPoint, out hitCollider);
					if (_ValidatePart(part2))
					{
						return part2;
					}
				}
				else if (Rules.ChainFireToggleComponent.HasValue)
				{
					Part part3 = ship.Physics.GetContactPart(fixture, worldPoint, out hitCollider);
					if (_ValidatePart(part3) && _ValidateChaining(part3))
					{
						return part3;
					}
				}
			}
			return null;
		}
		Segment worldFireSegment2 = GetWorldFireSegment(null, allowStretchedRange: false);
		if (!worldFireSegment2.IsValid)
		{
			worldPoint = default;
			return null;
		}
		Segment delayedWorldFireSegment = GetDelayedWorldFireSegment(worldFireSegment2);
		Sector targetingSector = GetWorldTargetingSector(null);
		using (TempList<Ship> ships = TempList<Cosmoteer.Ships.Ship>.Alloc())
		{
			Ship targetShip = explicitTarget?.Ship ?? (Ship.Commands.CurConfirmedCommand as IAttackCommand)?.Target;
			bool junk = targetShip?.IsJunk ?? false;
			Sim.Ships.DetFindIntersectingWith(targetingSector, ships, approximate: false, junk);
			Part bestPart = null;
			float bestPartSqrDist = float.PositiveInfinity;
			worldPoint = default;
			for (int i = 0; i < ships.Count; i++)
			{
				Ship ship2 = ships[i];
				Segment fireSegment;
				if (ship2 != Ship)
				{
					if (!GetTargetingEmitter().TryGetAimLocation(ship2, considerDelay: true, out var aimLoc))
					{
						continue;
					}
					Vector2 offset = ship2.DetWorldCenter - aimLoc;
					hitNormal = delayedWorldFireSegment.Point1 + offset;
					fireSegment = new Segment(in hitNormal, delayedWorldFireSegment.Point2 + offset);
				}
				else
				{
					fireSegment = worldFireSegment2;
				}
				float radius2 = GetTargetingEmitter().GetEmittedRadius() ?? 0.001f;
				Fixture fixture2 = Sim.PhysicsWorld.RayCastFirst(fireSegment.Point1, fireSegment.Point2, out var raycastWorldPoint, out hitNormal, Category.Cat1, radius2, (Fixture f, Vector2 p) => f.Body.UserData == ship2 && RaycastForTarget(f, p));
				if (fixture2 == null)
				{
					continue;
				}
				float sqrDist = raycastWorldPoint.DistanceSquaredTo(in fireSegment.Point1);
				if (!(sqrDist < bestPartSqrDist))
				{
					continue;
				}
				Part part4 = ship2.Physics.GetContactPart(fixture2, raycastWorldPoint, out hitCollider);
				if (((part4 != null) & autoExplicitSelfTarget) && Rules.ShouldAutoExplicitSelfTarget(Ship, part4) && part4 != explicitTarget)
				{
					Sim.EnqueueDeterministic(Ship.UniqueID, () =>
					{
						WeaponTarget target = new WeaponTarget(this, part4, Ship.Weapons.AllocGlobalTargetID(), true);
						ExplicitTargets.EnqueueTarget(target, append: false, confirmed: true);
					});
				}
				if (_ValidatePart(part4) && _IsPartInRange(part4, worldFireSegment2.Point1))
				{
					bool validShip = (!onlyIfChained && _ValidateShip(ship2)) || (Rules.ChainFireToggleComponent.HasValue && _ValidateChaining(part4));
					if (validShip || !ship2.IsJunk || (!Rules.IgnoreJunkLOSChecks && ship2.Rules.JunkBlocksWeaponLOS && (targetShip == null || !targetShip.Rules.JunkBlocksWeaponLOS)))
					{
						bestPart = (validShip ? part4 : null);
						worldPoint = raycastWorldPoint;
						bestPartSqrDist = sqrDist;
					}
				}
			}
			return bestPart;
		}
		bool _IsPartInRange(Part target, Vector2 worldSpawnLoc)
		{
			if (GetTargetingEmitter().TryGetAimLocation(target, considerDelay: true, out var aimLoc2))
			{
				return aimLoc2.DistanceSquaredTo(in worldSpawnLoc) <= GetEffectiveRange(WeaponCoverageMode.Confirmed, allowStretchedRange: true).Squared();
			}
			return false;
		}
		bool _ValidateChaining(Part part5)
		{
			if (!part5.Ship.IsAlliesWith(Ship))
			{
				return false;
			}
			if (part5.TryGetComponent<IPartComponentToggle>(Rules.ChainFireToggleComponent.Value, out IPartComponentToggle toggle))
			{
				if (updateCaching)
				{
					_cachedChainFireToggle = toggle;
				}
				return toggle.IsToggleOn;
			}
			return false;
		}
		bool _ValidatePart(Part? part5)
		{
			if (part5 == null || !part5.IsAlive)
			{
				return false;
			}
			if (part5.Ship == Ship)
			{
				return true;
			}
			if (part5 != explicitTarget && SalvageJob.HasSalvageJob(part5, (SalvageJob sj) => sj.Ship.IsAlliesWith(Ship)))
			{
				return false;
			}
			if (!Rules.AllowFireInFogOfWar)
			{
				return Sim.Ships.TeamSightCirclesContains(Ship.Metadata.Team, ((ITarget)part5).DetWorldCenter, deterministic: true, part5.Ship.IsHiddenToSight);
			}
			return true;
		}
		bool _ValidateShip(Ship ship3)
		{
			if (!ship3.ExistsInSim(Sim))
			{
				return false;
			}
			if (GetShipTarget(checkRange: false, checkProhibited: true) == ship3)
			{
				return ship3.CanBeAttackedBy(Ship, allowSelfTarget: true);
			}
			return ship3.IsEnemiesWith(Ship);
		}
	}

	/// <summary>
	/// Returns the ship-relative line segment that this weapon can hit.
	/// </summary>
	private Segment GetLocalFireSegment(float? radiusForIdealRange, bool allowStretchedRange, WeaponCoverageMode coverageMode = WeaponCoverageMode.Confirmed)
	{
		float range = GetEffectiveRange(coverageMode, allowStretchedRange, radiusForIdealRange);
		range /= Ship.WorldUniformScale;
		Vector2 localSpawnLoc = ShipLocation;
		return new Segment(in localSpawnLoc, localSpawnLoc + Vector2.FromAngle(ShipDirection) * range);
	}

	/// <summary>
	/// Returns the world-relative line segment that this weapon can hit.
	/// </summary>
	private Segment GetWorldFireSegment(float? radiusForIdealRange, bool allowStretchedRange, WeaponCoverageMode coverageMode = WeaponCoverageMode.Confirmed)
	{
		float range = GetEffectiveRange(coverageMode, allowStretchedRange, radiusForIdealRange);
		Vector2 worldSpawnLoc = DetWorldLocation;
		return new Segment(in worldSpawnLoc, worldSpawnLoc + Vector2.FromAngle(DetWorldDirection) * range);
	}

	/// <summary>
	/// Returns the world-relative line segment that this weapon can hit, delayed for any shot spawn delay.
	/// </summary>
	private Segment GetDelayedWorldFireSegment(Segment worldFireSegment)
	{
		IEmitter emitter = GetTargetingEmitter();
		Time delay = emitter.GetFireDelay();
		if (delay > Time.Zero)
		{
			float rot = Ship.Physics.Body.AngularVelocity * (float)delay;
			worldFireSegment.Point1 = worldFireSegment.Point1.RotateAround((Vector2)Ship.Physics.Body.WorldCenter, rot);
			worldFireSegment.Point2 = worldFireSegment.Point2.RotateAround((Vector2)Ship.Physics.Body.WorldCenter, rot);
			Vector2 offset = (Vector2)Ship.Physics.Body.LinearVelocity * delay;
			worldFireSegment.Point1 += offset;
			worldFireSegment.Point2 += offset;
		}
		return worldFireSegment;
	}

	/// <summary>
	/// Returns the ship-relative circle sector that represents the area in which this FixedWeapon can acquire targets.
	/// </summary>
	private Sector GetLocalTargetingSector(float? radiusForIdealRange)
	{
		float radius = Rules.TargetingRange?.GetValue(Part, 1f) ?? (GetEffectiveRange(WeaponCoverageMode.Confirmed, !radiusForIdealRange.HasValue, radiusForIdealRange) + (GetTargetingEmitter().AimLocationLeadsTarget() ? Ship.Rules.DefaultTargetingRangeExtension : 0f));
		radius /= Ship.WorldUniformScale;
		Circle localCircle = new Circle(ShipLocation, radius);
		Angle targetingArc = Rules.TargetingArc.GetValue(Part, 1f);
		return new Sector(in localCircle, new Arc(ShipDirection - (float)targetingArc / 2f, targetingArc));
	}

	/// <summary>
	/// Returns the world-relative circle sector that represents the area in which this FixedWeapon can acquire targets.
	/// </summary>
	private Sector GetWorldTargetingSector(float? radiusForIdealRange)
	{
		return Ship.DetTransformShapeToWorld(GetLocalTargetingSector(radiusForIdealRange));
	}
}
