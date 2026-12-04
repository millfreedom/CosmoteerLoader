using System.Runtime.CompilerServices;
using Cosmoteer.Input;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Windows;

namespace Cosmoteer.Game.SelectionStates;

/// <summary>
/// Allows the player to rotate a ship in place without moving.
/// </summary>
internal class RotateCommandState : BaseCommandState<Command>
{
	private readonly ConditionalWeakTable<Command, Command?> _correspondingCommands = new ConditionalWeakTable<Command, Command>();

	/// <summary>
	/// Creates a new RotateCommandState.
	/// </summary>
	/// <param name="game"></param>
	public RotateCommandState(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Updates the pending command for the specified ship.
	/// </summary>
	/// <param name="command">The pending command to use for the specified ship, or null to not give the ship a pending command.</param>
	protected override void UpdatePendingCommand(Ship ship, ref Command? command)
	{
		if (Inputs.General.UIEitherClick.WasDown)
		{
			return;
		}
		if (command == null || !_correspondingCommands.TryGetValue(command, out Command curCommand) || curCommand != ship.Commands.CurDisplayedCommand)
		{
			curCommand = ship.Commands.CurDisplayedCommand;
			if (!(curCommand is MoveCommand) && !(curCommand is BaseFollowCommand))
			{
				curCommand = null;
			}
			else if (!curCommand.IsValid())
			{
				curCommand = null;
			}
			command = curCommand?.Clone(ship.Commands.AllocLocalCommandID()) ?? new MoveCommand(ship, ship.Commands.AllocLocalCommandID(), null, null, CollisionAvoidanceFlags.None, isTentative: true);
			_correspondingCommands.AddOrUpdate(command, ship.Commands.CurDisplayedCommand);
			command.AdjustingSince = App.Clock.Time;
		}
		Command command2 = command;
		if (!(command2 is MoveCommand mc))
		{
			if (command2 is BaseFollowCommand fc)
			{
				ITarget rotTarget = GetRotationTarget(ship);
				if (rotTarget != null && rotTarget != fc.Target)
				{
					fc.RotationMode = FollowRotationMode.FollowAngleRelative;
					fc.RotationTarget = rotTarget;
				}
				else
				{
					fc.RotationMode = ((BaseFollowCommand)curCommand).RotationMode;
					fc.RotationTarget = null;
				}
				fc.PointAtVisualLoc(rotTarget?.WorldCenter ?? Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc);
			}
		}
		else
		{
			mc.PointAtVisualLoc((mc.RotationTarget = GetRotationTarget(ship))?.WorldCenter ?? Game.Gui.Minimap.WorldMouseLoc ?? Sim.WorldMouseLoc);
		}
	}

	/// <summary>
	/// Called to adjust a command while the user is holding the mouse button.
	/// </summary>
	protected override void HoldClickAdjustCommand(Command cmd, Vector2 worldMouseLoc, Vector2 screenMouseLoc, Vector2 originScreenMouseLoc)
	{
		if (!(cmd is MoveCommand mc))
		{
			if (cmd is BaseFollowCommand fc && screenMouseLoc.DistanceSquaredTo(in originScreenMouseLoc) >= (fc.Rules.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared())
			{
				fc.PointAtVisualLoc(worldMouseLoc);
			}
		}
		else if (screenMouseLoc.DistanceSquaredTo(in originScreenMouseLoc) >= (mc.Rules.RightClickAdjustPixelThreshold * GuiRoot.GlobalUIScale).Squared())
		{
			mc.PointAtVisualLoc(worldMouseLoc);
		}
	}

	/// <summary>
	/// Returns the rotation target.
	/// </summary>
	private ITarget? GetRotationTarget(Ship sourceShip)
	{
		if ((bool)Inputs.Game.SelectParts)
		{
			Part part = Sim.PlayerInput.GetPartUnderCursor();
			if (part == null || part.Ship == sourceShip)
			{
				return null;
			}
			return part;
		}
		CommandContext context = Game.Gui.UICommandContext ?? Sim.PlayerInput.GetCommandContext(allowShip: true, allowPart: false, allowNugget: false);
		Ship targetShip = (context as CommandContext.ShipContext)?.Ship;
		if (targetShip == null || targetShip == sourceShip)
		{
			return null;
		}
		return targetShip;
	}

	/// <summary>
	/// Returns whether this state is updating a command instead of adding a new command.
	/// </summary>
	protected override bool UseUpdateMode(Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether any movement commands should be separated from each other.
	/// </summary>
	protected override bool SeparateMoveCommands()
	{
		return false;
	}

	/// <summary>
	/// Returns the cursor to use while in this state, or null to use the default cursor.
	/// </summary>
	protected override Cursor GetCursor()
	{
		return Game.Gui.Rules.RotateCursor;
	}

	/// <summary>
	/// Returns whether the state should be kept active when a command is issued.
	/// </summary>
	protected override bool ShouldKeepStateActive()
	{
		if (!base.ShouldKeepStateActive())
		{
			return Inputs.Game.Rotate;
		}
		return true;
	}
}
