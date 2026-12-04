using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Elimination;

/// <summary>
/// The base class for PvP elimination-style initialization objects.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Elimination")]
internal class EliminationInit : PvpInit
{
	[Serialize]
	public float DestructionGoal;

	/// <summary>
	/// Initializes a new EliminationInit.
	/// </summary>
	public EliminationInit(List<MPPlayerInit> mpPlayers, ulong randSeed, int teams, float gameSpeed, GameSpeedControl gameSpeedControl, Time timeLimit, int asteroidDensityIndex, int nebulasTypeIndex, float perimeterDistance, bool shrinkingPerimeter, bool fogOfWar, float fleetDistance, bool friendlyFire, bool shipConstruction, bool resourceDrops, float destructionGoal)
		: base(mpPlayers, randSeed, teams, gameSpeed, gameSpeedControl, timeLimit, asteroidDensityIndex, nebulasTypeIndex, perimeterDistance, shrinkingPerimeter, fogOfWar, fleetDistance, friendlyFire, shipConstruction, resourceDrops)
	{
		DestructionGoal = destructionGoal;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		return new GameRoot((GameRoot g) => new EliminationGameModeManager(g, this), netManager);
	}
}
