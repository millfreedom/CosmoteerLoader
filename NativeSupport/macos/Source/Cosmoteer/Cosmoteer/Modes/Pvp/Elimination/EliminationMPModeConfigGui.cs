using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Graphics;

namespace Cosmoteer.Modes.Pvp.Elimination;

/// <summary>
/// Provides configuration options for elimination multiplayer games.
/// </summary>
[MPGameModeConfig("Elimination", "EliminationModeConfig/Name", "EliminationModeConfig/Description", LobbyType.PvP, SortOrder = 2)]
internal class EliminationMPModeConfigGui : PvpMPModeConfigGui
{
	protected readonly Wrapper<VictoryCondition>? _victoryCondition;

	/// <summary>
	/// Gets the icon for this game mode.
	/// </summary>
	public override ISprite Icon => Rules.Icon;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new EliminationModeRules Rules => GameApp.Rules.EliminationMode;

	/// <summary>
	/// Creates a new EliminationMPModeConfigGui.
	/// </summary>
	public EliminationMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo, "EliminationModeConfig", "Elimination", Features.All)
	{
		_victoryCondition = CreateSyncedDropList(Strings.KeyString("EliminationModeConfig/VictoryCondition"), Strings.KeyString("EliminationModeConfig/VictoryConditionTip"), Rules.VictoryConditions, Rules.VictoryConditions.First((VictoryCondition vc) => vc.IsDefault), (VictoryCondition vc) => Strings.KeyStringFmt(vc.NameFmtKey, vc.DestructionGoal * 100f), "VictoryCondition", null, null, 800, showInInfoPanel: true);
	}

	/// <summary>
	/// Creates the MPGameInit for this mode and current settings and the specified list of players.
	/// </summary>
	public override GameInit CreateMPGameInit(List<MPPlayerInit> players, ulong randSeed)
	{
		return new EliminationInit(players, randSeed, _teams.Value.TeamCount, _gameSpeed.Value.Speed, _gameSpeedControl.Value, _timeLimit.Value.Seconds, Rules.AsteroidDensities.IndexOf(_asteroidDensity.Value, null), Rules.NebulasTypes.IndexOf(_nebulasType.Value, null), _perimeterDistance.Value.Radius, _shrinkingPerimeter.Value, _fogOfWar.Value, _fleetDistance.Value.Distance, _friendlyFire.Value, _shipConstruction.Value, _resourceDrops.Value, _victoryCondition.Value.DestructionGoal);
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected sealed override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}
}
