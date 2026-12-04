using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Pooling;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// The base class for PvP game mode config GUIs.
/// </summary>
internal abstract class PvpMPModeConfigGui : MPModeConfigGui
{
	/// <summary>
	/// Specifies which features will be made configurable by the config gui.
	/// </summary>
	[Flags]
	protected enum Features : uint
	{
		Rulesets = 1u,
		MaxPlayers = 2u,
		Teams = 4u,
		GameSpeed = 8u,
		MaxShips = 0x10u,
		Funds = 0x20u,
		TimeLimit = 0x40u,
		ShipAssignment = 0x80u,
		FleetDistance = 0x100u,
		Perimeter = 0x200u,
		ShareTeamFunds = 0x400u,
		FogOfWar = 0x800u,
		AllowIllegalShips = 0x1000u,
		FriendlyFire = 0x2000u,
		LockTeams = 0x4000u,
		AllowObservers = 0x8000u,
		MaxShipValue = 0x10000u,
		GameSpeedControl = 0x20000u,
		AsteroidDensity = 0x40000u,
		NebulasType = 0x80000u,
		ShipConstruction = 0x100000u,
		ResourceDrops = 0x200000u,
		All = uint.MaxValue
	}

	/// <summary>
	/// Specifies whether players can see other players' ships before starting the game.
	/// </summary>
	protected enum ShipPreviewMode
	{
		/// <summary>
		/// Players cannot see anyone else's ships.
		/// </summary>
		Off,
		/// <summary>
		/// Players can only see the ships of players on the same team.
		/// </summary>
		Team,
		/// <summary>
		/// Players can see the ships of all players.
		/// </summary>
		All
	}

	/// <summary>
	/// Specifies which players can assign ships to other players.
	/// </summary>
	protected enum ShipAssignMode
	{
		/// <summary>
		/// Each player can only assign ships to themselves.
		/// Only the host can assign ships to A.I. players.
		/// </summary>
		Self,
		/// <summary>
		/// Only the host can assign ships to players.
		/// </summary>
		Host,
		/// <summary>
		/// Players on the same team can assign ships to each other.
		/// </summary>
		Team,
		/// <summary>
		/// Any player can assign ships to any other player.
		/// </summary>
		All
	}

	protected readonly string _keyStringGroup;

	protected readonly string _rulesetGroup;

	private readonly DropList? _rulesetsDropList;

	private readonly DataBinder<SelectableButton, Ruleset>? _rulesetsBinder;

	private readonly ListDataSource<Ruleset>? _rulesets;

	private readonly MenuItem? _deleteRulesetBtn;

	protected readonly Wrapper<int>? _maxPlayers;

	protected readonly Wrapper<Teams>? _teams;

	protected readonly Wrapper<GameSpeed>? _gameSpeed;

	protected readonly Wrapper<GameSpeedControl>? _gameSpeedControl;

	protected readonly Wrapper<int>? _maxShips;

	protected readonly Wrapper<int>? _funds;

	protected readonly Wrapper<int>? _maxShipValue;

	protected readonly Wrapper<ShipAssignMode>? _shipAssignMode;

	protected readonly Wrapper<ShipPreviewMode>? _shipPreviewMode;

	protected readonly Wrapper<TimeLimit>? _timeLimit;

	protected readonly Wrapper<PvpMapType>? _asteroidDensity;

	protected readonly Wrapper<PvpMapType>? _nebulasType;

	protected readonly Wrapper<FleetDistance>? _fleetDistance;

	protected readonly Wrapper<PerimeterDistance>? _perimeterDistance;

	protected readonly Wrapper<bool>? _shrinkingPerimeter;

	protected readonly Wrapper<bool>? _fogOfWar;

	protected readonly Wrapper<bool>? _allowObservers;

	protected readonly Wrapper<bool>? _allowIllegalShips;

	protected readonly Wrapper<bool>? _friendlyFire;

	protected readonly Wrapper<bool>? _shipConstruction;

	protected readonly Wrapper<bool>? _resourceDrops;

	protected readonly Wrapper<bool>? _shareTeamFunds;

	protected readonly Wrapper<bool>? _lockTeams;

	private bool _onRulesetOptionChangedRegistered;

	/// <summary>
	/// Gets the maximum number of players that are allowed to join the game.
	/// </summary>
	public override int MaxPlayers => _maxPlayers.Value;

	/// <summary>
	/// Gets whether A.I. players are allowed in the game.
	/// </summary>
	public override bool AllowAIPlayers => true;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public PvpModeRules Rules => GetPvpModeRules();

	/// <summary>
	/// Initializes a new PvpMPModeConfigGui.
	/// </summary>
	protected PvpMPModeConfigGui(IGameInfo gameInfo, string keyStringGroup, string rulesetGroup, Features features)
		: base(gameInfo)
	{
		PvpMPModeConfigGui pvpMPModeConfigGui = this;
		_keyStringGroup = keyStringGroup;
		_rulesetGroup = rulesetGroup;
		if (!gameInfo.IsPrototype && (features & Features.Rulesets) != 0)
		{
			SimpleBox box = new SimpleBox();
			box.Height = 32f;
			box.NineSlice.Flags = NineSliceFlags.None;
			box.ToolTips.TextProvider = Strings.KeyString(keyStringGroup + "/RulesetTip");
			AddInSortedOrder(this, box, 0);
			box.AddChild(new Label
			{
				TextProvider = Strings.KeyString(keyStringGroup + "/Ruleset"),
				PercentileRect = new Rect(0f, 0f, 50f, 100f)
			});
			_rulesetsDropList = new DropList();
			_rulesetsDropList.PercentileRect = new Rect(50f, 0f, 50f, 100f);
			_rulesetsDropList.Right = -37f;
			_rulesetsDropList.StateDisabledTextRenderer.CopySettingsFrom(_rulesetsDropList.StateNormalTextRenderer);
			_rulesetsDropList.StateDisabledTextRenderer.SelfActive = false;
			_rulesetsDropList.SelfInputActive = _gameInfo.IsHost;
			_rulesetsDropList.StateNormalTextRenderer.OversizeMode = OversizeMode.Shrink;
			_rulesetsDropList.StateHighlightedTextRenderer.OversizeMode = OversizeMode.Shrink;
			_rulesetsDropList.StatePressedTextRenderer.OversizeMode = OversizeMode.Shrink;
			_rulesetsDropList.StateDisabledTextRenderer.OversizeMode = OversizeMode.Shrink;
			box.AddChild(_rulesetsDropList);
			_rulesets = new ListDataSource<Ruleset>();
			OfficialRuleset[] officialRulesets = Rules.OfficialRulesets;
			if (officialRulesets != null && officialRulesets.Length > 0)
			{
				_rulesets.AddRange(Rules.OfficialRulesets);
			}
			if (Settings.CustomRulesets.TryGetValue(rulesetGroup, out List<CustomRuleset> customRulesets))
			{
				_rulesets.AddRange(customRulesets);
			}
			_rulesetsBinder = _rulesetsDropList.ListBox.Children.BindToData((IDataSource<Ruleset>)_rulesets, (DataBinder<SelectableButton, Ruleset>.WidgetCreator)((Ruleset rs) =>
			{
				ListItem listItem = new ListItem();
				if (rs is OfficialRuleset officialRuleset)
				{
					listItem.TextProvider = officialRuleset.NameKey;
				}
				else
				{
					listItem.Text = ((CustomRuleset)rs).Name;
				}
				return listItem;
			}), (DataBinder<SelectableButton, Ruleset>.WidgetUpdater?)null);
			if (gameInfo.IsHost)
			{
				_rulesetsDropList.ListBox.SelectionManager.WidgetSelected += OnRulesetSelected;
				_rulesetsDropList.ListBox.SelectionManager.WidgetDeselected += OnRulesetDeselected;
			}
			MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerButtonDown)
			{
				PercentileRect = new Rect(100f, 0f, 0f, 100f),
				Left = -32f
			};
			box.AddChild(menu);
			menu.AddItem(Strings.KeyString(keyStringGroup + "/SaveCustomRuleset"), null, OnSaveRulesetClicked);
			_deleteRulesetBtn = menu.AddItem(Strings.KeyString(keyStringGroup + "/DeleteCustomRuleset"), null, OnDeleteRulesetClicked);
			_deleteRulesetBtn.SelfActive = false;
		}
		if ((features & Features.MaxPlayers) != 0)
		{
			_maxPlayers = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/MaxPlayers"), Strings.KeyString(keyStringGroup + "/MaxPlayersTip"), new List<int>(Enumerable.Range(2, 7)), 8, (int i) => new SimpleTextProvider(i.ToString(), null), "MaxPlayers", (object? sender, ValueChangedEventArgs<int> e) =>
			{
				pvpMPModeConfigGui.InvokeMaxPlayersChanged(e);
				pvpMPModeConfigGui.InvokeShipPreviewChanged();
			}, null, 100, showInInfoPanel: false, basic: true, null, null, null, null, includeInRuleset: false);
		}
		if ((features & Features.Teams) != 0)
		{
			_teams = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/Teams"), Strings.KeyString(keyStringGroup + "/TeamsTip"), Rules.Teams, Rules.Teams.First((Teams t) => t.IsDefault), (Teams t) => Strings.KeyStringFmt(t.NameFmtKey, t.TeamCount), "TeamCount", (object? sender, ValueChangedEventArgs<Teams> e) =>
			{
				pvpMPModeConfigGui.InvokeTeamsChanged();
			}, null, 150, showInInfoPanel: true);
		}
		if ((features & Features.GameSpeed) != 0)
		{
			_gameSpeed = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/GameSpeed"), Strings.KeyString(keyStringGroup + "/GameSpeedTip"), GameApp.Rules.Simulation.GameSpeeds, GameApp.Rules.Simulation.GameSpeeds.Find((GameSpeed gs) => gs.Speed.Equals(1f)), (GameSpeed gs) => gs.LongNameKey, "GameSpeed", null, null, 200, showInInfoPanel: true);
		}
		if ((features & Features.GameSpeedControl) != 0)
		{
			_gameSpeedControl = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/GameSpeedControl"), Strings.KeyString(keyStringGroup + "/GameSpeedControlTip"), new GameSpeedControl[3]
			{
				GameSpeedControl.Disabled,
				GameSpeedControl.HostOnly,
				GameSpeedControl.Everyone
			}, GameSpeedControl.Disabled, (GameSpeedControl gsc) => Strings.KeyString($"{keyStringGroup}/GameSpeedControls/{gsc}"), "GameSpeedControl", null, null, 201, showInInfoPanel: true);
		}
		if ((features & Features.Funds) != 0)
		{
			_funds = CreateSyncedNumberBox(Strings.KeyString(keyStringGroup + "/Funds"), Strings.KeyString(keyStringGroup + "/FundsTip"), 1, 999999999, 1000000, "TeamFunds", delegate
			{
				pvpMPModeConfigGui.InvokePlayerFundsChanged();
			}, 400, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString());
		}
		if ((features & Features.MaxShipValue) != 0)
		{
			_maxShipValue = CreateSyncedNumberBox(Strings.KeyString(keyStringGroup + "/MaxShipValue"), Strings.KeyString(keyStringGroup + "/MaxShipValueTip"), 1, 999999999, 1000000, "MaxShipValue", delegate
			{
				pvpMPModeConfigGui.InvokeShipValueRangeChanged();
			}, 500, showInInfoPanel: true, basic: false, (int value) => value.ToXmlCostString(), () => pvpMPModeConfigGui._maxShips == null || pvpMPModeConfigGui._maxShips.Value > 1);
		}
		if ((features & Features.MaxShips) != 0)
		{
			_maxShips = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/MaxShips"), Strings.KeyString(keyStringGroup + "/MaxShipsTip"), new List<int>(Enumerable.Range(1, 5)), 1, (int i) => new SimpleTextProvider(i.ToString(), null), "MaxShips", delegate
			{
				pvpMPModeConfigGui.InvokeMaxShipsChanged();
				pvpMPModeConfigGui.InvokeShipValueRangeChanged();
			}, null, 300, showInInfoPanel: true);
		}
		if ((features & Features.TimeLimit) != 0)
		{
			_timeLimit = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/TimeLimit"), Strings.KeyString(keyStringGroup + "/TimeLimitTip"), Rules.TimeLimits, Rules.TimeLimits.First((TimeLimit tl) => tl.IsDefault), (TimeLimit tl) => Strings.KeyStringFmt(tl.NameFmtKey, tl.Seconds / 60f), "TimeLimit", null, null, 600, showInInfoPanel: true);
		}
		if ((features & Features.ShipAssignment) != 0)
		{
			_shipAssignMode = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/ShipAssignMode"), Strings.KeyString(keyStringGroup + "/ShipAssignModeTip"), new ShipAssignMode[4]
			{
				ShipAssignMode.Self,
				ShipAssignMode.Host,
				ShipAssignMode.Team,
				ShipAssignMode.All
			}, ShipAssignMode.Self, (ShipAssignMode spm) => Strings.KeyString(keyStringGroup + "/ShipAssignModes/" + spm), "ShipAssignMode", delegate
			{
				pvpMPModeConfigGui.InvokeShipAssignabilityChanged();
			}, null, 700);
			_shipPreviewMode = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/ShipPreviewMode"), Strings.KeyString(keyStringGroup + "/ShipPreviewModeTip"), new ShipPreviewMode[3]
			{
				ShipPreviewMode.Off,
				ShipPreviewMode.Team,
				ShipPreviewMode.All
			}, ShipPreviewMode.Off, (ShipPreviewMode spm) => Strings.KeyString(keyStringGroup + "/ShipPreviewModes/" + spm), "ShipPreviewMode", delegate
			{
				pvpMPModeConfigGui.InvokeShipPreviewChanged();
			}, null, 700);
		}
		if ((features & Features.AsteroidDensity) != 0)
		{
			_asteroidDensity = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/AsteroidDensity"), Strings.KeyString(keyStringGroup + "/AsteroidDensityTip"), Rules.AsteroidDensities, Rules.AsteroidDensities.First((PvpMapType fd) => fd.IsDefault), (PvpMapType fd) => fd.NameKey, "AsteroidDensity", null, null, 805, showInInfoPanel: true);
		}
		if ((features & Features.NebulasType) != 0)
		{
			_nebulasType = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/NebulasType"), Strings.KeyString(keyStringGroup + "/NebulasTypeTip"), Rules.NebulasTypes, Rules.NebulasTypes.First((PvpMapType fd) => fd.IsDefault), (PvpMapType fd) => fd.NameKey, "NebulasType", null, null, 806, showInInfoPanel: true);
		}
		if ((features & Features.FleetDistance) != 0)
		{
			_fleetDistance = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/FleetDistance"), Strings.KeyString(keyStringGroup + "/FleetDistanceTip"), Rules.FleetDistances, Rules.FleetDistances.First((FleetDistance fd) => fd.IsDefault), (FleetDistance fd) => Strings.KeyStringFmt(fd.NameFmtKey, fd.Distance), "FleetDistance", null, null, 810, showInInfoPanel: true);
		}
		if ((features & Features.Perimeter) != 0)
		{
			_perimeterDistance = CreateSyncedDropList(Strings.KeyString(keyStringGroup + "/PerimeterDistance"), Strings.KeyString(keyStringGroup + "/PerimeterDistanceTip"), Rules.PerimeterDistances, Rules.PerimeterDistances.First((PerimeterDistance pd) => pd.IsDefault), (PerimeterDistance pd) => Strings.KeyStringFmt(pd.NameFmtKey, pd.Radius), "PerimeterDistance", null, null, 820, showInInfoPanel: true);
			_shrinkingPerimeter = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/ShrinkingPerimeter"), Strings.KeyString(keyStringGroup + "/ShrinkingPerimeterTip"), defaultValue: true, "ShrinkingPerimeter", null, 880, showInInfoPanel: true, basic: false, null, () => pvpMPModeConfigGui._timeLimit == null || pvpMPModeConfigGui._timeLimit.Value.Seconds > 0f);
		}
		if ((features & Features.ShareTeamFunds) != 0)
		{
			_shareTeamFunds = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/ShareFunds"), Strings.KeyString(keyStringGroup + "/ShareFundsTip"), defaultValue: false, "ShareFunds", delegate
			{
				pvpMPModeConfigGui.InvokePlayerFundsChanged();
			}, 890, showInInfoPanel: true, basic: false, null, () => pvpMPModeConfigGui._teams == null || pvpMPModeConfigGui._teams.Value.TeamCount != 0);
		}
		if ((features & Features.FogOfWar) != 0)
		{
			_fogOfWar = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/FogOfWar"), Strings.KeyString(keyStringGroup + "/FogOfWarTip"), defaultValue: true, "FogOfWar", null, 1000, showInInfoPanel: true);
		}
		if ((features & Features.AllowIllegalShips) != 0)
		{
			_allowIllegalShips = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/AllowIllegalShips"), Strings.KeyString(keyStringGroup + "/AllowIllegalShipsTip"), defaultValue: false, "AllowIllegalShips", delegate
			{
				pvpMPModeConfigGui.InvokeShipLegalityChanged();
			}, 1100, showInInfoPanel: true);
		}
		if ((features & Features.FriendlyFire) != 0)
		{
			_friendlyFire = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/FriendlyFire"), Strings.KeyString(keyStringGroup + "/FriendlyFireTip"), defaultValue: false, "FriendlyFire", null, 1150, showInInfoPanel: true);
		}
		if ((features & Features.ShipConstruction) != 0)
		{
			_shipConstruction = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/ShipConstruction"), Strings.KeyString(keyStringGroup + "/ShipConstructionTip"), defaultValue: true, "ShipConstruction", null, 1155, showInInfoPanel: true);
		}
		if ((features & Features.ResourceDrops) != 0)
		{
			_resourceDrops = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/ResourceDrops"), Strings.KeyString(keyStringGroup + "/ResourceDropsTip"), defaultValue: false, "ResourceDrops", null, 1160, showInInfoPanel: true);
		}
		if ((features & Features.LockTeams) != 0)
		{
			_lockTeams = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/LockTeams"), Strings.KeyString(keyStringGroup + "/LockTeamsTip"), defaultValue: false, "LockTeams", delegate
			{
				pvpMPModeConfigGui.InvokeTeamJoinabilityChanged();
			}, 1190, showInInfoPanel: false, basic: false, null, null, null, includeInRuleset: false);
		}
		if ((features & Features.AllowObservers) != 0)
		{
			_allowObservers = CreateSyncedToggleButton(Strings.KeyString(keyStringGroup + "/AllowObservers"), Strings.KeyString(keyStringGroup + "/AllowObserversTip"), defaultValue: false, "AllowObservers", delegate
			{
				pvpMPModeConfigGui.InvokeTeamsChanged();
			}, 1200, showInInfoPanel: true, basic: false, null, null, null, includeInRuleset: false);
		}
	}

	/// <summary>
	/// Returns the maximum number of ships that the specified player can select.
	/// </summary>
	public override int GetMaxShipsForPlayer(IPlayerInfo player)
	{
		return _maxShips.Value;
	}

	/// <summary>
	/// Returns whether the local player can assign the specified other player's ships.
	/// </summary>
	public override bool CanAssignPlayerShips(IPlayerInfo player)
	{
		switch (_shipAssignMode.Value)
		{
		case ShipAssignMode.Self:
			if (!player.IsLocalPlayer)
			{
				if (_gameInfo.IsHost)
				{
					return player.IsAIPlayer;
				}
				return false;
			}
			return true;
		case ShipAssignMode.Host:
			return _gameInfo.IsHost;
		case ShipAssignMode.Team:
			if (!player.IsLocalPlayer && (!_gameInfo.IsHost || !player.IsAIPlayer || GetTeamCount() != 0))
			{
				if (_gameInfo.LocalPlayer != null && _gameInfo.LocalPlayer.Team == player.Team)
				{
					return GetTeamCount() > 0;
				}
				return false;
			}
			return true;
		case ShipAssignMode.All:
			return true;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns whether the specified player can assign the specified other player's ships.
	/// </summary>
	public override bool CanPlayerAssignShips(IPlayerInfo fromPlayer, IPlayerInfo forPlayer)
	{
		switch (_shipAssignMode.Value)
		{
		case ShipAssignMode.Self:
			if (fromPlayer != forPlayer)
			{
				if (fromPlayer.IsHostPlayer)
				{
					return forPlayer.IsAIPlayer;
				}
				return false;
			}
			return true;
		case ShipAssignMode.Host:
			return fromPlayer.IsHostPlayer;
		case ShipAssignMode.Team:
			return fromPlayer.Team == forPlayer.Team;
		case ShipAssignMode.All:
			return true;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns whether the local player can see the specified other player's ships.
	/// </summary>
	public override bool CanSeePlayerShips(IPlayerInfo player)
	{
		if (player.IsLocalPlayer)
		{
			return true;
		}
		if (CanAssignPlayerShips(player))
		{
			return true;
		}
		switch (_shipPreviewMode.Value)
		{
		case ShipPreviewMode.Off:
			return false;
		case ShipPreviewMode.Team:
			if (_gameInfo.LocalPlayer != null && _gameInfo.LocalPlayer.Team == player.Team)
			{
				return GetTeamCount() > 0;
			}
			return false;
		case ShipPreviewMode.All:
			return true;
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns the number of teams to display, or 0 for free-for-all.
	/// </summary>
	public virtual int GetTeamCount()
	{
		return _teams.Value.TeamCount;
	}

	/// <summary>
	/// Returns the team to which a newly-joined player should be assigned.
	/// </summary>
	public override int GetNewPlayerTeam()
	{
		int teams = GetTeamCount();
		if (teams > 0)
		{
			int bestTeam = -1;
			int bestCount = int.MaxValue;
			int team;
			for (team = 0; team < teams; team++)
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
		return 0;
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
		if (team == -5 && player.IsAIPlayer)
		{
			return false;
		}
		return !_lockTeams.Value | requestedByHost;
	}

	/// <summary>
	/// Gets the name of the specified team.
	/// </summary>
	public override ITextProvider GetTeamName(int team)
	{
		if (GetTeamCount() > 0)
		{
			return Strings.KeyStringFmt("GameSetupScreen/TeamFmt", team + 1);
		}
		return Strings.KeyString("GameSetupScreen/Players");
	}

	/// <summary>
	/// Returns the amount of funds that the specified player has remaining.
	/// </summary>
	public override int GetPlayerRemainingFunds(IPlayerInfo player)
	{
		if (GetTeamCount() > 0)
		{
			using (TempList<IPlayerInfo> teamPlayers = TempList<IPlayerInfo>.Alloc())
			{
				teamPlayers.AddRange(_gameInfo.Players.Where((IPlayerInfo playerInfo) => playerInfo.Team == player.Team));
				if (!teamPlayers.Contains(player))
				{
					teamPlayers.Add(player);
				}
				if (_shareTeamFunds.Value)
				{
					int remaining = _funds.Value;
					foreach (IPlayerInfo p in teamPlayers)
					{
						remaining -= p.TotalShipValue;
					}
					return remaining;
				}
				int remaining2 = _funds.Value / teamPlayers.Count;
				return remaining2 - player.TotalShipValue;
			}
		}
		return _funds.Value - player.TotalShipValue;
	}

	/// <summary>
	/// Returns the range of possible cost values for the specified ship slot of the specified player.
	/// </summary>
	public override Range<int> GetShipValueRange(IPlayerInfo player, int shipIndex)
	{
		return new Range<int>(0, (_maxShips.Value > 1) ? _maxShipValue.Value : int.MaxValue);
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
		Wrapper<bool> allowIllegalShips = _allowIllegalShips;
		if (allowIllegalShips == null || !allowIllegalShips.Value)
		{
			return Rules.IsShipDesignLegal(ship);
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified player is allowed to "ready" themselves to start the game.
	/// </summary>
	public override bool CanPlayerReady(IPlayerInfo player)
	{
		if (player.Team == -5)
		{
			return true;
		}
		int shipCount = player.ShipCount;
		if (shipCount == 0)
		{
			return false;
		}
		if (GetPlayerRemainingFunds(player) < 0)
		{
			return false;
		}
		for (int i = 0; i < shipCount; i++)
		{
			Range<int> valueRange = GetShipValueRange(player, i);
			int shipCost = player.GetShipCost(i);
			if (shipCost < valueRange.Min || shipCost > valueRange.Max)
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Fills the specified list with settings that should be sent with lobby game update messages
	/// to be displayed in the game info panel.
	/// </summary>
	public override void GetModeSettingsForLobbyGameUpdate(List<(string Key, int Value)> modeSettings, out int? officialRuleset)
	{
		base.GetModeSettingsForLobbyGameUpdate(modeSettings, out officialRuleset);
		if (_rulesetsDropList?.SelectedWidget != null)
		{
			Ruleset curRuleset = _rulesetsBinder.GetDataForWidget(_rulesetsDropList.SelectedWidget);
			if (curRuleset is OfficialRuleset official)
			{
				officialRuleset = Rules.OfficialRulesets.IndexOf(official, null);
			}
		}
	}

	/// <summary>
	/// Returns the name of the specified official ruleset, or null if that ruleset doesn't exist.
	/// </summary>
	public override ITextProvider? GetOfficialRulesetName(int index)
	{
		if (Rules.OfficialRulesets != null && index >= 0 && index < Rules.OfficialRulesets.Length)
		{
			return Rules.OfficialRulesets[index].NameKey;
		}
		return null;
	}

	/// <summary>
	/// Returns the short name of the specified official ruleset, or null if that ruleset doesn't exist.
	/// </summary>
	public override ITextProvider? GetOfficialRulesetShortName(int index)
	{
		if (Rules.OfficialRulesets != null && index >= 0 && index < Rules.OfficialRulesets.Length)
		{
			return Rules.OfficialRulesets[index].ShortNameKey;
		}
		return null;
	}

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	protected abstract PvpModeRules GetPvpModeRules();

	/// <summary>
	/// Returns the default ruleset, or null if there is no default ruleset.
	/// </summary>
	protected override Ruleset? GetDefaultRuleset()
	{
		return Rules.OfficialRulesets?.FirstOrDefault((OfficialRuleset rs) => rs.IsDefault);
	}

	/// <summary>
	/// Called when a ruleset is selected by the host.
	/// </summary>
	protected virtual void OnRulesetSelected(object? sender, WidgetEventArgs e)
	{
		Ruleset ruleset = _rulesetsBinder.GetDataForWidget(_rulesetsDropList.SelectedWidget);
		SetToRuleset(ruleset);
		_deleteRulesetBtn.SelfActive = ruleset is CustomRuleset;
	}

	/// <summary>
	/// Called when a rulesets is deselected by the host.
	/// </summary>
	private void OnRulesetDeselected(object? sender, WidgetEventArgs e)
	{
		_deleteRulesetBtn.SelfActive = false;
	}

	/// <summary>
	/// Called when a ruleset option has been changed.
	/// </summary>
	protected override void OnRulesetOptionChanged()
	{
		if (!_onRulesetOptionChangedRegistered)
		{
			App.Director.FrameStarting += OnUpdateRuleset;
			_onRulesetOptionChangedRegistered = true;
		}
	}

	/// <summary>
	/// Called when the ruleset needs to be updated.
	/// </summary>
	private void OnUpdateRuleset(object? sender, EventArgs e)
	{
		if (_rulesetsDropList != null)
		{
			Ruleset matchingRuleset = _GetMatchingRuleset();
			if (matchingRuleset != null)
			{
				_rulesetsDropList.SelectedWidget = _rulesetsBinder.GetWidgetForData(matchingRuleset);
			}
			else
			{
				_rulesetsDropList.SelectedWidget = null;
				_rulesetsDropList.TextProvider = Strings.KeyString(_keyStringGroup + "/CustomRuleset");
			}
			App.Director.FrameStarting -= OnUpdateRuleset;
			_onRulesetOptionChangedRegistered = false;
		}
		Ruleset? _GetMatchingRuleset()
		{
			if (_rulesetsDropList.SelectedWidget != null)
			{
				Ruleset curRuleset = _rulesetsBinder.GetDataForWidget(_rulesetsDropList.SelectedWidget);
				if (MatchesRuleset(curRuleset))
				{
					return curRuleset;
				}
			}
			foreach (Ruleset ruleset in _rulesets)
			{
				if (MatchesRuleset(ruleset))
				{
					return ruleset;
				}
			}
			return null;
		}
	}

	/// <summary>
	/// Called when the player clicks to save a custom ruleset.
	/// </summary>
	private async void OnSaveRulesetClicked(object? sender, EventArgs e)
	{
		string name = await TwoButtonTextEntryDialog.Show(Strings.GetText(_keyStringGroup + "/SaveCustomRulesetMsg"), null, null, null, (string s) => s.Length > 0);
		if (name != null)
		{
			CustomRuleset cr = new CustomRuleset(name);
			SaveToRuleset(cr);
			if (!Settings.CustomRulesets.TryGetValue(_rulesetGroup, out List<CustomRuleset> customRulesets))
			{
				Settings.CustomRulesets.Add(_rulesetGroup, customRulesets = new List<CustomRuleset>());
			}
			customRulesets.Add(cr);
			customRulesets.Sort((CustomRuleset customRuleset, CustomRuleset customRuleset2) => StringComparer.CurrentCulture.Compare(customRuleset.Name, customRuleset2.Name));
			int insertIndex = Rules.OfficialRulesets.Length + customRulesets.IndexOf(cr);
			_rulesets.Insert(insertIndex, cr);
			_rulesetsDropList.SelectedWidget = _rulesetsBinder.GetWidgetForData(cr);
			OnRulesetOptionChanged();
		}
	}

	/// <summary>
	/// Called when the player clicks to delete a custom ruleset.
	/// </summary>
	private async void OnDeleteRulesetClicked(object? sender, EventArgs e)
	{
		CustomRuleset rs = (CustomRuleset)_rulesetsBinder.GetDataForWidget(_rulesetsDropList.SelectedWidget);
		if (await TwoButtonDialog.Show(Strings.FormatText(_keyStringGroup + "/DeleteCustomRulesetConfirmFmt", StringTools.EscapeForXml(rs.Name))) == TwoButtonDialog.DialogResponse.Option1)
		{
			Settings.CustomRulesets[_rulesetGroup].Remove(rs);
			_rulesets.Remove(rs);
			OnRulesetOptionChanged();
		}
	}
}
