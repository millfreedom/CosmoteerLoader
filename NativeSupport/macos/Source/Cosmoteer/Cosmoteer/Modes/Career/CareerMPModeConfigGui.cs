using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Events;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.IO;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Provides configuration options for multiplayer co-op career mode games.
/// </summary>
[MPGameModeConfig("Career", "CareerModeConfig/Name", "CareerModeConfig/DescriptionMP", LobbyType.CoOp, SortOrder = 0)]
internal class CareerMPModeConfigGui : MPModeConfigGui
{
	protected readonly Wrapper<int>? _maxPlayers;

	protected readonly Wrapper<MapSize>? _mapSize;

	protected readonly Wrapper<CombatDifficultyRules>? _combatDifficulty;

	protected readonly Wrapper<EconDifficultyRules>? _econDifficulty;

	protected readonly Wrapper<CrewScarcityRules>? _crewScarcity;

	protected readonly Wrapper<bool>? _disableCrewConstruction;

	protected readonly Wrapper<bool>? _disableExploration;

	protected readonly Wrapper<bool>? _disableSalvaging;

	protected readonly Wrapper<bool>? _disableNebulas;

	protected readonly Wrapper<bool>? _enableIronmanMode;

	protected readonly Wrapper<ulong>? _galaxySeed;

	private readonly Label? _loadGameNameLbl;

	private readonly Button? _clearLoadedGameBtn;

	private AbsolutePath? _loadGamePath;

	/// <summary>
	/// Sets the name of the game to load, or null to clear the name.
	/// Displayed on all clients.
	/// </summary>
	private readonly RpcActionInvoker<string>? _setLoadGameNameRpc;

	/// <summary>
	/// Gets the icon for this game mode.
	/// </summary>
	public override ISprite Icon => Rules.Icon;

	/// <summary>
	/// Gets the maximum number of players that are allowed to join the game.
	/// </summary>
	public override int MaxPlayers => _maxPlayers.Value;

	/// <summary>
	/// Gets whether A.I. players are allowed in the game.
	/// </summary>
	public override bool AllowAIPlayers => false;

	/// <summary>
	/// Returns whether this game mode config allows the use of countdown.
	/// </summary>
	public override bool CanUseCountdown => false;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public CareerModeRules Rules => GameApp.Rules.CareerMode;

	/// <summary>
	/// Returns whether Ironman mode is enabled
	/// </summary>
	public bool IsIronmanModeEnabled => _enableIronmanMode.Value;

	/// <summary>
	/// Initialized save path for Ironman mode
	/// </summary>
	public AbsolutePath? IronmanSavePath { get; set; }

	/// <summary>
	/// Gets whether there is a game to be loaded
	/// </summary>
	public override bool IsGameLoaded => _loadGamePath != null;

	/// <summary>
	/// Creates a new CareerMPModeConfigGui.
	/// </summary>
	public CareerMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo)
	{
		_maxPlayers = CreateSyncedDropList(Strings.KeyString("CareerModeConfig/MaxPlayers"), Strings.KeyString("CareerModeConfig/MaxPlayersTip"), new List<int>(Enumerable.Range(2, Rules.MaxPlayers - 1)), Rules.MaxPlayers, (int i) => new SimpleTextProvider(i.ToString(), null), "CareerMaxPlayers", (object? sender, ValueChangedEventArgs<int> e) =>
		{
			InvokeMaxPlayersChanged(e);
			InvokeTeamsChanged();
		}, null, 100, showInInfoPanel: false, basic: true, null, null, null, null, includeInRuleset: false);
		_combatDifficulty = CreateSyncedDropList(Strings.KeyString("CareerModeConfig/CombatDifficulty"), Strings.KeyString("CareerModeConfig/CombatDifficultyTip"), Rules.CombatDifficultyLevels, Rules.CombatDifficultyLevels.First((CombatDifficultyRules cdr) => cdr.IsDefault), (CombatDifficultyRules cdr) => cdr.NameKey, "CombatDifficulty", null, (CombatDifficultyRules cdr) => cdr.TipKey, 200, showInInfoPanel: true, basic: true, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text), (CombatDifficultyRules combatRule) => !_enableIronmanMode.Value || !combatRule.DisabledInIronmanMode);
		_econDifficulty = CreateSyncedDropList(Strings.KeyString("CareerModeConfig/EconDifficulty"), Strings.KeyString("CareerModeConfig/EconDifficultyTip"), Rules.EconDifficultyLevels, Rules.EconDifficultyLevels.First((EconDifficultyRules edr) => edr.IsDefault), (EconDifficultyRules edr) => edr.NameKey, "EconDifficulty", delegate
		{
			InvokePlayerFundsChanged();
		}, (EconDifficultyRules edr) => edr.TipKey, 210, showInInfoPanel: true, basic: true, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text), (EconDifficultyRules econRule) => !_enableIronmanMode.Value || !econRule.DisabledInIronmanMode);
		_mapSize = CreateSyncedDropList(Strings.KeyString("CareerModeConfig/MapSize"), Strings.KeyString("CareerModeConfig/MapSizeTip"), Rules.MapSizes, Rules.MapSizes[0], (MapSize ms) => ms.NameKey, "MapSize", null, (MapSize ms) => ms.TipKey, 300, showInInfoPanel: true, basic: false, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_crewScarcity = CreateSyncedDropList(Strings.KeyString("CareerModeConfig/CrewScarcity"), Strings.KeyString("CareerModeConfig/CrewScarcityTip"), Rules.CrewScarcityLevels, Rules.CrewScarcityLevels.First((CrewScarcityRules csr) => csr.IsDefault), (CrewScarcityRules csr) => csr.NameKey, "CrewScarcity", null, (CrewScarcityRules csr) => csr.TipKey, 310, showInInfoPanel: true, basic: false, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_disableCrewConstruction = CreateSyncedToggleButton(Strings.KeyString("CareerModeConfig/DisableCrewConstruction"), Strings.KeyString("CareerModeConfig/DisableCrewConstructionTip"), defaultValue: false, "DisableCrewConstruction", null, 400, showInInfoPanel: true, basic: false, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_disableSalvaging = CreateSyncedToggleButton(Strings.KeyString("CareerModeConfig/DisableSalvaging"), Strings.KeyString("CareerModeConfig/DisableSalvagingTip"), defaultValue: false, "DisableSalvaging", null, 405, showInInfoPanel: true, basic: false, null, () => _disableCrewConstruction.Value, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_disableExploration = CreateSyncedToggleButton(Strings.KeyString("CareerModeConfig/DisableExploration"), Strings.KeyString("CareerModeConfig/DisableExplorationTip"), defaultValue: false, "DisableExploration", null, 410, showInInfoPanel: true, basic: false, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_disableNebulas = CreateSyncedToggleButton(Strings.KeyString("CareerModeConfig/DisableNebulas"), Strings.KeyString("CareerModeConfig/DisableNebulasTip"), defaultValue: false, "DisableNebulas", null, 415, showInInfoPanel: true, basic: false, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_enableIronmanMode = CreateSyncedToggleButton(Strings.KeyString("CareerModeConfig/IronmanMode"), Strings.KeyString("CareerModeConfig/IronmanModeTip"), defaultValue: false, "IronmanMode", null, 420, showInInfoPanel: true, basic: false, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_galaxySeed = CreateSyncedUInt64NumberBox(Strings.KeyString("CareerModeConfig/GalaxySeed"), Strings.KeyString("CareerModeConfig/GalaxySeedTip"), 0uL, ulong.MaxValue, gameInfo.IsHost ? App.Rand.UInt64() : 0, "GalaxySeed", null, 500, basic: false, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		if (gameInfo.IsPrototype)
		{
			return;
		}
		LayoutBox loadGameBox = new LayoutBox();
		loadGameBox.Height = 50f;
		loadGameBox.DockedChildren.BorderPadding = new Borders(5f);
		loadGameBox.DockedChildren.RemainderPadding = new Borders(10f, 0f, 10f, 0f);
		AddChild(loadGameBox);
		Button loadGameBtn = new Button();
		loadGameBtn.SelfInputActive = gameInfo.IsHost;
		loadGameBtn.TextProvider = Strings.KeyString("CreativeModeConfig/LoadGame");
		loadGameBtn.DockMode = DockMode.Left;
		loadGameBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		loadGameBtn.AutoSize.WidthPadding = 20f;
		loadGameBtn.Clicked += OnLoadGameClicked;
		loadGameBox.DockedChildren.Add(loadGameBtn);
		if (gameInfo.IsHost)
		{
			_clearLoadedGameBtn = new Button();
			_clearLoadedGameBtn.SelfActive = false;
			_clearLoadedGameBtn.Text = "X";
			_clearLoadedGameBtn.Width = 38f;
			_clearLoadedGameBtn.DockMode = DockMode.Right;
			_clearLoadedGameBtn.Clicked += OnClearLoadedGameClicked;
			loadGameBox.DockedChildren.Add(_clearLoadedGameBtn);
		}
		_loadGameNameLbl = new Label();
		_loadGameNameLbl.AnchorRect = AnchorPresets.Fill;
		_loadGameNameLbl.TextRenderer.FontSize = 20;
		_loadGameNameLbl.TextRenderer.HAlignment = HAlignment.Left;
		loadGameBox.AddChild(_loadGameNameLbl);
		_setLoadGameNameRpc = gameInfo.RpcManager.RegisterRpc<string>(SetLoadGameName, "SetLoadGameName", TransmitMode.Reliable, 0, RpcAccessibility.Server);
		WeakEventHandler.Subscribe<IGameInfo, PlayerEventArgs>(gameInfo, "PlayerAdded", OnPlayerAdded);
		WeakEventHandler.Subscribe<IGameInfo, PlayerEventArgs>(gameInfo, "PlayerRemoved", OnPlayerRemoved);
		foreach (IPlayerInfo player in gameInfo.Players)
		{
			OnPlayerAdded(null, new PlayerEventArgs(player));
		}
	}

	/// <summary>
	/// Returns the team to which a newly-joined player should be assigned.
	/// </summary>
	public override int GetNewPlayerTeam()
	{
		int bestTeam = -1;
		int bestCount = int.MaxValue;
		int team;
		for (team = 0; team < _maxPlayers.Value; team++)
		{
			int count = _gameInfo.Players.Count((IPlayerInfo p) => p.Team == team);
			if (count < bestCount)
			{
				bestTeam = team;
				bestCount = count;
			}
		}
		return bestTeam;
	}

	/// <summary>
	/// Returns the maximum number of ships that the specified player can select.
	/// </summary>
	public override int GetMaxShipsForPlayer(IPlayerInfo player)
	{
		return CanSelectShip(player) ? 1 : 0;
	}

	/// <summary>
	/// Returns whether the local player can assign the specified other player's ships.
	/// </summary>
	public override bool CanAssignPlayerShips(IPlayerInfo player)
	{
		if (_gameInfo.LocalPlayer != null)
		{
			return _gameInfo.LocalPlayer.Team == player.Team;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified player can assign the specified other player's ships.
	/// </summary>
	public override bool CanPlayerAssignShips(IPlayerInfo fromPlayer, IPlayerInfo forPlayer)
	{
		return fromPlayer.Team == forPlayer.Team;
	}

	/// <summary>
	/// Returns whether the local player can see the specified other player's ships.
	/// </summary>
	public override bool CanSeePlayerShips(IPlayerInfo player)
	{
		return CanSelectShip(player);
	}

	/// <summary>
	/// Returns the amount of funds that the specified player has remaining.
	/// </summary>
	public override int GetPlayerRemainingFunds(IPlayerInfo player)
	{
		if (_econDifficulty.Value.ConstructionMode == ConstructionMode.InstantFree)
		{
			return int.MaxValue;
		}
		if (!CanSelectShip(player))
		{
			return 0;
		}
		return _econDifficulty.Value.StartingMoney - player.TotalShipValue;
	}

	/// <summary>
	/// Returns the text to display for the player's remaining funds.
	/// </summary>
	public override string GetPlayerRemainingFundsText(IPlayerInfo player, out ITextProvider tooltip)
	{
		if (_econDifficulty.Value.ConstructionMode == ConstructionMode.InstantFree)
		{
			tooltip = Strings.KeyString("GameSetupScreen/FundsRemainingTip");
			return Strings.FormatText("GameSetupScreen/FundsRemainingFmt", 0);
		}
		return base.GetPlayerRemainingFundsText(player, out tooltip);
	}

	/// <summary>
	/// Returns the range of possible cost values for the specified ship slot of the specified player.
	/// </summary>
	public override Range<int> GetShipValueRange(IPlayerInfo player, int shipIndex)
	{
		return new Range<int>(0, int.MaxValue);
	}

	/// <summary>
	/// Returns whether the cost to purchase techs should be included in ship costs.
	/// </summary>
	public override bool IncludeShipTechsCost()
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specified team should be displayed in the list of players.
	/// </summary>
	public override bool CanSeeTeam(int team)
	{
		if (team >= 0)
		{
			return team < _maxPlayers.Value;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified player's current team is valid.
	/// </summary>
	public override bool IsCurrentTeamValid(IPlayerInfo player)
	{
		if (player.Team >= 0)
		{
			return player.Team < _maxPlayers.Value;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified player can join the specified team.
	/// </summary>
	public override bool CanPlayerJoinTeam(IPlayerInfo player, int team, bool requestedByHost)
	{
		if (team >= 0)
		{
			return team < _maxPlayers.Value;
		}
		return false;
	}

	/// <summary>
	/// Gets the name of the specified team.
	/// </summary>
	public override ITextProvider GetTeamName(int team)
	{
		if (_gameInfo.Players.Count((IPlayerInfo p) => p.Team == team) > 1)
		{
			return Strings.KeyStringFmt("CareerModeConfig/SharedPlayerTeamFmt", team + 1);
		}
		return Strings.KeyStringFmt("CareerModeConfig/PlayerTeamFmt", team + 1);
	}

	/// <summary>
	/// Returns whether the specified ship is legal for the specified ship slot of the specified player.
	/// </summary>
	public override bool IsShipLegal(IPlayerInfo player, int shipIndex, Ship ship)
	{
		Range<int> valueRange = GetShipValueRange(player, shipIndex);
		if (GetMaxShipsForPlayer(player) > 1)
		{
			int blueprintCost = ship.GetTotalBlueprintCost();
			if (blueprintCost < valueRange.Min || blueprintCost > valueRange.Max)
			{
				return false;
			}
		}
		return Rules.IsShipDesignLegal(ship);
	}

	/// <summary>
	/// Returns whether the specified player is allowed to "ready" themselves to start the game.
	/// </summary>
	public override bool CanPlayerReady(IPlayerInfo player)
	{
		if (CanSelectShip(player) && player.ShipCount == 0)
		{
			return false;
		}
		if (GetPlayerRemainingFunds(player) < 0)
		{
			return false;
		}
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
	/// Returns whether the game is in a launch-able state.
	/// </summary>
	public override bool ValidateGameLaunch()
	{
		if (_loadGamePath != null && !File.Exists(_loadGamePath))
		{
			OneButtonDialog.Show(Strings.GetText("GameSetupScreen/GameDoesntExist"));
			return false;
		}
		return true;
	}

	/// <summary>
	/// Creates the MPGameInit for this mode and current settings and the specified list of players.
	/// </summary>
	public override GameInit CreateMPGameInit(List<MPPlayerInit> players, ulong randSeed)
	{
		if (_loadGamePath != null)
		{
			byte[] data = File.ReadAllBytes(_loadGamePath);
			return new LoadGameInit(players, data, _loadGamePath);
		}
		return new CareerInit(players, Array.IndexOf(Rules.MapSizes, _mapSize.Value), Array.IndexOf(Rules.CombatDifficultyLevels, _combatDifficulty.Value), Array.IndexOf(Rules.EconDifficultyLevels, _econDifficulty.Value), Array.IndexOf(Rules.CrewScarcityLevels, _crewScarcity.Value), _disableCrewConstruction.Value, _disableExploration.Value, _disableSalvaging.Value, _disableNebulas.Value, _enableIronmanMode.Value, IronmanSavePath, _galaxySeed.Value, null);
	}

	/// <summary>
	/// Called when the GameSetupScreen is pushed onto the application state stack.
	/// </summary>
	public override void OnPushed()
	{
		if (_gameInfo.IsHost)
		{
			_enableIronmanMode.Value = false;
			if (GameApp.IsDeveloperMode && Settings.DevModeUseStaticCareerSeed)
			{
				_galaxySeed.Value = Settings.DevModeStaticCareerSeed;
			}
			else
			{
				_galaxySeed.Value = App.Rand.UInt64();
			}
		}
	}

	/// <summary>
	/// Called when this game mode config gui is no longer being used and should release its resources and unregister its RPCs.
	/// </summary>
	protected override void OnDisposing()
	{
		base.OnDisposing();
		_gameInfo.RpcManager.UnregisterRpc(_setLoadGameNameRpc);
	}

	/// <summary>
	/// Called when the initial game state should be sent to the specified player.
	/// This will be done automatically for settings widgets created using MPGameModeConfig helper methods.
	/// </summary>
	protected override void OnSendingInitialGameState(MessengerID playerID)
	{
		base.OnSendingInitialGameState(playerID);
		_setLoadGameNameRpc(_loadGameNameLbl.Text, RpcReceivers.Single(playerID));
	}

	/// <summary>
	/// Called when the load game button is clicked.
	/// </summary>
	private async void OnLoadGameClicked(object? sender, EventArgs e)
	{
		string mode = typeof(CareerGameModeManager).GetCustomAttribute<SerialDerivedTypeAttribute>(inherit: false).TypeName ?? "CareerGameModeManager";
		string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.Load, allowModSync: false, (string? m) => m == mode);
		if (filename != null)
		{
			GameSaveHandler.SaveHeaderInfo saveHeaderInfo = GameRoot.GetHeaderInfo(filename);
			if (!(mode != saveHeaderInfo.Mode))
			{
				_loadGamePath = new AbsolutePath(filename);
				_setLoadGameNameRpc(_loadGamePath.FilenameWithoutExtension);
				InvokeReadySettingChanged();
				_clearLoadedGameBtn.SelfActive = true;
			}
		}
	}

	/// <summary>
	/// Called when the clear load game button is clicked.
	/// </summary>
	private void OnClearLoadedGameClicked(object? sender, EventArgs e)
	{
		_loadGamePath = null;
		_setLoadGameNameRpc("");
		InvokeReadySettingChanged();
		_clearLoadedGameBtn.SelfActive = false;
	}

	private void SetLoadGameName(string name)
	{
		_loadGameNameLbl.Text = name;
		InvokeMaxShipsChanged();
		InvokeShipPreviewChanged();
	}

	/// <summary>
	/// Called when a player is added to the game.
	/// </summary>
	private void OnPlayerAdded(object? sender, PlayerEventArgs e)
	{
		InvokeShipAssignabilityChanged();
		WeakEventHandler.Subscribe<IPlayerInfo, EventArgs>(e.Player, "TeamChanged", OnPlayerTeamChanged);
	}

	/// <summary>
	/// Called when a player is removed from the game.
	/// </summary>
	private void OnPlayerRemoved(object? sender, PlayerEventArgs e)
	{
		InvokeShipAssignabilityChanged();
		WeakEventHandler.Unsubscribe<IPlayerInfo, EventArgs>(e.Player, "TeamChanged", OnPlayerTeamChanged);
	}

	/// <summary>
	/// Called when a player's team has been changed.
	/// </summary>
	private void OnPlayerTeamChanged(object? sender, EventArgs e)
	{
		InvokeMaxShipsChanged();
		InvokeShipAssignabilityChanged();
		InvokeShipPreviewChanged();
		InvokeTeamsChanged();
	}

	/// <summary>
	/// Returns whether the specified player is allowed to select a ship.
	/// </summary>
	private bool CanSelectShip(IPlayerInfo player)
	{
		if (player.IndexOnTeam == 0)
		{
			return string.IsNullOrEmpty(_loadGameNameLbl.Text);
		}
		return false;
	}
}
