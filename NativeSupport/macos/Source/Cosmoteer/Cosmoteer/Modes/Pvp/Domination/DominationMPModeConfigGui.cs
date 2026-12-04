using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Events;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// Provides configuration options for domination multiplayer games.
/// </summary>
[MPGameModeConfig("Domination", "DominationModeConfig/Name", "DominationModeConfig/Description", LobbyType.PvP, SortOrder = 4)]
internal class DominationMPModeConfigGui : PvpMPModeConfigGui
{
	private const Features FEATURES = ~(Features.Teams | Features.MaxShips | Features.FleetDistance | Features.Perimeter | Features.MaxShipValue | Features.AsteroidDensity);

	private readonly Wrapper<int>? _mapStyleIndex;

	private readonly Wrapper<int>? _maxFleetValue;

	private readonly Wrapper<int>? _minShipValue;

	private readonly Wrapper<int>? _basicIncome;

	private readonly Wrapper<int>? _cpIncome;

	protected readonly Wrapper<bool>? _allowChangeShips;

	protected readonly Wrapper<bool>? _spawnAsteroids;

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
	public new DominationModeRules Rules => GameApp.Rules.DominationMode;

	/// <summary>
	/// Creates a new DominationMPModeConfigGui.
	/// </summary>
	public DominationMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo, "DominationModeConfig", "Domination", ~(Features.Teams | Features.MaxShips | Features.FleetDistance | Features.Perimeter | Features.MaxShipValue | Features.AsteroidDensity))
	{
		_mapStyleIndex = CreateSyncedDropList(Strings.KeyString("DominationModeConfig/MapStyle"), Strings.KeyString("DominationModeConfig/MapStyleTip"), new List<int>(Enumerable.Range(0, Rules.MapStyles.Length)), 0, (int i) => Rules.MapStyles[i].NameKey, "MapStyleIndex", (object? sender, ValueChangedEventArgs<int> e) =>
		{
			InvokeTeamsChanged();
		}, (int i) => Rules.MapStyles[i].DescriptionKey, 150, showInInfoPanel: true);
		_maxFleetValue = CreateSyncedNumberBox(Strings.KeyString("DominationModeConfig/MaxFleetValue"), Strings.KeyString("DominationModeConfig/MaxFleetValueTip"), 1, int.MaxValue, 500000, "MaxFleetValue", (object? sender, ValueChangedEventArgs<int> e) =>
		{
			InvokeShipValueRangeChanged();
		}, 350, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		_minShipValue = CreateSyncedNumberBox(Strings.KeyString("DominationModeConfig/MinShipValue"), Strings.KeyString("DominationModeConfig/MinShipValueTip"), 0, int.MaxValue, 0, "MinShipValue", (object? sender, ValueChangedEventArgs<int> e) =>
		{
			InvokeShipValueRangeChanged();
		}, 351, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		_cpIncome = CreateSyncedNumberBox(Strings.KeyString("DominationModeConfig/CapturePointIncome"), Strings.KeyString("DominationModeConfig/CapturePointIncomeTip"), 1, int.MaxValue, 10000, "CapturePointIncome", null, 425, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		_basicIncome = CreateSyncedNumberBox(Strings.KeyString("DominationModeConfig/BasicIncome"), Strings.KeyString("DominationModeConfig/BasicIncomeTip"), 1, int.MaxValue, 10000, "BasicIncome", null, 450, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		_allowChangeShips = CreateSyncedToggleButton(Strings.KeyString("DominationModeConfig/AllowChangeShips"), Strings.KeyString("DominationModeConfig/AllowChangeShipsTip"), defaultValue: true, "AllowChangeShips", null, 850, showInInfoPanel: true);
		_spawnAsteroids = CreateSyncedToggleButton(Strings.KeyString("DominationModeConfig/SpawnAsteroids"), Strings.KeyString("DominationModeConfig/SpawnAsteroidsTip"), defaultValue: true, "SpawnAsteroids", null, 807, showInInfoPanel: true);
	}

	/// <summary>
	/// Returns the number of teams to display, or 0 for free-for-all.
	/// </summary>
	public override int GetTeamCount()
	{
		return Rules.MapStyles[_mapStyleIndex.Value].Teams;
	}

	/// <summary>
	/// Returns the maximum number of ships that the specified player can select.
	/// </summary>
	public override int GetMaxShipsForPlayer(IPlayerInfo player)
	{
		return 5;
	}

	/// <summary>
	/// Returns the range of possible cost values for the specified ship slot of the specified player.
	/// </summary>
	public override Range<int> GetShipValueRange(IPlayerInfo player, int shipIndex)
	{
		return new Range<int>(_minShipValue.Value, _maxFleetValue.Value);
	}

	/// <summary>
	/// Returns the amount of funds that the specified player has remaining.
	/// </summary>
	public override int GetPlayerRemainingFunds(IPlayerInfo player)
	{
		return int.MaxValue;
	}

	/// <summary>
	/// Returns the text to display for the player's remaining funds.
	/// </summary>
	public override string GetPlayerRemainingFundsText(IPlayerInfo player, out ITextProvider tooltip)
	{
		tooltip = Strings.KeyString("DominationModeConfig/StartingFundsTip");
		int funds = _funds.Value;
		if (!_shareTeamFunds.Value)
		{
			int count = _gameInfo.Players.Count((IPlayerInfo p) => p.Team == player.Team);
			if (!_gameInfo.Players.Contains(player))
			{
				count++;
			}
			funds /= count;
		}
		return Strings.FormatText("DominationModeConfig/StartingFundsFmt", funds);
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
		return new DominationInit(players, randSeed, teams, _gameSpeed.Value.Speed, _gameSpeedControl.Value, _timeLimit.Value.Seconds, Rules.NebulasTypes.IndexOf(_nebulasType.Value, null), Rules.PerimeterDistance, _fogOfWar.Value, _friendlyFire.Value, _shipConstruction.Value, _resourceDrops.Value, _mapStyleIndex.Value, _maxFleetValue.Value, _minShipValue.Value, _funds.Value, _basicIncome.Value, _cpIncome.Value, _shareTeamFunds.Value, _allowChangeShips.Value, _allowIllegalShips.Value, _spawnAsteroids.Value);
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
	/// Gets the rules for this game mode.
	/// </summary>
	protected override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}
}
