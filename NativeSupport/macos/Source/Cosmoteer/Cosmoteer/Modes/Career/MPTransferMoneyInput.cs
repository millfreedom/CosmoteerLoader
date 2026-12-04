using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Transfers money from one player to another.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TransferMoney")]
internal class MPTransferMoneyInput : MPInput
{
	/// <summary>
	/// Gets the amount of money to transfer.
	/// </summary>
	[Serialize]
	public int Amount { get; private set; }

	/// <summary>
	/// Gets the ID of the player to transfer money to.
	/// </summary>
	[Serialize]
	public MessengerID ToPlayerID { get; private set; }

	/// <summary>
	/// Creates a new MPTransferMoneyInput that transfers the specified amount of money to the specified player.
	/// </summary>
	public MPTransferMoneyInput(int amount, MessengerID toPlayerID)
	{
		if (amount <= 0)
		{
			throw new ArgumentOutOfRangeException("amount");
		}
		Amount = amount;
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
		if (Amount > 0 && game.TryGetPlayerState(playerID, out PlayerState fromPlayerState, deterministic: true) && game.TryGetPlayerState(ToPlayerID, out PlayerState toPlayerState, deterministic: true) && Amount <= fromPlayerState.Money)
		{
			fromPlayerState.AddMoney(-Amount);
			toPlayerState.AddMoney(Amount);
		}
	}
}
