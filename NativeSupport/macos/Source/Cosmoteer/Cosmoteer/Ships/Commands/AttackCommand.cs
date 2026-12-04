using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Simulation.Cameras;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Performance;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command for one ship to move within range of another ship and fire upon it.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Attack")]
internal class AttackCommand : BaseFollowCommand, IAttackCommand
{
	/// <summary>
	/// Allows the player to click to focus on both the ship and its target.
	/// </summary>
	private class FocusWidget : ClickableCommandWidget
	{
		private readonly AttackCommand _command;

		/// <summary>
		/// Creates a new FocusWidget.
		/// </summary>
		public FocusWidget(CommandWidgetRules rules, AttackCommand command)
			: base(rules, command)
		{
			if (command == null)
			{
				throw new ArgumentNullException("command");
			}
			_command = command;
		}

		/// <summary>
		/// Returns whether this command widget should be displayed.
		/// </summary>
		public override bool ShouldShowWidget(bool widgetMode)
		{
			if (!Settings.ShowMidpointFocusWidget || _command.Ship.Commands.CurDisplayedCommand != _command || !_command.Ship.IsSelected)
			{
				return false;
			}
			using TempList<IFocusTarget> focusTargets = TempList<IFocusTarget>.Alloc();
			focusTargets.Add(_command.Ship);
			focusTargets.Add(_command.Target);
			if (_command.Sim.Camera.ViewController.IsFocusedOn(focusTargets, only: true))
			{
				return false;
			}
			return Settings.AlwaysShowCommandWidgets || !widgetMode;
		}

		/// <summary>
		/// Returns the factor by which this CommandWidgets should be colored.
		/// </summary>
		protected override Color GetColorFactor()
		{
			return _command.GetCommandColor();
		}

		/// <summary>
		/// Returns the world-relative location of this command widget.
		/// </summary>
		protected override Vector2 GetWorldLocation(Vector2 origin)
		{
			return (_command.Ship.WorldCenter + _command.Target.WorldCenter) / 2f;
		}

		/// <summary>
		/// Returns the world-relative rotation of this command widget.
		/// </summary>
		protected override Direction GetWorldRotation(Vector2 origin)
		{
			return _command.Sim.Camera.WorldRotation;
		}

		/// <summary>
		/// Called when this widget is clicked by the player.
		/// </summary>
		protected override void OnClicked(ref Command? replacementCommand)
		{
			using TempList<IFocusTarget> focusTargets = TempList<IFocusTarget>.Alloc();
			focusTargets.Add(_command.Ship);
			focusTargets.Add(_command.Target);
			_command.Sim.Camera.ViewController.FocusOn(focusTargets, append: false, playSound: true, clearFrameOfReference: true, clearFrameOfRotation: true);
		}
	}

	private const float DEFAULT_ATTACK_RADIUS = 100f;

	private const float RADII_CHECK_INCREMENT = 10f;

	/// <summary>
	/// Dictionary for tracking last used attack commands for each ship.
	/// </summary>
	private static readonly ConditionalWeakTable<Ship, AttackCommandDefaultInfo> s_lastAttackCommands = new ConditionalWeakTable<Ship, AttackCommandDefaultInfo>();

	/// <summary>
	/// Gets the rules for this AttackCommand.
	/// </summary>
	public override AttackCommandRules Rules => GameApp.Rules.Commands.Attack;

	/// <summary>
	/// Gets or sets whether this command will be valid for friendly targets.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowFriendlyTargets { get; set; }

	/// <summary>
	/// Gets or sets whether this command will be valid for junk targets
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowJunkTargets { get; set; }

	/// <summary>
	/// Creates a new command to attack the specified ship.
	/// </summary>
	public AttackCommand(Ship ship, CommandID id, Ship target, CollisionAvoidanceFlags collisionAvoidance, bool isTentative, bool isConfirmed, bool rotationOnly = false, bool waitForCrew = false)
		: base(ship, id, target, collisionAvoidance, isTentative, waitForCrew)
	{
		if (rotationOnly)
		{
			SetBestAttackRotation(useIdealRange: true, onlyWithResources: false);
		}
		else
		{
			SetBestAttackRadiusAndRotation(useIdealRange: true, onlyWithResources: false);
		}
		float? defaultAttackRadius = (isConfirmed ? ship.Metadata.DefaultAttackRadius.Confirmed : ship.Metadata.DefaultAttackRadius.Displayed);
		if (defaultAttackRadius.HasValue)
		{
			EdgeToEdgeFollowRadius = defaultAttackRadius.Value;
		}
		Direction? defaultAttackRotation = (isConfirmed ? ship.Metadata.DefaultAttackRotation.Confirmed : ship.Metadata.DefaultAttackRotation.Displayed);
		if (defaultAttackRotation.HasValue)
		{
			Rotation = defaultAttackRotation.Value;
		}
		Direction? defaultAttackFollowAngle = (isConfirmed ? ship.Metadata.DefaultAttackFollowAngle.Confirmed : ship.Metadata.DefaultAttackFollowAngle.Displayed);
		if (defaultAttackFollowAngle.HasValue)
		{
			FollowAngle = defaultAttackFollowAngle.Value;
			UseWorldRelativeFollowAngle = false;
		}
		AllowFriendlyTargets = !ship.IsEnemiesWith(target);
		AllowJunkTargets = target.IsJunk;
	}

	/// <summary>
	/// Creates a new AttackCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected AttackCommand(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Gets the ships last used attack command, or null if one was never set.
	/// </summary>
	public static AttackCommandDefaultInfo? GetLastAttackCommand(Ship ship)
	{
		if (s_lastAttackCommands.TryGetValue(ship, out AttackCommandDefaultInfo value))
		{
			return value;
		}
		return null;
	}

	/// <summary>
	/// Generates the integrity hash for this Command.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		AllowFriendlyTargets.GetIntegrityHash(iHash);
		AllowJunkTargets.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (base.IsValid() && Target.CanBeAttackedBy(Ship) && (AllowFriendlyTargets || Ship.IsEnemiesWith(Target)))
		{
			if (!AllowJunkTargets)
			{
				return !Target.IsJunk;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public override void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin)
	{
		if (AdjustmentCommand != null)
		{
			((AttackCommand)AdjustmentCommand).GetWorldDestinations(dests, origin);
			return;
		}
		GetVisualDestination(Ship.WorldCenter, out var loc, out var rot);
		dests.Add((loc, rot, PlayerTimeGiven, GetCommandColor()));
	}

	/// <summary>
	/// Calculates and sets the best attack rotation given the current target and range.
	/// </summary>
	/// <param name="anglesToCheck">The number of different angles to check when choosing the best attack rotation.</param>
	/// <param name="firepowerThresholdFactor">If not null, the current rotation will be used unless a different rotation exceeds the current rotation's firepower by the specified factor.</param>
	/// <returns>The estimated firepower of the best rotation.</returns>
	public float SetBestAttackRotation(bool useIdealRange, bool onlyWithResources, int anglesToCheck = 4, float? firepowerThresholdFactor = null)
	{
		using TempReversibleDictionary<Weapon, Part> selfTargetMap = TempReversibleDictionary<Weapon, Part>.Alloc();
		using TempDictionary<Weapon, float> aiFirepowerRatingCache = TempDictionary<Weapon, float>.Alloc();
		return SetBestAttackRotation(useIdealRange, onlyWithResources, selfTargetMap, aiFirepowerRatingCache, anglesToCheck, firepowerThresholdFactor);
	}

	/// <summary>
	/// Calculates and sets the best attack rotation given the current target and range.
	/// </summary>
	/// <param name="anglesToCheck">The number of different angles to check when choosing the best attack rotation.</param>
	/// <param name="firepowerThresholdFactor">If not null, the current rotation will be used unless a different rotation exceeds the current rotation's firepower by the specified factor.</param>
	/// <returns>The estimated firepower of the best rotation.</returns>
	public float SetBestAttackRotation(bool useIdealRange, bool onlyWithResources, ReversibleDictionary<Weapon, Part> selfTargetMap, Dictionary<Weapon, float> aiFirepowerRatingCache, int anglesToCheck = 4, float? firepowerThresholdFactor = null)
	{
		bool stopFastParallel = false;
		if (!FastParallel.IsRunning)
		{
			FastParallel.Start();
			stopFastParallel = true;
		}
		Direction? bestRot = null;
		float bestFirepower = 0f;
		int bestIndex = int.MaxValue;
		FastParallel.For(0, anglesToCheck, (int from, int to, object? _) =>
		{
			for (int i = from; i < to; i++)
			{
				Direction direction = (Rotation ?? Ship.FlightDirection) + (float)Math.PI * 2f * (float)i / (float)anglesToCheck;
				float num = EstimateFirepowerInDirection(direction, useIdealRange, onlyWithResources, selfTargetMap, aiFirepowerRatingCache);
				if (i == 0 && firepowerThresholdFactor.HasValue)
				{
					num *= firepowerThresholdFactor.Value;
				}
				num -= (float)direction.AngularDistanceTo(Ship.FlightDirection);
				lock (this)
				{
					if (num > bestFirepower || (num.Equals(bestFirepower) && i < bestIndex))
					{
						bestRot = direction;
						bestFirepower = num;
						bestIndex = i;
					}
				}
			}
		}, null, copyStackData: false, null, "SetBestAttackRotation");
		if (bestRot.HasValue)
		{
			Rotation = bestRot;
		}
		else
		{
			Rotation = Ship.FlightDirection;
		}
		if (stopFastParallel)
		{
			FastParallel.Stop();
		}
		return bestFirepower;
	}

	/// <summary>
	/// Calculates and sets the best attack radius and rotation given the current target and attack rotation.
	/// </summary>
	/// <param name="anglesToCheck">The number of different angles to check when choosing the best attack rotation.</param>
	/// <param name="firepowerThresholdFactor">If not null, the current rotation will be used unless a different rotation exceeds the current rotation's firepower by the specified factor.</param>
	/// <param name="checkRandomRadius">If true, only a single randomly-selected radius will be checked and compared to the current radius.</param>
	/// <returns>The estimated firepower of the best attack radius and rotation.</returns>
	public float SetBestAttackRadiusAndRotation(bool useIdealRange, bool onlyWithResources, int anglesToCheck = 4, float? firepowerThresholdFactor = null, bool checkRandomRadius = false)
	{
		bool stopFastParallel = false;
		if (!FastParallel.IsRunning)
		{
			FastParallel.Start();
			stopFastParallel = true;
		}
		float rangeLow = Ship.DetWorldCenter.DistanceTo(Target.DetWorldCenter) - Ship.Parts.GetDetWorldConvexHullSeparation(Target.Parts);
		float rangeHigh = Mathx.Min(Ship.Parts.BoundingRadius + GetMaxWeaponRange(useIdealRange), Ship.Sensors.SightRadius);
		rangeHigh = Mathx.Max(rangeLow, rangeHigh);
		Direction? originalFollowRot = Rotation;
		Direction? bestRot = null;
		float bestRadius = 100f;
		float bestFirepower = 0f;
		using TempReversibleDictionary<Weapon, Part> selfTargetMap = TempReversibleDictionary<Weapon, Part>.Alloc();
		using TempDictionary<Weapon, float> aiFirepowerRatingCache = TempDictionary<Weapon, float>.Alloc();
		Ship.Weapons.GetSelfTargetMap(selfTargetMap, confirmed: true);
		if (checkRandomRadius)
		{
			bestRadius = Mathx.Clamp(FollowRadius ?? Ship.DetWorldCenter.DistanceTo(Target.DetWorldCenter), rangeLow, rangeHigh);
			bestFirepower = SetBestAttackRotation(useIdealRange, onlyWithResources, selfTargetMap, aiFirepowerRatingCache, anglesToCheck, firepowerThresholdFactor);
			bestRot = Rotation;
			float range = Ship.Rand.Single(rangeLow, rangeHigh);
			rangeLow = range;
			rangeHigh = range;
		}
		for (float radius = rangeLow; radius <= rangeHigh; radius += 10f)
		{
			FollowRadius = radius;
			Rotation = originalFollowRot;
			float firepower = SetBestAttackRotation(!radius.Equals(rangeLow) & useIdealRange, onlyWithResources, selfTargetMap, aiFirepowerRatingCache, anglesToCheck, firepowerThresholdFactor);
			if (firepower > bestFirepower || (firepower > 0f && firepower.Equals(bestFirepower) && radius > bestRadius))
			{
				bestRot = Rotation.Value;
				bestRadius = radius;
				bestFirepower = firepower;
			}
		}
		FollowRadius = bestRadius;
		if (bestRot.HasValue)
		{
			Rotation = bestRot;
		}
		else
		{
			Rotation = Ship.FlightDirection;
		}
		if (stopFastParallel)
		{
			FastParallel.Stop();
		}
		return bestFirepower;
	}

	/// <summary>
	/// Called by the CommandManager when this command is added to the ship's command queue.
	/// The command may not yet be confirmed, so this method should not affect the game simulation.
	/// </summary>
	protected override void Enqueued()
	{
		s_lastAttackCommands.AddOrUpdate(Ship, new AttackCommandDefaultInfo(EdgeToEdgeFollowRadius, Rotation, UseWorldRelativeFollowAngle ? ((Direction?)null) : FollowAngle));
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new AttackCommand(Ship, newID, Target, CollisionAvoidanceFlags, isTentative: false, isConfirmed: false)
		{
			FollowRadius = FollowRadius,
			FollowAngle = FollowAngle,
			UseWorldRelativeFollowAngle = UseWorldRelativeFollowAngle,
			Rotation = Rotation,
			RotationMode = RotationMode,
			RotationTarget = RotationTarget,
			CollisionAvoidanceFlags = CollisionAvoidanceFlags,
			WaitForCrew = WaitForCrew
		};
	}

	/// <summary>
	/// Draws the underlay for this command.
	/// </summary>
	protected override void DrawUnderlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
		base.DrawUnderlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending);
		if (isPending && AdjustingSince.HasValue)
		{
			GetVisualDestination(origin, out var destLoc, out var destRot);
			Circle localTargetCircle = new Circle((Target.WorldCenter - destLoc).RotateAroundOrigin(0f - (float)destRot) / Ship.WorldUniformScale + Ship.LocalCenter, TargetRadius / Ship.WorldUniformScale);
			DrawWeaponCoverage(destLoc, destRot, showWeapons: true, showShields: true, localTargetCircle);
		}
	}

	/// <summary>
	/// Returns the estimated firepower of the commanded ship that can be brought to bare in the specified direction.
	/// </summary>
	private float EstimateFirepowerInDirection(Direction rot, bool useIdealRange, bool onlyWithResources, ReversibleDictionary<Weapon, Part> selfTargetMap, Dictionary<Weapon, float> aiFirepowerRatingCache)
	{
		float followRadius = FollowRadius ?? Ship.DetWorldCenter.DistanceTo(Target.DetWorldCenter);
		Vector2 testPoint = Ship.LocalCenter + Vector2.FromAngle(rot) * (followRadius + TargetRadius) / Ship.WorldUniformScale;
		return EstimateFirepowerTowards(testPoint, useIdealRange, onlyWithResources, selfTargetMap, aiFirepowerRatingCache);
	}

	/// <summary>
	/// Returns the estimated firepower of the commanded ship that can be brought to bear on the specified target.
	/// </summary>
	private float EstimateFirepowerTowards(Vector2 testPoint, bool useIdealRange, bool onlyWithResources, ReversibleDictionary<Weapon, Part> selfTargetMap, Dictionary<Weapon, float> aiFirepowerRatingCache)
	{
		float? radiusForIdealRange = (useIdealRange ? new float?(Target.WorldBoundingRadius) : ((float?)null));
		float[] firepowers;
		using (TempArray<float>.AllocMin(Ship.Weapons.OperationalWeapons.Count, out firepowers))
		{
			FastParallel.For(0, Ship.Weapons.OperationalWeapons.Count, (int from, int to, object? _) =>
			{
				for (int i = from; i < to; i++)
				{
					Weapon weapon = Ship.Weapons.OperationalWeapons[i];
					if (weapon.ShouldEstimateFirepower && (!onlyWithResources || weapon.HasResources(useAnticipated: true)) && weapon.IsInCoverage(testPoint, WeaponCoverageMode.Confirmed, checkLOS: true, radiusForIdealRange))
					{
						firepowers[i] = weapon.GetAIFirepowerRating(selfTargetMap, aiFirepowerRatingCache);
					}
				}
			}, null, copyStackData: false, null, "EstimateFirepowerTowards");
			float total = 0f;
			float[] array = firepowers;
			foreach (float firepower in array)
			{
				total += firepower;
			}
			return total;
		}
	}

	/// <summary>
	/// Returns the maximum range of any weapon on the ship.
	/// </summary>
	private float GetMaxWeaponRange(bool useIdealRange)
	{
		float targetRadius = Target.WorldBoundingRadius;
		float max = float.MinValue;
		foreach (Weapon weapon in Ship.Weapons)
		{
			if (weapon.ShouldEstimateFirepower)
			{
				float range = weapon.GetEffectiveRange(WeaponCoverageMode.Confirmed, allowStretchedRange: false, useIdealRange ? new float?(targetRadius) : ((float?)null));
				max = Mathx.Max(max, range);
			}
		}
		if (max < 0f)
		{
			return 100f;
		}
		return max;
	}

	/// <summary>
	/// Returns the intended rotation of the target ship.
	/// </summary>
	protected override Direction GetTargetIntendedRotation()
	{
		return Target.DetRotation;
	}

	/// <summary>
	/// Returns the intended interpolated rotation of the target ship.
	/// </summary>
	protected override Direction GetTargetIntendedVisualRotation()
	{
		return Target.Rotation;
	}

	/// <summary>
	/// Called while the player is hold-click-adjusting the command.
	/// </summary>
	protected override void OnHoldClickAdjusting(bool isTentative)
	{
		if (!isTentative || RotationTarget != null || Ship.Metadata.DefaultAttackRotation.Displayed.HasValue)
		{
			return;
		}
		using TempReversibleDictionary<Weapon, Part> selfTargetMap = TempReversibleDictionary<Weapon, Part>.Alloc();
		using TempDictionary<Weapon, float> aiFirepowerRatingCache = TempDictionary<Weapon, float>.Alloc();
		Ship.Weapons.GetSelfTargetMap(selfTargetMap, confirmed: true);
		SetBestAttackRotation(useIdealRange: false, onlyWithResources: false, selfTargetMap, aiFirepowerRatingCache);
	}

	/// <summary>
	/// Returns the base color to use for this command.
	/// </summary>
	protected override Color GetCommandColor()
	{
		return Settings.GetCurrentEnemyColor();
	}

	/// <summary>
	/// Returns whether this command should prefer to use a world-relative follow angle.
	/// </summary>
	protected override bool PreferWorldRelativeFollowAngle()
	{
		if ((bool)Inputs.Game.WorldRelativeFollowAngle == Settings.PreferWorldRelativeAttackAngle)
		{
			return !HasTarget;
		}
		return true;
	}

	/// <summary>
	/// Adds the widgets specific to this MoveCommand.
	/// </summary>
	protected override void AddWidgets()
	{
		base.AddWidgets();
		AddWidget(new FocusWidget(Rules.FocusWidget, this));
	}

	/// <summary>
	/// Returns whether the commanded ship should enter strafing mode when inside the desired radius,
	/// regardless of actual distance to the desired position.
	/// </summary>
	protected override bool ShouldUseRadiusStrafeMode()
	{
		return true;
	}

	/// <summary>
	/// Returns whether the commanded ship should "orbit" around its target or head straight to it.
	/// </summary>
	protected override bool ShouldUseOrbitMode()
	{
		return true;
	}
}
