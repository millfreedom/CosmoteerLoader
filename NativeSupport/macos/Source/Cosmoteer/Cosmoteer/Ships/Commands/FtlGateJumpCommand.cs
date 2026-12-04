using System.Collections.Generic;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Ships.Special;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Commands;

/// <summary>
/// A command to spool up the FTL drives and initiate a jump to another sector.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FtlGateJump")]
internal class FtlGateJumpCommand : BaseFollowCommand
{
	/// <summary>
	/// Gets the rules for this FtlGateJumpCommand.
	/// </summary>
	public override FtlGateJumpCommandRules Rules => GameApp.Rules.Commands.FtlGateJump;

	/// <summary>
	/// Gets whether the ship should be prepping for FTL jump.
	/// </summary>
	public bool PreparingToJump => _adjustingPosition;

	/// <summary>
	/// Gets the destination map node to which the commanded ship will jump.
	/// </summary>
	public MapNode? DestinationNode => FtlGate.GetGate(Target)?.DestinationNode;

	/// <summary>
	/// Gets the distance from this command to its destination.
	/// The final destination is in a different galaxy. We assume it to be a large number.
	/// </summary>
	public override float DistToFinalDest => float.MaxValue;

	/// <summary>
	/// Creates a new FtlGateJumpCommand for the specified ship.
	/// </summary>
	public FtlGateJumpCommand(Ship ship, CommandID id, Ship gateShip, CollisionAvoidanceFlags collisionAvoidance, bool isTentative, bool waitForCrew = false)
		: base(ship, id, gateShip, collisionAvoidance, isTentative, waitForCrew)
	{
		FollowRadius = Mathx.Min(ship.WorldBoundingRadius + gateShip.WorldBoundingRadius + Rules.DefaultDistRadiusFactor * Mathx.Max(ship.WorldBoundingRadius, gateShip.WorldBoundingRadius), ship.DetWorldCenter.DistanceTo(Target.DetWorldCenter));
		Rotation = gateShip.FlightDirection - (float)ship.FlightDirection;
		RotationMode = FollowRotationMode.TargetRotationRelative;
	}

	/// <summary>
	/// Reads an FtlGateJumpCommand from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	public FtlGateJumpCommand(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Returns whether this command is currently valid.
	/// </summary>
	public override bool IsValid()
	{
		if (!base.IsValid() || !Ship.Ftl.HasFtlDrives)
		{
			return false;
		}
		if (!GameApp.IsDemo && IsConfirmed && Ship.IsHumanPlayerShip && Game != null)
		{
			if (Game.DestinationMapNode.Confirmed == null)
			{
				return false;
			}
			if (Game.Map.Nodes.GetFirstNodeInPathTo(Game.DestinationMapNode.Confirmed, requireJumpable: true) != DestinationNode)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Gets the world-relative destinations (location and rotation) of this command.
	/// </summary>
	public override void GetWorldDestinations(List<(Vector2 Location, Direction Rotation, Time TimeGiven, Color Color)> dests, Vector2 origin)
	{
		if (AdjustmentCommand != null)
		{
			((FtlGateJumpCommand)AdjustmentCommand).GetWorldDestinations(dests, origin);
			return;
		}
		GetVisualDestination(Ship.WorldCenter, out var loc, out var rot);
		dests.Add((loc, rot, PlayerTimeGiven, GetCommandColor()));
	}

	/// <summary>
	/// Returns whether an icon and distance should be shown on the ship card and, if true, outputs the desired icon and distance.
	/// </summary>
	public override bool TryGetIconInfo(out ISprite icon, out float value, out IconValueMode mode)
	{
		if (!PreparingToJump)
		{
			return base.TryGetIconInfo(out icon, out value, out mode);
		}
		icon = Rules.FtlReadinessIcon;
		value = Ship.Ftl.FtlReadinessProgress;
		mode = IconValueMode.Percentage;
		return true;
	}

	/// <summary>
	/// Called by the CommandManager when this command's simulation effects have been activated.
	/// </summary>
	protected override void EnqueuedConfirmed()
	{
		base.EnqueuedConfirmed();
		MapNode dest;
		if (!GameApp.IsDemo && Ship.IsHumanPlayerShip && Game != null)
		{
			dest = DestinationNode;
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
	/// Draws the underlay for this command.
	/// </summary>
	/// <param name="isPending">True if this command is pending and hasn't yet been given to its ship.</param>
	protected override void DrawUnderlayImpl(Vector2 origin, Vector2 worldMouseLoc, float cameraScale, float pixelToWorldScale, bool isPending)
	{
		base.DrawUnderlayImpl(origin, worldMouseLoc, cameraScale, pixelToWorldScale, isPending);
		if (PreparingToJump)
		{
			MapNode dest = DestinationNode;
			if (dest != null)
			{
				Color color = Color.Lerp(in Color.White, in Rules.CourseLinePulseColorFactor, Mathx.Wave(App.Clock.Time, Rules.CourseLinePulseInterval));
				Direction dir = Game.CurrentMapNode.Location.DirectionTo(dest.Location);
				Rules.CourseLine.Draw(Ship.WorldCenter, Ship.WorldCenter + Vector2.FromAngle(dir) * 100f * cameraScale, color, Sim.Camera.UniformScale, (float)(-App.Clock.Time) * Rules.CourseLineUOffsetSpeed * cameraScale);
			}
		}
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
	/// Returns the base color to use for this command.
	/// </summary>
	protected override Color GetCommandColor()
	{
		return Rules.CommandColor;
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
		return false;
	}

	/// <summary>
	/// Returns whether the commanded ship should "orbit" around its target or head straight to it.
	/// </summary>
	protected override bool ShouldUseOrbitMode()
	{
		return false;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	protected override Command CloneSubclass(CommandID newID)
	{
		return new FtlGateJumpCommand(Ship, newID, Target, CollisionAvoidanceFlags, isTentative: false)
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
}
