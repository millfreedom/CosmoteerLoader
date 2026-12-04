using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Application;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// The base class for PvP game modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PvpGameModeManager : GameModeManager, Scoreboard.IScoreboardDataProvider
{
	/// <summary>
	/// Specifies which GUI features should be enabled (or disabled) by the PvpGameModeManager.
	/// </summary>
	[Flags]
	protected enum GuiFeatures : uint
	{
		TimeRemaining = 1u,
		VictoryDefeat = 2u,
		NextGameCountdown = 4u,
		Forfeit = 8u,
		Scoreboard = 0x10u,
		DisableMoney = 0x20u,
		DisableMap = 0x40u,
		DisableSpeed = 0x80u,
		DisableBuild = 0x100u,
		DisablePaint = 0x200u,
		DisableShipEdit = 0x400u,
		DisableShipScreenshot = 0x800u,
		All = uint.MaxValue
	}

	/// <summary>
	/// Causes a player to forfeit by self-destructing all of their control rooms.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Forfeit")]
	public class MPForfeitInput : MPInput
	{
		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			PvpGameModeManager gameMode = (PvpGameModeManager)game.Mode;
			if (force || gameMode.CanForfeit(playerIndex))
			{
				((PvpSimModeManager)game.Sim.Mode).OnPlayerForfeited(playerIndex);
				gameMode.OnPlayerForfeited(playerIndex);
			}
		}
	}

	private const float NEXT_GAME_SECONDS = 11f;

	protected LayoutBox? _timeBox;

	private Label? _timeRemainingLbl;

	private Label? _victoryDefeatLbl;

	private Label? _nextGameCountdownLbl;

	private ImageButton? _forfeitBtn;

	protected LayoutBox? _scoreboardBox;

	private Scoreboard? _scoreboard;

	private Time _battleEndTime;

	[Serialize(ReadContentOnly = true)]
	private readonly HashSet<int> _forfeitedPlayers = new HashSet<int>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public PvpModeRules Rules => GetPvpModeRules();

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new PvpInit Init => (PvpInit)base.Init;

	/// <summary>
	/// Gets the PvpSimModeManager for the current simulation.
	/// </summary>
	public PvpSimModeManager SimMode => (PvpSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets whether the player should be able to save the game.
	/// </summary>
	public override bool AllowSaveGame => GameApp.IsDeveloperMode;

	/// <summary>
	/// Gets whether the player should be allowed to start a new game from the game menu.
	/// </summary>
	public override bool AllowNewGame => false;

	/// <summary>
	/// Gets whether the player should be allowed to load a saved game from the game menu.
	/// </summary>
	public override bool AllowLoadGame => false;

	/// <summary>
	/// Gets whether tutorials should be shown when playing this mode.
	/// </summary>
	public override bool ShowTutorials => false;

	/// <summary>
	/// Gets a read-only collection of the non-observer players in the game.
	/// </summary>
	public ReadOnlyCollection<int> Players { get; private set; }

	/// <summary>
	/// Gets a read-only collection of the different teams in the game.
	/// </summary>
	public ReadOnlyCollection<int> Teams { get; private set; }

	/// <summary>
	/// Gets whether the battle has been ended.
	/// </summary>
	public bool IsBattleEnded { get; private set; }

	/// <summary>
	/// Gets the NetManager for the current game session.
	/// </summary>
	NetManager Scoreboard.IScoreboardDataProvider.NetManager => Game.NetManager;

	/// <summary>
	/// Creates a new PvpGameModeManager for the specified GameRoot.
	/// </summary>
	protected PvpGameModeManager(GameRoot game, PvpInit init)
		: base(game, init)
	{
		if (init == null)
		{
			throw new ArgumentNullException("init");
		}
		InitPlayersAndTeams();
	}

	/// <summary>
	/// Creates a new PvpGameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PvpGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
		InitPlayersAndTeams();
	}

	/// <summary>
	/// Creates and initializes the galaxy map.
	/// </summary>
	public override MapRoot InitGalaxyMap(out MapNode initNode)
	{
		MapRoot map = new MapRoot(Game, null);
		Rules.MapGenerator.Generate(map, new FastRand(Init.RandSeed));
		initNode = map.Nodes.GetNodeClosestTo(Vector2.Zero) ?? throw new Exception("Map had no nodes.");
		return map;
	}

	/// <summary>
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public override void Update()
	{
		base.Update();
		if (_timeRemainingLbl != null)
		{
			if (SimMode.TimeRemaining.HasValue)
			{
				TimeSpan remaining = (Time)(SimMode.TimeRemaining.Value / Sim.ClockScale.Confirmed);
				_timeRemainingLbl.Text = $"{remaining.Minutes:00}:{remaining.Seconds:00}";
			}
			else
			{
				_timeRemainingLbl.Text = "--";
			}
		}
		if (_forfeitBtn != null)
		{
			_forfeitBtn.SelfActive = !IsBattleEnded && Game.LocalPlayerState.Team != -5 && CanForfeit(Game.LocalPlayerIndex);
		}
		if (_scoreboard != null)
		{
			_scoreboard.SelfActive = (bool)Inputs.Multiplayer.ShowScoreboard || ForceScoreboardDisplay();
			if (_scoreboard.SelfActive)
			{
				_scoreboard.Update();
			}
		}
		if (IsBattleEnded && _nextGameCountdownLbl != null)
		{
			Time timeRemaining = Mathx.Max((int)(float)(11f - (Game.NetManager.NetworkTime - _battleEndTime)), 0);
			_nextGameCountdownLbl.Text = Strings.FormatText(GetKeyStringGroup() + "/NextGameCountdownFmt", (int)Mathx.Ceiling(timeRemaining));
			if (timeRemaining <= 0f)
			{
				(Game.NetManager as MPHostManager)?.ReturnToGameSetupScreen();
			}
		}
	}

	/// <summary>
	/// Returns the color to use for ship indicators and minimap dots.
	/// </summary>
	public override Color GetShipIndicatorColor(Ship ship, bool brightenNeutral = false)
	{
		if (ship.Metadata.PlayerIndex < 0)
		{
			if (!brightenNeutral)
			{
				return Settings.GetCurrentNeutralColor();
			}
			return Settings.GetCurrentNeutralColor().Brighten();
		}
		switch (Settings.MPBlipColorMode)
		{
		case MPBlipColorMode.RandomPerPlayer:
			return GetPlayerColor(ship.Metadata.PlayerIndex);
		case MPBlipColorMode.FriendAndFoe:
			if (Game.LocalPlayerState.Team != -5)
			{
				return base.GetShipIndicatorColor(ship, brightenNeutral);
			}
			goto case MPBlipColorMode.RandomPerTeam;
		case MPBlipColorMode.RandomPerTeam:
			return GetTeamColor(ship.Metadata.Team);
		default:
			throw new ArgumentOutOfRangeException();
		}
	}

	/// <summary>
	/// Returns the color for the specified team.
	/// </summary>
	public Color GetTeamColor(int team)
	{
		foreach (int player in Players)
		{
			if (Game.GetPlayerState(player, deterministic: false).Team == team)
			{
				return GetPlayerColor(player);
			}
		}
		return Color.White;
	}

	/// <summary>
	/// Returns the color that should be displayed on UI to identify the specified team.
	/// </summary>
	public Color GetTeamUIColor(int team)
	{
		if (!Teams.Contains(team))
		{
			return Settings.GetCurrentNeutralColor();
		}
		MPBlipColorMode mPBlipColorMode = Settings.MPBlipColorMode;
		if ((uint)mPBlipColorMode > 1u)
		{
			if (mPBlipColorMode != MPBlipColorMode.FriendAndFoe)
			{
				throw new ArgumentOutOfRangeException();
			}
			if (Game.LocalPlayerState.Team != -5)
			{
				if (team == Game.LocalPlayerState.Team)
				{
					return Settings.GetCurrentPlayerColor();
				}
				return Settings.GetCurrentEnemyColor();
			}
		}
		return GetTeamColor(team);
	}

	/// <summary>
	/// Returns the team to which the specified player should belong.
	/// </summary>
	public virtual int GetTeamIndex(int playerIndex)
	{
		if (Init.MPPlayers[playerIndex].Team == -5)
		{
			return -5;
		}
		if (Init.Teams > 0)
		{
			return Init.MPPlayers[playerIndex].Team;
		}
		return playerIndex;
	}

	/// <summary>
	/// Returns the name for the specified team.
	/// </summary>
	public ITextProvider GetTeamName(int team)
	{
		if (Game.PlayerStates.Count((PlayerState ps) => ps.Team == team) == 1)
		{
			foreach (int playerIndex in Players)
			{
				if (Game.GetPlayerState(playerIndex, deterministic: false).Team == team)
				{
					return new SimpleTextProvider(GetPlayerName(playerIndex), null);
				}
			}
			throw new Exception("Internal error.");
		}
		return Strings.KeyStringFmt(GetKeyStringGroup() + "/TeamFmt", team + 1);
	}

	/// <summary>
	/// Returns all of the players that are on the specified team.
	/// </summary>
	public IEnumerable<PlayerState> GetPlayersOnTeam(int team)
	{
		foreach (int playerIndex in Players)
		{
			PlayerState ps = Game.GetPlayerState(playerIndex, deterministic: false);
			if (ps.Team == team)
			{
				yield return ps;
			}
		}
	}

	/// <summary>
	/// Ends the battle, displaying victory, defeat, or draw as appropriate.
	/// </summary>
	public void EndBattle(int? winningTeam)
	{
		using TempList<int> winningTeams = TempList<int>.Alloc();
		if (winningTeam.HasValue)
		{
			winningTeams.Add(winningTeam.Value);
		}
		EndBattle(winningTeams);
	}

	/// <summary>
	/// Ends the battle, displaying victory, defeat, or draw as appropriate.
	/// </summary>
	public async void EndBattle(List<int> winningTeams)
	{
		if (winningTeams == null)
		{
			throw new ArgumentNullException("winningTeams");
		}
		IsBattleEnded = true;
		_battleEndTime = Game.NetManager.NetworkTime;
		Sim.Ships.InvalidateAllSightAndRadarCircles();
		App.Audio.Play(Rules.GameEndSound);
		if (_victoryDefeatLbl != null)
		{
			if (winningTeams.Count == 1)
			{
				_victoryDefeatLbl.Text = Strings.FormatText(GetKeyStringGroup() + "/WinnerFmt", GetTeamName(winningTeams[0]).Text);
				if (Game.LocalPlayerState.Team != -5)
				{
					if (winningTeams.Contains(Game.LocalPlayerState.Team))
					{
						_victoryDefeatLbl.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
					}
					else
					{
						_victoryDefeatLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
					}
				}
			}
			else
			{
				_victoryDefeatLbl.Text = Strings.GetText(GetKeyStringGroup() + "/TieGame");
			}
		}
		Sim.IsPaused = new MPValue<bool>(value: true);
		if (_victoryDefeatLbl != null)
		{
			_victoryDefeatLbl.SelfActive = true;
			InlineArray2<Task> buffer = default;
			buffer[0] = _victoryDefeatLbl.Animator.TweenColorFrom(Color.TransparentWhite, 0.25f, Mathx.EaseIn);
			buffer[1] = _victoryDefeatLbl.Animator.TweenScaleFrom(new Vector2(3f, 3f), 0.5f, Mathx.EaseIn);
			await Task.WhenAll(buffer);
		}
		if (_nextGameCountdownLbl != null)
		{
			_nextGameCountdownLbl.SelfActive = true;
			_nextGameCountdownLbl.Animator.TweenColorFrom(Color.TransparentWhite, 1f, Mathx.EaseInOut);
		}
		if (_forfeitBtn != null)
		{
			_forfeitBtn.SelfActive = false;
		}
	}

	/// <summary>
	/// Returns an application state that displays the results of this game.
	/// </summary>
	public override IAppState? GetMatchResultsScreen(out Action? disposeMatchResults)
	{
		disposeMatchResults = null;
		if (_scoreboard != null)
		{
			MatchResultsDialog mrd = new MatchResultsDialog(Game);
			_scoreboard.Unparent();
			_scoreboard.SelfActive = true;
			_scoreboard.Update();
			_scoreboard.AutoSize.Bounds = new PaddedRectProvider(Game.Gui.ScaledBoundsProvider, new Borders(0f, 20f, 0f, 52f));
			_scoreboard.AutoSize.Anchor = new Vector2(0.5f, 0f);
			mrd.Box.AddChild(_scoreboard);
			_scoreboard = null;
			return mrd;
		}
		return null;
	}

	/// <summary>
	/// Called when a player has forfeited the game.
	/// </summary>
	public virtual void OnPlayerForfeited(int playerIndex)
	{
		_forfeitedPlayers.Add(playerIndex);
	}

	/// <summary>
	/// Returns whether the specified player can forfeit the game.
	/// </summary>
	public bool CanForfeit(int playerIndex)
	{
		if (!_forfeitedPlayers.Contains(playerIndex))
		{
			return !IsPlayerDefeated(playerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified player has forfeited the game.
	/// </summary>
	public bool HasPlayerForfeited(int playerIndex)
	{
		return _forfeitedPlayers.Contains(playerIndex);
	}

	/// <summary>
	/// Returns whether the specified team has forfeited.
	/// </summary>
	public virtual bool HasTeamForfeited(int team)
	{
		foreach (int playerIndex in Players)
		{
			int t = Game.GetPlayerState(playerIndex, deterministic: false).Team;
			if (t == team && !HasPlayerForfeited(playerIndex))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified player has been defeated.
	/// </summary>
	public virtual bool IsPlayerDefeated(int playerIndex)
	{
		return HasPlayerForfeited(playerIndex);
	}

	/// <summary>
	/// Returns whether the specified team has been defeated.
	/// </summary>
	public virtual bool IsTeamDefeated(int team)
	{
		foreach (int playerIndex in Players)
		{
			int t = Game.GetPlayerState(playerIndex, deterministic: false).Team;
			if (t == team && !IsPlayerDefeated(playerIndex))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Returns the number of undefeated players still in the game.
	/// </summary>
	public int CountUndefeatedPlayers()
	{
		int total = 0;
		foreach (int playerIndex in Players)
		{
			if (!IsPlayerDefeated(playerIndex))
			{
				total++;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the number of undefeated teams still in the game.
	/// </summary>
	public int CountUndefeatedTeams()
	{
		int total = 0;
		foreach (int team in Teams)
		{
			if (!IsTeamDefeated(team))
			{
				total++;
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the number of players on the specified team.
	/// </summary>
	public int CountPlayersOnTeam(int team, bool undefeated)
	{
		return Enumerable.Count(Players, (int index) => Game.GetPlayerState(index, deterministic: false).Team == team && (!undefeated || !IsPlayerDefeated(index)));
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public override bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (mpInput == null)
		{
			throw new ArgumentNullException("mpInput");
		}
		if (!(mpInput is MPSetPausedInput) && !(mpInput is MPSetClockScaleInput))
		{
			if (!(mpInput is MPUpdateShipInput usi))
			{
				if (!(mpInput is MPUpdatePaintInput))
				{
					if (mpInput is MPForfeitInput)
					{
						return true;
					}
					return base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID);
				}
				return Init.ShipConstruction;
			}
			if (!usi.UpdateInfo.HasShip)
			{
				return false;
			}
			return Init.ShipConstruction;
		}
		return AllowSpeedControl(sourcePlayerID);
	}

	/// <summary>
	/// Called when the specified player has left the game.
	/// </summary>
	public override void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
		base.OnPlayerLeft(playerIndex, playerID);
		int team = Game.GetPlayerState(playerIndex, deterministic: true).Team;
		if (team != -5)
		{
			OnPlayerForfeited(playerIndex);
		}
	}

	/// <summary>
	/// Returns whether the specified ship is legal to be spawned.
	/// </summary>
	public virtual bool IsShipLegal(int playerIndex, int shipIndex, Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specified player has been defeated.
	/// </summary>
	bool Scoreboard.IScoreboardDataProvider.IsPlayerDefeated(MessengerID playerID)
	{
		if (Game.DisconnectedPlayersByID.ContainsKey(playerID))
		{
			return true;
		}
		return IsPlayerDefeated(GetPlayerIndex(playerID));
	}

	/// <summary>
	/// Initializes the lists of players and teams.
	/// </summary>
	[MemberNotNull(new string[] { "Players", "Teams" })]
	private void InitPlayersAndTeams()
	{
		using TempHashSet<int> teams = TempHashSet<int>.Alloc();
		List<int> players = new List<int>();
		for (int playerIndex = 0; playerIndex < Init.MPPlayers.Count; playerIndex++)
		{
			int team = GetTeamIndex(playerIndex);
			Game.GetPlayerState(playerIndex, deterministic: true).Team = team;
			if (team != -5)
			{
				players.Add(playerIndex);
				teams.Add(team);
			}
		}
		Players = players.AsReadOnly();
		List<int> list = new List<int>(teams);
		list.Sort();
		Teams = list.AsReadOnly();
	}

	/// <summary>
	/// Returns the rules for this game mode.
	/// </summary>
	protected abstract PvpModeRules GetPvpModeRules();

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected abstract string GetKeyStringGroup();

	/// <summary>
	/// Returns whether the scoreboard should be displayed even if the player isn't deliberately showing it.
	/// </summary>
	protected virtual bool ForceScoreboardDisplay()
	{
		return false;
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		GuiFeatures features = GuiFeatures.All;
		if (Init.ShipConstruction)
		{
			features &= ~(GuiFeatures.DisableBuild | GuiFeatures.DisablePaint);
		}
		CreateModeSpecificGui(features);
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected void CreateModeSpecificGui(GuiFeatures features)
	{
		base.CreateModeSpecificGui();
		if ((features & GuiFeatures.TimeRemaining) != 0)
		{
			_timeBox = new LayoutBox();
			_timeBox.AnchorRect = AnchorPresets.TopCenter;
			_timeBox.Y = 10f;
			_timeBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_timeBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_timeBox.AutoSize.Anchor = new Vector2(0.5f, 0f);
			_timeBox.ToolTipDisplay = Game.Gui.ToolTipBelow;
			_timeBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
			Game.Gui.RootWidget.AddChild(_timeBox);
			Game.Gui.IndicatorBlockers.Add(_timeBox);
			_timeRemainingLbl = new Label();
			_timeRemainingLbl.Size = new Vector2(76f, 36f);
			_timeRemainingLbl.TextRenderer.FontSize = 24;
			_timeRemainingLbl.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/TimeRemainingTip");
			_timeBox.AddChild(_timeRemainingLbl);
			Game.Gui.GameSpeedBar.Y += 46f;
			Game.Gui.PausedLabel.Y += 46f;
		}
		if ((features & GuiFeatures.VictoryDefeat) != 0)
		{
			_victoryDefeatLbl = new Label();
			_victoryDefeatLbl.TextRenderer.FontSize = 48;
			_victoryDefeatLbl.TextRenderer.Font = WidgetRules.Instance.GlowFont;
			_victoryDefeatLbl.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_victoryDefeatLbl.SelfActive = false;
			Game.Gui.RootWidget.AddChild(_victoryDefeatLbl);
		}
		if ((features & GuiFeatures.NextGameCountdown) != 0)
		{
			_nextGameCountdownLbl = new Label();
			_nextGameCountdownLbl.SelfActive = false;
			_nextGameCountdownLbl.AnchorRect = AnchorPresets.Center;
			_nextGameCountdownLbl.Rect = new Rect(0f, 30f, 0f, 0f);
			_nextGameCountdownLbl.TextRenderer.HAlignment = HAlignment.Center;
			_nextGameCountdownLbl.TextRenderer.VAlignment = VAlignment.Top;
			_nextGameCountdownLbl.TextRenderer.OversizeMode = OversizeMode.None;
			_nextGameCountdownLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			Game.Gui.RootWidget.AddChild(_nextGameCountdownLbl);
		}
		if ((features & GuiFeatures.Forfeit) != 0)
		{
			_forfeitBtn = new ImageButton(Rules.ForfeitIcon);
			_forfeitBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
			_forfeitBtn.Size = new Vector2(40f, 40f);
			_forfeitBtn.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/ForfeitTip");
			_forfeitBtn.Clicked += OnForfeitClicked;
			Game.Gui.MenuBar.AddChild(_forfeitBtn);
		}
		if ((features & GuiFeatures.Scoreboard) != 0)
		{
			_scoreboardBox = new LayoutBox();
			_scoreboardBox.NineSlice.Flags = NineSliceFlags.None;
			_scoreboardBox.AnchorRect = AnchorPresets.Center;
			_scoreboardBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_scoreboardBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_scoreboardBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
			_scoreboardBox.AutoSize.Bounds = Game.Gui.ScaledBoundsProvider;
			_scoreboardBox.InputBlockMode = InputBlockMode.Auto;
			Game.Gui.RootWidget.AddChild(_scoreboardBox);
			Scoreboard.ScoreboardConfig scoreboardConfig = new Scoreboard.ScoreboardConfig(GetKeyStringGroup());
			GetScoreboardColumns(scoreboardConfig.Columns);
			scoreboardConfig.ShowTeams = Init.Teams > 0;
			scoreboardConfig.HeaderFontSize = 16;
			scoreboardConfig.TeamFontSize = 16;
			scoreboardConfig.PlayerFontSize = (scoreboardConfig.ShowTeams ? 14 : 16);
			scoreboardConfig.HeaderHeight = 32f;
			scoreboardConfig.TeamHeight = 32f;
			scoreboardConfig.PlayerHeight = (scoreboardConfig.ShowTeams ? 28 : 32);
			scoreboardConfig.LocalPlayerIsHost = Game.NetManager.IsHost;
			scoreboardConfig.EnableScrollbar = true;
			for (int i = 0; i < Init.MPPlayers.Count; i++)
			{
				if (Init.Teams != -5)
				{
					MPPlayerInit player = Init.MPPlayers[i];
					Scoreboard.PlayerInfo pi = new Scoreboard.PlayerInfo(GetPlayerName(i));
					pi.PlayerID = player.PlayerID;
					pi.UniquePlayerKey = player.UniquePlayerKey;
					pi.Color = GetPlayerScoreboardColor(player.PlayerID);
					pi.Team = player.Team;
					pi.IsLocalPlayer = player.PlayerID == Game.NetManager.LocalPlayerID;
					pi.IsHost = player.IsHost;
					pi.IsHuman = player.IsHuman;
					pi.IsAIPlayer = player.IsAIPlayer;
					pi.IsObserver = player.Team == -5;
					scoreboardConfig.Players.Add(pi);
				}
			}
			_scoreboard = new Scoreboard(this, scoreboardConfig);
			_scoreboard.SelfActive = false;
			_scoreboard.NineSlice.Flags = NineSliceFlags.Center;
			_scoreboard.DockedChildren.BorderPadding = new Borders(10f, 0f, 10f, 5f);
			_scoreboard.InputBlockMode = InputBlockMode.Never;
			_scoreboard.AutoSize.Bounds = Game.Gui.ScaledBoundsProvider;
			_scoreboard.AutoSize.Anchor = new Vector2(0.5f, 0f);
			_scoreboard.AnchorRect = AnchorPresets.TopLeft;
			_scoreboardBox.AddChild(_scoreboard);
			_scoreboard.Activated += delegate
			{
				Game.Gui.RootWidget.Children.RaiseToFront(_scoreboardBox);
			};
		}
		if ((features & GuiFeatures.DisableMoney) != 0)
		{
			Game.Gui.PlayerMoneyLabel.Unparent();
		}
		if ((features & GuiFeatures.DisableMap) != 0)
		{
			Game.Gui.ToggleMapButton.Unparent();
		}
		if ((features & GuiFeatures.DisableSpeed) != 0 && !AllowSpeedControl(Game.NetManager.LocalPlayerID))
		{
			Game.Gui.GameSpeedBar.Unparent();
		}
		if ((features & GuiFeatures.DisableBuild) != 0)
		{
			Game.Gui.ShipGui.BuildButton.Unparent();
		}
		if ((features & GuiFeatures.DisablePaint) != 0)
		{
			Game.Gui.ShipGui.PaintButton.Unparent();
		}
		if ((features & GuiFeatures.DisableShipEdit) != 0)
		{
			Game.Gui.ShipGui.ShipsCard.EditInfoButton.Unparent();
		}
		if ((features & GuiFeatures.DisableShipScreenshot) != 0)
		{
			Game.Gui.ShipGui.ShipsCard.ScreenshotMenu.Unparent();
		}
	}

	/// <summary>
	/// Fills the specified list with the information for each scoreboard column.
	/// </summary>
	protected virtual void GetScoreboardColumns(List<Scoreboard.ColumnInfo> columns)
	{
	}

	/// <summary>
	/// Fills the specified list with the information for each player board column.
	/// </summary>
	protected virtual void GetPlayerBoardColumns(List<Scoreboard.ColumnInfo> columns)
	{
	}

	/// <summary>
	/// Returns the object that provides data to the player board.
	/// </summary>
	protected override Scoreboard.IScoreboardDataProvider GetPlayerBoardDataProvider()
	{
		return this;
	}

	/// <summary>
	/// Returns the player board configuration object.
	/// </summary>
	protected override Scoreboard.ScoreboardConfig GetPlayerBoardConfig(string keyStringGroup)
	{
		Scoreboard.ScoreboardConfig ret = base.GetPlayerBoardConfig(GetKeyStringGroup());
		ret.ShowTeams = Init.Teams > 0;
		GetPlayerBoardColumns(ret.Columns);
		return ret;
	}

	/// <summary>
	/// Called when the player clicks to forfeit the battle.
	/// </summary>
	protected virtual async void OnForfeitClicked(object? sender, EventArgs e)
	{
		if (await TwoButtonDialog.Show(Strings.GetText(GetKeyStringGroup() + "/ForfeitConfirm")) == TwoButtonDialog.DialogResponse.Option1)
		{
			Game.NetManager.EnqueueInput(new MPForfeitInput());
		}
	}

	/// <summary>
	/// Returns whether the specified player is allowed to adjust the game speed.
	/// </summary>
	private bool AllowSpeedControl(MessengerID sourcePlayerID)
	{
		if (IsBattleEnded)
		{
			return false;
		}
		return Init.GameSpeedControl switch
		{
			GameSpeedControl.Disabled => false, 
			GameSpeedControl.HostOnly => Init.MPPlayers.FirstOrDefault((MPPlayerInit p) => p.PlayerID == sourcePlayerID)?.IsHost ?? false, 
			GameSpeedControl.Everyone => true, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns the player index for the specified player ID.
	/// </summary>
	protected int GetPlayerIndex(MessengerID playerID)
	{
		for (int i = 0; i < Init.MPPlayers.Count; i++)
		{
			if (Init.MPPlayers[i].PlayerID == playerID)
			{
				return i;
			}
		}
		throw new Exception("Player ID not found.");
	}
}
