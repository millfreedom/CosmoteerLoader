using System.Collections.Generic;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Halfling.Collections;
using Halfling.IO;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Contains initialization data for single and multiplayer career mode games.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Career")]
internal class CareerInit : GameInit
{
	[Serialize]
	public int MapSizeIndex;

	[Serialize(Optional = true)]
	public int CombatDifficultyIndex = GameApp.Rules.CareerMode.CombatDifficultyLevels.FindIndex((CombatDifficultyRules cdr) => cdr.IsDefault);

	[Serialize(Optional = true)]
	public int EconDifficultyIndex = GameApp.Rules.CareerMode.EconDifficultyLevels.FindIndex((EconDifficultyRules edr) => edr.IsDefault);

	[Serialize(Optional = true)]
	public int CrewScarcityIndex = GameApp.Rules.CareerMode.CrewScarcityLevels.FindIndex((CrewScarcityRules csr) => csr.IsDefault);

	[Serialize(Optional = true)]
	public bool DisableCrewConstruction;

	[Serialize(Optional = true)]
	public bool DisableExploration;

	[Serialize(Optional = true)]
	public bool DisableSalvaging;

	[Serialize(Optional = true)]
	public bool DisableNebulas;

	[Serialize(Optional = true)]
	public bool IronmanModeEnabled;

	[Serialize]
	public (string Name, byte[] Data)? StarterShip;

	public AbsolutePath? IronmanSaveName;

	/// <summary>
	/// Gets whether this is a team-based game.
	/// </summary>
	public override bool HasTeams => false;

	/// <summary>
	/// Creates a new CareerInit.
	/// </summary>
	public CareerInit(List<MPPlayerInit>? mpPlayers, int mapSizeIndex, int combatDifficultyIndex, int econDifficultyIndex, int crewScarcityIndex, bool disableCrewConstruction, bool disableExploration, bool disableSalvaging, bool disableNebulas, bool enableIronmanMode, AbsolutePath? ironmanSaveName, ulong randSeed, (string Name, byte[] Data)? starterShip)
		: base(mpPlayers, randSeed)
	{
		MapSizeIndex = mapSizeIndex;
		CombatDifficultyIndex = combatDifficultyIndex;
		EconDifficultyIndex = econDifficultyIndex;
		CrewScarcityIndex = crewScarcityIndex;
		DisableCrewConstruction = disableCrewConstruction;
		DisableExploration = disableExploration;
		DisableSalvaging = disableSalvaging;
		DisableNebulas = disableNebulas;
		IronmanModeEnabled = enableIronmanMode;
		IronmanSaveName = ironmanSaveName;
		StarterShip = starterShip;
	}

	/// <summary>
	/// Creates the GameRoot for the multiplayer session.
	/// </summary>
	public override GameRoot CreateGame(NetManagerFactory netManager)
	{
		return new GameRoot((GameRoot g) => new CareerGameModeManager(g, this), netManager);
	}
}
