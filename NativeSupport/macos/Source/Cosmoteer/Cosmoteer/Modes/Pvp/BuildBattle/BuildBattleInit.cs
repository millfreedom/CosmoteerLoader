using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// The base class for PvP BuildBattle-style initialization objects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BuildBattle")]
internal class BuildBattleInit : PvpInit
{
	public const int MAX_ROUNDS = 17;

	[Serialize]
	public int MapStyleIndex;

	[Serialize]
	public Time[] BuildTimeLimits;

	[Serialize]
	public Time BattleTimeLimit;

	[Serialize]
	public int[] FundsPerRound;

	[Serialize]
	public int AdditionalUnlockCost;

	[Serialize]
	public int CapturePointIncome;

	[Serialize]
	public int VictoryPointLimit;

	[Serialize]
	public bool MirrorTechOfferings;

	[Serialize]
	public bool AIControlledBattles;

	[Serialize]
	public bool AllowShipLoading;

	[Serialize]
	public float BattleGameSpeed;

	public int GetMaxRoundsThisGame
	{
		get
		{
			int teams = ((Teams > 0) ? Teams : Enumerable.Count(MPPlayers, (MPPlayerInit p) => !p.IsObserver));
			return (VictoryPointLimit - 1) * teams + 1;
		}
	}

	/// <summary>
	/// Gets the battle phase time limit of the round, which is the set real-world TimeLimit multiplied with the GameSpeed.
	/// </summary>
	public Time GetBattleTotalTime => (float)BattleTimeLimit * GameSpeed;

	/// <summary>
	/// Initializes a new BuildBattleInit.
	/// </summary>
	public BuildBattleInit(List<MPPlayerInit> mpPlayers, ulong randSeed, int teams, Time[] buildTimeLimits, Time battleTimeLimit, int asteroidDensityIndex, int nebulasTypeIndex, float gameSpeed, float perimeterDistance, bool fogOfWar, float fleetDistance, bool friendlyFire, int[] fundsPerRound, int additionalUnlockCost, int capturePointIncome, int victoryPointLimit, bool mirrorTechOfferings, bool aiControlledBattles, bool allowShipLoading)
		: base(mpPlayers, randSeed, teams, gameSpeed, GameSpeedControl.Disabled, 1f, asteroidDensityIndex, nebulasTypeIndex, perimeterDistance, shrinkingPerimeter: true, fogOfWar, fleetDistance, friendlyFire, shipConstruction: true, resourceDrops: false)
	{
		BuildTimeLimits = buildTimeLimits;
		BattleTimeLimit = battleTimeLimit;
		FundsPerRound = fundsPerRound;
		AdditionalUnlockCost = additionalUnlockCost;
		CapturePointIncome = capturePointIncome;
		VictoryPointLimit = victoryPointLimit;
		MirrorTechOfferings = mirrorTechOfferings;
		AIControlledBattles = aiControlledBattles;
		AllowShipLoading = allowShipLoading;
	}

	/// <summary>
	/// Gets the build phase time limit of the round, which is the set real-world TimeLimit for that specific round multiplied with the GameSpeed.
	/// </summary>
	public Time GetBuildTotalTime(int round)
	{
		return (float)BuildTimeLimits[round] * GameApp.Rules.BuildBattleMode.BuildGameSpeed;
	}

	/// <summary>
	/// Gets the max allowed victory points for a certain team count.
	/// </summary>
	public static int GetMaxVictoryPointsForTeams(int teamCount)
	{
		if (teamCount == 0 || teamCount > 4)
		{
			return 3;
		}
		if (teamCount >= 3)
		{
			return 5;
		}
		return 7;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		return new GameRoot((GameRoot g) => new BuildBattleGameModeManager(g, this), netManager);
	}
}
