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

namespace Cosmoteer.Modes.Creative;

/// <summary>
/// Provides configuration options for multiplayer creative mode games.
/// </summary>
[MPGameModeConfig("Creative", "CreativeModeConfig/Name", "CreativeModeConfig/Description", LobbyType.CoOp, SortOrder = 1)]
internal class CreativeMPModeConfigGui : MPModeConfigGui
{
	protected readonly Wrapper<int>? _maxPlayers;

	protected readonly Wrapper<MapSize>? _mapSize;

	protected readonly Wrapper<bool>? _generatePlanets;

	protected readonly Wrapper<bool>? _generateNebulas;

	protected readonly Wrapper<bool>? _generateFtlGates;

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
	/// Gets the rules for this game mode.
	/// </summary>
	public CreativeModeRules Rules => GameApp.Rules.CreativeMode;

	/// <summary>
	/// Gets whether there is a game to be loaded
	/// </summary>
	public override bool IsGameLoaded => _loadGamePath != null;

	/// <summary>
	/// Creates a new CreativeMPModeConfigGui.
	/// </summary>
	public CreativeMPModeConfigGui(IGameInfo gameInfo)
		: base(gameInfo)
	{
		_maxPlayers = CreateSyncedDropList(Strings.KeyString("CreativeModeConfig/MaxPlayers"), Strings.KeyString("CreativeModeConfig/MaxPlayersTip"), new List<int>(Enumerable.Range(2, 7)), 8, (int i) => new SimpleTextProvider(i.ToString(), null), "MaxPlayers", (object? sender, ValueChangedEventArgs<int> e) =>
		{
			InvokeMaxPlayersChanged(e);
		}, null, 100, showInInfoPanel: false, basic: true, null, null, null, null, includeInRuleset: false);
		_mapSize = CreateSyncedDropList(Strings.KeyString("CreativeModeConfig/MapSize"), Strings.KeyString("CreativeModeConfig/MapSizeTip"), Rules.MapSizes, Rules.MapSizes[0], (MapSize ms) => ms.NameKey, "MapSize", null, (MapSize ms) => ms.TipKey, 200, showInInfoPanel: true, basic: true, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_generatePlanets = CreateSyncedToggleButton(Strings.KeyString("CreativeModeConfig/GeneratePlanets"), Strings.KeyString("CreativeModeConfig/GeneratePlanetsTip"), defaultValue: false, "GeneratePlanets", null, 210, showInInfoPanel: true, basic: true, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_generateNebulas = CreateSyncedToggleButton(Strings.KeyString("CreativeModeConfig/GenerateNebulas"), Strings.KeyString("CreativeModeConfig/GenerateNebulasTip"), defaultValue: false, "GenerateNebulas", null, 211, showInInfoPanel: true, basic: true, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		_generateFtlGates = CreateSyncedToggleButton(Strings.KeyString("CreativeModeConfig/GenerateFtlGates"), Strings.KeyString("CreativeModeConfig/GenerateFtlGatesTip"), defaultValue: false, "GenerateFtlGates", null, 212, showInInfoPanel: true, basic: true, null, null, () => string.IsNullOrEmpty(_loadGameNameLbl.Text));
		if (!gameInfo.IsPrototype)
		{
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
		}
	}

	/// <summary>
	/// Returns the team to which a newly-joined player should be assigned.
	/// </summary>
	public override int GetNewPlayerTeam()
	{
		return 0;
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
		return team == 0;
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
		return CanSeeTeam(player.Team);
	}

	/// <summary>
	/// Gets the name of the specified team.
	/// </summary>
	public override ITextProvider GetTeamName(int team)
	{
		return Strings.KeyString("GameSetupScreen/Players");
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
			return new LoadGameInit(players, data);
		}
		SimGenerationFlags genFlags = SimGenerationFlags.None;
		if (_generatePlanets.Value)
		{
			genFlags |= SimGenerationFlags.Planets;
		}
		if (_generateNebulas.Value)
		{
			genFlags |= SimGenerationFlags.Nebulas;
		}
		if (_generateFtlGates.Value)
		{
			genFlags |= SimGenerationFlags.FtlGates;
		}
		return new CreativeInit(players, Array.IndexOf(Rules.MapSizes, _mapSize.Value), genFlags, randSeed);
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
		string mode = typeof(CreativeGameModeManager).GetCustomAttribute<SerialDerivedTypeAttribute>(inherit: false).TypeName ?? "CreativeGameModeManager";
		string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.Load, allowModSync: false, (string? m) => m == mode);
		if (filename != null)
		{
			GameSaveHandler.SaveHeaderInfo saveHeaderInfo = GameRoot.GetHeaderInfo(filename);
			if (!(mode != saveHeaderInfo.Mode))
			{
				_loadGamePath = new AbsolutePath(filename);
				_setLoadGameNameRpc(Path.GetFileNameWithoutExtension(filename));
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
	}
}
