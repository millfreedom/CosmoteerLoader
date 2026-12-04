using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Multiplayer;
using Halfling.Graphics;

namespace Cosmoteer.Modes.Pvp.Pointmatch.Arena;

/// <summary>
/// Provides configuration options for arena multiplayer games.
/// </summary>
[MPGameModeConfig("Arena", "ArenaModeConfig/Name", "ArenaModeConfig/Description", LobbyType.PvP, SortOrder = 3)]
internal class ArenaMPModeConfigGui : PointmatchMPModeConfigGui
{
	/// <summary>
	/// Gets the icon for this game mode.
	/// </summary>
	public override ISprite Icon => Rules.Icon;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new ArenaModeRules Rules => GameApp.Rules.ArenaMode;

	/// <summary>
	/// Creates a new ArenaMPModeConfigGui.
	/// </summary>
	public ArenaMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo, "ArenaModeConfig", "Arena", Features.All)
	{
	}

	/// <summary>
	/// Creates the MPGameInit for this mode and current settings and the specified list of players.
	/// </summary>
	public override GameInit CreateMPGameInit(List<MPPlayerInit> players, ulong randSeed)
	{
		return new ArenaInit(players, randSeed, _teams.Value.TeamCount, _gameSpeed.Value.Speed, _gameSpeedControl.Value, _timeLimit.Value.Seconds, Rules.AsteroidDensities.IndexOf(_asteroidDensity.Value, null), Rules.NebulasTypes.IndexOf(_nebulasType.Value, null), _perimeterDistance.Value.Radius, _shrinkingPerimeter.Value, _fogOfWar.Value, _fleetDistance.Value.Distance, _friendlyFire.Value, _shipConstruction.Value, _resourceDrops.Value, _funds.Value, _shareTeamFunds.Value, _allowChangeShips.Value, _maxShips.Value, (_maxShips.Value > 1) ? _maxShipValue.Value : int.MaxValue, _allowIllegalShips.Value, _goalPoints.Value);
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected override PointmatchModeRules GetPointmatchModeRules()
	{
		return Rules;
	}
}
