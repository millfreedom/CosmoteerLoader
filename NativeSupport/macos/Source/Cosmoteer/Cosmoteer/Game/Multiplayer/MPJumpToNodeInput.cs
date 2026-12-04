using System;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Commands;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Initiates a creative mode free node jump to another map node.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "JumpToNode")]
internal class MPJumpToNodeInput : MPInput
{
	/// <summary>
	/// Gets the MapNode to which we are jumping.
	/// </summary>
	[Serialize]
	public MapNode Destination { get; private set; }

	/// <summary>
	/// Creates a new MPJumpToNodeInput.
	/// </summary>
	public MPJumpToNodeInput(MapNode dest)
	{
		if (dest == null)
		{
			throw new ArgumentNullException("dest");
		}
		Destination = dest;
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override async void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		if (game.IsDoingNodeJump || game.Gui.OngoingVotes.Count > 0)
		{
			return;
		}
		if (game.NetManager is BaseMPManager mpm && game.HumanPlayerCount > 1)
		{
			string name = ((!mpm.TryGetPlayer(playerID, out MPPlayer p)) ? Strings.GetText("Misc/Unknown") : p.Name);
			CommandID voteID = mpm.AllocGlobalVoteID();
			string desc = Strings.FormatText("CreativeMode/GotoNodeVoteFmt", name, Destination.Name);
			if (await VoteWindow.ShowVote(game, voteID, VoteWindow.VoteMode.Unanimous, desc, playerID) == VoteWindow.VoteResult.Failed)
			{
				return;
			}
		}
		if (!game.IsDoingNodeJump)
		{
			while (game.IsGameSavingBlocked)
			{
				game.Sim.IsPaused = new MPValue<bool>(value: false);
				await game.NetManager.UntilTick();
			}
			if (!game.IsDoingNodeJump && (!GameApp.IsDemo || Destination == game.CurrentMapNode))
			{
				await game.JumpToNode(Destination, doFtlAnimation: false);
			}
		}
	}
}
