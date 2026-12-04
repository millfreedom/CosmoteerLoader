using System;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// The base class for commands that follow ships.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class BaseFollowCommand : Command, ICrewWaitableCommand
{
	/// <summary>
	/// An adjustment widget that allows the player to move the location of a BaseFollowCommand.
	/// </summary>
	private class MoverWidget : DraggableCommandWidget
	{
		private readonly BaseFollowCommand _command;

		private Vector2 _worldMouseLocOffset;

		/// <summary>
		/// Creates a new MoverWidget.
		/// </summary>
		public MoverWidget(CommandWidgetRules rules, BaseFollowCommand command)
			: base(rules, command)
		{
			if (command == null)
			{
				throw new ArgumentNullException("command");
			}
			_command = command;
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
			BaseFollowCommand command = ((BaseFollowCommand)_command.AdjustmentCommand) ?? _command;
			command.GetVisualDestination(origin, out var loc, out var _);
			return loc;
		}

		/// <summary>
		/// Returns the world-relative rotation of this command widget.
		/// </summary>
		protected override Direction GetWorldRotation(Vector2 origin)
		{
			BaseFollowCommand command = ((BaseFollowCommand)_command.AdjustmentCommand) ?? _command;
			command.GetVisualDestination(origin, out var loc, out var _);
			return loc.DirectionTo(command.Target.WorldCenter);
		}

		/// <summary>
		/// Called when the player starts dragging this widget.
		/// </summary>
		protected override void OnStartDragging(Vector2 origin, Vector2 worldMouseLoc)
		{
			_worldMouseLocOffset = worldMouseLoc - GetWorldLocation(origin);
		}

		/// <summary>
		/// Called when the player is dragging this widget.
		/// </summary>
		protected override void OnDragging(Vector2 origin, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
		{
			BaseFollowCommand cmd = (BaseFollowCommand)_command.AdjustmentCommand;
			if (!cmd.FollowAngle.HasValue)
			{
				cmd.UseWorldRelativeFollowAngle = cmd.PreferWorldRelativeFollowAngle();
			}
			Vector2 worldLoc = curWorldMouseLoc - _worldMouseLocOffset;
			Vector2 targetCenter = cmd.Target.WorldCenter;
			cmd.FollowRadius = worldLoc.DistanceTo(in targetCenter);
			if ((float)targetCenter.DirectionTo(in worldLoc).AngularDistanceTo(targetCenter.DirectionTo(cmd.Ship.WorldCenter)) >= (float)cmd.Rules.RightClickSetsAngleThreshold / cmd.FollowRadius * _command.Sim.Camera.UniformScale)
			{
				if (cmd.PreferWorldRelativeFollowAngle())
				{
					cmd.FollowAngle = targetCenter.DirectionTo(in worldLoc);
					cmd.UseWorldRelativeFollowAngle = true;
					return;
				}
				if (cmd.Target.IsWithinSightOfLocalPlayer)
				{
					cmd.FollowAngle = targetCenter.DirectionTo(in worldLoc) - (Angle)cmd.Target.WorldRotation;
				}
				else
				{
					cmd.FollowAngle = targetCenter.DirectionTo(in worldLoc) - (Angle)cmd.Target.WorldCenter.DirectionTo(cmd.Ship.WorldCenter) + (Angle)cmd.Target.FlightDirection;
				}
				cmd.UseWorldRelativeFollowAngle = false;
			}
			else
			{
				cmd.FollowAngle = null;
			}
		}
	}

	/// <summary>
	/// An adjustment widget that allows the player to rotate the orientation of a BaseFollowCommand.
	/// </summary>
	private class RotatorWidget : DraggableCommandWidget
	{
		private readonly BaseFollowCommand _command;

		/// <summary>
		/// Creates a new RotatorWidget.
		/// </summary>
		public RotatorWidget(CommandWidgetRules rules, BaseFollowCommand command)
			: base(rules, command)
		{
			if (command == null)
			{
				throw new ArgumentNullException("command");
			}
			_command = command;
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
			BaseFollowCommand command = ((BaseFollowCommand)_command.AdjustmentCommand) ?? _command;
			command.GetVisualDestination(origin, out var center, out var _);
			float radius = command.Ship.GetWorldBoundingRadius(1f);
			return center + new Vector2(radius, 0f).RotateAroundOrigin(GetWorldRotation(origin));
		}

		/// <summary>
		/// Returns the world-relative rotation of this command widget.
		/// </summary>
		protected override Direction GetWorldRotation(Vector2 origin)
		{
			BaseFollowCommand command = ((BaseFollowCommand)_command.AdjustmentCommand) ?? _command;
			command.GetVisualDestination(origin, out var _, out var rot);
			return rot + (Angle)command.Ship.FlightDirection;
		}

		/// <summary>
		/// Called when the player is dragging this widget.
		/// </summary>
		protected override void OnDragging(Vector2 origin, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
		{
			_command.GetVisualDestination(origin, out var commandCenter, out var commandRot);
			Direction dirToStartLoc = commandCenter.DirectionTo(in startWorldMouseLoc);
			Direction dirToCurLoc = commandCenter.DirectionTo(in curWorldMouseLoc);
			Direction newRot = commandRot + dirToStartLoc.AngleTo(dirToCurLoc);
			BaseFollowCommand cmd = (BaseFollowCommand)_command.AdjustmentCommand;
			cmd.SetWorldVisualRotation(_command.GetWorldVisualFollowAngle(), commandCenter, newRot);
		}
	}

	/// <summary>
	/// An adjustment widget that allows the player to delete a MoveCommand.
	/// </summary>
	private class DeleterWidget : ClickableCommandWidget
	{
		private readonly BaseFollowCommand _command;

		/// <summary>
		/// Creates a new DeleterWidget.
		/// </summary>
		public DeleterWidget(CommandWidgetRules rules, BaseFollowCommand command)
			: base(rules, command)
		{
			if (command == null)
			{
				throw new ArgumentNullException("command");
			}
			_command = command;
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
			BaseFollowCommand command = ((BaseFollowCommand)_command.AdjustmentCommand) ?? _command;
			command.GetVisualDestination(origin, out var center, out var _);
			float radius = command.Ship.WorldBoundingRadius + 1f;
			return center + new Vector2(0f - radius, 0f - radius).RotateAroundOrigin(GetWorldRotation(origin));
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
			replacementCommand = null;
		}
	}

	[Serialize(Optional = true)]
	protected bool _adjustingPosition;

	protected bool _wasAdjustingPosition;

	[Serialize(Optional = true)]
	protected bool _adjustingRotation;

	private Vector2? _collisionAvoidanceAdjustedLoc;

	private bool _handlingInput;

	[Serialize(Alias = "Target")]
	private Ship? _target;

	private PathfindCache _pathfindCache;

	/// <summary>
	/// Gets or sets the target ship to follow.
	/// </summary>
	public Ship Target
	{
		get
		{
			return _target ?? throw new InvalidOperationException("This command does not have a target.");
		}
		protected set
		{
			_target = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets whether this command currently has a target that exists within the same simulation.
	/// </summary>
	[MemberNotNullWhen(true, "_target")]
	public bool HasTarget
	{
		[MemberNotNullWhen(true, "_target")]
		get
		{
			if (_target != null)
			{
				return _target.ExistsInSim(Sim, falseIfNoParts: true, allowNullSim: true);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the radius of the target's circle, or 0 if the radius is currently unknown.
	/// </summary>
	public float TargetRadius => Target.WorldBoundingRadius;

	/// <summary>
	/// Gets or sets the distance from which the commanded ship will attempt to stay from the target ship.
	/// The distance is measured from the ships' centers but will update as the radii of the ships change.
	/// </summary>
	public float? FollowRadius
	{
		get
		{
			return EdgeToEdgeFollowRadius + Ship.WorldBoundingRadius + TargetRadius;
		}
		set
		{
			if (value.HasValue)
			{
				float followRadius = value.GetValueOrDefault();
				float max = Mathx.Max(Ship.WorldBoundingRadius, TargetRadius) * Rules.MaxFollowRadiusFactor;
				followRadius -= Ship.WorldBoundingRadius + TargetRadius;
				EdgeToEdgeFollowRadius = Mathx.Min(followRadius, max);
			}
			else
			{
				EdgeToEdgeFollowRadius = null;
			}
		}
	}

	/// <summary>
	/// Gets or sets the distance from which the commanded ship will attempt to stay from the target ship,
	/// measured as the distance between their bounding circles.
	/// </summary>
	[Serialize(Optional = true)]
	public float? EdgeToEdgeFollowRadius { get; set; }

	/// <summary>
	/// Gets the angle from which the target ship will be followed, or null if the angle doesn't matter.
	/// The coordinate system of this angle depends on the UseWorldRelativeFollowAngle property.
	/// </summary>
	[Serialize(Optional = true)]
	public Direction? FollowAngle { get; set; }

	/// <summary>
	/// Gets or sets whether the FollowAngle is referring to a world-relative angle instead
	/// of a ship-relative angle.
	/// </summary>
	[Serialize(Optional = true)]
	public bool UseWorldRelativeFollowAngle { get; set; }

	/// <summary>
	/// Gets or sets the rotation relative to the direction to the target, or null if it doesn't matter.
	/// </summary>
	[Serialize(Optional = true)]
	public Direction? Rotation { get; set; }

	/// <summary>
	/// Gets or sets the frame of reference to use for a BaseFollowCommand's Rotation.
	/// </summary>
	[Serialize(Optional = true)]
	public FollowRotationMode RotationMode { get; set; } = FollowRotationMode.FollowAngleRelative;

	/// <summary>
	/// Gets or sets the target to use for calculating desired rotation, or null to use the Target.
	/// </summary>
	[Serialize(Optional = true)]
	public ITarget? RotationTarget { get; set; }

	/// <summary>
	/// Gets or sets whether collision avoidance should be enabled.
	/// </summary>
	[Serialize(Optional = true)]
	public CollisionAvoidanceFlags CollisionAvoidanceFlags { get; set; }

	/// <summary>
	/// Gets or sets whether this command should wait for all off-ship crew to return before flying to the destination.
	/// </summary>
	[Serialize(Optional = true)]
	public bool WaitForCrew { get; set; }

	/// <summary>
	/// Gets the rules for this BaseFollowCommand.
	/// </summary>
	public override BaseFollowCommandRules Rules
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets whether ships targeted by this command should be "clicked through" into their individual parts.
	/// </summary>
	public bool AllowCommandContextClickThrough => App.Clock.Time > PlayerTimeGiven + Rules.CircleDuration;

	/// <summary>
	/// Gets the distance from this command to its destination.
	/// </summary>
	public virtual float DistToFinalDest => Ship.DetWorldCenter.DistanceTo(Target.DetWorldCenter);

	/// <summary>
	/// Creates a new BaseFollowCommand to follow the specified ship.
	/// </summary>
	protected BaseFollowCommand(Ship ship, CommandID id, Ship target, CollisionAvoidanceFlags collisionAvoidance, bool isTentative, bool waitForCrew = false)
		: base(ship, id, isTentative)
	{
		if (target == null)
		{
			throw new ArgumentNullException("target");
		}
		if (target == ship)
		{
			throw new InvalidOperationException("A ship can't target itself!");
		}
		Target = target;
		CollisionAvoidanceFlags = collisionAvoidance;
		WaitForCrew = waitForCrew;
		AddWidgets();
	}

	/// <summary>
	/// Creates a new BaseFollowCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected BaseFollowCommand(GenericSerialReader reader)
		: base(reader)
	{
		AddWidgets();
	}

	/// <summary>
	/// Generates the integrity hash for this Command.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_adjustingPosition.GetIntegrityHash(iHash);
		_adjustingRotation.GetIntegrityHash(iHash);
		Target.UniqueID.GetIntegrityHash(iHash);
		FollowAngle?.GetIntegrityHash(iHash);
		UseWorldRelativeFollowAngle.GetIntegrityHash(iHash);
		((int)RotationMode).GetIntegrityHash(iHash);
		if (EdgeToEdgeFollowRadius.HasValue)
		{
			EdgeToEdgeFollowRadius.Value.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		if (Rotation.HasValue)
		{
			Rotation.Value.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
		if (HasRotationTarget())
		{
			RotationTarget.DetWorldCenter.GetIntegrityHash(iHash);
		}
		else
		{
			0.GetIntegrityHash(iHash);
		}
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (base.IsValid() && HasTarget && Target.IsWithinRadarOfTeam(Ship.Metadata.Team))
		{
			float? edgeToEdgeFollowRadius = EdgeToEdgeFollowRadius;
			if (edgeToEdgeFollowRadius.HasValue)
			{
				float etefr = edgeToEdgeFollowRadius.GetValueOrDefault();
				return float.IsFinite(etefr);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns the command that should replace this command when it becomes invalid.
	/// </summary>
	public override Command? GetInvalidReplacementCommand()
	{
		if (Ship.Commands.CurConfirmedCommand == this && Ship.Commands.ConfirmedCount == 1 && _target != null && !Target.IsWithinSightOfTeam(Ship.Metadata.Team))
		{
			MoveCommand replacement = new MoveCommand(Ship, Ship.Commands.AllocGlobalCommandID(), GetDestination().Location, null, CollisionAvoidanceFlags, isTentative: false, forceDestinationRotation: false, WaitForCrew);
			replacement.RevertToCommand = RevertToCommand;
			replacement.MatchArrivalTimesOf.AddRange(MatchArrivalTimesOf);
			replacement.MatchArrivalTimesOfFormationFollowers = MatchArrivalTimesOfFormationFollowers;
			return replacement;
		}
		return null;
	}

	/// <summary>
	/// Returns the current destination of this command.
	/// </summary>
	public override (Vector2 Location, Direction? Rotation) GetDestination()
	{
		GetDestination(out var loc, out var rot);
		return (Location: loc, Rotation: rot);
	}

	/// <summary>
	/// Returns the current intended rotation of the commanded ship.
	/// </summary>
	public override Direction? GetCurrentIntendedRotation()
	{
		if (!Target.ExistsInSim(Sim))
		{
			return null;
		}
		if (_wasAdjustingPosition)
		{
			GetDestination(out var _, out var rot);
			return rot;
		}
		Vector2? collisionAvoidanceAdjustedLoc = _collisionAvoidanceAdjustedLoc;
		if (collisionAvoidanceAdjustedLoc.HasValue)
		{
			Vector2 adjustedLoc = collisionAvoidanceAdjustedLoc.GetValueOrDefault();
			return Ship.DetWorldCenter.DirectionTo(in adjustedLoc) - (Angle)Ship.FlightDirection;
		}
		GetDestination(out var loc2, out var _);
		return Ship.DetWorldCenter.DirectionTo(in loc2) - (Angle)Ship.FlightDirection;
	}

	/// <summary>
	/// Returns the origin to use when drawing the path to the next command in the queue.
	/// </summary>
	public override Vector2 GetNextCommandOrigin(Vector2 prevCommandOrigin)
	{
		if (AdjustmentCommand != null)
		{
			return AdjustmentCommand.GetNextCommandOrigin(prevCommandOrigin);
		}
		GetVisualDestination(prevCommandOrigin, out var loc, out var _);
		return loc;
	}

	/// <summary>
	/// Will be called when the player clicks-and-drags the command to adjust it.
	/// </summary>
	public override void HoldClickAdjust(Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2 originScreenMouseLoc)
	{
		if (!AdjustingSince.HasValue && (!(worldMouseLoc.DistanceSquaredTo(Target.WorldCenter) >= TargetRadius.Squared()) || !(screenMouseLoc.DistanceSquaredTo(in originScreenMouseLoc) >= (Rules.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared())))
		{
			return;
		}
		Vector2 targetCenter = Target.WorldCenter;
		FollowRadius = worldMouseLoc.DistanceTo(in targetCenter);
		if ((float)targetCenter.DirectionTo(in worldMouseLoc).AngularDistanceTo(targetCenter.DirectionTo(Ship.WorldCenter)) >= (float)Rules.RightClickSetsAngleThreshold / FollowRadius * Sim.Camera.UniformScale)
		{
			if (PreferWorldRelativeFollowAngle())
			{
				FollowAngle = targetCenter.DirectionTo(in worldMouseLoc);
				UseWorldRelativeFollowAngle = true;
			}
			else
			{
				if (Target.IsWithinSightOfLocalPlayer)
				{
					FollowAngle = targetCenter.DirectionTo(in worldMouseLoc) - (Angle)Target.WorldRotation;
				}
				else
				{
					FollowAngle = targetCenter.DirectionTo(in worldMouseLoc) - (Angle)Target.WorldCenter.DirectionTo(Ship.WorldCenter) + (Angle)Ship.FlightDirection;
				}
				UseWorldRelativeFollowAngle = false;
			}
		}
		else
		{
			FollowAngle = null;
		}
		OnHoldClickAdjusting(isTentative: true);
		Time? adjustingSince = AdjustingSince;
		Time valueOrDefault = adjustingSince.GetValueOrDefault();
		if (!adjustingSince.HasValue)
		{
			valueOrDefault = App.Clock.Time;
			Time? adjustingSince2 = valueOrDefault;
			AdjustingSince = adjustingSince2;
		}
	}

	/// <summary>
	/// Updates this command to point at the specified world-relative location.
	/// </summary>
	public void PointAtVisualLoc(Vector2 worldLoc)
	{
		GetVisualDestination(Ship.WorldCenter, out var shipLoc, out var _);
		Direction worldRot = shipLoc.DirectionTo(in worldLoc) - (Angle)Ship.FlightDirection;
		SetWorldVisualRotation(GetWorldVisualFollowAngle(), shipLoc, worldRot);
	}

	/// <summary>
	/// Called when the ship's Thruster activation levels should be set.
	/// </summary>
	public override void SetThrusterActivations(Time interval)
	{
		if (WaitForCrew)
		{
			if (HasWaitableCrew())
			{
				Ship.Thrusters.CalculateDesiredSRV(Vector3.Zero, interval, Rules.ThrusterSRFStrafeFactors);
				Ship.Thrusters.CommitActivationLevels(interval);
				return;
			}
			WaitForCrew = false;
		}
		Vector2 targetLoc = Target.DetWorldCenter;
		Vector2 shipLoc = Ship.DetWorldCenter;
		bool radiusStrafeMode = ShouldUseRadiusStrafeMode();
		bool inside = false;
		if (radiusStrafeMode)
		{
			float? followRadius = FollowRadius;
			if (followRadius.HasValue)
			{
				float followRadius2 = followRadius.GetValueOrDefault();
				float sqrDist = shipLoc.DistanceSquaredTo(in targetLoc);
				if (sqrDist < (followRadius2 * Ship.Rules.OrbitModeRadiusFactor + Ship.WorldBoundingRadius * Ship.Rules.TargetReachedDistanceSizeRatio * 2f).Squared())
				{
					_adjustingPosition = true;
					_adjustingRotation = true;
					inside = true;
				}
			}
		}
		bool orbiting = false;
		Vector2 destLoc;
		Direction? destRot;
		if (_adjustingPosition && FollowRadius.HasValue && ShouldUseOrbitMode())
		{
			GetDestinationOrbitHack(out destLoc, out destRot);
			orbiting = true;
		}
		else
		{
			GetDestination(out destLoc, out destRot);
			float? followRadius = FollowRadius;
			if (followRadius.HasValue)
			{
				float followRadius3 = followRadius.GetValueOrDefault();
				if (ShouldUseOrbitMode())
				{
					Segment? seg = new Circle(in targetLoc, followRadius3).FindIntersection(new Segment(in destLoc, in shipLoc));
					if (seg.HasValue)
					{
						Segment value = seg.Value;
						float sqrDist2 = shipLoc.DistanceSquaredTo(in value.Point1);
						value = seg.Value;
						float sqrDist3 = shipLoc.DistanceSquaredTo(in value.Point2);
						destLoc = ((sqrDist2 <= sqrDist3) ? seg.Value.Point1 : seg.Value.Point2);
						destRot = null;
					}
				}
			}
		}
		bool avoided = false;
		bool usingLookahead = false;
		Vector2 adjustedDestLoc = destLoc;
		if (_adjustingPosition && CollisionAvoidanceFlags != CollisionAvoidanceFlags.None)
		{
			Vector2 possibleNewDestLoc = shipLoc + (Vector2)Ship.Physics.Body.LinearVelocity * Rules.AvoidanceLookaheadTime;
			if (shipLoc.DistanceSquaredTo(in possibleNewDestLoc) > shipLoc.DistanceSquaredTo(in destLoc))
			{
				adjustedDestLoc = possibleNewDestLoc;
				usingLookahead = true;
			}
		}
		Vector2 overrideSRV = Vector2.Zero;
		float overrideFactor = 0f;
		if ((CollisionAvoidanceFlags & CollisionAvoidanceFlags.Nebulas) != 0)
		{
			using TempHashSet<Circle> avoidableNebulas = TempHashSet<Circle>.Alloc();
			avoided |= AdjustDesiredDestForNebulaPathfinding(ref adjustedDestLoc, out var success, ref _pathfindCache);
			avoidableNebulas.Clear();
			if (success)
			{
				GetAvoidableNebulasOnPath(adjustedDestLoc, avoidableNebulas);
			}
			avoided |= AdjustDesiredDestForAvoidance(ref adjustedDestLoc, ref destRot, ref overrideSRV, out overrideFactor, ref _adjustingPosition, CollisionAvoidanceFlags, _adjustingRotation, isExplicitLoc: false, avoidableNebulas, Target);
		}
		else if (CollisionAvoidanceFlags != CollisionAvoidanceFlags.None)
		{
			avoided = AdjustDesiredDestForAvoidance(ref adjustedDestLoc, ref destRot, ref overrideSRV, out overrideFactor, ref _adjustingPosition, CollisionAvoidanceFlags, _adjustingRotation, isExplicitLoc: false, null, Target);
		}
		if (!avoided)
		{
			adjustedDestLoc = destLoc;
		}
		Vector2 extraSRV = Vector2.Zero;
		if ((!avoided | usingLookahead) && FollowRadius.HasValue)
		{
			Vector2 targetVel = ((FollowAngle.HasValue && !UseWorldRelativeFollowAngle) ? ((Vector2)Target.Physics.Body.GetLinearVelocityFromWorldPoint(destLoc)) : ((Vector2)Target.Physics.Body.LinearVelocity));
			if (avoided & usingLookahead)
			{
				targetVel = (adjustedDestLoc - shipLoc).Normalize() * targetVel.Length;
				adjustedDestLoc = shipLoc;
			}
			extraSRV += targetVel.RotateAroundOrigin(0f - (float)Ship.DetRotation) * Rules.MatchVelocityFactor;
		}
		Vector2? newCollisionAvoidanceAdjustedLoc = (avoided ? new Vector2?(adjustedDestLoc) : ((Vector2?)null));
		Vector2? vector = newCollisionAvoidanceAdjustedLoc;
		Vector2? collisionAvoidanceAdjustedLoc = _collisionAvoidanceAdjustedLoc;
		if (vector.HasValue != collisionAvoidanceAdjustedLoc.HasValue || (vector.HasValue && vector.GetValueOrDefault() != collisionAvoidanceAdjustedLoc.GetValueOrDefault()))
		{
			_UpdateCollisionAvoidanceAdjustedLoc(newCollisionAvoidanceAdjustedLoc);
		}
		SetThrusterActivations(interval, destLoc, adjustedDestLoc, destRot, ref _adjustingPosition, ref _adjustingRotation, overrideSRV, overrideFactor, extraSRV, allowOvershoot: false, orbiting);
		if (inside)
		{
			_adjustingPosition = true;
			_adjustingRotation = true;
		}
		void _UpdateCollisionAvoidanceAdjustedLoc(Vector2? newLoc)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				_collisionAvoidanceAdjustedLoc = newLoc;
			});
		}
	}

	/// <summary>
	/// Returns whether this command already satisfies the specified command context and thus a new command should not be issued.
	/// </summary>
	public override bool AlreadySatisfiesContext(CommandContext context)
	{
		if (context is CommandContext.ShipContext sc)
		{
			return sc.Ship == Target;
		}
		return false;
	}

	/// <summary>
	/// Returns whether an icon and distance should be shown on the ship card and, if true, outputs the desired icon and distance.
	/// </summary>
	public override bool TryGetIconInfo(out ISprite icon, out float value, out IconValueMode mode)
	{
		icon = Rules.DistIcon;
		GetVisualDestination(Ship.WorldCenter, out var dest, out var _);
		value = Ship.WorldCenter.DistanceTo(in dest);
		mode = IconValueMode.Distance;
		return true;
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		base.EnqueuedConfirmed();
		if (RotationTarget != null && SerialState.CurrentOperation == null && !HasRotationTarget())
		{
			RotationTarget = null;
		}
	}

	/// <summary>
	/// Adds the widgets specific to this MoveCommand.
	/// </summary>
	protected virtual void AddWidgets()
	{
		AddWidget(new MoverWidget(Rules.MoverWidget, this));
		AddWidget(new RotatorWidget(Rules.RotatorWidget, this));
		AddWidget(new DeleterWidget(Rules.DeleterWidget, this));
	}

	/// <summary>
	/// Updates this command according to the current state of the game.
	/// </summary>
	protected override void UpdateImpl(ref Command replacementCommand)
	{
		base.UpdateImpl(ref replacementCommand);
		_wasAdjustingPosition = _adjustingPosition;
		if (RotationTarget != null && !HasRotationTarget())
		{
			RotationTarget = null;
			SetWorldRotation(GetWorldFollowAngle(), Ship.DetRotation);
		}
	}

	/// <summary>
	/// Draws the underlay for this command.
	/// </summary>
	protected override void DrawUnderlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
		GetVisualDestination(origin, out var destLoc, out var destRot);
		Time timeSinceGiven = App.Clock.Time - PlayerTimeGiven;
		float dist = origin.DistanceTo(in destLoc);
		Angle angDist = Ship.Rotation.AngularDistanceTo(destRot);
		float distFade = Mathx.InverseLerp(Rules.FadeMinDistance, Rules.FadeMaxDistance, dist);
		float angFade = Mathx.InverseLerp(Rules.FadeMinAngle, Rules.FadeMaxAngle, angDist);
		float fade = Mathx.Max(distFade, angFade);
		Color cmdColor = GetCommandColor();
		Color color = cmdColor;
		Rules.TargetPathLine?.Draw(destLoc, Target.WorldCenter, color, Mathx.Max(Mathx.Pow(cameraScale, Rules.TargetPathLineCamScaleExponent), cameraScale * Rules.MinTargetPathLineSize));
		color.A *= fade;
		Rules.MovePathLine.Draw(origin, destLoc, color, Mathx.Max(Mathx.Pow(cameraScale, Rules.MovePathLineCamScaleExponent), cameraScale * Rules.MinMovePathLineSize));
		if (!UseWorldRelativeFollowAngle && FollowAngle.HasValue)
		{
			float radius = destLoc.DistanceTo(Target.WorldCenter);
			Direction baseRot = ((!Target.IsWithinSightOfLocalPlayer) ? Target.WorldCenter.DirectionTo(Ship.WorldCenter) : (Target.Rotation + (float)Target.FlightDirection));
			Arc arc = new Arc(baseRot, baseRot.AngleTo(GetWorldVisualFollowAngle())).Regularize();
			if (Rules.RadiusAngleLines != null)
			{
				Vector2 p1 = Target.WorldCenter;
				Vector2 p2 = p1 + Vector2.FromAngle(arc.NearEdge) * radius;
				Vector2 p3 = p1 + Vector2.FromAngle(arc.FarEdge) * radius;
				Rules.RadiusAngleLines.Draw(p1, p2, cmdColor, cameraScale);
				Rules.RadiusAngleLines.Draw(p1, p3, cmdColor, cameraScale);
			}
			if (Rules.RadiusAngleCircle != null)
			{
				Rules.RadiusAngleCircle.Draw(Target.WorldCenter, radius, cameraScale, cmdColor, arc);
			}
		}
		DrawExtraUnderlays(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending, destLoc, destRot);
		float halfBlinkInterval = Rules.BlinkInterval / 2f;
		Color ghostColor = cmdColor * Color.Lerp(in Rules.GhostColorFactor, in Rules.GhostBlinkColorFactor, Mathx.Blink(timeSinceGiven, halfBlinkInterval, halfBlinkInterval, Rules.BlinkCount));
		ghostColor.A *= fade;
		Ship.Renderer.DrawShipGhost(destLoc, destRot, ghostColor);
		if (HasRotationTarget())
		{
			Rules.RotationTargetLine.Draw(destLoc, RotationTarget.WorldCenter, Settings.GetCurrentPlayerColor(), cameraScale);
		}
		if (timeSinceGiven >= 0f && Target.IsWithinSightOfLocalPlayer && Sim.Overlays.FollowCirclesRendered.Add(Target))
		{
			float t = Mathx.InverseLerp(0f, Rules.CircleDuration, timeSinceGiven);
			Color color2 = cmdColor;
			color2.A *= t;
			float sizeFactor = Mathx.Lerp(Rules.CircleShrinkFromFactor, 1f, t);
			float radius2 = (TargetRadius + Rules.CircleAddedRadius * Target.UniformScale) * sizeFactor;
			Rules.Circle.Draw(Target.WorldCenter, radius2, cameraScale, color2);
		}
	}

	/// <summary>
	/// Draws any extra underlays required by this command.
	/// </summary>
	protected virtual void DrawExtraUnderlays(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending, Vector2 destLoc, Direction destRot)
	{
	}

	/// <summary>
	/// Allows this command to handle extra user input after it has been issued.
	/// </summary>
	protected override void InputImpl(Vector2 origin, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2? originScreenMouseLoc, float cameraScale, float pixelToWorldScale, bool appendMode, ref Command? replacementCommand)
	{
		if (Ship.Commands.CurDisplayedCommand != this)
		{
			return;
		}
		if (Inputs.Game.Command.WasPressed && !Inputs.View.FocusCursorMode && !Inputs.Game.SelectParts)
		{
			_handlingInput = (Game.Gui.UICommandContext is CommandContext.ShipContext cc && cc.Ship == Target) || Sim.PlayerInput.GetShipUnderCursor() == Target;
		}
		else if (_handlingInput && (bool)Inputs.Game.Command)
		{
			Vector2 vecFromCenter = worldMouseLoc - Target.WorldCenter;
			if (AdjustmentCommand == null && vecFromCenter.LengthSquared > TargetRadius.Squared() && screenMouseLoc.DistanceSquaredTo(originScreenMouseLoc.Value) >= (Rules.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared())
			{
				AdjustmentCommand = Clone(Ship.Commands.AllocLocalCommandID());
			}
			if (AdjustmentCommand == null)
			{
				return;
			}
			BaseFollowCommand cmd = (BaseFollowCommand)AdjustmentCommand;
			cmd.FollowRadius = vecFromCenter.Length;
			if ((float)Target.WorldCenter.DirectionTo(in worldMouseLoc).AngularDistanceTo(Target.WorldCenter.DirectionTo(Ship.WorldCenter)) >= (float)Rules.RightClickSetsAngleThreshold / cmd.FollowRadius * Sim.Camera.UniformScale)
			{
				if (PreferWorldRelativeFollowAngle())
				{
					cmd.FollowAngle = vecFromCenter.Direction;
					cmd.UseWorldRelativeFollowAngle = true;
				}
				else
				{
					if (Target.IsWithinSightOfLocalPlayer)
					{
						cmd.FollowAngle = Target.WorldCenter.DirectionTo(in worldMouseLoc) - (Angle)Target.WorldRotation;
					}
					else
					{
						cmd.FollowAngle = Target.WorldCenter.DirectionTo(in worldMouseLoc) - (Angle)Target.WorldCenter.DirectionTo(Ship.WorldCenter) + (Angle)Ship.FlightDirection;
					}
					cmd.UseWorldRelativeFollowAngle = false;
				}
			}
			else
			{
				cmd.FollowAngle = null;
			}
			cmd.OnHoldClickAdjusting(isTentative: false);
			BaseFollowCommand baseFollowCommand = cmd;
			Time? adjustingSince = baseFollowCommand.AdjustingSince;
			Time valueOrDefault = adjustingSince.GetValueOrDefault();
			if (!adjustingSince.HasValue)
			{
				valueOrDefault = App.Clock.Time;
				Time? adjustingSince2 = valueOrDefault;
				baseFollowCommand.AdjustingSince = adjustingSince2;
			}
		}
		else if (_handlingInput && Inputs.Game.Command.WasReleased)
		{
			if (AdjustmentCommand != null)
			{
				replacementCommand = AdjustmentCommand;
				AdjustmentCommand = null;
			}
			else
			{
				OnRightClickedOnSelf(appendMode);
			}
		}
		else
		{
			AdjustmentCommand = null;
			_handlingInput = false;
		}
	}

	/// <summary>
	/// Outputs the commanded ship's destination given the location of the target ship and the follow radius and follow angle.
	/// </summary>
	protected void GetDestination(out Vector2 loc, out Direction? rot, Vector2? overrideTargetLoc = null, Direction? overrideTargetRot = null)
	{
		Vector2 targetLoc = overrideTargetLoc ?? Target.DetWorldCenter;
		Direction followAngle = GetWorldFollowAngle(overrideTargetRot);
		float? followRadius = FollowRadius;
		if (followRadius.HasValue)
		{
			float followRadius2 = followRadius.GetValueOrDefault();
			loc = targetLoc + Vector2.FromAngle(followAngle) * followRadius2;
		}
		else
		{
			loc = Ship.DetWorldCenter;
		}
		rot = GetWorldRotation(followAngle, loc, overrideTargetRot);
	}

	/// <summary>
	/// Outputs the commanded ship's interpolated non-deterministic destination in visual space.
	/// </summary>
	protected void GetVisualDestination(Vector2 fromShipCenter, out Vector2 loc, out Direction rot, Vector2? overrideTargetLoc = null, Direction? overrideTargetRot = null)
	{
		Vector2 targetLoc = overrideTargetLoc ?? Target.WorldCenter;
		Direction followAngle = GetWorldVisualFollowAngle(overrideTargetRot);
		float? followRadius = FollowRadius;
		if (followRadius.HasValue)
		{
			float followRadius2 = followRadius.GetValueOrDefault();
			loc = targetLoc + Vector2.FromAngle(followAngle) * followRadius2;
		}
		else
		{
			loc = Ship.WorldCenter;
		}
		rot = GetWorldVisualRotation(followAngle, loc, overrideTargetRot) ?? (_adjustingPosition ? Ship.Rotation : (fromShipCenter.DirectionTo(in loc) - (Angle)Ship.FlightDirection));
	}

	/// <summary>
	/// Returns the current follow angle, which will be computed from the ship's direction to the target if FollowAngle is null.
	/// </summary>
	protected Direction GetWorldFollowAngle(Direction? overrideTargetRotation = null)
	{
		if (FollowAngle.HasValue && (UseWorldRelativeFollowAngle || Target.ExistsInSim(Sim)))
		{
			if (UseWorldRelativeFollowAngle)
			{
				return FollowAngle.Value;
			}
			return FollowAngle.Value + (float)(overrideTargetRotation ?? GetTargetIntendedRotation());
		}
		return Target.DetWorldCenter.DirectionTo(Ship.DetWorldCenter);
	}

	/// <summary>
	/// Returns the current interpolated follow angle, which will be computed from the ship's direction to the target if FollowAngle is null.
	/// </summary>
	protected Direction GetWorldVisualFollowAngle(Direction? overrideTargetRotation = null)
	{
		if (FollowAngle.HasValue && (UseWorldRelativeFollowAngle || Target.ExistsInSim(Sim)))
		{
			if (UseWorldRelativeFollowAngle)
			{
				return FollowAngle.Value;
			}
			if (!Target.IsWithinSightOfLocalPlayer)
			{
				return FollowAngle.Value + (((float?)overrideTargetRotation) ?? ((float)(Angle)Target.WorldCenter.DirectionTo(Ship.WorldCenter) - (float)(Angle)Target.FlightDirection));
			}
			return FollowAngle.Value + (float)(overrideTargetRotation ?? GetTargetIntendedVisualRotation());
		}
		return Target.WorldCenter.DirectionTo(Ship.WorldCenter);
	}

	/// <summary>
	/// Returns the desired world rotation of this command, taking into account its target and any rotation target it has.
	/// </summary>
	private Direction? GetWorldRotation(Direction worldFollowAngle, Vector2 worldDest, Direction? overrideTargetRot = null)
	{
		if (!Rotation.HasValue)
		{
			return null;
		}
		switch (RotationMode)
		{
		case FollowRotationMode.WorldRelative:
			return Rotation.Value;
		case FollowRotationMode.FollowAngleRelative:
			if (HasRotationTarget())
			{
				return Ship.DetWorldCenter.DirectionTo(RotationTarget.DetWorldCenter) + (float)Rotation.Value;
			}
			return 0f - (float)Rotation.Value + worldFollowAngle + (float)Math.PI;
		case FollowRotationMode.TargetRotationRelative:
			if (HasRotationTarget())
			{
				return Ship.DetRotation + (float)RotationTarget.DetWorldRotation;
			}
			return Rotation.Value + (float)(overrideTargetRot ?? GetTargetIntendedRotation());
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns the desired interpolated world rotation of this command, taking into account its target and any rotation target it has.
	/// </summary>
	private Direction? GetWorldVisualRotation(Direction worldFollowAngle, Vector2 worldDest, Direction? overrideTargetRot = null)
	{
		if (!Rotation.HasValue)
		{
			return null;
		}
		switch (RotationMode)
		{
		case FollowRotationMode.WorldRelative:
			return Rotation.Value;
		case FollowRotationMode.FollowAngleRelative:
			if (HasRotationTarget())
			{
				return worldDest.DirectionTo(RotationTarget.WorldCenter) + (float)Rotation.Value;
			}
			return 0f - (float)Rotation.Value + worldFollowAngle + (float)Math.PI;
		case FollowRotationMode.TargetRotationRelative:
			if (HasRotationTarget())
			{
				return Rotation.Value + (float)RotationTarget.WorldRotation;
			}
			return Rotation.Value + (float)(overrideTargetRot ?? GetTargetIntendedVisualRotation());
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Sets the desired world rotation of this command, taking into account its target and any rotation target it has.
	/// </summary>
	private void SetWorldRotation(Direction worldFollowAngle, Direction rot)
	{
		switch (RotationMode)
		{
		case FollowRotationMode.WorldRelative:
			Rotation = rot;
			break;
		case FollowRotationMode.FollowAngleRelative:
			if (HasRotationTarget())
			{
				Rotation = rot - (float)Ship.DetWorldCenter.DirectionTo(RotationTarget.DetWorldCenter);
			}
			else
			{
				Rotation = 0f - (float)rot + worldFollowAngle + (float)Math.PI;
			}
			break;
		case FollowRotationMode.TargetRotationRelative:
			if (HasRotationTarget())
			{
				Rotation = Ship.DetRotation - (float)RotationTarget.DetWorldRotation;
			}
			else
			{
				Rotation = rot - (float)GetTargetIntendedRotation();
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Sets the desired interpolated world rotation of this command, taking into account its target and any rotation target it has.
	/// </summary>
	private void SetWorldVisualRotation(Direction worldFollowAngle, Vector2 worldDest, Direction rot)
	{
		switch (RotationMode)
		{
		case FollowRotationMode.WorldRelative:
			Rotation = rot;
			break;
		case FollowRotationMode.FollowAngleRelative:
			if (HasRotationTarget())
			{
				Rotation = rot - (float)worldDest.DirectionTo(RotationTarget.WorldCenter);
			}
			else
			{
				Rotation = 0f - (float)rot + worldFollowAngle + (float)Math.PI;
			}
			break;
		case FollowRotationMode.TargetRotationRelative:
			if (HasRotationTarget())
			{
				Rotation = rot - (float)RotationTarget.WorldRotation;
			}
			else
			{
				Rotation = rot - (float)GetTargetIntendedVisualRotation();
			}
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns whether this command has a valid rotation target.
	/// </summary>
	[MemberNotNullWhen(true, "RotationTarget")]
	private bool HasRotationTarget()
	{
		if (RotationTarget != null && RotationTarget.ExistsInSim(Sim))
		{
			return RotationTarget.IsWithinRadarOfTeam(Ship.Metadata.Team);
		}
		return false;
	}

	/// <summary>
	/// Returns the intended rotation of the target ship.
	/// </summary>
	protected abstract Direction GetTargetIntendedRotation();

	/// <summary>
	/// Returns the intended interpolated rotation of the target ship.
	/// </summary>
	protected abstract Direction GetTargetIntendedVisualRotation();

	/// <summary>
	/// Returns the destination and rotation that should be fed to SetThrusterActivations() so that the ship will orbit around its target.
	/// </summary>
	private void GetDestinationOrbitHack(out Vector2 loc, out Direction? rot)
	{
		Vector2 targetLoc = Target.DetWorldCenter;
		Vector2 shipLoc = Ship.DetWorldCenter;
		Direction curFollowAngle = targetLoc.DirectionTo(in shipLoc);
		Direction desiredFollowAngle = GetWorldFollowAngle();
		Angle angleTo = curFollowAngle.AngleTo(desiredFollowAngle);
		float curRadius = targetLoc.DistanceTo(in shipLoc);
		float lateralMovement = FollowRadius.Value * (float)angleTo;
		float radialMovement = curRadius - FollowRadius.Value;
		Vector2 normalToTarget = (targetLoc - shipLoc).Normalize();
		Vector2 perpToTarget = normalToTarget.Perp();
		loc = shipLoc + normalToTarget * radialMovement - perpToTarget * lateralMovement;
		rot = GetWorldRotation(curFollowAngle, loc);
	}

	/// <summary>
	/// Returns the current predicted time at which the ship will arrive at this command's destination.
	/// </summary>
	protected override float GetPredictedArrivalTime(Command whoIsAsking)
	{
		if (_wasAdjustingPosition)
		{
			return 0f;
		}
		Vector2 shipLoc = Ship.DetWorldCenter;
		GetDestination(out var dest, out var _);
		Vector2 delta = dest - shipLoc;
		float dist = delta.Length;
		float speed = ((Vector2)Ship.Physics.Body.LinearVelocity).ScalarProjectOnto(in delta);
		float time = dist / speed;
		if (!(time >= 0f))
		{
			return float.PositiveInfinity;
		}
		return time;
	}

	/// <summary>
	/// Returns the base color to use for this command.
	/// </summary>
	protected abstract Color GetCommandColor();

	/// <summary>
	/// Returns whether this command should prefer to use a world-relative follow angle.
	/// </summary>
	protected abstract bool PreferWorldRelativeFollowAngle();

	/// <summary>
	/// Called while the player is hold-click-adjusting the command.
	/// </summary>
	protected virtual void OnHoldClickAdjusting(bool isTentative)
	{
	}

	/// <summary>
	/// Called when the player is adjusting the follow radius using a widget.
	/// </summary>
	protected virtual void OnWidgetAdjustingRadius()
	{
	}

	/// <summary>
	/// Called when the player is adjusting the follow angle using a widget.
	/// </summary>
	protected virtual void OnWidgetAdjustingAngle()
	{
	}

	/// <summary>
	/// Called when the player is adjusting the follow rotation using a widget.
	/// </summary>
	protected virtual void OnWidgetAdjustingRotation()
	{
	}

	/// <summary>
	/// Called when the player has right-clicked on the commanded ship.
	/// </summary>
	protected virtual void OnRightClickedOnSelf(bool appendMode)
	{
	}

	/// <summary>
	/// Returns whether the commanded ship should enter strafing mode when inside the desired radius,
	/// regardless of actual distance to the desired position.
	/// </summary>
	protected abstract bool ShouldUseRadiusStrafeMode();

	/// <summary>
	/// Returns whether the commanded ship should "orbit" around its target or head straight to it.
	/// </summary>
	protected abstract bool ShouldUseOrbitMode();

	/// <summary>
	/// Returns there are any off-ship crew or other crew-related tasks that should be waited for.
	/// </summary>
	protected virtual bool HasWaitableCrew()
	{
		return Ship.Crew.OffShipAssigned.Count > 0;
	}
}
