using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Transfers control of a ship to another player.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TransferShipControl")]
internal class MPTransferShipControlInput : MPInput
{
	/// <summary>
	/// Gets the ship to be transferred.
	/// </summary>
	[Serialize]
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the ID of the player to whom control should be transferred.
	/// </summary>
	[Serialize]
	public MessengerID ToPlayerID { get; private set; }

	/// <summary>
	/// Creates a new MPTransferShipControlInput that transfers control of the specified ship to the specified player.
	/// </summary>
	public MPTransferShipControlInput(Ship ship, MessengerID toPlayerID)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
		ToPlayerID = toPlayerID;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (Ship == null || Ship.Metadata.PlayerIndex != playerIndex)
		{
			return;
		}
		int toIndex = game.GetHumanPlayerIndex(ToPlayerID, allowUnknown: true);
		if (toIndex != -5)
		{
			Ship.Metadata.PlayerIndex = toIndex;
			Ship.Metadata.OriginalPlayerIndex = toIndex;
			if (Ship.Commands.CurConfirmedCommand is DirectControlCommand dcc)
			{
				Ship.Commands.RemoveCommand(dcc);
			}
		}
	}
}
