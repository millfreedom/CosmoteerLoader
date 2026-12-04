using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling;
using Halfling.Geometry;
using Halfling.Timing;
using Halfling.Windows;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the user to issue a strafe (move without rotation) command to the selected ships.
/// </summary>
internal class StrafeCommandState : BaseCommandState<MoveCommand>
{
	/// <summary>
	/// Creates a new StrafeCommandState.
	/// </summary>
	public StrafeCommandState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Updates the pending command for the specified ship.
	/// </summary>
	/// <param name="command">The pending command to use for the specified ship, or null to not give the ship a pending command.</param>
	protected override void UpdatePendingCommand(Ship ship, ref MoveCommand? command)
	{
		if (command == null)
		{
			command = new MoveCommand(ship, ship.Commands.AllocLocalCommandID(), null, null, CollisionAvoidanceFlags.None, isTentative: true, forceDestinationRotation: true);
		}
		Vector2 loc = Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc;
		command.Location = loc;
		command.OriginalLocation = loc;
		command.CollisionAvoidanceFlags = Command.GetDesiredCollisionAvoidanceFlags();
		MoveCommand moveCommand = command;
		Time? adjustingSince = moveCommand.AdjustingSince;
		Time valueOrDefault = adjustingSince.GetValueOrDefault();
		if (!adjustingSince.HasValue)
		{
			valueOrDefault = App.Clock.Time;
			Time? adjustingSince2 = valueOrDefault;
			moveCommand.AdjustingSince = adjustingSince2;
		}
	}

	/// <summary>
	/// Allows the derived class to perform any final modifications before the specified command is executed.
	/// </summary>
	protected override void FinalizeCommand(ref MoveCommand command)
	{
		MoveCommand moveCommand = command;
		Direction? rotation = moveCommand.Rotation;
		Direction valueOrDefault = rotation.GetValueOrDefault();
		if (!rotation.HasValue)
		{
			valueOrDefault = command.Ship.DetRotation;
			Direction? rotation2 = valueOrDefault;
			moveCommand.Rotation = rotation2;
		}
	}

	/// <summary>
	/// Returns the cursor to use while in this state, or null to use the default cursor.
	/// </summary>
	protected override Cursor GetCursor()
	{
		return Game.Gui.Rules.StrafeCursor;
	}

	/// <summary>
	/// Returns whether the state should be kept active when a command is issued.
	/// </summary>
	protected override bool ShouldKeepStateActive()
	{
		if (!base.ShouldKeepStateActive())
		{
			return Inputs.Game.Strafe;
		}
		return true;
	}
}
