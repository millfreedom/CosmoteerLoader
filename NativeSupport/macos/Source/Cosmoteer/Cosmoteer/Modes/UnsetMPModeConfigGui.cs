using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Graphics;

namespace Cosmoteer.Modes;

/// <summary>
/// The implementation of MPModeConfigGui that is used until the game mode is set.
/// </summary>
internal class UnsetMPModeConfigGui : MPModeConfigGui
{
	/// <summary>
	/// Gets the icon for this game mode.
	/// </summary>
	public override ISprite Icon
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets the maximum number of players that are allowed to join the game.
	/// </summary>
	public override int MaxPlayers => 8;

	/// <summary>
	/// Gets whether A.I. players are allowed in the game.
	/// </summary>
	public override bool AllowAIPlayers => true;

	/// <summary>
	/// Creates a new UnsetMPModeConfigGui.
	/// </summary>
	public UnsetMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo)
	{
	}

	/// <summary>
	/// Returns the team to which a newly-joined player should be assigned.
	/// </summary>
	public override int GetNewPlayerTeam()
	{
		return 0;
	}

	/// <summary>
	/// Returns the maximum number of ships that the specified player can select.
	/// </summary>
	public override int GetMaxShipsForPlayer(IPlayerInfo player)
	{
		return 0;
	}

	/// <summary>
	/// Returns whether the local player can assign the specified other player's ships.
	/// </summary>
	public override bool CanAssignPlayerShips(IPlayerInfo player)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified player can assign the specified other player's ships.
	/// </summary>
	public override bool CanPlayerAssignShips(IPlayerInfo fromPlayer, IPlayerInfo forPlayer)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the local player can see the specified other player's ships.
	/// </summary>
	public override bool CanSeePlayerShips(IPlayerInfo player)
	{
		return false;
	}

	/// <summary>
	/// Returns the amount of funds that the specified player has remaining.
	/// </summary>
	public override int GetPlayerRemainingFunds(IPlayerInfo player)
	{
		return 0;
	}

	/// <summary>
	/// Returns the range of possible cost values for the specified ship slot of the specified player.
	/// </summary>
	public override Range<int> GetShipValueRange(IPlayerInfo player, int shipIndex)
	{
		return new Range<int>(0, int.MaxValue);
	}

	/// <summary>
	/// Returns whether the specified team should be displayed in the list of players.
	/// </summary>
	public override bool CanSeeTeam(int team)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified player's current team is valid.
	/// </summary>
	public override bool IsCurrentTeamValid(IPlayerInfo player)
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specified player can join the specified team.
	/// </summary>
	public override bool CanPlayerJoinTeam(IPlayerInfo player, int team, bool requestedByHost)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship is legal for the specified ship slot of the specified player.
	/// </summary>
	public override bool IsShipLegal(IPlayerInfo player, int shipIndex, Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specified player is allowed to "ready" themselves to start the game.
	/// </summary>
	public override bool CanPlayerReady(IPlayerInfo player)
	{
		return false;
	}

	/// <summary>
	/// Creates the MPGameInit for this mode and current settings and the specified list of players.
	/// </summary>
	public override GameInit CreateMPGameInit(List<MPPlayerInit> players, ulong randSeed)
	{
		throw new NotSupportedException();
	}
}
