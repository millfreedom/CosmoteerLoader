using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Executed when a player has left the game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "PlayerLeft")]
internal class MPPlayerLeftInput : MPInput
{
	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		game.RemoveHumanPlayerIndex(playerID, disconnected: true);
		game.Sim.Mode.OnPlayerLeft(playerIndex, playerID);
		game.Mode.OnPlayerLeft(playerIndex, playerID);
	}
}
