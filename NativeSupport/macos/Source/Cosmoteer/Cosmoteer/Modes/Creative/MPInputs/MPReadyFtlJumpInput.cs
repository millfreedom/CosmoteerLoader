using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Creative.MPInputs;

/// <summary>
/// Marks the sending player as being ready for an FTL jump.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ReadyFtlJump")]
internal class MPReadyFtlJumpInput : MPInput
{
	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (game.DestinationMapNode.Confirmed != null && !game.IsDoingNodeJump)
		{
			game.PlayersReadyToJump.Add(playerID);
			if (_AllPlayersReadyToJump())
			{
				game.DoHumanPlayersFtlJump();
			}
		}
		bool _AllPlayersReadyToJump()
		{
			foreach (MessengerID id in game.HumanPlayersByID.Keys)
			{
				if (!game.PlayersReadyToJump.Contains(id))
				{
					return false;
				}
			}
			return true;
		}
	}
}
