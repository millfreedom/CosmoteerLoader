using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// The base class for PvP domination-style initialization objects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Domination")]
internal class DominationInit : PvpInit
{
	[Serialize]
	public int MapStyleIndex;

	[Serialize]
	public int MaxFleetValue;

	[Serialize]
	public int MinShipValue;

	[Serialize]
	public int TeamFunds;

	[Serialize]
	public int BasicIncome;

	[Serialize]
	public int CapturePointIncome;

	[Serialize]
	public bool ShareTeamFunds;

	[Serialize]
	public bool AllowChangeShips;

	[Serialize]
	public bool AllowIllegalShips;

	[Serialize]
	public bool SpawnAsteroids;

	public DominationMapRules MapStyle => GameApp.Rules.DominationMode.MapStyles[MapStyleIndex];

	/// <summary>
	/// Initializes a new DominationInit.
	/// </summary>
	public DominationInit(List<MPPlayerInit> mpPlayers, ulong randSeed, int teams, float gameSpeed, GameSpeedControl gameSpeedControl, Time timeLimit, int nebulasTypeIndex, float perimeterDistance, bool fogOfWar, bool friendlyFire, bool shipConstruction, bool resourceDrops, int mapStyleIndex, int maxFleetValue, int minShipValue, int teamFunds, int basicIncome, int capturePointIncome, bool shareTeamFunds, bool allowChangeShips, bool allowIllegalShips, bool spawnAsteroids)
		: base(mpPlayers, randSeed, teams, gameSpeed, gameSpeedControl, timeLimit, 0, nebulasTypeIndex, perimeterDistance, shrinkingPerimeter: false, fogOfWar, 0f, friendlyFire, shipConstruction, resourceDrops)
	{
		MapStyleIndex = mapStyleIndex;
		MaxFleetValue = maxFleetValue;
		MinShipValue = minShipValue;
		TeamFunds = teamFunds;
		BasicIncome = basicIncome;
		CapturePointIncome = capturePointIncome;
		ShareTeamFunds = shareTeamFunds;
		AllowChangeShips = allowChangeShips;
		AllowIllegalShips = allowIllegalShips;
		SpawnAsteroids = spawnAsteroids;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		return new GameRoot((GameRoot g) => new DominationGameModeManager(g, this), netManager);
	}
}
