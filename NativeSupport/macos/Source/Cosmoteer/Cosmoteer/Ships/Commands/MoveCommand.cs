using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Overlays;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command to move a ship to a particular space coordinate with an optional rotation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Move")]
internal class MoveCommand : Command, ICrewWaitableCommand
{
	/// <summary>
	/// An adjustment widget that allows the player to move the location of a MoveCommand.
	/// </summary>
	private class MoverWidget : DraggableCommandWidget
	{
		private readonly MoveCommand _command;

		/// <summary>
		/// Creates a new MoverWidget.
		/// </summary>
		public MoverWidget(CommandWidgetRules rules, MoveCommand command)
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
			return Settings.GetCurrentPlayerColor();
		}

		/// <summary>
		/// Returns the world-relative location of this command widget.
		/// </summary>
		protected override Vector2 GetWorldLocation(Vector2 origin)
		{
			MoveCommand command = ((MoveCommand)_command.AdjustmentCommand) ?? _command;
			return command.Location ?? command.Ship.WorldCenter;
		}

		/// <summary>
		/// Returns the world-relative rotation of this command widget.
		/// </summary>
		protected override Direction GetWorldRotation(Vector2 origin)
		{
			return Direction.Zero;
		}

		/// <summary>
		/// Called when the player is dragging this widget.
		/// </summary>
		protected override void OnDragging(Vector2 origin, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
		{
			Vector2 diff = curWorldMouseLoc - startWorldMouseLoc;
			Vector2 baseLocation = _command.Location ?? _command.Ship.WorldCenter;
			((MoveCommand)_command.AdjustmentCommand).Location = baseLocation + diff;
		}
	}

	/// <summary>
	/// An adjustment widget that allows the player to rotate the orientation of a MoveCommand.
	/// </summary>
	private class RotatorWidget : DraggableCommandWidget
	{
		private readonly MoveCommand _command;

		/// <summary>
		/// Creates a new RotatorWidget.
		/// </summary>
		public RotatorWidget(CommandWidgetRules rules, MoveCommand command)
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
			return Settings.GetCurrentPlayerColor();
		}

		/// <summary>
		/// Returns the world-relative location of this command widget.
		/// </summary>
		protected override Vector2 GetWorldLocation(Vector2 origin)
		{
			MoveCommand command = ((MoveCommand)_command.AdjustmentCommand) ?? _command;
			Vector2 center = command.Location ?? command.Ship.WorldCenter;
			float radius = command.Ship.GetWorldBoundingRadius(1f);
			return center + new Vector2(radius, 0f).RotateAroundOrigin(GetWorldRotation(origin));
		}

		/// <summary>
		/// Returns the world-relative rotation of this command widget.
		/// </summary>
		protected override Direction GetWorldRotation(Vector2 origin)
		{
			MoveCommand command = ((MoveCommand)_command.AdjustmentCommand) ?? _command;
			Vector2 loc = command.Location ?? command.Ship.WorldCenter;
			float dist = origin.DistanceTo(in loc);
			Direction rot = command.GetRenderedRotation(origin, command.GetWorldVisualRotation(), dist, loc);
			return rot + (Angle)command.Ship.FlightDirection;
		}

		/// <summary>
		/// Called when the player is dragging this widget.
		/// </summary>
		protected override void OnDragging(Vector2 origin, Vector2 startWorldMouseLoc, Vector2 curWorldMouseLoc)
		{
			Vector2 commandCenter = _command.Location ?? _command.Ship.WorldCenter;
			float dist = origin.DistanceTo(in commandCenter);
			Direction commandRot = _command.GetRenderedRotation(origin, _command.GetWorldVisualRotation(), dist, commandCenter);
			Direction dirToStartLoc = commandCenter.DirectionTo(in startWorldMouseLoc);
			Direction dirToCurLoc = commandCenter.DirectionTo(in curWorldMouseLoc);
			Direction newRot = commandRot + dirToStartLoc.AngleTo(dirToCurLoc);
			((MoveCommand)_command.AdjustmentCommand).SetVisualWorldRotation(newRot);
		}
	}

	/// <summary>
	/// An adjustment widget that allows the player to delete a MoveCommand.
	/// </summary>
	private class DeleterWidget : ClickableCommandWidget
	{
		private readonly MoveCommand _command;

		/// <summary>
		/// Creates a new DeleterWidget.
		/// </summary>
		public DeleterWidget(CommandWidgetRules rules, MoveCommand command)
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
			return Settings.GetCurrentPlayerColor();
		}

		/// <summary>
		/// Returns the world-relative location of this command widget.
		/// </summary>
		protected override Vector2 GetWorldLocation(Vector2 origin)
		{
			MoveCommand command = ((MoveCommand)_command.AdjustmentCommand) ?? _command;
			Vector2 center = command.Location ?? command.Ship.WorldCenter;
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
	private bool _adjustingPosition;

	protected bool _wasAdjustingPosition;

	[Serialize(Optional = true)]
	private bool _adjustingRotation;

	private Vector2? _collisionAvoidanceAdjustedLoc;

	private PathfindCache _pathfindCache;

	/// <summary>
	/// Gets or sets the target location.
	/// </summary>
	[Serialize]
	public Vector2? Location { get; set; }

	/// <summary>
	/// Gets the location to which this MoveCommand was originally assigned before it was separated from the other commands.
	/// </summary>
	public Vector2? OriginalLocation { get; set; }

	/// <summary>
	/// Gets or sets the target rotation, or null if rotation doesn't matter.
	/// If RotationTarget exists, the direction to that target will be added to this rotation.
	/// </summary>
	[Serialize(Optional = true)]
	public Direction? Rotation { get; set; }

	/// <summary>
	/// Gets or sets the target towards which the ship should rotate.
	/// </summary>
	[Serialize(Optional = true)]
	public ITarget? RotationTarget { get; set; }

	/// <summary>
	/// Gets or sets whether the destination rotation should always be used.
	/// </summary>
	[Serialize(Optional = true)]
	public bool ForceDestinationRotation { get; set; }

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
	/// Gets or sets the ID of the doodad or stasis object associated with this MoveCommand.
	/// Does not have any actual effect on the behavior of the command itself but is used by automatic POI removal to replace the command.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? TargetObjectID { get; set; }

	/// <summary>
	/// Gets the rules for this MoveCommand.
	/// </summary>
	public override MoveCommandRules Rules => GameApp.Rules.Commands.Move;

	/// <summary>
	/// Gets the distance from this command to its destination.
	/// </summary>
	public float DistToFinalDest
	{
		get
		{
			Vector2? location = Location;
			if (location.HasValue)
			{
				Vector2 loc = location.GetValueOrDefault();
				return Ship.DetWorldCenter.DistanceTo(in loc);
			}
			return 0f;
		}
	}

	/// <summary>
	/// Creates a new command to move to the specified location with optional rotation.
	/// </summary>
	public MoveCommand(Ship ship, CommandID id, Vector2? location, Direction? rotation, CollisionAvoidanceFlags collisionAvoidance, bool isTentative, bool forceDestinationRotation = false, bool waitForCrew = false)
		: base(ship, id, isTentative)
	{
		Location = location;
		OriginalLocation = location;
		Rotation = rotation;
		ForceDestinationRotation = forceDestinationRotation;
		CollisionAvoidanceFlags = collisionAvoidance;
		WaitForCrew = waitForCrew;
		float dist = (Location.HasValue ? ship.DetWorldCenter.DistanceTo((IShape)Location) : 0f);
		_adjustingPosition = ForceDestinationRotation || dist <= ship.WorldBoundingRadius * 2f * ship.Rules.TargetReachedDistanceSizeRatio;
		_adjustingRotation = ForceDestinationRotation || (_adjustingPosition && ship.Thrusters.GetCurrentSRV().XY.Length <= ship.Rules.AdjustRotationVelocity);
		AddWidgets();
	}

	/// <summary>
	/// Creates a new MoveCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected MoveCommand(GenericSerialReader reader)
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
		if (Location.HasValue)
		{
			Location.Value.GetIntegrityHash(iHash);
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
		ForceDestinationRotation.GetIntegrityHash(iHash);
		CollisionAvoidanceFlags.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this command has been sufficiently satisfied so that the next command in the queue may be executed.
	/// </summary>
	public override bool IsSatisfied()
	{
		if (!Location.HasValue)
		{
			return true;
		}
		float sqrSatisfiedDist = (Rules.SatisfiedDistanceAsRadiusFraction * Ship.WorldBoundingRadius).Squared();
		return Ship.DetWorldCenter.DistanceSquaredTo((IShape)Location) <= sqrSatisfiedDist;
	}

	/// <summary>
	/// Returns the desired world rotation of this MoveCommand, taking into account any rotation target it has.
	/// </summary>
	public Direction? GetWorldRotation()
	{
		if (Rotation.HasValue && HasRotationTarget())
		{
			return Ship.DetWorldCenter.DirectionTo(RotationTarget.DetWorldCenter) + (float)Rotation.Value;
		}
		return Rotation;
	}

	/// <summary>
	/// Returns the desired interpolated world rotation of this MoveCommand, taking into account any rotation target it has.
	/// </summary>
	public Direction? GetWorldVisualRotation()
	{
		if (Rotation.HasValue && HasRotationTarget())
		{
			return (Location ?? Ship.WorldCenter).DirectionTo(RotationTarget.WorldCenter) + (float)Rotation.Value;
		}
		return Rotation;
	}

	/// <summary>
	/// Sets the desired world rotation of this MoveCommand, taking into account any rotation target it has.
	/// </summary>
	public void SetWorldRotation(Direction rot)
	{
		if (HasRotationTarget())
		{
			Rotation = rot - (float)Ship.DetWorldCenter.DirectionTo(RotationTarget.DetWorldCenter);
		}
		else
		{
			Rotation = rot;
		}
	}

	/// <summary>
	/// Sets the desired interpolated world rotation of this MoveCommand, taking into account any rotation target it has.
	/// </summary>
	public void SetVisualWorldRotation(Direction rot)
	{
		if (HasRotationTarget())
		{
			Rotation = rot - (float)(Location ?? Ship.WorldCenter).DirectionTo(RotationTarget.WorldCenter);
		}
		else
		{
			Rotation = rot;
		}
	}

	/// <summary>
	/// Returns the origin to use when drawing the path to the next command in the queue.
	/// </summary>
	public override Vector2 GetNextCommandOrigin(Vector2 prevCommandOrigin)
	{
		if (AdjustmentCommand != null)
		{
			return ((MoveCommand)AdjustmentCommand).Location ?? Ship.WorldCenter;
		}
		return Location ?? Ship.WorldCenter;
	}

	/// <summary>
	/// Returns the current destination of this command.
	/// </summary>
	public override (Vector2 Location, Direction? Rotation) GetDestination()
	{
		return (Location: Location ?? Ship.DetWorldCenter, Rotation: GetWorldRotation());
	}

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public override void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin)
	{
		if (AdjustmentCommand != null)
		{
			((MoveCommand)AdjustmentCommand).GetWorldDestinations(dests, origin);
			return;
		}
		Vector2 loc = Location ?? Ship.WorldCenter;
		Direction? worldVisualRotation = GetWorldVisualRotation();
		Direction direction;
		if (!worldVisualRotation.HasValue)
		{
			if (!_adjustingPosition)
			{
				Vector2 v = origin;
				Vector2? location = Location;
				if (!location.HasValue || !(v == location.GetValueOrDefault()))
				{
					direction = origin.DirectionTo(in loc) - (Angle)Ship.FlightDirection;
					goto IL_00bb;
				}
			}
			direction = Ship.Rotation;
		}
		else
		{
			direction = worldVisualRotation.GetValueOrDefault();
		}
		goto IL_00bb;
		IL_00bb:
		Direction rot = direction;
		dests.Add((loc, rot, PlayerTimeGiven, Settings.GetCurrentPlayerColor()));
	}

	/// <summary>
	/// Returns the current intended rotation of the commanded ship.
	/// </summary>
	public override Direction? GetCurrentIntendedRotation()
	{
		if (_wasAdjustingPosition || ForceDestinationRotation || !Location.HasValue)
		{
			return GetWorldRotation();
		}
		Vector2? collisionAvoidanceAdjustedLoc = _collisionAvoidanceAdjustedLoc;
		if (collisionAvoidanceAdjustedLoc.HasValue)
		{
			Vector2 adjustedLoc = collisionAvoidanceAdjustedLoc.GetValueOrDefault();
			return Ship.DetWorldCenter.DirectionTo(in adjustedLoc) - (Angle)Ship.FlightDirection;
		}
		return Ship.DetWorldCenter.DirectionTo(Location.Value) - (Angle)Ship.FlightDirection;
	}

	/// <summary>
	/// Will be called when the player clicks-and-drags the command to adjust it.
	/// </summary>
	public override void HoldClickAdjust(Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2 originScreenMouseLoc)
	{
		if (!(screenMouseLoc.DistanceSquaredTo(in originScreenMouseLoc) >= (Rules.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared()))
		{
			return;
		}
		float shipRadius = Ship.WorldBoundingRadius;
		if (worldMouseLoc.DistanceSquaredTo(OriginalLocation.Value) > shipRadius.Squared())
		{
			SetVisualWorldRotation(OriginalLocation.Value.DirectionTo(in worldMouseLoc) - (Angle)Ship.FlightDirection);
			Time? adjustingSince = AdjustingSince;
			Time valueOrDefault = adjustingSince.GetValueOrDefault();
			if (!adjustingSince.HasValue)
			{
				valueOrDefault = App.Clock.Time;
				Time? adjustingSince2 = valueOrDefault;
				AdjustingSince = adjustingSince2;
			}
		}
	}

	/// <summary>
	/// Updates this command to point at the specified world-relative location.
	/// </summary>
	public void PointAtVisualLoc(Vector2 worldLoc)
	{
		SetVisualWorldRotation((Location ?? Ship.WorldCenter).DirectionTo(in worldLoc) - (Angle)Ship.FlightDirection);
	}

	/// <summary>
	/// Called when the ship's thruster activation levels should be set.
	/// </summary>
	public override void SetThrusterActivations(Time interval)
	{
		if (WaitForCrew)
		{
			if (Ship.Crew.OffShipAssigned.Count > 0)
			{
				Ship.Thrusters.CalculateDesiredSRV(Vector3.Zero, interval, Rules.ThrusterSRFStrafeFactors);
				Ship.Thrusters.CommitActivationLevels(interval);
				return;
			}
			WaitForCrew = false;
		}
		if (ForceDestinationRotation || !Location.HasValue)
		{
			_adjustingPosition = true;
			_adjustingRotation = true;
		}
		Vector2 desiredLoc = Location ?? Ship.DetWorldCenter;
		Direction? desiredRot = GetWorldRotation();
		Vector2 adjustedDesiredLoc = desiredLoc;
		Vector2 overrideSRV = Vector2.Zero;
		float overrideFactor = 0f;
		bool avoided = false;
		if ((CollisionAvoidanceFlags & CollisionAvoidanceFlags.Nebulas) != 0)
		{
			AdjustDesiredDestForNebulaPathfinding(ref adjustedDesiredLoc, out var success, ref _pathfindCache);
			using TempHashSet<Circle> avoidableNebulas = TempHashSet<Circle>.Alloc();
			if (success)
			{
				GetAvoidableNebulasOnPath(adjustedDesiredLoc, avoidableNebulas);
			}
			avoided = AdjustDesiredDestForAvoidance(ref adjustedDesiredLoc, ref desiredRot, ref overrideSRV, out overrideFactor, ref _adjustingPosition, CollisionAvoidanceFlags, _adjustingRotation, isExplicitLoc: true, avoidableNebulas);
		}
		else if (CollisionAvoidanceFlags != CollisionAvoidanceFlags.None)
		{
			avoided = AdjustDesiredDestForAvoidance(ref adjustedDesiredLoc, ref desiredRot, ref overrideSRV, out overrideFactor, ref _adjustingPosition, CollisionAvoidanceFlags, _adjustingRotation, isExplicitLoc: true, null);
		}
		Vector2? newCollisionAvoidanceAdjustedLoc = (avoided ? new Vector2?(adjustedDesiredLoc) : ((Vector2?)null));
		Vector2? vector = newCollisionAvoidanceAdjustedLoc;
		Vector2? collisionAvoidanceAdjustedLoc = _collisionAvoidanceAdjustedLoc;
		if (vector.HasValue != collisionAvoidanceAdjustedLoc.HasValue || (vector.HasValue && vector.GetValueOrDefault() != collisionAvoidanceAdjustedLoc.GetValueOrDefault()))
		{
			_UpdateCollisionAvoidanceAdjustedLoc(newCollisionAvoidanceAdjustedLoc);
		}
		bool allowOvershoot = !ForceDestinationRotation && CollisionAvoidanceFlags == CollisionAvoidanceFlags.None && Ship.Commands.LastConfirmedCommand != this;
		Vector2 adjustedDesiredLoc2 = adjustedDesiredLoc;
		Direction? desiredRot2 = desiredRot;
		ref bool adjustingPosition = ref _adjustingPosition;
		ref bool adjustingRotation = ref _adjustingRotation;
		Vector2 overrideSRV2 = overrideSRV;
		float overrideFactor2 = overrideFactor;
		bool allowOvershoot2 = allowOvershoot;
		SetThrusterActivations(interval, desiredLoc, adjustedDesiredLoc2, desiredRot2, ref adjustingPosition, ref adjustingRotation, overrideSRV2, overrideFactor2, default, allowOvershoot2);
		if (_adjustingPosition && RotationTarget == null)
		{
			_UpdateRotation();
		}
		void _UpdateCollisionAvoidanceAdjustedLoc(Vector2? newLoc)
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				_collisionAvoidanceAdjustedLoc = newLoc;
			});
		}
		void _UpdateRotation()
		{
			Sim.EnqueueDeterministic(Ship.UniqueID, () =>
			{
				Direction? rotation = Rotation;
				Direction valueOrDefault = rotation.GetValueOrDefault();
				if (!rotation.HasValue)
				{
					valueOrDefault = Ship.DetRotation;
					Direction? rotation2 = valueOrDefault;
					Rotation = rotation2;
				}
			});
		}
	}

	/// <summary>
	/// Will be called by a ship's CommandManager when the ship's parts have changed.
	/// </summary>
	/// <param name="centerAdjust">The amount by which the ship's center moved.</param>
	public override void OnShipPartsChanged(Vector2 centerAdjust)
	{
		Vector2? location = Location;
		Vector2 v = centerAdjust;
		Location = (location.HasValue ? new Vector2?(location.GetValueOrDefault() + v) : ((Vector2?)null));
	}

	/// <summary>
	/// Returns whether an icon and distance should be shown on the ship card and, if true, outputs the desired icon and distance.
	/// </summary>
	public override bool TryGetIconInfo(out ISprite icon, out float value, out IconValueMode mode)
	{
		icon = (ForceDestinationRotation ? Rules.StrafeDistIcon : Rules.MoveDistIcon);
		value = (Location.HasValue ? Ship.WorldCenter.DistanceTo((IShape)Location) : 0f);
		mode = IconValueMode.Distance;
		return true;
	}

	/// <summary>
	/// Physically separates the specified list of move commands so that their destinations don't overlap.
	/// </summary>
	public static void SeparateMoveCommands(IEnumerable<MoveCommand> moveCommands, Vector2 center)
	{
		if (moveCommands == null)
		{
			throw new ArgumentNullException("moveCommands");
		}
		TempList<MoveCommand> list = TempList<MoveCommand>.Alloc();
		try
		{
			using TempFastRand rand = TempFastRand.Alloc(0uL);
			list.AddRange(moveCommands.Where((MoveCommand mc) => mc.Location.HasValue));
			Algorithms.SeparateCircles(rand, list.Count, (int i) => new Circle(list[i].Location.Value, list[i].Ship.WorldBoundingRadius * list[i].Rules.SeparationRadiusFactor), (int i, Vector2 c) =>
			{
				list[i].Location = c;
			}, (int i, int j) => (list[j].Ship.WorldCenter - list[i].Ship.WorldCenter).Normalize());
		}
		finally
		{
			if (list != null)
			{
				((IDisposable)list).Dispose();
			}
		}
	}

	/// <summary>
	/// Replaces any move commands targeting the specified ID with a command to follow or attack the specified ship.
	/// </summary>
	public static void ReplaceMoveCommandsWith(ObjectID id, Ship newTarget)
	{
		if (newTarget == null)
		{
			throw new ArgumentNullException("newTarget");
		}
		bool isFtlGate = FtlGate.GetGate(newTarget) != null;
		using (TempList<MoveCommand>.Alloc())
		{
			foreach (Ship ship in newTarget.Sim.Ships)
			{
				if (ship != newTarget && ship.Commands.ConfirmedCount == 1 && ship.Commands.CurConfirmedCommand is MoveCommand { TargetObjectID: var targetObjectID } oldCommand)
				{
					if (targetObjectID.HasValue && targetObjectID.GetValueOrDefault() == id && newTarget.IsWithinRadarOfTeam(ship.Metadata.Team))
					{
						Command newCommand;
						if (newTarget.DefaultToAttackFrom(ship) && newTarget.CanBeAttackedBy(ship))
						{
							newCommand = new AttackCommand(ship, ship.Commands.AllocGlobalCommandID(), newTarget, oldCommand.CollisionAvoidanceFlags, isTentative: false, isConfirmed: true, rotationOnly: false, oldCommand.WaitForCrew);
						}
						else
						{
							newCommand = ((!isFtlGate) ? ((BaseFollowCommand)new FollowCommand(ship, ship.Commands.AllocGlobalCommandID(), newTarget, oldCommand.CollisionAvoidanceFlags, isTentative: false, oldCommand.WaitForCrew)) : ((BaseFollowCommand)new FtlGateJumpCommand(ship, ship.Commands.AllocGlobalCommandID(), newTarget, oldCommand.CollisionAvoidanceFlags, isTentative: false, oldCommand.WaitForCrew)));
						}
						ship.Commands.Clear();
						ship.Commands.EnqueueCommand(newCommand, append: false, confirmed: true);
					}
				}
			}
		}
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		base.EnqueuedConfirmed();
		if (!Ship.IsHumanPlayerShip || Game == null)
		{
			return;
		}
		ObjectID? targetObjectID = TargetObjectID;
		if (!targetObjectID.HasValue)
		{
			return;
		}
		ObjectID id = targetObjectID.GetValueOrDefault();
		StasisSpawner ss = Sim.Stasis[id];
		if (ss == null)
		{
			return;
		}
		StasisFtlGate gate = StasisFtlGate.GetGate(ss);
		MapNode dest;
		if (gate != null && !GameApp.IsDemo)
		{
			dest = gate.DestinationNode;
			if (dest != null && !_IsDestinationSet())
			{
				Game.DestinationMapNode = new MPValue<MapNode>(dest);
			}
		}
		bool _IsDestinationSet()
		{
			if (Game.DestinationMapNode.Confirmed != null)
			{
				return Game.Map.Nodes.GetFirstNodeInPathTo(Game.DestinationMapNode.Confirmed, requireJumpable: true) == dest;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new MoveCommand(Ship, newID, Location, Rotation, CollisionAvoidanceFlags, isTentative: false, ForceDestinationRotation)
		{
			RotationTarget = RotationTarget,
			ForceDestinationRotation = ForceDestinationRotation,
			CollisionAvoidanceFlags = CollisionAvoidanceFlags,
			WaitForCrew = WaitForCrew
		};
	}

	/// <summary>
	/// Allows this command to handle extra user input after it has been issued.
	/// </summary>
	/// <returns>Whether this command reacted to player input.</returns>
	protected override void InputImpl(Vector2 origin, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2? originScreenMouseLoc, float cameraScale, float pixelToWorldScale, bool appendMode, ref Command? replacementCommand)
	{
		AdjustmentCommand = null;
	}

	/// <summary>
	/// Updates this command according to the current state of the game.
	/// </summary>
	protected override void UpdateImpl(ref Command replacementCommand)
	{
		ObjectID? targetObjectID = TargetObjectID;
		if (targetObjectID.HasValue)
		{
			ObjectID dID = targetObjectID.GetValueOrDefault();
			if (Sim.Doodads[dID] is POIDoodad poi)
			{
				Ship shipUnderPOI = Sim.Ships.DetFindUnderPoint(poi.WorldLocation, approximate: true);
				if (shipUnderPOI != null && shipUnderPOI != Ship && shipUnderPOI.IsWithinRadarOfTeam(Ship.Metadata.Team) && (!(shipUnderPOI.Commands.CurConfirmedCommand is FollowCommand fc) || !fc.IsFollowingConfirmed(Ship)))
				{
					replacementCommand = ((shipUnderPOI.DefaultToAttackFrom(Ship) && shipUnderPOI.CanBeAttackedBy(Ship)) ? ((BaseFollowCommand)new AttackCommand(Ship, Ship.Commands.AllocGlobalCommandID(), shipUnderPOI, CollisionAvoidanceFlags, isTentative: false, isConfirmed: true, rotationOnly: false, WaitForCrew)) : ((BaseFollowCommand)new FollowCommand(Ship, Ship.Commands.AllocGlobalCommandID(), shipUnderPOI, CollisionAvoidanceFlags, isTentative: false, WaitForCrew)));
					return;
				}
			}
		}
		base.UpdateImpl(ref replacementCommand);
		_wasAdjustingPosition = _adjustingPosition;
		if (RotationTarget != null && !HasRotationTarget())
		{
			RotationTarget = null;
			Rotation = null;
		}
	}

	/// <summary>
	/// Draws the underlay for this command.
	/// </summary>
	protected override void DrawUnderlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
		Vector2 loc = Location ?? Ship.WorldCenter;
		Direction? desiredRot = GetWorldVisualRotation();
		Time timeSinceGiven = App.Clock.Time - PlayerTimeGiven;
		float dist = origin.DistanceTo(in loc);
		Direction rot = GetRenderedRotation(origin, desiredRot, dist, loc);
		Angle angDist = Ship.Rotation.AngularDistanceTo(desiredRot ?? Ship.Rotation);
		float distFade = Mathx.InverseLerp(Rules.FadeMinDistance, Rules.FadeMaxDistance, dist);
		float angFade = Mathx.InverseLerp(Rules.FadeMinAngle, Rules.FadeMaxAngle, angDist);
		float fade = Mathx.Max(distFade, angFade);
		float duration = Rules.CircleDuration;
		if (timeSinceGiven >= 0f && timeSinceGiven <= duration)
		{
			float t = Mathx.InverseLerp(0f, duration, timeSinceGiven);
			Color color = Settings.GetCurrentPlayerColor();
			color.A *= 1f - t;
			float sizeFactor = Mathx.Lerp(1f, Rules.CircleGrowFactor, t);
			float radius = Ship.GetWorldBoundingRadius(1f) * sizeFactor;
			Rules.Circle.Draw(loc, radius, cameraScale, color);
		}
		Color color2 = Settings.GetCurrentPlayerColor();
		color2.A *= fade;
		Rules.PathLine.Draw(origin, loc, color2, Mathx.Max(Mathx.Pow(cameraScale, Rules.PathLineCamScaleExponent), cameraScale * Rules.MinPathLineSize));
		float halfBlinkInterval = Rules.BlinkInterval / 2f;
		Color ghostColor = Settings.GetCurrentPlayerColor() * Color.Lerp(in Rules.GhostColorFactor, in Rules.GhostBlinkColorFactor, Mathx.Blink(timeSinceGiven, halfBlinkInterval, halfBlinkInterval, Rules.BlinkCount));
		ghostColor.A *= fade;
		Ship.Renderer.DrawShipGhost(loc, rot, ghostColor);
		if (HasRotationTarget())
		{
			Rules.RotationTargetLine.Draw(loc, RotationTarget.WorldCenter, Settings.GetCurrentPlayerColor(), cameraScale);
		}
		if (isPending && AdjustingSince.HasValue)
		{
			DrawWeaponCoverage(loc, rot);
		}
	}

	/// <summary>
	/// Returns the rotation of the rendered ship ghost.
	/// </summary>
	private Direction GetRenderedRotation(Vector2 origin, Direction? desiredRot, float dist, Vector2 loc)
	{
		if (desiredRot.HasValue)
		{
			return desiredRot.Value;
		}
		if (PlayerTimeGiven == Time.MaxValue)
		{
			if (ForceDestinationRotation || dist <= Ship.WorldBoundingRadius * 2f * Ship.Rules.TargetReachedDistanceSizeRatio)
			{
				return Ship.Rotation;
			}
			return origin.DirectionTo(in loc) - (Angle)Ship.FlightDirection;
		}
		if (_adjustingPosition)
		{
			return Ship.Rotation;
		}
		return origin.DirectionTo(in loc) - (Angle)Ship.FlightDirection;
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
	/// Returns the current predicted time at which the ship will arrive at this command's destination.
	/// </summary>
	protected override float GetPredictedArrivalTime(Command whoIsAsking)
	{
		if (!Location.HasValue || _wasAdjustingPosition)
		{
			return 0f;
		}
		Vector2 shipLoc = Ship.DetWorldCenter;
		Vector2 delta = Location.Value - shipLoc;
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
	/// Adds the widgets specific to this MoveCommand.
	/// </summary>
	private void AddWidgets()
	{
		AddWidget(new MoverWidget(Rules.MoverWidget, this));
		AddWidget(new RotatorWidget(Rules.RotatorWidget, this));
		AddWidget(new DeleterWidget(Rules.DeleterWidget, this));
	}
}
