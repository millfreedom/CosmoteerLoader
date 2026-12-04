using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Removes a command for a ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "RemoveCommand")]
internal class MPRemoveCommandInput : MPInput
{
	/// <summary>
	/// Gets the ship whose command is being removed.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the ID of th command being removed.
	/// </summary>
	[Serialize]
	public CommandID CommandID { get; private set; }

	/// <summary>
	/// Gets whether any salvage jobs set to auto-cancel should indeed be canceled.
	/// </summary>
	[Serialize]
	public bool AutoCancelSalvageJobs { get; private set; }

	/// <summary>
	/// Creates a new MPRemoveCommandInput that removes the specified command from the specified ship.
	/// </summary>
	public MPRemoveCommandInput(Ship ship, CommandID commandID, bool autoCancelSalvageJobs)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		CommandID = commandID;
		AutoCancelSalvageJobs = autoCancelSalvageJobs;
	}

	/// <summary>
	/// Creates a new MPRemoveCommandInput that removes the specified command from its ship.
	/// </summary>
	public MPRemoveCommandInput(Command command, bool autoCancelSalvageJobs)
	{
		if (command == null)
		{
			throw new ArgumentNullException("command");
		}
		Ship = command.Ship;
		CommandID = command.UniqueID;
		AutoCancelSalvageJobs = autoCancelSalvageJobs;
	}

	/// <summary>
	/// Returns an MPInput that clears all commands on the specified ship.
	/// </summary>
	public static MPInput ClearCommands(Ship ship, bool autoCancelSalvageJobs)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		MPMultiInput ret = new MPMultiInput();
		foreach (Command c in ship.Commands)
		{
			ret.SubInputs.Add(new MPRemoveCommandInput(c, autoCancelSalvageJobs));
		}
		return ret;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		if (Ship != null && Ship.ExistsInSim(game.Sim))
		{
			Command c = Ship.Commands[CommandID];
			if (c != null)
			{
				Ship.Commands.SetDisplayed(c, displayed: false);
			}
			if (AutoCancelSalvageJobs)
			{
				Ship.Resources.AutoCancelJobs(confirmed: false);
			}
		}
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship == null)
		{
			return;
		}
		if (force || (Ship.Commands.CanExecuteCommandsFrom(playerIndex) && Ship.ExistsInSim(game.Sim)))
		{
			Command c = Ship.Commands[CommandID];
			if (c != null)
			{
				Ship.Commands.RemoveCommand(c);
			}
			if (AutoCancelSalvageJobs)
			{
				Ship.Resources.AutoCancelJobs(confirmed: true);
			}
		}
		else
		{
			Command c2 = Ship.Commands[CommandID];
			if (c2 != null)
			{
				Ship.Commands.SetDisplayed(c2, displayed: true);
			}
		}
	}
}
