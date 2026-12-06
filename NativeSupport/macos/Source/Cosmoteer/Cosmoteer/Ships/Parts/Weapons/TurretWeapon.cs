using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using Cosmoteer.Bullets;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts.Colliders;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Geometry;
using Halfling.Geometry.Containers;
using Halfling.Graphics;
using Halfling.Physics2D.Dynamics;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// A weapon that can rotate to aim at its target.
/// </summary>
internal class TurretWeapon : Weapon, IPartComponentDistance
{
	/// <summary>
	/// Specifies which type of arc to use.
	/// </summary>
	private enum ArcType
	{
		Normal,
		Targeting,
		Valid
	}

	private class HoldTargetTimers
	{
		public float TargetLostHoldTime;

		public float FiringHoldTime;
	}

	private static readonly ConditionalWeakTable<object, TurretWeapon> s_firstTargeters = new ConditionalWeakTable<object, TurretWeapon>();

	private static readonly ConditionalWeakTable<TurretWeapon, ITarget> s_detTargets = new ConditionalWeakTable<TurretWeapon, ITarget>();

	[Serialize(Alias = "BaseRelativeRotation", ReadContentOnly = true, Optional = true)]
	private readonly Wrapper<Direction> _baseRelativeRot = new Wrapper<Direction>(Direction.Zero);

	private Direction _newBaseRelativeRot;

	[Serialize(Optional = true)]
	private float _accumulatedAcquisitions;

	private static readonly ConditionalWeakTable<TurretWeapon, HoldTargetTimers> s_holdTargetTimers = new ConditionalWeakTable<TurretWeapon, HoldTargetTimers>();

	private Direction _baseShipRot;

	private readonly Func<Fixture, Vector2, bool> _isFixtureBlocking;

	private readonly Func<Fixture, Vector2, bool> _raycastForTargetIncludingStructure;

	[ThreadStatic]
	private static Ship? s_explicitShipTarget;

	private int? _autoTargetIndex;

	private readonly IPartComponentToggle?[] _autoTargetToggles;

	/// <summary>
	/// Gets the rules for this TurretWeapon.
	/// </summary>
	public new TurretWeaponRules Rules
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		get
		{
			return Unsafe.As<TurretWeaponRules>(base.Rules);
		}
	}

	/// <summary>
	/// Gets this TurretWeapon's current target.
	/// </summary>
	[Serialize(Optional = true)]
	public ITarget? Target { get; private set; }

	/// <summary>
	/// Gets the distance to the target.
	/// </summary>
	float IPartComponentDistance.Distance
	{
		get
		{
			if (Target == null || !Target.ExistsInSim(Sim))
			{
				return 0f;
			}
			return DetWorldLocation.DistanceTo(Target.DetWorldCenter);
		}
	}

	/// <summary>
	/// Creates a new TurretWeapon.
	/// </summary>
	public TurretWeapon(TurretWeaponRules rules)
		: base(rules)
	{
		_baseRelativeRot.Value = Direction.Zero;
		_baseRelativeRot.ValueChanged += delegate
		{
			InvalidateRotation();
		};
		_isFixtureBlocking = IsFixtureBlocking;
		_raycastForTargetIncludingStructure = (Fixture f, Vector2 p) => RaycastForTarget(f, p, checkForStructure: true);
		_autoTargetToggles = new IPartComponentToggle[rules.AutoTargets.Length];
	}

	/// <summary>
	/// Generates the integrity hash for this PartComponent.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_baseRelativeRot.Value.GetIntegrityHash(iHash);
		if (Target is Part { Ship: not null } targetPart)
		{
			targetPart.Ship.UniqueID.GetIntegrityHash(iHash);
			targetPart.Location.GetIntegrityHash(iHash);
			Target.DetWorldCenter.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		if (ExplicitTargets.CurConfirmedTarget != null)
		{
			1.GetIntegrityHash(iHash);
			ExplicitTargets.CurConfirmedTarget.GetIntegrityHash(this, iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Returns whether the ship-relative point is within firing coverage of this weapon.
	/// </summary>
	public override bool IsInCoverage(Vector2 localPoint, WeaponCoverageMode coverageMode, bool checkLOS, float? radiusForIdealRange)
	{
		Sector localSector = GetLocalSector(ArcType.Valid, coverageMode, allowStretchedRange: false, radiusForIdealRange);
		bool useCenterLine = (float)localSector.Arc.Width < (float)Angle.Ninety;
		if (useCenterLine)
		{
			localSector.Arc = Arc.CenteredOn(localSector.Arc.Center, Angle.Ninety);
		}
		if (!localSector.Contains(in localPoint))
		{
			return false;
		}
		if (checkLOS && !Rules.AllowFireWithBlockedLOS)
		{
			Vector2 localLOSPoint = (useCenterLine ? localSector.Circle.FindPointAtDirection(localSector.Arc.Center) : localPoint);
			Vector2 point = DetWorldLocation;
			Vector2 point2 = Ship.DetTransformPointToWorld(localLOSPoint);
			Segment worldSeg = new Segment(in point, in point2);
			return (Ship)(Sim.PhysicsWorld.RayCastFirst(worldSeg.Point1, worldSeg.Point2, out point, out point2, Category.Cat1, 0f, _raycastForTarget)?.Body.UserData) != Ship;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the ship-relative circle is within firing coverage of this weapon.
	/// </summary>
	public override bool IsInCoverage(Circle localCircle, WeaponCoverageMode coverageMode, bool checkLOS, float? radiusForIdealRange)
	{
		if (!GetLocalSector(ArcType.Valid, coverageMode, allowStretchedRange: false, radiusForIdealRange).IntersectsWith(in localCircle))
		{
			return false;
		}
		if (checkLOS && !Rules.AllowFireWithBlockedLOS)
		{
			Vector2 point = DetWorldLocation;
			Vector2 point2 = Ship.DetTransformPointToWorld(localCircle.Center);
			Segment worldSeg = new Segment(in point, in point2);
			return (Ship)(Sim.PhysicsWorld.RayCastFirst(worldSeg.Point1, worldSeg.Point2, out point, out point2, Category.Cat1, 0f, _raycastForTarget)?.Body.UserData) != Ship;
		}
		return true;
	}

	/// <summary>
	/// When overridden, causes this weapon to adjust its aim to fire at its current target.
	/// Called on the thread pool before AdjustAimSyncStep().
	/// </summary>
	public override void AdjustAimAsyncStep(Time dt, ulong randSeed)
	{
		bool holdTargetWhileFiring = Rules.HoldTargetWhileFiring > Time.Zero;
		bool holdTargetAfterCancel = Rules.HoldTargetAfterCancel > Time.Zero;
		HoldTargetTimers holdTargetTimers = ((holdTargetWhileFiring | holdTargetAfterCancel) ? s_holdTargetTimers.GetOrCreateValue(this) : null);
		float targetSearchesPerSecond = Rules.TargetSearchesPerSecond.GetValue(Part, 1f);
		_accumulatedAcquisitions += (float)dt * targetSearchesPerSecond;
		if (_accumulatedAcquisitions >= 1f || (Target != null && !Target.ExistsInSim(Sim)))
		{
			_UpdateTarget();
		}
		if (holdTargetWhileFiring && IsToggleOn)
		{
			holdTargetTimers.FiringHoldTime = Mathx.Max(holdTargetTimers.FiringHoldTime, Rules.HoldTargetWhileFiring);
		}
		if (_CanAim())
		{
			ID<PartComponentRules>? allowRotationToggle = Rules.AllowRotationToggle;
			int num;
			if (allowRotationToggle.HasValue)
			{
				ID<PartComponentRules> allowRot = allowRotationToggle.GetValueOrDefault();
				num = ((!Part.GetComponent<IPartComponentToggle>(allowRot).IsToggleOn) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			bool disabledRotation = (byte)num != 0;
			if (disabledRotation && !Rules.ResetRotationIfNotAllowed)
			{
				_KeepCurrentRotation();
			}
			else
			{
				_RotateTurret(disabledRotation);
			}
		}
		else
		{
			_KeepCurrentRotation();
		}
		if (holdTargetTimers != null)
		{
			HoldTargetTimers holdTargetTimers2 = holdTargetTimers;
			holdTargetTimers2.FiringHoldTime -= dt;
			HoldTargetTimers holdTargetTimers3 = holdTargetTimers;
			holdTargetTimers3.TargetLostHoldTime -= dt;
		}
		bool _CanAiAim()
		{
			if (_accumulatedAcquisitions >= 0f)
			{
				return _IsNotHoldingOnCancel();
			}
			return false;
		}
		bool _CanAim()
		{
			if (_IsNotHoldingOnFire())
			{
				if (!IsUnderDirectControl)
				{
					return _CanAiAim();
				}
				return true;
			}
			return false;
		}
		bool _IsNotHoldingOnCancel()
		{
			float? num2 = holdTargetTimers?.TargetLostHoldTime;
			if (num2.HasValue)
			{
				float valueOrDefault = num2.GetValueOrDefault();
				if (!(valueOrDefault <= 0f))
				{
					return false;
				}
			}
			return true;
		}
		bool _IsNotHoldingOnFire()
		{
			float? num2 = holdTargetTimers?.FiringHoldTime;
			if (num2.HasValue)
			{
				float valueOrDefault = num2.GetValueOrDefault();
				if (!(valueOrDefault <= 0f))
				{
					return false;
				}
			}
			return true;
		}
		void _KeepCurrentRotation()
		{
			_newBaseRelativeRot = _baseRelativeRot.Value;
		}
		void _RotateTurret(bool rotationDisabled)
		{
			Arc physicalArc = GetBaseArc(ArcType.Normal);
			Direction desiredBaseRelativeRot = (rotationDisabled ? ((Direction)0f) : (GetDesiredRotation() - (float)_baseShipRot).Clamp(physicalArc));
			Direction originalRot = _baseRelativeRot.Value;
			if ((float)physicalArc.Width < (float)Angle.ThreeSixty)
			{
				_newBaseRelativeRot = (Direction)Mathx.MoveToward(originalRot, desiredBaseRelativeRot, (float)Rules.RotateSpeed.GetValue(Part, 1f) * (float)dt);
			}
			else
			{
				_newBaseRelativeRot = originalRot.RotateToward(desiredBaseRelativeRot, (float)Rules.RotateSpeed.GetValue(Part, 1f) * (float)dt);
			}
		}
		void _UpdateTarget()
		{
			bool hadTarget = Target != null;
			AcquireTarget(randSeed, hadTarget);
			_accumulatedAcquisitions--;
			if (holdTargetTimers != null)
			{
				if (Target != null)
				{
					holdTargetTimers.TargetLostHoldTime = 0f;
				}
				else if (hadTarget & holdTargetAfterCancel)
				{
					holdTargetTimers.TargetLostHoldTime = Mathx.Max(holdTargetTimers.TargetLostHoldTime, Rules.HoldTargetAfterCancel);
				}
			}
		}
	}

	/// <summary>
	/// When overridden, causes this weapon to adjust its aim to fire at its current target.
	/// Called on the main thread after AdjustAimAsyncStep().
	/// </summary>
	public override void AdjustAimSyncStep()
	{
		_baseRelativeRot.Value = _newBaseRelativeRot;
		if (Rules.PreventOverlappingTargets)
		{
			_UpdateFirstTargeter();
		}
		void _UpdateFirstTargeter()
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				if (Target != null)
				{
					s_detTargets.AddOrUpdate(this, Target);
					TurretWeapon firstTargeter = GetFirstTargeter(Target);
					if (firstTargeter == null || (firstTargeter != this && IsBetterFirstTargeterThan(firstTargeter)))
					{
						s_firstTargeters.AddOrUpdate(Target.OverlappingTargetKey, this);
						if (firstTargeter != null)
						{
							firstTargeter.Target = null;
						}
					}
				}
				else
				{
					s_detTargets.Remove(this);
				}
			});
		}
	}

	/// <summary>
	/// When overridden, causes this weapon to instantly aim at its target.
	/// </summary>
	public override void InstantAimAtTarget()
	{
		_baseRelativeRot.Value = (GetDesiredRotation() - (float)_baseShipRot).Clamp(GetBaseArc(ArcType.Normal));
	}

	/// <summary>
	/// Returns the specific target at which this weapon is firing.
	/// </summary>
	/// <param name="checkRange">Whether to return null if the current target is out of range.</param>
	/// <param name="checkArc">Whether to return null if the current target is outside this weapon's arc.</param>
	/// <param name="checkProhibited">Whether to return null if the current target is prohibited.</param>
	public override ITarget? GetFireTarget(bool checkRange, bool checkArc, bool checkProhibited, bool includeExplicitTarget)
	{
		if (Target != null && (!Rules.AllowAimAtProhibitedTarget || !Rules.IsTargetProhibited(Ship, Target)))
		{
			return Target;
		}
		if (!IsAutoFiring)
		{
			ITarget target = base.GetFireTarget(checkRange, checkArc, checkProhibited, includeExplicitTarget);
			if (target != null && (!checkArc || IsTargetInArc(Ship.DetTransformPointFromWorld(target.DetWorldCenter), ArcType.Valid, (target as Part) ?? (target as SalvageJob)?.SalvagePart)))
			{
				return target;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns this weapon's effective range.
	/// </summary>
	public override float GetEffectiveRange(WeaponCoverageMode coverageMode, bool allowStretchedRange = false, float? radiusForIdealRange = null)
	{
		return GetTurretRange(ArcType.Valid, coverageMode, allowStretchedRange, radiusForIdealRange);
	}

	/// <summary>
	/// Draws this weapon's coverage area to the screen given the specified ship location and rotation.
	/// </summary>
	public override void DrawCoverageArea(Vector2 shipLoc, Direction shipRot, Color colorFactor)
	{
		Sector coverageSector = new Sector(new Circle(ShipLocation, GetEffectiveRange(WeaponCoverageMode.Displayed) / Ship.WorldUniformScale), GetLocalCoverageArc(WeaponCoverageMode.Displayed));
		Vector2 centerOffset = Ship.LocalCenter;
		float shipScale = Ship.WorldUniformScale;
		Vector2 loc = (coverageSector.Circle.Center - centerOffset).RotateAroundOrigin(shipRot) * shipScale + shipLoc;
		float radius = coverageSector.Circle.Radius * shipScale;
		Arc arc = coverageSector.Arc.Rotate(shipRot);
		if (arc.Width == Angle.Zero)
		{
			Segment coverageLine = coverageSector.NearSegment;
			if (!Rules.AllowFireWithBlockedLOS)
			{
				Segment worldLine = new Segment(Ship.DetTransformPointToWorld(coverageLine.Point1), Ship.DetTransformPointToWorld(coverageLine.Point2));
				float length = ClipCoverageLineLength(worldLine) / shipScale;
				coverageLine.Point2 = coverageLine.Point1 + (coverageLine.Point2 - coverageLine.Point1).Normalize() * length;
			}
			coverageLine.Point1 = (coverageLine.Point1 - centerOffset).RotateAroundOrigin(shipRot) * shipScale + shipLoc;
			coverageLine.Point2 = (coverageLine.Point2 - centerOffset).RotateAroundOrigin(shipRot) * shipScale + shipLoc;
			DrawCoverageLine(coverageLine, colorFactor, 1f);
		}
		else
		{
			CircleRenderer coverageSectorArc = Rules.CoverageSectorArc ?? Sim.Rules.SimGui.DefaultWeaponCoverageSectorArc;
			float originalThickness = coverageSectorArc.Thickness;
			coverageSectorArc.Thickness = radius;
			coverageSectorArc.Draw(loc, radius / 2f, 1f, colorFactor, arc);
			coverageSectorArc.Thickness = originalThickness;
		}
	}

	/// <summary>
	/// Returns the valid or passed in coverage arc relative to the weapon's neutral facing for the selected mode without targeting-width expansion.
	/// </summary>
	public Arc GetBaseCoverageArc(WeaponCoverageMode coverageMode, Arc? baseArcOverride = null)
	{
		Arc arc = baseArcOverride ?? GetBaseArc(ArcType.Valid);
		if (coverageMode == WeaponCoverageMode.Physical)
		{
			return arc;
		}
		Arc? arc2 = GetWeaponCoverage(coverageMode)?.Arc;
		if (arc2.HasValue)
		{
			Arc coverageArc = arc2.GetValueOrDefault();
			if (coverageArc.Width == Angle.Zero)
			{
				return new Arc(coverageArc.NearEdge.Clamp(arc), Angle.Zero);
			}
			return arc.FindIntersection(in coverageArc) ?? arc;
		}
		if (!Rules.ForceCustomCoverageWidthZero)
		{
			return arc;
		}
		return Arc.Zero;
	}

	/// <summary>
	/// Returns the ship-relative valid coverage arc for the selected mode without targeting-width expansion.
	/// </summary>
	public Arc GetLocalCoverageArc(WeaponCoverageMode coverageMode)
	{
		return GetBaseCoverageArc(coverageMode).Rotate(_baseShipRot);
	}

	public override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		if (s_holdTargetTimers.TryGetValue(this, out HoldTargetTimers holdTargetTimers))
		{
			writer.WriteToPath("HoldTargetTimers", holdTargetTimers);
		}
	}

	/// <summary>
	/// Reads the state of this TurretWeapon from a GenericSerialReader.
	/// </summary>
	public override void ReadFrom(GenericSerialReader reader)
	{
		base.ReadFrom(reader);
		InvalidateRotation();
		if (reader.TryReadFromPath<HoldTargetTimers>("HoldTargetTimers", out var holdTimers) && (Rules.HoldTargetAfterCancel > Time.Zero || Rules.HoldTargetWhileFiring > Time.Zero))
		{
			s_holdTargetTimers.Add(this, holdTimers);
		}
	}

	/// <summary>
	/// Attempts to retrieve the distance from this component's ship to the target ship, if this
	/// component is targeting the specified ship. Returns false if this component is not targeting the specified ship.
	/// </summary>
	bool IPartComponentDistance.TryGetShipToShipDistance(Ship targetShip, out float distance)
	{
		if (Target != null && Target.Ship == targetShip)
		{
			distance = Ship.DetWorldCenter.DistanceTo(targetShip.DetWorldCenter);
			return true;
		}
		distance = 0f;
		return false;
	}

	/// <summary>
	/// Called when this component is added to a part.
	/// </summary>
	protected sealed override void OnAddedToPart4(Part part)
	{
		_baseShipRot = Part.TransformDirectionFromRules(base.GetRulesRotation());
		for (int i = 0; i < _autoTargetToggles.Length; i++)
		{
			ID<PartComponentRules>? toggle = Rules.AutoTargets[i].Toggle;
			if (toggle.HasValue)
			{
				ID<PartComponentRules> id = toggle.GetValueOrDefault();
				_autoTargetToggles[i] = Part.GetComponent<IPartComponentToggle>(id);
			}
		}
	}

	/// <summary>
	/// Called when this component is removed from its part.
	/// </summary>
	protected sealed override void OnRemovedFromPart4(Part part)
	{
		Array.Clear(_autoTargetToggles);
	}

	/// <summary>
	/// Called when this component's part has been added to a ship.
	/// </summary>
	protected sealed override void OnPartAttached2()
	{
		if (_accumulatedAcquisitions >= 0f)
		{
			_accumulatedAcquisitions = Ship.Rand.Single();
		}
	}

	/// <summary>
	/// Causes this weapon to acquire a target if it does not already have one.
	/// </summary>
	private void AcquireTarget(ulong randSeed, bool hadTarget)
	{
		Ship explicitShipTarget = (Ship.Commands.CurConfirmedCommand as IAttackCommand)?.Target;
		bool partTargetingExplicitShip = false;
		if (explicitShipTarget != null && !explicitShipTarget.ExistsInSim(Sim))
		{
			explicitShipTarget = null;
		}
		else
		{
			ITarget explicitTarget = ExplicitTargets.CurConfirmedTarget?.Target;
			if (IsTargetValid(explicitTarget, explicitTarget?.Ship ?? explicitShipTarget))
			{
				Target = ExplicitTargets.CurConfirmedTarget.Target;
				_autoTargetIndex = null;
				return;
			}
			if (ExplicitTargets.CurConfirmedTarget?.Target is Ship ship)
			{
				explicitShipTarget = ship;
				partTargetingExplicitShip = true;
			}
		}
		int? autoTargetIndex = _autoTargetIndex;
		if (autoTargetIndex.HasValue)
		{
			int autoTargetIndex2 = autoTargetIndex.GetValueOrDefault();
			if (autoTargetIndex2 >= 0 || IsUnderDirectControl)
			{
				IPartComponentToggle partComponentToggle = _autoTargetToggles[_GetRealAutoFireIndex(autoTargetIndex2)];
				if (partComponentToggle == null || partComponentToggle.IsToggleOn || (partTargetingExplicitShip && Target?.Ship == explicitShipTarget))
				{
					goto IL_0134;
				}
			}
			Target = null;
			_autoTargetIndex = null;
		}
		else
		{
			Target = null;
		}
		goto IL_0134;
		IL_020d:
		bool findNewTarget;
		if (!findNewTarget)
		{
			return;
		}
		goto IL_0225;
		IL_0134:
		bool skipNonExplicitShipTargets = partTargetingExplicitShip;
		bool skipStructureTargets = false;
		int stopBeforeIndex = int.MaxValue;
		if (IsTargetValid(Target, explicitShipTarget))
		{
			findNewTarget = false;
			if (explicitShipTarget != null && (!(Target is Part targetPart) || targetPart.Ship != explicitShipTarget))
			{
				skipNonExplicitShipTargets = true;
				findNewTarget = true;
			}
			else
			{
				if (!Rules.AllowEnemyStructureAutoTargeting && Target is Part structureTarget)
				{
					PartRules rules = structureTarget.Rules;
					if (rules != null && rules.HealthType == HealthType.Structural && structureTarget.Ship.Parts.OperationalCount > 0)
					{
						skipStructureTargets = true;
						findNewTarget = true;
						goto IL_020d;
					}
				}
				autoTargetIndex = _autoTargetIndex;
				if (autoTargetIndex.HasValue)
				{
					int ati = autoTargetIndex.GetValueOrDefault();
					ati = _GetRealAutoFireIndex(ati);
					if (Rules.AutoTargets[ati].Overridable)
					{
						findNewTarget = true;
						stopBeforeIndex = ati;
					}
				}
			}
			goto IL_020d;
		}
		Target = null;
		_autoTargetIndex = null;
		goto IL_0225;
		IL_0225:
		IntVector2 partLoc = Part.Location;
		randSeed ^= (ulong)((uint)partLoc.X | ((long)partLoc.Y << 32));
		using (TempFastRand rand = TempFastRand.Alloc(randSeed))
		{
			Sector worldSector = Ship.DetTransformShapeToWorld(GetLocalSector(ArcType.Targeting, WeaponCoverageMode.Confirmed, allowStretchedRange: true, null));
			int tries = ((!hadTarget || Target != null) ? 1 : Rules.InstantSearchesAfterTargetLost);
			for (int t = 0; t < tries; t++)
			{
				for (int i = 0; i < Rules.AutoTargets.Length && i < stopBeforeIndex; i++)
				{
					IPartComponentToggle partComponentToggle = _autoTargetToggles[i];
					if (partComponentToggle == null || partComponentToggle.IsToggleOn || partTargetingExplicitShip)
					{
						bool dcMode = IsUnderDirectControl;
						WeaponAutoTargetRules autoTargetRules = Rules.AutoTargets[i];
						ITarget newTarget;
						if (!(!autoTargetRules.EnableInDirectControlMode & dcMode) && autoTargetRules.TargetType switch
						{
							WeaponTargetType.ShipParts => TryAcquireShipTarget(rand, worldSector, explicitShipTarget, skipNonExplicitShipTargets, skipStructureTargets, out newTarget, targetShipCenter: false),
							WeaponTargetType.ShipCenters => TryAcquireShipTarget(rand, worldSector, explicitShipTarget, skipNonExplicitShipTargets, skipStructureTargets, out newTarget, targetShipCenter: true), 
							WeaponTargetType.Bullets => TryAcquireBulletTarget(rand, autoTargetRules, worldSector, out newTarget), 
							WeaponTargetType.Crew => TryAcquireCrewTarget(rand, autoTargetRules, worldSector, out newTarget), 
							WeaponTargetType.Salvage => TryAcquireSalvageTarget(rand, autoTargetRules, worldSector, out newTarget), 
							WeaponTargetType.CollectNuggets => TryAcquireCollectNuggetsTarget(rand, autoTargetRules, worldSector, out newTarget), 
							WeaponTargetType.MoveCrew => TryAcquireMoveCrewTarget(rand, autoTargetRules, worldSector, out newTarget), 
							_ => throw new ArgumentOutOfRangeException(), 
						})
						{
							Target = newTarget;
							_autoTargetIndex = (dcMode ? (~i) : i);
							return;
						}
					}
				}
			}
		}
		static int _GetRealAutoFireIndex(int num)
		{
			if (num < 0)
			{
				return ~num;
			}
			return num;
		}
	}

	/// <summary>
	/// Clears target
	/// </summary>
	public void ClearTarget()
	{
		Target = null;
		_autoTargetIndex = null;
	}

	/// <summary>
	/// Attempts to acquire a ship or ship part target.
	/// </summary>
	private bool TryAcquireShipTarget(Rand rand, Sector worldSector, Ship? explicitShipTarget, bool skipNonExplicitShipTargets, bool skipStructureTargets, [MaybeNullWhen(false)] out ITarget target, bool targetShipCenter)
	{
		if (explicitShipTarget != null)
		{
			if (targetShipCenter)
			{
				if (IsTargetValid(explicitShipTarget, explicitShipTarget))
				{
					target = explicitShipTarget;
					return true;
				}
			}
			else if (TryAcquireShipPartTarget(rand, worldSector, explicitShipTarget, explicitShipTarget, skipStructureTargets, out target))
			{
				return true;
			}
		}
		target = null;
		if (skipNonExplicitShipTargets)
		{
			return false;
		}
		if (!Ship.Weapons.HasNearbyEnemy)
		{
			return false;
		}
		using TempList<Ship> candidateShips = TempList<Cosmoteer.Ships.Ship>.Alloc();
		Sim.Ships.DetFindIntersectingWith(worldSector, candidateShips, approximate: true, false);
		if (candidateShips.Count == 0)
		{
			return false;
		}
		using TempFloatRouletteWheel<Ship> approvedShips = TempFloatRouletteWheel<Cosmoteer.Ships.Ship>.Alloc();
		for (int i = 0; i < candidateShips.Count; i++)
		{
			Ship ship = candidateShips[i];
			if (ship != explicitShipTarget && ship.CanBeAttackedBy(Ship) && ship.IsEnemiesWith(Ship))
			{
				approvedShips.Add(ship, ship.WorldBoundingRadius);
			}
		}
		if (approvedShips.Count == 0)
		{
			return false;
		}
		int tries = Rules.TargetChecksPerSearch.GetValue(Part, 1f);
		while (tries > 0 && target == null)
		{
			Ship targetShip = approvedShips.PickRandom(rand).Object;
			if (targetShipCenter)
			{
				if (IsTargetValid(targetShip, explicitShipTarget))
				{
					target = targetShip;
					return true;
				}
			}
			else
			{
				TryAcquireShipPartTarget(rand, worldSector, explicitShipTarget, targetShip, skipStructureTargets, out target);
			}
			tries--;
		}
		return target != null;
	}

	/// <summary>
	/// Attempts to acquire a part target on the specified target ship.
	/// </summary>
	private bool TryAcquireShipPartTarget(Rand rand, Sector worldSector, Ship? explicitShipTarget, Ship targetShip, bool skipStructureTargets, [MaybeNullWhen(false)] out ITarget target)
	{
		target = null;
		Vector2 checkStart = worldSector.Circle.Center;
		Arc arcToShip = targetShip.Parts.GetDetWorldConvexHullTangents(checkStart) ?? Arc.ThreeSixty;
		Arc? searchArc = worldSector.Arc.FindIntersection(in arcToShip);
		if (searchArc.HasValue)
		{
			Direction checkAngle = rand.Direction(searchArc.Value);
			ref Vector2 center = ref worldSector.Circle.Center;
			Vector2 v = Vector2.FromAngle(checkAngle);
			Vector2 checkEnd = center + v * worldSector.Circle.Radius;
			Fixture fixture = ((!Rules.AllowFireWithBlockedLOS) ? Sim.PhysicsWorld.RayCastFirst(checkStart, checkEnd, out var hitPoint, out v, Category.Cat1, 0f, skipStructureTargets ? _raycastForTarget : _raycastForTargetIncludingStructure) : Sim.PhysicsWorld.RayCastFirst(checkStart, checkEnd, out hitPoint, out v, Category.Cat1, 0f, (Fixture f, Vector2 p) => f.Body.UserData == targetShip && RaycastForTarget(f, p, !skipStructureTargets)));
			if (fixture != null)
			{
				Ship hitShip = (Ship)fixture.Body.UserData;
				if (hitShip.ExistsInSim(Sim) && hitShip.CanBeAttackedBy(Ship) && (hitShip == explicitShipTarget || hitShip.IsEnemiesWith(Ship)))
				{
					Part potentialTarget = hitShip.Physics.GetContactPart(fixture, hitPoint, out BaseCollider _);
					if (IsTargetValid(potentialTarget, explicitShipTarget))
					{
						target = potentialTarget;
					}
				}
			}
		}
		return target != null;
	}

	/// <summary>
	/// Attempts to acquire a bullet target.
	/// </summary>
	private bool TryAcquireBulletTarget(Rand rand, WeaponAutoTargetRules autoTargetRules, Sector worldSector, [MaybeNullWhen(false)] out ITarget target)
	{
		target = null;
		using TempList<Geo<BulletTargetable, Vector2>> candidateTargets = TempList<Geo<BulletTargetable, Vector2>>.Alloc();
		Sim.Bullets.TargetableBullets.FindWithin(worldSector, candidateTargets);
		if (candidateTargets.Count == 0)
		{
			return false;
		}
		using TempList<Bullet> approvedTargets = TempList<Bullet>.Alloc();
		for (int i = 0; i < candidateTargets.Count; i++)
		{
			BulletTargetable bt = candidateTargets[i].Object;
			Bullet b = bt.Bullet;
			if (b.ShouldBeTargetedBy(Ship) && autoTargetRules.BulletTargetCategories != null && bt.MatchesCategories(autoTargetRules.BulletTargetCategories))
			{
				approvedTargets.Add(b);
			}
		}
		if (approvedTargets.Count == 0)
		{
			return false;
		}
		int tries = Rules.TargetChecksPerSearch.GetValue(Part, 1f);
		while (tries > 0 && approvedTargets.Count > 0)
		{
			ITarget t = rand.RemoveElement(approvedTargets);
			if (IsTargetValid(t, null))
			{
				target = t;
				break;
			}
			tries--;
		}
		return target != null;
	}

	/// <summary>
	/// Attempts to acquire a crew target.
	/// </summary>
	private bool TryAcquireCrewTarget(Rand rand, WeaponAutoTargetRules autoTargetRules, Sector worldSector, [MaybeNullWhen(false)] out ITarget target)
	{
		target = null;
		using TempList<SpaceCrew> candidateTargets = TempList<SpaceCrew>.Alloc();
		Sim.Crew.DetFindSpaceCrewIntersectingWith(worldSector, candidateTargets);
		if (candidateTargets.Count == 0)
		{
			return false;
		}
		using TempList<SpaceCrew> approvedTargets = TempList<SpaceCrew>.Alloc();
		for (int i = 0; i < candidateTargets.Count; i++)
		{
			SpaceCrew sc = candidateTargets[i];
			if (sc.ShouldBeTargetedBy(Ship))
			{
				approvedTargets.Add(sc);
			}
		}
		if (approvedTargets.Count == 0)
		{
			return false;
		}
		int tries = Rules.TargetChecksPerSearch.GetValue(Part, 1f);
		while (tries > 0 && approvedTargets.Count > 0)
		{
			SpaceCrew t = rand.RemoveElement(approvedTargets);
			if (IsTargetValid(t, null) && _IsTargetSafe())
			{
				target = t;
				break;
			}
			tries--;
			bool _IsTargetSafe()
			{
				if (Rules.AutoTargetCrewSafetyDist > 0f)
				{
					Circle c = new Circle(t.DetWorldLocation, Rules.AutoTargetCrewSafetyDist);
					return !Sim.Crew.DetHasSpaceCrewIntersectingWith(c, (SpaceCrew spaceCrew) => Ship.IsAlliesWith(spaceCrew.Soul.PlayerIndex));
				}
				return true;
			}
		}
		return target != null;
	}

	/// <summary>
	/// Attempts to acquire a salvage target.
	/// </summary>
	private bool TryAcquireSalvageTarget(Rand rand, WeaponAutoTargetRules autoTargetRules, Sector worldSector, [MaybeNullWhen(false)] out ITarget target)
	{
		TempList<SalvageJob> jobs = TempList<SalvageJob>.Alloc();
		try
		{
			foreach (SalvageJob job in Ship.Resources.GetSalvageJobs(MPValueType.Confirmed, onlyUnfinished: false))
			{
				if (job.SalvagePart.ExistsInSim(Sim))
				{
					Vector2 loc = Ship.DetTransformPointFromWorld(job.SalvagePart.DetWorldCenter);
					if (IsTargetInRange(loc, ArcType.Targeting) && IsTargetInArc(loc, ArcType.Targeting, job.SalvagePart))
					{
						jobs.Add(job);
					}
				}
			}
			SalvageJob closest = _GetClosestSalvage();
			if (closest != null && IsTargetValid(closest, null))
			{
				target = closest;
				return true;
			}
			rand.RandomizeOrder(jobs);
			int checks = Rules.TargetChecksPerSearch.GetValue(Part, 1f);
			for (int i = 0; i < jobs.Count && i < checks; i++)
			{
				SalvageJob job2 = jobs[i];
				if (job2.SalvagePart.Ship != Ship && !job2.GetFinished(checkSightAndDist: false) && IsTargetValid(job2, null))
				{
					target = job2;
					return true;
				}
			}
			target = null;
			return false;
		}
		finally
		{
			if (jobs != null)
			{
				((IDisposable)jobs).Dispose();
			}
		}
		SalvageJob? _GetClosestSalvage()
		{
			Vector2 ourLoc = DetWorldLocation;
			Direction ourDir = DetWorldDirection;
			Angle bestAngle = Angle.ThreeSixty;
			SalvageJob bestJob = null;
			for (int j = 0; j < jobs.Count; j++)
			{
				SalvageJob job3 = jobs[j];
				if (job3.SalvagePart.Ship != Ship)
				{
					Direction dirToTarget = ourLoc.DirectionTo(((ITarget)job3).DetWorldCenter);
					Angle a = ourDir.AngularDistanceTo(dirToTarget);
					if ((float)a < (float)bestAngle)
					{
						bestAngle = a;
						bestJob = job3;
					}
				}
			}
			return bestJob;
		}
	}

	/// <summary>
	/// Attempts to acquire a nugget that has been marked for collection as a target.
	/// </summary>
	private bool TryAcquireCollectNuggetsTarget(Rand rand, WeaponAutoTargetRules autoTargetRules, Sector worldSector, [MaybeNullWhen(false)] out ITarget target)
	{
		if (Ship.Resources.ManualTransferJobs.Count == 0)
		{
			target = null;
			return false;
		}
		using TempList<(ResourceTransferJob, Nugget)> nuggets = TempList<(ResourceTransferJob, Nugget)>.Alloc();
		foreach (ResourceTransferJob job in Ship.Resources.ManualTransferJobs)
		{
			if (job.ResourcesRequested.Confirmed > 0 && job.Sink.AllowExternalDelivery && job.Source is Nugget n && !CollectNuggetTarget.IsSinkBlocked(job.Sink))
			{
				Vector2 loc = Ship.DetTransformPointFromWorld(n.DetWorldLocation);
				if (IsTargetInRange(loc, ArcType.Targeting) && IsTargetInArc(loc, ArcType.Targeting))
				{
					nuggets.Add((job, n));
				}
			}
		}
		rand.RandomizeOrder(nuggets);
		int checks = Rules.TargetChecksPerSearch.GetValue(Part, 1f);
		for (int i = 0; i < nuggets.Count && i < checks; i++)
		{
			var (job2, n2) = nuggets[i];
			if (!job2.GetFinished(MPValueType.Confirmed, checkSourceValid: true) && IsTargetValid(n2, null))
			{
				target = new CollectNuggetTarget(n2, job2.Sink);
				return true;
			}
		}
		target = null;
		return false;
	}

	/// <summary>
	/// Attempts to acquire a move crew target.
	/// </summary>
	private bool TryAcquireMoveCrewTarget(Rand rand, WeaponAutoTargetRules autoTargetRules, Sector worldSector, [MaybeNullWhen(false)] out ITarget target)
	{
		using TempList<SpaceCrew> spaceCrew = TempList<SpaceCrew>.Alloc();
		Circle targettingCircle = new Circle(Ship.DetWorldCenter, GetTurretRange(ArcType.Targeting, WeaponCoverageMode.Confirmed, allowStretchedRange: true, null));
		Sim.Crew.DetFindSpaceCrewIntersectingWith(targettingCircle, spaceCrew);
		using TempList<SpaceCrew> availableTargets = TempList<SpaceCrew>.Alloc();
		foreach (SpaceCrew sc in spaceCrew)
		{
			Vector2 loc = Ship.DetTransformPointFromWorld(sc.DetWorldLocation);
			if (IsTargetInRange(loc, ArcType.Targeting) && IsTargetInArc(loc, ArcType.Targeting) && MoveCrewTarget.IsViableTarget(Ship, sc) && sc.DetNextDestination.HasValue)
			{
				availableTargets.Add(sc);
			}
		}
		rand.RandomizeOrder(availableTargets);
		int checks = Rules.TargetChecksPerSearch.GetValue(Part, 1f);
		for (int i = 0; i < availableTargets.Count && i < checks; i++)
		{
			if (IsTargetValid(availableTargets[i], null))
			{
				target = new MoveCrewTarget(availableTargets[i]);
				return true;
			}
		}
		target = null;
		return false;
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
			WeaponDirectControlInput dci = Ship.Weapons.DirectControlInput.Value;
			bool hasAimAssistTarget = dci.AimAssistTarget != null && dci.AimAssistTarget.ExistsInSim(Sim);
			if (IsDirectControlBindingPressed && IsTargetInArc(hasAimAssistTarget ? Ship.DetTransformPointFromWorld(dci.AimAssistTarget.DetWorldCenter) : dci.AimAtShipLoc, ArcType.Valid, hasAimAssistTarget ? (dci.AimAssistTarget as Part) : null))
			{
				return !IsPathToTargetBlocked(hasAimAssistTarget ? dci.AimAssistTarget.DetWorldCenter : Ship.DetTransformPointToWorld(dci.AimAtShipLoc), hasAimAssistTarget ? dci.AimAssistTarget.Ship : GetShipTarget(checkRange: false, checkProhibited: true));
			}
			return false;
		}
		if (Target == null || !Target.ExistsInSim(Sim))
		{
			return false;
		}
		if (_autoTargetIndex < 0)
		{
			return false;
		}
		IEmitter emitter = GetTargetingEmitter();
		if (emitter.TryGetAimLocation(Target, considerDelay: false, out var worldAimLoc))
		{
			Vector2 localAimLoc = Ship.DetTransformPointFromWorld(worldAimLoc);
			if (Rules.AimIncludesEmitterOffset)
			{
				localAimLoc += ShipLocation - emitter.GetLocalSpawnLoc();
			}
			if ((float)(_baseRelativeRot + _baseShipRot).AngularDistanceTo(ShipLocation.DirectionTo(in localAimLoc)) <= (float)Rules.FireThresholdAngle.GetValue(Part, 1f))
			{
				return true;
			}
			Part targetPart = (Target as Part) ?? (Target as SalvageJob)?.SalvagePart;
			if (targetPart != null)
			{
				Segment fireSegment = new Segment(DetWorldLocation, DetWorldLocation + Vector2.FromAngle(DetWorldDirection) * GetTurretRange(ArcType.Valid, WeaponCoverageMode.Confirmed, allowStretchedRange: true, null));
				return HasSpecificPartInSights(targetPart, fireSegment, worldAimLoc);
			}
		}
		return false;
	}

	/// <summary>
	/// Returns the desired ship-relative rotation of this turret.
	/// </summary>
	private Direction GetDesiredRotation()
	{
		Arc validArc = GetLocalArc(ArcType.Valid, WeaponCoverageMode.Confirmed);
		if (IsUnderDirectControl)
		{
			ITarget aimAssistTarget = Ship.Weapons.DirectControlInput.Value.AimAssistTarget;
			if (aimAssistTarget != null && aimAssistTarget.ExistsInSim(Sim) && TryGetLocalAimLoc(aimAssistTarget, out var localAimLoc))
			{
				return validArc.ClampDirection(ShipLocation.DirectionTo(in localAimLoc));
			}
			Vector2 shipLocation = ShipLocation;
			WeaponDirectControlInput value = Ship.Weapons.DirectControlInput.Value;
			return validArc.ClampDirection(shipLocation.DirectionTo(in value.AimAtShipLoc));
		}
		if (Target != null && Target.ExistsInSim(Sim) && TryGetLocalAimLoc(Target, out var localAimLoc2))
		{
			return validArc.ClampDirection(ShipLocation.DirectionTo(in localAimLoc2));
		}
		ITarget explicitTarget = ExplicitTargets.CurConfirmedTarget?.Target;
		if (explicitTarget != null && explicitTarget.ExistsInSim(Sim) && TryGetLocalAimLoc(explicitTarget, out var localAimLoc3))
		{
			return validArc.ClampDirection(ShipLocation.DirectionTo(in localAimLoc3));
		}
		if (Ship.Weapons.AutoRotate && Sim != null)
		{
			Arc localArc = GetLocalArc(ArcType.Normal, WeaponCoverageMode.Confirmed);
			if ((float)localArc.Width > (float)Angle.Zero)
			{
				float rotateSpeed = Rules.RotateSpeed.GetValue(Part, 1f);
				return validArc.ClampDirection(localArc.NearEdge + (float)localArc.Width * Mathx.PingPong((float)Sim.LogicalTime / (float)localArc.Width * rotateSpeed, 0f, 1f));
			}
			return validArc.ClampDirection(localArc.Center);
		}
		if (Rules.ReturnToCenter)
		{
			float? num = GetWeaponCoverage(WeaponCoverageMode.Confirmed)?.RestPosition;
			if (num.HasValue)
			{
				float restPosition = num.GetValueOrDefault();
				return validArc.NearEdge + (float)validArc.Width * restPosition;
			}
		}
		return validArc.ClampDirection(Rules.ReturnToCenter ? validArc.Center : ShipDirection);
	}

	/// <summary>
	/// Returns the ship-relative firing arc.
	/// </summary>
	private Arc GetLocalArc(ArcType arcType, WeaponCoverageMode coverageMode)
	{
		return arcType switch
		{
			ArcType.Targeting => GetBaseCoverageArc(coverageMode, GetBaseArc(ArcType.Targeting)).Rotate(_baseShipRot), 
			ArcType.Valid => GetLocalCoverageArc(coverageMode), 
			_ => GetBaseArc(ArcType.Normal).Rotate(_baseShipRot), 
		};
	}

	/// <summary>
	/// Returns the base-relative firing arc.
	/// </summary>
	private Arc GetBaseArc(ArcType arcType)
	{
		Angle firingArc;
		switch (arcType)
		{
		case ArcType.Targeting:
		{
			ModifiableAngle targetingArc = Rules.TargetingArc;
			if (targetingArc == null)
			{
				return GetBaseArc(ArcType.Valid);
			}
			firingArc = targetingArc.GetValue(Part, 1f);
			break;
		}
		case ArcType.Valid:
		{
			ModifiableAngle validArc = Rules.ValidArc;
			if (validArc == null)
			{
				return GetBaseArc(ArcType.Normal);
			}
			firingArc = validArc.GetValue(Part, 1f);
			break;
		}
		case ArcType.Normal:
			firingArc = Rules.FiringArc.GetValue(Part, 1f);
			break;
		default:
			throw new ArgumentOutOfRangeException("arcType", arcType, null);
		}
		return new Arc((Direction)((0f - (float)firingArc) / 2f), firingArc);
	}

	/// <summary>
	/// Returns the ship-relative circle sector that represents where this turret can shoot.
	/// </summary>
	private Sector GetLocalSector(ArcType arcType, WeaponCoverageMode coverageMode, bool allowStretchedRange, float? radiusForIdealRange)
	{
		return new Sector(new Circle(ShipLocation, GetTurretRange(arcType, coverageMode, allowStretchedRange, radiusForIdealRange) / Ship.WorldUniformScale), GetLocalArc(arcType, coverageMode));
	}

	/// <summary>
	/// Returns whether the specified target is currently valid.
	/// </summary>
	private bool IsTargetValid([NotNullWhen(true)] ITarget? target, Ship? explicitShipTarget)
	{
		if (target == null || !target.ExistsInSim(Sim) || target.Sim != Sim || !target.CanBeAttackedBy(Ship, allowSelfTarget: true) || (!Rules.AllowAimAtProhibitedTarget && Rules.IsTargetProhibited(Ship, target)))
		{
			return false;
		}
		if (target.AlwaysTreatAsExplicitTarget)
		{
			explicitShipTarget = target.Ship;
		}
		if (target != ExplicitTargets.CurConfirmedTarget?.Target)
		{
			Ship targetShip = target.Ship;
			if (targetShip != null && targetShip != explicitShipTarget && !targetShip.IsEnemiesWith(Ship))
			{
				return false;
			}
			if (Rules.PreventOverlappingTargets)
			{
				TurretWeapon first = GetFirstTargeter(target);
				if (first != null && first != this && !IsBetterFirstTargeterThan(first))
				{
					return false;
				}
			}
		}
		if (target != ExplicitTargets.CurConfirmedTarget?.Target && target is Part part && SalvageJob.HasSalvageJob(part, (SalvageJob sj) => sj.Ship.IsAlliesWith(Ship)))
		{
			return false;
		}
		Part targetPart = (target as Part) ?? (target as SalvageJob)?.SalvagePart;
		Vector2 worldTargetLoc = target.DetWorldCenter;
		Vector2 localTargetLoc = Ship.DetTransformPointFromWorld(worldTargetLoc);
		if (!IsTargetInRange(localTargetLoc, ArcType.Targeting) || !IsTargetInArc(localTargetLoc, ArcType.Targeting, targetPart))
		{
			return false;
		}
		if (!GetTargetingEmitter().TryGetAimLocation(target, considerDelay: false, out var worldAimLoc))
		{
			return false;
		}
		Vector2 localAimLoc = Ship.DetTransformPointFromWorld(worldAimLoc);
		if (IsTargetInRange(localAimLoc, ArcType.Valid) && IsTargetInArc(localAimLoc, ArcType.Valid, targetPart) && (Rules.AllowFireInFogOfWar || Sim.Ships.TeamSightCirclesContains(Ship.Metadata.Team, worldTargetLoc, deterministic: true, target.IsHiddenToSight)))
		{
			return !IsPathToTargetBlocked(worldAimLoc, explicitShipTarget);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship-relative target location is within range of this weapon.
	/// </summary>
	private bool IsTargetInRange(Vector2 localLoc, ArcType arcType)
	{
		float range = GetTurretRange(arcType, WeaponCoverageMode.Confirmed, allowStretchedRange: true, null) / Ship.WorldUniformScale;
		return localLoc.DistanceSquaredTo(ShipLocation) <= range.Squared();
	}

	/// <summary>
	/// Gets the effective contextual turret range for the selected coverage mode.
	/// </summary>
	private float GetTurretRange(ArcType arcType, WeaponCoverageMode coverageMode, bool allowStretchedRange, float? radiusForIdealRange)
	{
		switch (arcType)
		{
		case ArcType.Targeting:
		{
			ModifiableFloat targetingRange = Rules.TargetingRange;
			if (targetingRange != null)
			{
				return targetingRange.GetValue(Part, 1f);
			}
			float targetingValidRange = GetTurretRange(ArcType.Valid, coverageMode, allowStretchedRange, radiusForIdealRange);
			if (!GetTargetingEmitter().AimLocationLeadsTarget())
			{
				return targetingValidRange;
			}
			return targetingValidRange + Ship.Rules.DefaultTargetingRangeExtension;
		}
		case ArcType.Valid:
		{
			if (allowStretchedRange)
			{
				float? stretchRange = GetTargetingEmitter().GetStretchRange();
				if (stretchRange.HasValue)
				{
					return stretchRange.GetValueOrDefault();
				}
			}
			float range = Rules.ValidRange?.GetValue(Part, 1f) ?? GetTurretRange(ArcType.Normal, coverageMode, allowStretchedRange, radiusForIdealRange);
			return ClampRangeToWeaponCoverage(range, coverageMode);
		}
		case ArcType.Normal:
			if (radiusForIdealRange.HasValue)
			{
				return GetTargetingEmitter().GetStandardIdealRange(radiusForIdealRange.Value);
			}
			if (allowStretchedRange)
			{
				float? stretchRange = GetTargetingEmitter().GetStretchRange();
				if (stretchRange.HasValue)
				{
					return stretchRange.GetValueOrDefault();
				}
			}
			return GetStandardRange();
		default:
			throw new ArgumentOutOfRangeException("arcType", arcType, null);
		}
	}

	/// <summary>
	/// Returns whether the specified ship-relative target location or optional part's physical rectangle is within arc of this weapon.
	/// </summary>
	private bool IsTargetInArc(Vector2 localLoc, ArcType arcType, Part? targetPart = null)
	{
		Direction direction = ShipLocation.DirectionTo(in localLoc);
		Arc arc = GetLocalArc(arcType, WeaponCoverageMode.Confirmed);
		if (arc.Contains(direction))
		{
			return true;
		}
		if (targetPart != null)
		{
			Direction worldDirection = Ship.DetTransformRotationToWorld(arc.ClampDirection(direction));
			Segment fireSegment = new Segment(DetWorldLocation, DetWorldLocation + Vector2.FromAngle(worldDirection) * GetTurretRange(arcType, WeaponCoverageMode.Confirmed, allowStretchedRange: true, null));
			return HasSpecificPartInSights(targetPart, fireSegment, Ship.DetTransformPointToWorld(localLoc));
		}
		return false;
	}

	/// <summary>
	/// Returns whether the path to the specified target is currently blocked.
	/// </summary>
	private bool IsPathToTargetBlocked(Vector2 worldTargetLoc, Ship? explicitShipTarget)
	{
		if (Rules.AllowFireWithBlockedLOS)
		{
			return false;
		}
		s_explicitShipTarget = explicitShipTarget;
		Fixture fixture = Sim.PhysicsWorld.RayCastAny(DetWorldLocation, worldTargetLoc, out var _, out var _, Category.Cat1, Rules.TargetPathThickness / 2f, _isFixtureBlocking);
		s_explicitShipTarget = null;
		return fixture != null;
	}

	/// <summary>
	/// Returns whether the specified fixture should block the path to the target.
	/// </summary>
	private bool IsFixtureBlocking(Fixture f, Vector2 p)
	{
		Ship ship = (Ship)f.Body.UserData;
		if (ship != Ship && IsUnderDirectControl)
		{
			return false;
		}
		if (!ship.ExistsInSim(Sim))
		{
			return false;
		}
		Ship explicitShipTarget = s_explicitShipTarget;
		if (explicitShipTarget == ship)
		{
			return false;
		}
		if (ship.IsJunk && (Rules.IgnoreJunkLOSChecks || !ship.Rules.JunkBlocksWeaponLOS || (explicitShipTarget != null && explicitShipTarget.Rules.JunkBlocksWeaponLOS)))
		{
			return false;
		}
		if (ship.Physics.GetContactPart(f, p, out BaseCollider _) == Part)
		{
			return false;
		}
		if (ship.IsEnemiesWith(Ship))
		{
			return false;
		}
		if (Rules.IgnoreFriendlyShipLowLOSChecks && (f.CollisionCategories & Category.Cat4) != 0 && !ship.CanBeDamagedBy(Ship, explicitShipTarget, HealthType.Structural))
		{
			return false;
		}
		if (Rules.IgnoreFriendlyShipHighLOSChecks && (f.CollisionCategories & Category.Cat5) != 0 && !ship.CanBeDamagedBy(Ship, explicitShipTarget, HealthType.Structural))
		{
			return false;
		}
		if ((f.CollisionCategories & Category.Cat3) != 0 && Rules.IgnoreFriendlyStructureLOSChecks && !ship.CanBeDamagedBy(Ship, explicitShipTarget, HealthType.Structural))
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Attempts to calculate the local location at which this weapon should aim.
	/// </summary>
	private bool TryGetLocalAimLoc(ITarget target, out Vector2 localAimLoc)
	{
		IEmitter emitter = GetTargetingEmitter();
		if (emitter.TryGetAimLocation(target, considerDelay: false, out var worldAimLoc))
		{
			localAimLoc = Ship.DetTransformPointFromWorld(worldAimLoc);
			if (Rules.AimIncludesEmitterOffset)
			{
				localAimLoc += ShipLocation - emitter.GetLocalSpawnLoc();
			}
			return true;
		}
		localAimLoc = Vector2.Zero;
		return false;
	}

	/// <summary>
	/// Called when necessary to recalculate the rules-relative rotation of this component.
	/// </summary>
	protected override Direction GetRulesRotation()
	{
		return Part.TransformDirectionToRules(_baseRelativeRot + _baseShipRot);
	}

	/// <summary>
	/// Returns the first TurretWeapon to be targeting the specified target.
	/// Only supported for TurretWeapons with PreventOverlappingTargets enabled.
	/// </summary>
	private TurretWeapon? GetFirstTargeter(ITarget target)
	{
		object key = target.OverlappingTargetKey;
		if (s_firstTargeters.TryGetValue(key, out TurretWeapon tw) && tw.Sim == Sim)
		{
			s_detTargets.TryGetValue(tw, out ITarget twTarget);
			if (twTarget != null && twTarget.ExistsInSim(Sim) && twTarget.OverlappingTargetKey == key)
			{
				return tw;
			}
		}
		return null;
	}

	/// <summary>
	/// Returns whether this TurretWeapon is a better "first targeter" than the specified other TurretWeapon.
	/// </summary>
	private bool IsBetterFirstTargeterThan(TurretWeapon other)
	{
		int cmp = Ship.UniqueID.CompareTo(other.Ship.UniqueID);
		if (cmp < 0)
		{
			return true;
		}
		if (cmp > 0)
		{
			return false;
		}
		cmp = Part.Location.CompareTo(other.Part.Location);
		if (cmp < 0)
		{
			return true;
		}
		if (cmp > 0)
		{
			return false;
		}
		cmp = Rules.ComponentIndex.CompareTo(other.Rules.ComponentIndex);
		if (cmp < 0)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when the chained component's Rotation has changed.
	/// </summary>
	protected override void OnAttachedRotationChanged(object? sender, EventArgs e)
	{
		_baseShipRot = Part.TransformDirectionFromRules(base.GetRulesRotation());
		base.OnAttachedRotationChanged(sender, e);
	}

	/// <summary>
	/// Called when this component becomes non-operational.
	/// </summary>
	protected sealed override void OnNonOperational2()
	{
		Target = null;
		_autoTargetIndex = null;
	}
}
