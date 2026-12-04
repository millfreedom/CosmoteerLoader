using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch.Arena;

/// <summary>
/// Stores information needed to initialize a multiplayer arena game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Arena")]
internal class ArenaInit : PointmatchInit
{
	/// <summary>
	/// Initializes a new ArenaInit.
	/// </summary>
	public ArenaInit(List<MPPlayerInit> mpPlayers, ulong randSeed, int teams, float gameSpeed, GameSpeedControl gameSpeedControl, Time timeLimit, int asteroidDensityIndex, int nebulasTypeIndex, float perimeterDistance, bool shrinkingPerimeter, bool fogOfWar, float fleetDistance, bool friendlyFire, bool shipConstruction, bool resourceDrops, int teamFunds, bool shareTeamFunds, bool allowChangeShips, int maxShipPerPlayer, int maxShipValue, bool allowIllegalShips, int goalPoints)
		: base(mpPlayers, randSeed, teams, gameSpeed, gameSpeedControl, timeLimit, asteroidDensityIndex, nebulasTypeIndex, perimeterDistance, shrinkingPerimeter, fogOfWar, fleetDistance, friendlyFire, shipConstruction, resourceDrops, teamFunds, shareTeamFunds, allowChangeShips, maxShipPerPlayer, maxShipValue, allowIllegalShips, goalPoints)
	{
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		return new GameRoot((GameRoot g) => new ArenaGameModeManager(g, this), netManager);
	}
}
