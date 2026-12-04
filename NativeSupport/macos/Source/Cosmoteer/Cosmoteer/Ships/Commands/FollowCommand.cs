using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Input;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation.Overlays;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command for one ship to follow another ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Follow")]
internal class FollowCommand : BaseFollowCommand
{
	private static readonly ConditionalWeakTable<Ship, List<FollowCommand>> s_followsForShips = new ConditionalWeakTable<Ship, List<FollowCommand>>();

	[Serialize(Optional = true)]
	private Direction? _targetIntendedRotation;

	private Vector2 _locBeforeTargetSplit;

	/// <summary>
	/// Gets whether this FollowCommand is set up as a "formation".
	/// </summary>
	public bool IsFormation
	{
		get
		{
			if (RotationMode == FollowRotationMode.TargetRotationRelative && Rotation.HasValue)
			{
				return Target.IsAlliesWith(Ship);
			}
			return false;
		}
	}

	/// <summary>
	/// Gets whether this command is in its formation position near the lead ship.
	/// </summary>
	public bool IsInFormationPosition
	{
		get
		{
			if (IsFormation)
			{
				return _adjustingPosition;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the rules for this FollowCommand.
	/// </summary>
	public override FollowCommandRules Rules => GameApp.Rules.Commands.Follow;

	/// <summary>
	/// Gets or sets whether this command will be valid for junk targets.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowJunkTargets { get; set; }

	/// <summary>
	/// Creates a new command to follow the specified ship.
	/// </summary>
	public FollowCommand(Ship ship, CommandID id, Ship target, CollisionAvoidanceFlags collisionAvoidance, bool isTentative, bool waitForCrew = false)
		: base(ship, id, target, collisionAvoidance, isTentative, waitForCrew)
	{
		if (SpaceStation.GetStation(target, onlyOperating: false) != null)
		{
			FollowRadius = ship.WorldBoundingRadius + target.WorldBoundingRadius + Rules.StationFollowDistRadiusFactor * Mathx.Max(ship.WorldBoundingRadius, target.WorldBoundingRadius);
		}
		else if (target.IsJunk)
		{
			FollowRadius = ship.WorldBoundingRadius + target.WorldBoundingRadius + Rules.JunkDistRadiusFactor * ship.WorldBoundingRadius;
		}
		else
		{
			FollowRadius = ship.WorldBoundingRadius + target.WorldBoundingRadius + Rules.DefaultDistRadiusFactor * Mathx.Max(ship.WorldBoundingRadius, target.WorldBoundingRadius);
		}
		Rotation = ship.FlightDirection;
		AllowJunkTargets = target.IsJunk;
	}

	/// <summary>
	/// Creates a new FollowCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected FollowCommand(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Generates the integrity hash for this Command.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		AllowJunkTargets.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (base.IsValid())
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
			((FollowCommand)AdjustmentCommand).GetWorldDestinations(dests, origin);
			return;
		}
		bool drawFinal = ShouldDrawFinalDestination();
		origin = Target.WorldCenter;
		foreach (Command cmd in Target.Commands.DisplayedCommandsWithPending)
		{
			if (!cmd.IsValid())
			{
				continue;
			}
			if (drawFinal)
			{
				using TempList<(Vector2, Direction, Time, Color)> subDests = TempList<(Vector2, Direction, Time, Color)>.Alloc();
				cmd.GetWorldDestinations(subDests, origin);
				foreach (var (targetLoc, targetRot, timeGiven, color) in subDests)
				{
					GetVisualDestination(Ship.WorldCenter, out var loc, out var rot, targetLoc, targetRot);
					dests.Add((loc, rot, timeGiven, color));
				}
			}
			else
			{
				GetVisualDestination(Ship.WorldCenter, out var loc2, out var rot2, Target.WorldCenter, Target.WorldRotation);
				dests.Add((loc2, rot2, PlayerTimeGiven, GetCommandColor()));
			}
			origin = cmd.GetNextCommandOrigin(origin);
		}
	}

	/// <summary>
	/// Returns whether this command is following the specified ship with a confirmed command, either directly
	/// or indirectly through other ship's follow commands.
	/// </summary>
	public bool IsFollowingConfirmed(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		FollowCommand cmd = this;
		using TempHashSet<FollowCommand> commands = TempHashSet<FollowCommand>.Alloc();
		do
		{
			if (cmd.Target == ship && cmd.Target != Ship)
			{
				return true;
			}
			cmd = cmd.Target.Commands.CurConfirmedCommand as FollowCommand;
		}
		while (cmd != null && cmd != this && commands.Add(cmd));
		return false;
	}

	/// <summary>
	/// Returns whether this command is following the specified ship with a displayed command, either directly
	/// or indirectly through other ship's follow commands.
	/// </summary>
	public bool IsFollowingDisplayed(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		FollowCommand cmd = this;
		using TempHashSet<FollowCommand> commands = TempHashSet<FollowCommand>.Alloc();
		do
		{
			if (cmd.Target == ship && cmd.Target != Ship)
			{
				return true;
			}
			cmd = cmd.Target.Commands.CurDisplayedCommand as FollowCommand;
		}
		while (cmd != null && cmd != this && commands.Add(cmd));
		return false;
	}

	/// <summary>
	/// Gets the ship leading the confirmed formation.
	/// </summary>
	public Ship GetLeadShipConfirmed()
	{
		Ship ship = Ship;
		using TempHashSet<FollowCommand> commands = TempHashSet<FollowCommand>.Alloc();
		while (ship.Commands.CurConfirmedCommand is FollowCommand { IsFormation: not false } fc && fc.Target != Ship && commands.Add(fc))
		{
			ship = fc.Target;
		}
		return ship;
	}

	/// <summary>
	/// Gets the ship leading the displayed formation.
	/// </summary>
	public Ship GetLeadShipDisplayed()
	{
		Ship ship = Ship;
		using TempHashSet<FollowCommand> commands = TempHashSet<FollowCommand>.Alloc();
		while (ship.Commands.CurDisplayedCommand is FollowCommand { IsFormation: not false } fc && fc.Target != Ship && commands.Add(fc))
		{
			ship = fc.Target;
		}
		return ship;
	}

	/// <summary>
	/// Creates a formation out of the currently-selected ships using their current
	/// positions, without overwriting existing formation commands. Returns the commands
	/// but does not actually give the commands to the ships.
	/// </summary>
	/// <param name="checkDistance">If true, ships that are too far apart won't be put in formation with each other.</param>
	/// <param name="useShipDest">If true, the destination of the ships will be used for their formation positions instead of their current positions.</param>
	public static IEnumerable<FollowCommand> CreateAdHocFormationCommands(IEnumerable<Ship> ships, bool isTentative, bool checkDistance, bool useShipDest)
	{
		if (ships == null)
		{
			throw new ArgumentNullException("ships");
		}
		CollisionAvoidanceFlags collisionAvoidance = Command.GetDesiredCollisionAvoidanceFlags();
		if (checkDistance)
		{
			using (TempList<Ship> remainingShips = TempList<Cosmoteer.Ships.Ship>.Alloc())
			{
				remainingShips.AddRange(ships);
				while (remainingShips.Count > 0)
				{
					using TempHashSet<Ship> shipsInGroup = TempHashSet<Cosmoteer.Ships.Ship>.Alloc();
					bool added;
					do
					{
						added = false;
						int i = 0;
						while (i < remainingShips.Count)
						{
							Ship ship = remainingShips[i];
							if (shipsInGroup.Count == 0 || shipsInGroup.Any((Ship s) => _CheckDistance(ship, s)))
							{
								shipsInGroup.Add(ship);
								remainingShips.RemoveAt(i);
								added = true;
							}
							else
							{
								i++;
							}
						}
					}
					while (added);
					foreach (FollowCommand item in CreateAdHocFormationCommands(shipsInGroup, isTentative, checkDistance: false, useShipDest))
					{
						yield return item;
					}
				}
			}
			yield break;
		}
		using (TempList<Ship> remainingShips = TempList<Cosmoteer.Ships.Ship>.Alloc())
		{
			remainingShips.AddRange(ships);
			if (remainingShips.Count <= 1)
			{
				yield break;
			}
			remainingShips.Sort(_CompareShips);
			Ship leadShip = remainingShips[0];
			for (int i2 = 1; i2 < remainingShips.Count; i2++)
			{
				Ship ship2 = remainingShips[i2];
				if (ship2.Commands.IsFollowingInFormationDisplayed(leadShip))
				{
					continue;
				}
				Direction? followRot = null;
				Vector2 shipLoc;
				if (useShipDest && ship2.Commands.CurDisplayedCommand is MoveCommand { Location: var location } mc)
				{
					shipLoc = location ?? ship2.WorldCenter;
					if (mc.Rotation.HasValue && mc.RotationTarget == null)
					{
						followRot = (float)mc.Rotation.Value - leadShip.WorldRotation;
					}
				}
				else
				{
					shipLoc = ship2.WorldCenter;
				}
				FollowCommand fc = new FollowCommand(ship2, ship2.Commands.AllocLocalCommandID(), leadShip, collisionAvoidance, isTentative);
				fc.FollowRadius = leadShip.WorldCenter.DistanceTo(in shipLoc);
				fc.UseWorldRelativeFollowAngle = false;
				fc.FollowAngle = leadShip.WorldCenter.DirectionTo(in shipLoc) - (float)leadShip.Rotation;
				fc.RotationMode = FollowRotationMode.TargetRotationRelative;
				fc.Rotation = followRot ?? (leadShip.FlightDirection - (float)ship2.FlightDirection);
				yield return fc;
			}
		}
		static bool _CheckDistance(Ship s1, Ship s2)
		{
			if (s1.Commands.IsFollowingDisplayed(s2) || s2.Commands.IsFollowingDisplayed(s1))
			{
				return true;
			}
			float factor = GameApp.Rules.Commands.Follow.AdHocFormationRadiusFactor;
			float maxDist = s1.WorldBoundingRadius + s2.WorldBoundingRadius + Mathx.Max(s1.WorldBoundingRadius * factor, s2.WorldBoundingRadius * factor);
			return s1.WorldCenter.DistanceTo(s2.WorldCenter) <= maxDist;
		}
		static int _CompareShips(Ship s1, Ship s2)
		{
			if (s1.Commands.IsFollowingDisplayed(s2))
			{
				return 1;
			}
			if (s2.Commands.IsFollowingDisplayed(s1))
			{
				return -1;
			}
			int res = s2.Parts.Mass.CompareTo(s1.Parts.Mass);
			if (res != 0)
			{
				return res;
			}
			return s1.UniqueID.CompareTo(s2.UniqueID);
		}
	}

	/// <summary>
	/// Returns all of the FollowCommands targeting the specified ship.
	/// </summary>
	public static void GetFollowsForShip(Ship ship, ICollection<FollowCommand> followCommands)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (s_followsForShips.TryGetValue(ship, out List<FollowCommand> list))
		{
			followCommands.AddRange(list);
		}
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		base.EnqueuedConfirmed();
		Target.StructureContiguity.ShipSplitting += OnTargetShipSplitting;
		Target.StructureContiguity.ShipSplit += OnTargetShipSplit;
		RegisterShipFollow(Target, this);
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been deactivated.
	/// </summary>
	protected override void DequeuedConfirmed()
	{
		base.DequeuedConfirmed();
		UnregisterShipFollow(Target, this);
		Target.StructureContiguity.ShipSplitting -= OnTargetShipSplitting;
		Target.StructureContiguity.ShipSplit -= OnTargetShipSplit;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new FollowCommand(Ship, newID, Target, CollisionAvoidanceFlags, WaitForCrew)
		{
			FollowRadius = FollowRadius,
			FollowAngle = FollowAngle,
			UseWorldRelativeFollowAngle = UseWorldRelativeFollowAngle,
			Rotation = Rotation,
			RotationMode = RotationMode,
			RotationTarget = RotationTarget,
			CollisionAvoidanceFlags = CollisionAvoidanceFlags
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
			DrawWeaponCoverage(destLoc, destRot);
		}
	}

	/// <summary>
	/// Updates this command according to the current state of the game.
	/// </summary>
	protected override void UpdateImpl(ref Command replacementCommand)
	{
		_targetIntendedRotation = GetTargetIntendedRotation();
		base.UpdateImpl(ref replacementCommand);
		if (Game == null || !Settings.BreakFormationToAttack)
		{
			return;
		}
		MessengerID? playerID = UniqueID.PlayerID;
		MessengerID localPlayerID = Game.NetManager.LocalPlayerID;
		if (playerID.HasValue && playerID.GetValueOrDefault() == localPlayerID && IsFormation && Ship.Commands.CurDisplayedCommand == this)
		{
			Ship leadShip = GetLeadShipConfirmed();
			if (leadShip.Commands.CurDisplayedCommand is AttackCommand atkCmd && atkCmd.IsValid() && atkCmd.Target.CanBeAttackedBy(Ship) && leadShip.DetWorldCenter.DistanceTo(atkCmd.Target.DetWorldCenter) <= atkCmd.FollowRadius + leadShip.WorldBoundingRadius + atkCmd.TargetRadius)
			{
				AttackCommand newCmd = new AttackCommand(Ship, Ship.Commands.AllocLocalCommandID(), atkCmd.Target, CollisionAvoidanceFlags, isTentative: false, isConfirmed: true, rotationOnly: false, WaitForCrew);
				newCmd.RevertToCommand = Clone(Ship.Commands.AllocLocalCommandID());
				Game.NetManager.EnqueueInput(new MPReplaceCommandInput(this, newCmd, playLocalSound: false));
			}
		}
	}

	/// <summary>
	/// Draws any extra underlays required by this command.
	/// </summary>
	protected override void DrawExtraUnderlays(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending, Vector2 destLoc, Direction destRot)
	{
		if (!ShouldDrawFinalDestination())
		{
			return;
		}
		origin = Target.WorldCenter;
		foreach (Command cmd in Target.Commands.DisplayedCommandsWithPending)
		{
			if (!cmd.IsValid())
			{
				continue;
			}
			using TempList<(Vector2, Direction, Time, Color)> dests = TempList<(Vector2, Direction, Time, Color)>.Alloc();
			cmd.GetWorldDestinations(dests, origin);
			foreach (var item in dests)
			{
				var (targetLoc, targetRot, timeGiven, destColor) = item;
				GetVisualDestination(destLoc, out var finalLoc, out var finalRot, targetLoc, targetRot);
				float dist = destLoc.DistanceTo(in finalLoc);
				Angle angDist = destRot.AngularDistanceTo(finalRot);
				float distFade = Mathx.InverseLerp(Rules.FadeMinDistance, Rules.FadeMaxDistance, dist);
				float angFade = Mathx.InverseLerp(Rules.FadeMinAngle, Rules.FadeMaxAngle, angDist);
				float fade = Mathx.Max(distFade, angFade);
				Color cmdColor = destColor * fade;
				float duration = Rules.FinalCircleDuration;
				Time timeSinceGiven = App.Clock.Time - timeGiven;
				if (timeSinceGiven >= 0f && timeSinceGiven <= duration)
				{
					float t = Mathx.InverseLerp(0f, duration, timeSinceGiven);
					Color color = destColor;
					color.A *= 1f - t;
					float sizeFactor = Mathx.Lerp(1f, Rules.FinalCircleGrowFactor, t);
					float radius = Ship.GetWorldBoundingRadius(1f) * sizeFactor;
					Rules.FinalCircle.Draw(finalLoc, radius, cameraScale, color);
				}
				Rules.MovePathLine.Draw(destLoc, finalLoc, cmdColor, Mathx.Min(Mathx.Pow(cameraScale, Rules.MovePathLineCamScaleExponent), cameraScale * Rules.MinMovePathLineSize));
				float halfBlinkInterval = Rules.BlinkInterval / 2f;
				Color ghostColor = cmdColor * Color.Lerp(in Rules.GhostColorFactor, in Rules.GhostBlinkColorFactor, Mathx.Blink(timeSinceGiven, halfBlinkInterval, halfBlinkInterval, Rules.BlinkCount));
				ghostColor.A *= fade;
				Ship.Renderer.DrawShipGhost(finalLoc, finalRot, ghostColor);
				destLoc = finalLoc;
				destRot = finalRot;
			}
			if (cmd is FollowCommand)
			{
				break;
			}
			origin = cmd.GetNextCommandOrigin(origin);
		}
	}

	/// <summary>
	/// Called when the target ship is about to split in two.
	/// </summary>
	private void OnTargetShipSplitting(Ship oldShip, Ship newShip)
	{
		GetDestination(out _locBeforeTargetSplit, out var _);
	}

	/// <summary>
	/// Called when the target ship has split in two.
	/// </summary>
	private void OnTargetShipSplit(Ship oldShip, Ship newShip)
	{
		if (newShip.IsSignificant && (!oldShip.IsSignificant || newShip.Parts.Mass > oldShip.Parts.Mass))
		{
			Target.StructureContiguity.ShipSplitting -= OnTargetShipSplitting;
			Target.StructureContiguity.ShipSplit -= OnTargetShipSplit;
			UnregisterShipFollow(Target, this);
			Target = newShip;
			RegisterShipFollow(Target, this);
			Target.StructureContiguity.ShipSplitting += OnTargetShipSplitting;
			Target.StructureContiguity.ShipSplit += OnTargetShipSplit;
			if (AdjustmentCommand != null)
			{
				((FollowCommand)AdjustmentCommand).Target = newShip;
			}
		}
		FollowRadius = _locBeforeTargetSplit.DistanceTo(Target.DetWorldCenter);
		if (FollowAngle.HasValue)
		{
			FollowAngle = Target.DetWorldCenter.DirectionTo(in _locBeforeTargetSplit);
			if (!UseWorldRelativeFollowAngle)
			{
				FollowAngle -= (Angle)Target.DetRotation;
			}
		}
	}

	/// <summary>
	/// Returns the base color to use for this command.
	/// </summary>
	protected override Color GetCommandColor()
	{
		return Settings.GetCurrentPlayerColor();
	}

	/// <summary>
	/// Called while the player is hold-click-adjusting the command.
	/// </summary>
	protected override void OnHoldClickAdjusting(bool isTentative)
	{
		if (RotationMode != FollowRotationMode.TargetRotationRelative)
		{
			RotationMode = FollowRotationMode.TargetRotationRelative;
			Rotation = Target.FlightDirection - (Angle)Ship.FlightDirection;
		}
	}

	/// <summary>
	/// Returns whether this command should draw its destination relative to the destination of its follow target.
	/// </summary>
	private bool ShouldDrawFinalDestination()
	{
		if (IsFormation && Target.Commands.CurDisplayedCommand != null)
		{
			return Sim.PlayerInput.IsShipSelected(Target);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this command should prefer to use a world-relative follow angle.
	/// </summary>
	protected override bool PreferWorldRelativeFollowAngle()
	{
		if ((bool)Inputs.Game.WorldRelativeFollowAngle == Settings.PreferWorldRelativeFollowAngle)
		{
			return !HasTarget;
		}
		return true;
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

	/// <summary>
	/// Returns the current predicted time at which the ship will arrive at this command's destination.
	/// </summary>
	protected override float GetPredictedArrivalTime(Command whoIsAsking)
	{
		if (whoIsAsking.Ship != Target)
		{
			return base.GetPredictedArrivalTime(whoIsAsking);
		}
		if (!_wasAdjustingPosition)
		{
			return float.PositiveInfinity;
		}
		var (targetDestLoc, targetDestRot) = whoIsAsking.GetDestination();
		GetDestination(out var dest, out var _, targetDestLoc, targetDestRot);
		Vector2 delta = dest - Ship.DetWorldCenter;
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
	/// Returns the intended rotation of the target ship.
	/// </summary>
	protected override Direction GetTargetIntendedRotation()
	{
		Direction? rot;
		if (Target.Metadata.Team == Ship.Metadata.Team)
		{
			Command cmd = Target.Commands.CurConfirmedCommand;
			if (cmd != null)
			{
				if (cmd is FollowCommand fc && fc.IsFollowingConfirmed(Ship))
				{
					return Target.DetRotation;
				}
				rot = cmd.GetCurrentIntendedRotation();
				if (rot.HasValue)
				{
					if (_targetIntendedRotation.HasValue)
					{
						rot = ((!((float)rot.Value.AngularDistanceTo(_targetIntendedRotation.Value) < (float)rot.Value.AngularDistanceTo(Target.DetRotation))) ? new Direction?(Target.DetRotation) : new Direction?(_targetIntendedRotation.Value));
					}
					else
					{
						rot = Target.DetRotation;
					}
				}
				else
				{
					rot = _targetIntendedRotation ?? Target.DetRotation;
				}
				goto IL_013d;
			}
		}
		rot = Target.DetRotation;
		goto IL_013d;
		IL_013d:
		return rot.Value;
	}

	/// <summary>
	/// Returns the intended interpolated rotation of the target ship.
	/// </summary>
	protected override Direction GetTargetIntendedVisualRotation()
	{
		Direction? rot;
		if (Target.Metadata.Team == Ship.Metadata.Team)
		{
			Command cmd = Target.Commands.CurConfirmedCommand;
			if (cmd != null)
			{
				if (cmd is FollowCommand fc && fc.IsFollowingDisplayed(Ship))
				{
					return Target.Rotation;
				}
				rot = cmd.GetCurrentIntendedRotation();
				if (rot.HasValue)
				{
					if (_targetIntendedRotation.HasValue)
					{
						rot = ((!((float)rot.Value.AngularDistanceTo(_targetIntendedRotation.Value) < (float)rot.Value.AngularDistanceTo(Target.Rotation))) ? new Direction?(Target.Rotation) : new Direction?(_targetIntendedRotation.Value));
					}
					else
					{
						rot = Target.Rotation;
					}
				}
				else
				{
					rot = _targetIntendedRotation ?? Target.Rotation;
				}
				goto IL_013d;
			}
		}
		rot = Target.Rotation;
		goto IL_013d;
		IL_013d:
		return rot.Value;
	}

	/// <summary>
	/// Registers the specified FollowCommand as following the specified ship.
	/// </summary>
	private static void RegisterShipFollow(Ship ship, FollowCommand fc)
	{
		List<FollowCommand> list = s_followsForShips.GetOrCreateValue(ship);
		list.Add(fc);
	}

	/// <summary>
	/// Unregisters the specified FollowCommand as following the specified ship.
	/// </summary>
	private static void UnregisterShipFollow(Ship ship, FollowCommand fc)
	{
		if (!s_followsForShips.TryGetValue(ship, out List<FollowCommand> list))
		{
			throw new InvalidOperationException("Ship didn't have any follow commands registered.");
		}
		if (!list.Remove(fc))
		{
			throw new InvalidOperationException("Follow command wasn't registered on the ship.");
		}
	}
}
