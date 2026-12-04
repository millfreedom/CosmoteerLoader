using System;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Adjusts the commands of a ship as appropriate for the lead ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "MakeLeadShip")]
internal class MPMakeLeadShipInput : MPInput
{
	/// <summary>
	/// Gets the ship which will be the lead ship.
	/// </summary>
	[Serialize]
	public Ship Ship { get; private set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty => Ship == null;

	/// <summary>
	/// Creates a new MPMakeLeadShipInput that adjusts the commands of the specified ship.
	/// </summary>
	public MPMakeLeadShipInput(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (!force && (Ship == null || !Ship.Commands.CanExecuteCommandsFrom(playerIndex) || !Ship.ExistsInSim(game.Sim)))
		{
			return;
		}
		foreach (Command c in Ship.Commands.ConfirmedCommands)
		{
			if (c.RevertToCommand is FollowCommand { IsFormation: not false })
			{
				c.RevertToCommand = null;
			}
		}
	}
}
