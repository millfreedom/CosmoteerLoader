using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Events;
using Halfling.Graphics;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// Provides configuration options for BuildBattle multiplayer games.
/// </summary>
[MPGameModeConfig("BuildBattleMode", "BuildBattleModeConfig/Name", "BuildBattleModeConfig/Description", LobbyType.PvP, SortOrder = 5)]
internal class BuildBattleMPModeConfigGui : PvpMPModeConfigGui
{
	private const Features FEATURES = ~(Features.MaxShips | Features.Funds | Features.TimeLimit | Features.ShipAssignment | Features.Perimeter | Features.ShareTeamFunds | Features.AllowIllegalShips | Features.MaxShipValue | Features.GameSpeedControl | Features.ShipConstruction | Features.ResourceDrops);

	private readonly List<Wrapper<int>>? _fundsPerRound;

	private readonly Wrapper<int>? _additionalUnlockCost;

	private readonly Wrapper<int>? _cpIncome;

	private readonly Wrapper<int>? _vpLimit;

	private readonly Wrapper<bool>? _mirrorTechOfferings;

	private readonly Wrapper<bool>? _aiControlledBattles;

	private readonly Wrapper<bool>? _allowShipLoading;

	private readonly List<Wrapper<TimeLimit>>? _buildTimeLimits;

	private readonly Wrapper<TimeLimit>? _battleTimeLimit;

	private readonly Wrapper<PerimeterDistance>? _battlePerimeterDistance;

	/// <summary>
	/// Gets the icon for this game mode.
	/// </summary>
	public override ISprite Icon => Rules.Icon;

	/// <summary>
	/// Gets whether A.I. players are allowed in the game.
	/// </summary>
	public override bool AllowAIPlayers => false;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new BuildBattleModeRules Rules => GameApp.Rules.BuildBattleMode;

	/// <summary>
	/// Creates a new DominationMPModeConfigGui.
	/// </summary>
	public BuildBattleMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo, "BuildBattleModeConfig", "BuildBattle", ~(Features.MaxShips | Features.Funds | Features.TimeLimit | Features.ShipAssignment | Features.Perimeter | Features.ShareTeamFunds | Features.AllowIllegalShips | Features.MaxShipValue | Features.GameSpeedControl | Features.ShipConstruction | Features.ResourceDrops))
	{
		_vpLimit = CreateSyncedNumberBox(Strings.KeyString("BuildBattleModeConfig/VictoryPointLimit"), Strings.KeyString("BuildBattleModeConfig/VictoryPointLimitTip"), 1, 7, 3, "VictoryPointLimit", (object? sender, ValueChangedEventArgs<int> e) =>
		{
			ClampToMaxVictoryPointsForTeams();
		}, 424, showInInfoPanel: true);
		_cpIncome = CreateSyncedNumberBox(Strings.KeyString("BuildBattleModeConfig/CapturePointIncome"), Strings.KeyString("BuildBattleModeConfig/CapturePointIncomeTip"), 1, int.MaxValue, 2000, "CapturePointIncome", null, 425, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		_fundsPerRound = new List<Wrapper<int>>();
		for (int i = 0; i < 17; i++)
		{
			int index = i;
			Wrapper<int> fundsPerRound = CreateSyncedNumberBox(Strings.KeyStringFmt("BuildBattleModeConfig/FundsPerRound", index + 1), Strings.KeyStringFmt("BuildBattleModeConfig/FundsPerRoundTip", index + 1), 1, int.MaxValue, 100000, $"FundsInRound{i}", null, 450, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString(), () => ShowForSelectedVictoryPointLimit(index));
			if (fundsPerRound != null)
			{
				_fundsPerRound.Add(fundsPerRound);
			}
		}
		_additionalUnlockCost = CreateSyncedNumberBox(Strings.KeyString("BuildBattleModeConfig/AdditionalUnlockCost"), Strings.KeyString("BuildBattleModeConfig/AdditionalUnlockCostTip"), 0, int.MaxValue, 5000, "AdditionalUnlockCost", null, 452, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		_buildTimeLimits = new List<Wrapper<TimeLimit>>();
		for (int i2 = 0; i2 < 17; i2++)
		{
			int index2 = i2;
			Wrapper<TimeLimit> timeLimit = CreateSyncedDropList(Strings.KeyStringFmt("BuildBattleModeConfig/BuildTimeLimit", index2 + 1), Strings.KeyStringFmt("BuildBattleModeConfig/BuildTimeLimitTip", index2 + 1), Rules.TimeLimits, Rules.TimeLimits.First((TimeLimit tl) => tl.IsDefault), (TimeLimit tl) => Strings.KeyStringFmt(tl.NameFmtKey, tl.Seconds / 60f), $"BuildTimeLimit{i2}", null, null, 600, showInInfoPanel: true, basic: false, null, () => ShowForSelectedVictoryPointLimit(index2));
			if (timeLimit != null)
			{
				_buildTimeLimits.Add(timeLimit);
			}
		}
		_battleTimeLimit = CreateSyncedDropList(Strings.KeyString("BuildBattleModeConfig/BattleTimeLimit"), Strings.KeyString("BuildBattleModeConfig/BattleTimeLimitTip"), Rules.TimeLimits, Rules.TimeLimits.First((TimeLimit tl) => tl.IsDefault), (TimeLimit tl) => Strings.KeyStringFmt(tl.NameFmtKey, tl.Seconds / 60f), "BattleTimeLimit", null, null, 601, showInInfoPanel: true);
		_battlePerimeterDistance = CreateSyncedDropList(Strings.KeyString("BuildBattleModeConfig/PerimeterDistance"), Strings.KeyString("BuildBattleModeConfig/PerimeterDistanceTip"), Rules.PerimeterDistances, Rules.PerimeterDistances.First((PerimeterDistance pd) => pd.IsDefault), (PerimeterDistance pd) => Strings.KeyStringFmt(pd.NameFmtKey, pd.Radius), "PerimeterDistance", null, null, 820, showInInfoPanel: true);
		_mirrorTechOfferings = CreateSyncedToggleButton(Strings.KeyString("BuildBattleModeConfig/MirrorTechOfferings"), Strings.KeyString("BuildBattleModeConfig/MirrorTechOfferingsTip"), defaultValue: false, "MirrorTechOfferings", null, 840, showInInfoPanel: true);
		_aiControlledBattles = CreateSyncedToggleButton(Strings.KeyString("BuildBattleModeConfig/AIControlledBattles"), Strings.KeyString("BuildBattleModeConfig/AIControlledBattlesTip"), defaultValue: false, "AIControlledBattles", null, 860, showInInfoPanel: true);
		_allowShipLoading = CreateSyncedToggleButton(Strings.KeyString("BuildBattleModeConfig/AllowShipLoading"), Strings.KeyString("BuildBattleModeConfig/AllowShipLoadingTip"), defaultValue: false, "AllowShipLoading", null, 880, showInInfoPanel: true);
		TeamsChanged += (object? sender, EventArgs args) =>
		{
			ClampToMaxVictoryPointsForTeams();
		};
		if (!_gameInfo.IsPrototype)
		{
			_gameInfo.PlayerAdded += (object? sender, PlayerEventArgs args) =>
			{
				ClampToMaxVictoryPointsForTeams();
			};
			_gameInfo.PlayerRemoved += (object? sender, PlayerEventArgs args) =>
			{
				ClampToMaxVictoryPointsForTeams();
			};
		}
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
		return int.MaxValue;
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
		if (team != 0 && (team < 0 || team >= GetTeamCount()))
		{
			if (team == -5)
			{
				return _allowObservers?.Value ?? false;
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified player's current team is valid.
	/// </summary>
	public override bool IsCurrentTeamValid(IPlayerInfo player)
	{
		return CanSeeTeam(player.Team);
	}

	/// <summary>
	/// Returns whether the specified player can join the specified team.
	/// </summary>
	public override bool CanPlayerJoinTeam(IPlayerInfo player, int team, bool requestedByHost)
	{
		if (!CanSeeTeam(team))
		{
			return false;
		}
		return !_lockTeams.Value | requestedByHost;
	}

	/// <summary>
	/// Returns whether the specified ship is legal for the specified ship slot of the specified player.
	/// </summary>
	public override bool IsShipLegal(IPlayerInfo player, int shipIndex, Ship ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified player is allowed to "ready" themselves to start the game.
	/// </summary>
	public override bool CanPlayerReady(IPlayerInfo player)
	{
		return true;
	}

	/// <summary>
	/// Returns the team that the specified player should be placed on if they aren't ready to start the game.
	/// </summary>
	public override int GetNotReadyTeam(IPlayerInfo player)
	{
		return player.Team;
	}

	/// <summary>
	/// Creates the MPGameInit for this mode and current settings and the specified list of players.
	/// </summary>
	public override GameInit CreateMPGameInit(List<MPPlayerInit> players, ulong randSeed)
	{
		int teams = GetTeamCount();
		if (!ShowTeams(players, teams))
		{
			teams = 0;
		}
		Time[] buildTimeLimits = new Time[17];
		for (int i = 0; i < _buildTimeLimits.Count; i++)
		{
			buildTimeLimits[i] = _buildTimeLimits[i].Value.Seconds;
		}
		int[] fundsPerRound = new int[17];
		for (int j = 0; j < fundsPerRound.Length; j++)
		{
			fundsPerRound[j] = _fundsPerRound[j].Value;
		}
		return new BuildBattleInit(players, randSeed, teams, buildTimeLimits, _battleTimeLimit.Value.Seconds, Rules.AsteroidDensities.IndexOf(_asteroidDensity.Value, null), Rules.NebulasTypes.IndexOf(_nebulasType.Value, null), _gameSpeed.Value.Speed, _battlePerimeterDistance.Value.Radius, _fogOfWar.Value, _fleetDistance.Value.Distance, _friendlyFire.Value, fundsPerRound, _additionalUnlockCost.Value, _cpIncome.Value, _vpLimit.Value, _mirrorTechOfferings.Value, _aiControlledBattles.Value, _allowShipLoading.Value);
	}

	/// <summary>
	/// Returns whether teams should be shown on the scoreboard and player board.
	/// </summary>
	private static bool ShowTeams(List<MPPlayerInit> players, int teams)
	{
		int i;
		for (i = 0; i < teams; i++)
		{
			if (Enumerable.Count(players, (MPPlayerInit p) => p.Team == i) > 1)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether to show the config option based upon the maximum number of rounds with the current victory point limit.
	/// </summary>
	private bool ShowForSelectedVictoryPointLimit(int i)
	{
		if (GetTeamCount() == 0)
		{
			return i < (_vpLimit.Value - 1) * _gameInfo.Players.Count() + 1;
		}
		return i < (_vpLimit.Value - 1) * _teams.Value.TeamCount + 1;
	}

	private void ClampToMaxVictoryPointsForTeams()
	{
		if (GetTeamCount() == 0)
		{
			_vpLimit.Value = Mathx.Min(_vpLimit.Value, BuildBattleInit.GetMaxVictoryPointsForTeams(_gameInfo.Players.Count()));
		}
		else
		{
			_vpLimit.Value = Mathx.Min(_vpLimit.Value, BuildBattleInit.GetMaxVictoryPointsForTeams(_teams.Value.TeamCount));
		}
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}
}
