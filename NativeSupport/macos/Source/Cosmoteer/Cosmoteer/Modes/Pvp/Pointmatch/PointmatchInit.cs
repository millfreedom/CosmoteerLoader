using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch;

/// <summary>
/// The base class for PvP pointmatch-style initialization objects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PointmatchInit : PvpInit
{
	[Serialize]
	public int TeamFunds;

	[Serialize]
	public bool ShareTeamFunds;

	[Serialize]
	public bool AllowChangeShips;

	[Serialize]
	public int MaxShipsPerPlayer;

	[Serialize]
	public int MaxShipValue;

	[Serialize]
	public bool AllowIllegalShips;

	[Serialize]
	public int GoalPoints;

	/// <summary>
	/// Initializes a new PointmatchInit.
	/// </summary>
	protected PointmatchInit(List<MPPlayerInit> mpPlayers, ulong randSeed, int teams, float gameSpeed, GameSpeedControl gameSpeedControl, Time timeLimit, int asteroidDensityIndex, int nebulasTypeIndex, float perimeterDistance, bool shrinkingPerimeter, bool fogOfWar, float fleetDistance, bool friendlyFire, bool shipConstruction, bool resourceDrops, int teamFunds, bool shareTeamFunds, bool allowChangeShips, int maxShipPerPlayer, int maxShipValue, bool allowIllegalShips, int goalPoints)
		: base(mpPlayers, randSeed, teams, gameSpeed, gameSpeedControl, timeLimit, asteroidDensityIndex, nebulasTypeIndex, perimeterDistance, shrinkingPerimeter, fogOfWar, fleetDistance, friendlyFire, shipConstruction, resourceDrops)
	{
		TeamFunds = teamFunds;
		ShareTeamFunds = shareTeamFunds;
		AllowChangeShips = allowChangeShips;
		MaxShipsPerPlayer = maxShipPerPlayer;
		MaxShipValue = maxShipValue;
		AllowIllegalShips = allowIllegalShips;
		GoalPoints = goalPoints;
	}
}
