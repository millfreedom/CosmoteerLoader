using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.UI;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Application;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// The base class for PvP BuildBattle-style game modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "BuildBattleMode")]
internal class BuildBattleGameModeManager : PvpGameModeManager
{
	/// <summary>
	/// Can be sent by a player to unlock a tech.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "UnlockTech_BuildBattle")]
	public class MPUnlockTechInput : MPInput
	{
		[Serialize]
		public ID<BuildBattleTechRules> TechID;

		public MPUnlockTechInput(ID<BuildBattleTechRules> techID)
		{
			TechID = techID;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			BuildBattleGameModeManager gameMode = (BuildBattleGameModeManager)game.Mode;
			if (gameMode._currentlyOfferedTechs[playerIndex].Contains(TechID) || (gameMode._playersStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> stashedTechID) && stashedTechID == TechID))
			{
				int additionalCost = gameMode._playerUnlockedTechsThisRound[playerIndex].Count * gameMode.Init.AdditionalUnlockCost;
				int totalCost = gameMode.Rules.TechsByID[TechID].Cost + additionalCost;
				if (totalCost <= 0 || totalCost <= gameMode.Game.GetPlayerState(playerIndex, deterministic: true).Money)
				{
					gameMode.UnlockTech(TechID, playerIndex);
				}
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to unlock a tech.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "LockTech_BuildBattle")]
	public class MPRefundTechInput : MPInput
	{
		[Serialize]
		public ID<BuildBattleTechRules> TechID;

		public MPRefundTechInput(ID<BuildBattleTechRules> techID)
		{
			TechID = techID;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			BuildBattleGameModeManager gameMode = (BuildBattleGameModeManager)game.Mode;
			if (gameMode.CanRefundTech(TechID, playerIndex, flashAndSoundOnError: false))
			{
				gameMode.RefundUnlockedTech(TechID, playerIndex);
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to indicate that they're ready for the next phase.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "Ready_BuildBattle")]
	public class MPSetReadyInput : MPInput
	{
		[Serialize]
		public bool Ready;

		public MPSetReadyInput(bool ready)
		{
			Ready = ready;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			BuildBattleGameModeManager gameMode = (BuildBattleGameModeManager)game.Mode;
			if (Ready)
			{
				if (gameMode.SimMode.PlayersBuildPhaseShips[playerIndex].Commands.CanExecuteCommands)
				{
					gameMode._playersReady[playerIndex] = Ready;
					if (playerIndex == game.LocalPlayerIndex)
					{
						game.Gui.ShipGui.BuildToolbox.SelfActive = false;
						gameMode._readyButton.SelfActive = false;
						gameMode._cancelReadyButton.SelfActive = true;
					}
				}
			}
			else
			{
				gameMode._playersReady[playerIndex] = Ready;
				if (playerIndex == game.LocalPlayerIndex)
				{
					gameMode._cancelReadyButton.SelfActive = false;
					gameMode._readyButton.SelfActive = true;
				}
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to self destruct their battle phase ship even if it's currently under the control of an AI player.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "TeamSelfDestruct_BuildBattle")]
	private class MPTeamSelfDestructInput : MPInput
	{
		/// <summary>
		/// Gets a modifiable list of ships to self-destruct.
		/// </summary>
		[Serialize(ReadContentOnly = true)]
		public List<Ship?> Ships { get; } = new List<Ship>();

		/// <summary>
		/// Gets or sets the duration of the self-destruct.
		/// </summary>
		[Serialize]
		public Time Duration { get; set; } = 5f;

		/// <summary>
		/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
		/// </summary>
		public override bool IsEmpty => Ships.Count == 0;

		/// <summary>
		/// Creates a new MPSelfDestructShipsInput.
		/// </summary>
		public MPTeamSelfDestructInput()
		{
		}

		/// <summary>
		/// Creates a new MPSelfDestructShipsInput that self-destructs the specified ship.
		/// </summary>
		public MPTeamSelfDestructInput(Ship ship)
		{
			Ships.Add(ship);
		}

		/// <summary>
		/// Creates a new MPSelfDestructShipsInput that self-destructs the specified ships.
		/// </summary>
		public MPTeamSelfDestructInput(IEnumerable<Ship> ships)
		{
			Ships.AddRange(ships);
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Ships.Count == 0)
			{
				throw new Exception("Expected at least one ship.");
			}
			BuildBattleGameModeManager gameMode = (BuildBattleGameModeManager)game.Mode;
			if (gameMode.IsBuildPhase)
			{
				return;
			}
			for (int i = 0; i < Ships.Count; i++)
			{
				Ship s = Ships[i];
				if ((force && s != null) || (s != null && s.Metadata.Team == game.GetPlayerState(playerIndex, deterministic: true).Team && (s.Metadata.PlayerIndex == playerIndex || s.Metadata.PlayerIndex == playerIndex + 100)))
				{
					s.SelfDestruct(Duration, forceAllParts: false);
				}
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to stash a tech.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "StashTech_BuildBattle")]
	public class MPStashTechInput : MPInput
	{
		[Serialize]
		public ID<BuildBattleTechRules> TechID;

		public MPStashTechInput(ID<BuildBattleTechRules> techID)
		{
			TechID = techID;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			BuildBattleGameModeManager gameMode = (BuildBattleGameModeManager)game.Mode;
			if (gameMode._currentlyOfferedTechs[playerIndex].Contains(TechID))
			{
				gameMode.StashTech(TechID, playerIndex);
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to un-stash a tech.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "UnStashTech_BuildBattle")]
	public class MPUnStashTechInput : MPInput
	{
		[Serialize]
		public ID<BuildBattleTechRules> TechID;

		public MPUnStashTechInput(ID<BuildBattleTechRules> techID)
		{
			TechID = techID;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			BuildBattleGameModeManager gameMode = (BuildBattleGameModeManager)game.Mode;
			if (gameMode._playersStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> stashedTechID) && stashedTechID == TechID)
			{
				gameMode.StashTech(null, playerIndex);
			}
		}
	}

	public const int AI_CONTROLLED_PLAYER_INDEX_OFFSET = 100;

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<BuildBattleTechRules>>> _playerLockedTechs = new Dictionary<int, HashSet<ID<BuildBattleTechRules>>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<BuildBattleTechRules>>> _playerOfferedTechs = new Dictionary<int, HashSet<ID<BuildBattleTechRules>>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<BuildBattleTechRules>>> _currentlyOfferedTechs = new Dictionary<int, HashSet<ID<BuildBattleTechRules>>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, ID<BuildBattleTechRules>> _playersStashedTech = new Dictionary<int, ID<BuildBattleTechRules>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, ID<BuildBattleTechRules>> _playersUnlockedStashedTech = new Dictionary<int, ID<BuildBattleTechRules>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<PartRules>>> _playerLockedParts = new Dictionary<int, HashSet<ID<PartRules>>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<ResourceRules>>> _playerLockedResources = new Dictionary<int, HashSet<ID<ResourceRules>>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<BuildBattleTechRules.ToggleChoice>> _playerLockedToggleChoices = new Dictionary<int, HashSet<BuildBattleTechRules.ToggleChoice>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<BuildBattleTechRules>>> _playerUnlockedTechs = new Dictionary<int, HashSet<ID<BuildBattleTechRules>>>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, HashSet<ID<BuildBattleTechRules>>> _playerUnlockedTechsThisRound = new Dictionary<int, HashSet<ID<BuildBattleTechRules>>>();

	private LayoutBox? _techButtonBox;

	private BuildBattleTechButton? _stashedTechButton;

	private LayoutBox? _readyBox;

	private Button? _readyButton;

	private Button? _cancelReadyButton;

	private readonly Dictionary<int, bool> _playersReady = new Dictionary<int, bool>();

	private readonly Dictionary<int, Texture?[]> _playerShipSnapshots = new Dictionary<int, Texture[]>();

	private Label? _phaseTimeLbl;

	private Label? _battleVictoryDefeatLbl;

	private Label? _roundAnnouncementLbl;

	private Label? _roundPhaseLbl;

	private LayoutBox? _roundAnnouncementBox;

	private int _prevSecondsLeft;

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, int> _playerTotalMoneyEarned = new Dictionary<int, int>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, float> _playerTeamMoneyFactor = new Dictionary<int, float>();

	[Serialize]
	private int _currentRoundNumber;

	[Serialize]
	private readonly int[] _winningTeamEachRound;

	[Serialize]
	private readonly Dictionary<int, int> _teamVictoryPoints = new Dictionary<int, int>();

	private readonly Dictionary<int, LayoutBox<Image, Widget>?> _teamVictoryPointIcons = new Dictionary<int, LayoutBox<Image, Widget>>();

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new BuildBattleModeRules Rules => GameApp.Rules.BuildBattleMode;

	/// <summary>
	/// Gets the BuildBattleSimModeManager for the current simulation.
	/// </summary>
	public new BuildBattleSimModeManager SimMode => (BuildBattleSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new BuildBattleInit Init => (BuildBattleInit)base.Init;

	/// <summary>
	/// Gets the number of techs the supplied player (keyed by playerIndex) has unlocked in the current round.
	/// </summary>
	public Dictionary<int, HashSet<ID<BuildBattleTechRules>>> PlayerUnlockedTechsThisRound => _playerUnlockedTechsThisRound;

	/// <summary>
	/// Gets the total money the supplied player (keyed by playerIndex) has earned this game.
	/// </summary>
	public Dictionary<int, int> PlayerTotalMoneyEarned => _playerTotalMoneyEarned;

	/// <summary>
	/// Gets all of the techs the supplied player (keyed by playerIndex) has unlocked this game.
	/// </summary>
	public Dictionary<int, HashSet<ID<BuildBattleTechRules>>> PlayerUnlockedTechs => _playerUnlockedTechs;

	/// <summary>
	/// Gets the supplied players stashed tech (or null if there isn't one stashed).
	/// </summary>
	public Dictionary<int, ID<BuildBattleTechRules>> PlayersStashedTech => _playersStashedTech;

	/// <summary>
	/// Gets the supplied players previously stashed tech if it was unlocked this round (or null if it wasn't unlocked or there isn't one stashed).
	/// </summary>
	public Dictionary<int, ID<BuildBattleTechRules>> PlayersUnlockedStashedTech => _playersUnlockedStashedTech;

	/// <summary>
	/// Gets the whether we're in Build or Battle Phase.
	/// </summary>
	[Serialize]
	public bool IsBuildPhase { get; private set; }

	/// <summary>
	/// Returns false if there are any players who have not indicated they are ready by pressing the ready button.
	/// </summary>
	public bool AllPlayersReady => !_playersReady.ContainsValue(value: false);

	/// <summary>
	/// Gets the current round number.
	/// </summary>
	public int CurrentRoundNumber => _currentRoundNumber;

	/// <summary>
	/// Creates a new BuildBattleGameModeManager for the specified GameRoot.
	/// </summary>
	public BuildBattleGameModeManager(GameRoot game, PvpInit init)
		: base(game, init)
	{
		foreach (int playerIndex in Players)
		{
			_playerLockedTechs.Add(playerIndex, new HashSet<ID<BuildBattleTechRules>>(Rules.TechsByID.Keys));
			_playerLockedParts.Add(playerIndex, new HashSet<ID<PartRules>>(GameApp.Rules.GetShipRules(Rules.ShipRules).PartsByID.Keys));
			_playerLockedParts[playerIndex].RemoveRange(Rules.WhitelistedPartIDs);
			_playerLockedResources.Add(playerIndex, new HashSet<ID<ResourceRules>>(Rules.TechsByResource.Keys));
			_playerLockedToggleChoices.Add(playerIndex, new HashSet<BuildBattleTechRules.ToggleChoice>(Rules.ToggleChoicesUnlockedByTech.Values.SelectMany((HashSet<BuildBattleTechRules.ToggleChoice> set) => set)));
			_playersReady.Add(playerIndex, value: false);
			_playerUnlockedTechsThisRound.Add(playerIndex, new HashSet<ID<BuildBattleTechRules>>());
			_playerShipSnapshots.Add(playerIndex, new Texture[Init.GetMaxRoundsThisGame]);
		}
		_winningTeamEachRound = new int[Init.GetMaxRoundsThisGame];
		for (int i = 0; i < _winningTeamEachRound.Length; i++)
		{
			_winningTeamEachRound[i] = -1;
		}
	}

	/// <summary>
	/// Creates a new BuildBattleGameModeManager for the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected BuildBattleGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
		foreach (int playerIndex in Players)
		{
			_playersReady.Add(playerIndex, value: false);
			_playerShipSnapshots.Add(playerIndex, new Texture[Init.GetMaxRoundsThisGame]);
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this game mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		foreach (Texture[] array in _playerShipSnapshots.Values)
		{
			Texture[] array2 = array;
			for (int i = 0; i < array2.Length; i++)
			{
				array2[i]?.Dispose();
			}
		}
		_playerShipSnapshots.Clear();
		foreach (Ship ship in SimMode.PlayersBuildPhaseShips.Values)
		{
			if (!ship.IsDisposed)
			{
				ship.Dispose();
			}
		}
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public override SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		return new BuildBattleSimModeManager(sim);
	}

	/// <summary>
	/// Called after the galaxy map and initial simulation are created to finish initializing a new game.
	/// </summary>
	public override void FinishInitNewGame()
	{
		int largestTeamPlayerCount = Teams.Select((int team3) => GetPlayersOnTeam(team3).Count()).Max();
		foreach (int team in Teams)
		{
			foreach (PlayerState ps in GetPlayersOnTeam(team))
			{
				float factor = (float)largestTeamPlayerCount / (float)GetPlayersOnTeam(team).Count();
				_playerTeamMoneyFactor.Add(ps.Index, factor);
			}
		}
		foreach (int playerIndex in Players)
		{
			_playerTotalMoneyEarned.Add(playerIndex, (int)((float)Init.FundsPerRound[0] * _playerTeamMoneyFactor[playerIndex]));
		}
		foreach (int team2 in Teams)
		{
			_teamVictoryPoints.Add(team2, 0);
		}
		RandomizeAllPlayersTechSelection();
		IsBuildPhase = true;
	}

	/// <summary>
	/// Adds a victory point to the team it is passed, updates the victory point UI icons and ends the game if the victory point is enough to declare a winner.
	/// </summary>
	public void AddVictoryPoint(int winningTeam)
	{
		if (winningTeam != int.MaxValue)
		{
			_teamVictoryPoints[winningTeam]++;
		}
		else
		{
			foreach (int team in Teams)
			{
				_teamVictoryPoints[team]++;
			}
		}
		_winningTeamEachRound[_currentRoundNumber] = winningTeam;
		UpdateVictoryPointUI();
		if (!_teamVictoryPoints.Any((KeyValuePair<int, int> keyValuePair) => keyValuePair.Value >= Init.VictoryPointLimit))
		{
			return;
		}
		_currentRoundNumber++;
		if (winningTeam != int.MaxValue)
		{
			EndBattle(winningTeam);
			return;
		}
		using TempList<int> winningTeams = TempList<int>.Alloc();
		foreach (int team2 in Teams)
		{
			if (_teamVictoryPoints[team2] >= Init.VictoryPointLimit)
			{
				winningTeams.Add(team2);
			}
		}
		EndBattle(winningTeams);
	}

	private void UpdateVictoryPointUI()
	{
		foreach (int team in Teams)
		{
			if (_teamVictoryPointIcons.TryGetValue(team, out LayoutBox<Image, Widget> vpParent) && vpParent != null)
			{
				for (int i = 0; i < _teamVictoryPoints[team]; i++)
				{
					vpParent.Children[i].Sprite.CopySpriteFrom(Rules.VictoryPointWonIcon);
					WidgetSingleSprite sprite = vpParent.Children[i].Sprite;
					sprite.VertexColor *= GetTeamUIColor(team);
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the specified player has been defeated.
	/// </summary>
	public override bool IsPlayerDefeated(int playerIndex)
	{
		PlayerState ps = Game.GetPlayerState(playerIndex, deterministic: true);
		return IsTeamDefeated(ps.Team);
	}

	/// <summary>
	/// Returns whether the specified team has been defeated.
	/// </summary>
	public override bool IsTeamDefeated(int team)
	{
		foreach (var (t, vp) in _teamVictoryPoints)
		{
			if (vp >= Init.VictoryPointLimit && t != team)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified part is currently locked and cannot be built by the player.
	/// </summary>
	public override bool IsPartLocked(PartRules part, bool hasExisting, bool isRepair, out ITextProvider? tooltip, int? playerIndex = null)
	{
		tooltip = null;
		return IsPartLockedForPlayer(part.ID, playerIndex ?? Game.LocalPlayerIndex);
	}

	/// <summary>
	/// Returns whether the specified resource is currently locked and cannot be designated by the player.
	/// </summary>
	public override bool IsResourceLocked(ResourceRules resourceRules, int? playerIndex = null)
	{
		return IsResourceLockedForPlayer(resourceRules.ID, playerIndex ?? Game.LocalPlayerIndex);
	}

	/// <summary>
	/// Returns whether the specified part is currently locked because the player doesn't have the tech for it.
	/// </summary>
	public bool IsPartLockedForPlayer(ID<PartRules> part, int playerIndex)
	{
		if (IsHumanPlayerIndex(playerIndex))
		{
			return _playerLockedParts[playerIndex].Contains(part);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified part is currently locked because the player doesn't have the tech for it.
	/// </summary>
	public bool IsResourceLockedForPlayer(ID<ResourceRules> resource, int playerIndex)
	{
		if (IsHumanPlayerIndex(playerIndex))
		{
			return _playerLockedResources[playerIndex].Contains(resource);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified part toggle choice is currently locked and cannot be selected by the player.
	/// </summary>
	public override bool IsToggleChoiceLocked(PartRules part, ID<PartToggleGuiRules> toggleID, int choice, Ship? ship)
	{
		if (ship != null)
		{
			return IsToggleChoiceLockedForPlayer(part.ID, toggleID, choice, ship.Metadata.PlayerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified toggle choice is currently locked because the player doesn't have the tech for it.
	/// </summary>
	public bool IsToggleChoiceLockedForPlayer(ID<PartRules> partID, ID<PartToggleGuiRules> toggleID, int choice, int playerIndex)
	{
		if (IsHumanPlayerIndex(playerIndex))
		{
			if (!_playerLockedToggleChoices[playerIndex].Contains(new BuildBattleTechRules.ToggleChoice(toggleID, choice)))
			{
				return _playerLockedToggleChoices[playerIndex].Contains(new BuildBattleTechRules.ToggleChoice(toggleID, choice, partID));
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called after a new game has started and has been initialized, or after a game has been loaded.
	/// </summary>
	/// <param name="loaded">True if the game was loaded from an existing saved game, otherwise false.</param>
	public override void OnGameStarting(bool loaded)
	{
		base.OnGameStarting(loaded);
		if (!Init.MPPlayers[Game.LocalPlayerIndex].IsObserver)
		{
			if (IsBuildPhase)
			{
				Sim.PlayerInput.SelectSingleShip(SimMode.PlayersBuildPhaseShips[Game.LocalPlayerIndex]);
				Game.Gui.ShipGui.BuildToolbox.SelfActive = true;
				_prevSecondsLeft = (int)(SimMode.PhaseTimeRemaining / Sim.ClockScale.Confirmed);
			}
			else
			{
				_readyBox.SelfActive = false;
				_techButtonBox.SelfActive = false;
				_timeBox.Y = 10f;
			}
		}
		AnimatePhaseAnnouncement();
		if (loaded)
		{
			UpdateVictoryPointUI();
		}
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public override bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (!(mpInput is MPUnlockTechInput) && !(mpInput is MPRefundTechInput) && !(mpInput is MPSetReadyInput) && !(mpInput is MPStashTechInput) && !(mpInput is MPUnStashTechInput))
		{
			if (!(mpInput is MPAbandonShipsInput))
			{
				if (mpInput is MPSelfDestructShipsInput || mpInput is MPTeamSelfDestructInput)
				{
					return !IsBuildPhase;
				}
				return base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Called when the specified player has left the game.
	/// </summary>
	public override void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
		base.OnPlayerLeft(playerIndex, playerID);
		_playersReady[playerIndex] = true;
	}

	/// <summary>
	/// Called when a player has forfeited the game.
	/// </summary>
	public override void OnPlayerForfeited(int playerIndex)
	{
		base.OnPlayerForfeited(playerIndex);
		_playersReady[playerIndex] = true;
		if (playerIndex == Game.LocalPlayerIndex)
		{
			_readyBox.SelfActive = false;
			_techButtonBox.SelfActive = false;
			_timeBox.Y = 10f;
		}
		int teamsLeft = 0;
		int survivingTeam = int.MaxValue;
		foreach (int team in Teams)
		{
			if (!HasTeamForfeited(team))
			{
				teamsLeft++;
				survivingTeam = team;
			}
		}
		if (teamsLeft == 1)
		{
			EndBattle(survivingTeam);
		}
		Game.GetPlayerState(playerIndex, deterministic: true).Team = -5;
	}

	/// <summary>
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public override void Update()
	{
		base.Update();
		if (_phaseTimeLbl != null)
		{
			TimeSpan remaining = (Time)(SimMode.PhaseTimeRemaining / Sim.ClockScale.Confirmed);
			_phaseTimeLbl.Text = $"{remaining.Minutes:00}:{remaining.Seconds:00}";
		}
		if (IsBuildPhase)
		{
			ProcessCountdownTimer();
		}
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		_GetDictHashIntHashSet<BuildBattleTechRules>(_playerLockedTechs);
		_GetDictHashIntHashSet<BuildBattleTechRules>(_playerOfferedTechs);
		_GetDictHashIntHashSet<BuildBattleTechRules>(_currentlyOfferedTechs);
		_GetDictHashIntID<BuildBattleTechRules>(_playersStashedTech);
		_GetDictHashIntID<BuildBattleTechRules>(_playersUnlockedStashedTech);
		_GetDictHashIntHashSet<PartRules>(_playerLockedParts);
		_GetDictHashIntHashSet<ResourceRules>(_playerLockedResources);
		_GetDictHashIntHashSetToggleChoice(_playerLockedToggleChoices);
		_GetDictHashIntHashSet<BuildBattleTechRules>(_playerUnlockedTechs);
		_GetDictHashIntHashSet<BuildBattleTechRules>(_playerUnlockedTechsThisRound);
		void _GetDictHashIntHashSet<T>(Dictionary<int, HashSet<ID<T>>> dict)
		{
			dict.Count.GetIntegrityHash(iHash);
			foreach (var (player, set) in dict.OrderBy((KeyValuePair<int, HashSet<ID<T>>> kvp) => kvp.Key))
			{
				player.GetIntegrityHash(iHash);
				set.Count.GetIntegrityHash(iHash);
				foreach (ID<T> item in set.Order())
				{
					item.GetIntegrityHash(iHash);
				}
			}
		}
		void _GetDictHashIntHashSetToggleChoice(Dictionary<int, HashSet<BuildBattleTechRules.ToggleChoice>> dict)
		{
			dict.Count.GetIntegrityHash(iHash);
			foreach (var (player, set) in dict.OrderBy((KeyValuePair<int, HashSet<BuildBattleTechRules.ToggleChoice>> kvp) => kvp.Key))
			{
				player.GetIntegrityHash(iHash);
				set.Count.GetIntegrityHash(iHash);
				foreach (BuildBattleTechRules.ToggleChoice toggleChoice in from v in set
					orderby v.ToggleID, v.PartID
					select v)
				{
					toggleChoice.ToggleID.GetIntegrityHash(iHash);
					toggleChoice.PartID.GetValueOrDefault().GetIntegrityHash(iHash);
					toggleChoice.Mode.GetIntegrityHash(iHash);
				}
			}
		}
		void _GetDictHashIntID<T>(Dictionary<int, ID<T>> dict)
		{
			dict.Count.GetIntegrityHash(iHash);
			foreach (var (player, id) in dict.OrderBy((KeyValuePair<int, ID<T>> kvp) => kvp.Key))
			{
				player.GetIntegrityHash(iHash);
				id.GetIntegrityHash(iHash);
			}
		}
	}

	/// <summary>
	/// Plays countdown beeps every minute, then every Rules.CountdownInterval when the time to next phase is less than Rules.CountdownStart, and finally every
	/// Rules.FastCountdownInterval when the time to next phase is less than Rules.FastCountdownStart .
	/// </summary>
	public void ProcessCountdownTimer()
	{
		int secondsLeft = (int)(SimMode.PhaseTimeRemaining / Sim.ClockScale.Confirmed);
		bool beep = false;
		while (_prevSecondsLeft > secondsLeft)
		{
			_prevSecondsLeft--;
			beep = _prevSecondsLeft <= Rules.FastestCountdownStart || ((!(_prevSecondsLeft <= Rules.FastCountdownStart)) ? (_prevSecondsLeft % Rules.BaseCountdownInterval == 0f) : (_prevSecondsLeft % Rules.FastCountdownInterval == 0f));
		}
		if (beep)
		{
			App.Audio.Play(GameApp.Rules.Menus.CountdownBeepSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Adds income for the specified team.
	/// </summary>
	public void AddTeamIncome(int team, int amount)
	{
		using TempList<int> players = TempList<int>.Alloc();
		foreach (int playerIndex in Players)
		{
			PlayerState ps = Game.GetPlayerState(playerIndex, deterministic: true);
			if (ps.Team == team && !IsPlayerDefeated(playerIndex))
			{
				players.Add(playerIndex);
			}
		}
		if (players.Count == 0)
		{
			return;
		}
		amount /= players.Count;
		foreach (int playerIndex2 in players)
		{
			_playerTotalMoneyEarned[playerIndex2] += amount;
		}
	}

	public bool IsPlayerReady(int playerIndex)
	{
		bool isReady;
		return _playersReady.TryGetValue(playerIndex, out isReady) & isReady;
	}

	/// <summary>
	/// Called by the BuildBattle Sim Mode manager at the end of each build or battle phase. Handles all of the logic to cleanup the existing phase and initialize the next phase.
	/// </summary>
	public void AdvancePhase()
	{
		if (IsBuildPhase)
		{
			Sim.ClockScale = new MPValue<float>(Init.GameSpeed);
			ResetReadyPlayers();
			if (!Init.MPPlayers[Game.LocalPlayerIndex].IsObserver && !HasPlayerForfeited(Game.LocalPlayerIndex))
			{
				_readyBox.SelfActive = false;
				_techButtonBox.SelfActive = false;
				_timeBox.Y = 10f;
			}
			IsBuildPhase = false;
			foreach (int playerIndex in Players)
			{
				if (!HasPlayerForfeited(playerIndex))
				{
					BeginBattlePhaseForPlayer(playerIndex, SimMode.PlayersBuildPhaseShips[playerIndex]);
				}
			}
			SimMode.RestockShipsToCapacity(ignoreManualReceiveToggles: true);
			SimMode.PositionShipsAndCamerasForBattle();
		}
		else
		{
			Sim.ClockScale = new MPValue<float>(1f);
			if (_battleVictoryDefeatLbl != null)
			{
				_battleVictoryDefeatLbl.SelfActive = false;
			}
			ResetReadyPlayers();
			if (!Init.MPPlayers[Game.LocalPlayerIndex].IsObserver && !HasPlayerForfeited(Game.LocalPlayerIndex))
			{
				_readyBox.SelfActive = true;
				_techButtonBox.SelfActive = true;
				_timeBox.Y = 112f;
			}
			ResetPlayersUnlockedTechsThisPhase();
			CleanupAfterBattlePhase();
			_currentRoundNumber++;
			IsBuildPhase = true;
			foreach (int playerIndex2 in Players)
			{
				if (!HasPlayerForfeited(playerIndex2))
				{
					BeginBuildPhaseForPlayer(playerIndex2, SimMode.PlayersBuildPhaseShips[playerIndex2]);
				}
			}
			SimMode.PositionBuildShips(SimMode.PlayersBuildPhaseShips.Values.ToList());
			RandomizeAllPlayersTechSelection();
			if (!Init.MPPlayers[Game.LocalPlayerIndex].IsObserver && !HasPlayerForfeited(Game.LocalPlayerIndex))
			{
				UpdateTechButtons(_techButtonBox);
			}
		}
		AnimatePhaseAnnouncement();
		SimMode.SetNewPhaseTime();
		_prevSecondsLeft = (int)(SimMode.PhaseTimeRemaining / Sim.ClockScale.Confirmed);
	}

	/// <summary>
	/// Animates the victory/defeat label, plays the battle end sound and changes the clock-scale to 1/8.
	/// </summary>
	public void PostBattlePhase(int winningTeam)
	{
		App.Audio.Play(Rules.GameEndSound);
		if (_battleVictoryDefeatLbl != null)
		{
			if (winningTeam != int.MaxValue)
			{
				_battleVictoryDefeatLbl.Text = Strings.FormatText(GetKeyStringGroup() + "/BattleWinnerFmt", GetTeamName(winningTeam).Text, (_currentRoundNumber + 1).ToString());
				if (Game.LocalPlayerState.Team != -5)
				{
					_battleVictoryDefeatLbl.TextRenderer.Color = ((winningTeam == Game.LocalPlayerState.Team) ? WidgetRules.Instance.GoodTextColor : WidgetRules.Instance.BadTextColor);
				}
			}
			else
			{
				_battleVictoryDefeatLbl.Text = Strings.GetText(GetKeyStringGroup() + "/TieRound");
			}
		}
		Sim.ClockScale = new MPValue<float>(0.125f);
		if (_battleVictoryDefeatLbl != null)
		{
			_battleVictoryDefeatLbl.SelfActive = true;
			_battleVictoryDefeatLbl.Animator.TweenColorFrom(Color.TransparentWhite, 0.25f, Mathx.EaseIn);
			_battleVictoryDefeatLbl.Animator.TweenScaleFrom(new Vector2(3f, 3f), 0.5f, Mathx.EaseIn);
		}
	}

	/// <summary>
	/// Returns an application state that displays the results of this game.
	/// </summary>
	public override IAppState? GetMatchResultsScreen(out Action? disposeMatchResults)
	{
		MatchResultsDialog matchResults = (MatchResultsDialog)base.GetMatchResultsScreen(out Action disposeBaseMatchResults);
		List<Texture> toDispose = new List<Texture>();
		foreach (Texture[] array in _playerShipSnapshots.Values)
		{
			Texture[] array2 = array;
			foreach (Texture tex in array2)
			{
				if (tex != null)
				{
					toDispose.Add(tex);
				}
			}
		}
		_playerShipSnapshots.Clear();
		disposeMatchResults = () =>
		{
			disposeBaseMatchResults?.Invoke();
			if (matchResults.RootWidget.IsRenderingActive)
			{
				matchResults.RootWidget.RenderingDeactivated += delegate
				{
					foreach (Texture current2 in toDispose)
					{
						current2.Dispose();
					}
				};
				return;
			}
			foreach (Texture current in toDispose)
			{
				current.Dispose();
			}
		};
		return matchResults;
	}

	/// <summary>
	/// Stores the build ship and spawns a clone in position by the capture point to be used during the battle phase.  Also assigns the battle phase ship an AI if that option was selected.
	/// </summary>
	private void BeginBattlePhaseForPlayer(int playerIndex, Ship buildShip)
	{
		_playerShipSnapshots[playerIndex][_currentRoundNumber] = buildShip.Renderer.CaptureScreenShot(new IntVector2(128, 128), showRoof: true);
		IReadOnlyList<Ship> ships = Sim.Ships.GetShipsForPlayer(playerIndex);
		for (int i = ships.Count - 1; i >= 0; i--)
		{
			Sim.Ships.Remove(ships[i], ships[i] != buildShip, handleLostShip: false);
		}
		ulong seed = Sim.Rand.UInt64();
		Ship battleShip;
		if (Init.AIControlledBattles)
		{
			int team = Game.GetPlayerState(playerIndex, deterministic: true).Team;
			int aiPlayerIndex = playerIndex + 100;
			battleShip = Ship.CloneExactFrom(buildShip, aiPlayerIndex, seed);
			Game.GetPlayerState(aiPlayerIndex, deterministic: true).Team = team;
			ID<ShipAIRules> id = Rules.AIRules;
			ShipAIRules rules = GameApp.Rules.ShipAIs[id];
			battleShip.AI = new ShipAI(rules);
			battleShip.AI.Origin = SimMode.CapturePoints[0].Location;
		}
		else
		{
			battleShip = Ship.CloneExactFrom(buildShip, playerIndex, seed);
		}
		Sim.Ships.Add(battleShip);
	}

	/// <summary>
	/// Places and respawns the build ship for the supplied player and provides them with the FundsPerRound income.
	/// </summary>
	private void BeginBuildPhaseForPlayer(int playerIndex, Ship buildShip)
	{
		buildShip.WorldRotation = Direction.Up - (float)buildShip.FlightDirection;
		buildShip.WorldCenter = SimMode.GetBuildAreaForPlayer(playerIndex).Circle.Center;
		buildShip.Physics.PhysicsWrapper.LinearVelocity = Vector2.Zero;
		buildShip.Physics.PhysicsWrapper.AngularVelocity = Angle.Zero;
		buildShip.Thrusters.ZeroActivationLevels();
		Sim.Ships.Add(buildShip);
		_playerTotalMoneyEarned[playerIndex] += (int)((float)Init.FundsPerRound[_currentRoundNumber] * _playerTeamMoneyFactor[playerIndex]);
		if (playerIndex == Game.LocalPlayerIndex)
		{
			Sim.Camera.WorldLocation = buildShip.WorldCenter;
			Sim.PlayerInput.SelectSingleShip(buildShip);
			Game.Gui.ShipGui.BuildToolbox.SelfActive = true;
		}
	}

	/// <summary>
	/// Selects the techs to be offered to each player and stores the selection in _currentlyOfferedTechs.
	/// </summary>
	private void RandomizeAllPlayersTechSelection()
	{
		foreach (int playerIndex in Players)
		{
			UpdateStashedTechForPlayer(playerIndex);
		}
		if (Init.MirrorTechOfferings)
		{
			ulong seed = Sim.Rand.UInt64();
			{
				foreach (int player in Players)
				{
					FastRand rand = new FastRand(seed);
					RandomizeTechSelectionForPlayer(rand, player);
				}
				return;
			}
		}
		foreach (int player2 in Players)
		{
			RandomizeTechSelectionForPlayer(Sim.Rand, player2);
		}
	}

	/// <summary>
	/// Returns the techs that are available to be offered to the supplied player.
	/// </summary>
	private HashSet<ID<BuildBattleTechRules>> GetAvailableTechsForPlayer(int playerIndex, HashSet<ID<BuildBattleTechRules>> playerOfferedTechs, HashSet<ID<BuildBattleTechRules>> playerUnlockedTechs, int totalCurrentFunds)
	{
		HashSet<ID<BuildBattleTechRules>> availableTechs = new HashSet<ID<BuildBattleTechRules>>();
		foreach (ID<BuildBattleTechRules> id in _playerLockedTechs[playerIndex])
		{
			BuildBattleTechRules techRules = Rules.TechsByID[id];
			if (!playerOfferedTechs.Contains(id) && (techRules.Prerequisites == null || playerUnlockedTechs.IsSupersetOf(techRules.Prerequisites)) && totalCurrentFunds >= techRules.FundsThresholdBeforeOffered)
			{
				availableTechs.Add(id);
			}
		}
		return availableTechs;
	}

	/// <summary>
	/// Contains the logic that selects the techs to be offered to the specified player for each category each round and stores that selection in
	///             _currentlyOfferedTechs as well as _playerOfferedTechs (to prevent repeat offerings).
	/// </summary>
	private void RandomizeTechSelectionForPlayer(Rand rand, int playerIndex)
	{
		int randomOfferings = Rules.RandomOfferingsPerRound;
		if (_currentRoundNumber == 0)
		{
			randomOfferings += Rules.ExtraFirstRoundOfferings;
		}
		if (!_playerOfferedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> playerOfferedTechs))
		{
			_playerOfferedTechs.Add(playerIndex, playerOfferedTechs = new HashSet<ID<BuildBattleTechRules>>());
		}
		if (!_playerUnlockedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> playerUnlockedTechs))
		{
			_playerUnlockedTechs.Add(playerIndex, playerUnlockedTechs = new HashSet<ID<BuildBattleTechRules>>());
		}
		int totalCurrentFunds = 0;
		for (int i = 0; i <= _currentRoundNumber; i++)
		{
			totalCurrentFunds += Init.FundsPerRound[i];
		}
		HashSet<ID<BuildBattleTechRules>> availableTechs = GetAvailableTechsForPlayer(playerIndex, playerOfferedTechs, playerUnlockedTechs, totalCurrentFunds);
		if (availableTechs.Count < Rules.TotalOfferingsPerRound)
		{
			playerOfferedTechs.Clear();
			playerOfferedTechs.AddRange(playerUnlockedTechs);
			if (_playersStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> stashedTech))
			{
				playerOfferedTechs.Add(stashedTech);
			}
			availableTechs = GetAvailableTechsForPlayer(playerIndex, playerOfferedTechs, playerUnlockedTechs, totalCurrentFunds);
		}
		if (!_currentlyOfferedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> currentlyOfferedTechs))
		{
			_currentlyOfferedTechs.Add(playerIndex, currentlyOfferedTechs = new HashSet<ID<BuildBattleTechRules>>());
		}
		currentlyOfferedTechs.Clear();
		foreach (var (techCategory, count) in Rules.TechOfferingsPerRound)
		{
			_SelectTechsForCategory(Rules.TechsByCategory[techCategory], count);
		}
		_SelectTechsForCategory(availableTechs, randomOfferings);
		playerOfferedTechs.AddRange(currentlyOfferedTechs);
		void _SelectTechsForCategory(HashSet<ID<BuildBattleTechRules>> techsInCategory, int offeringsPerRound)
		{
			List<ID<BuildBattleTechRules>> availableCategoryTechs = availableTechs.Where(techsInCategory.Contains).ToList();
			int offerings = Mathx.Min(availableCategoryTechs.Count, offeringsPerRound);
			randomOfferings += offeringsPerRound - offerings;
			for (int j = 0; j < offerings; j++)
			{
				ID<BuildBattleTechRules> id = rand.RemoveElement(availableCategoryTechs);
				currentlyOfferedTechs.Add(id);
				availableTechs.Remove(id);
			}
		}
	}

	/// <summary>
	/// Unlocks the supplied tech for the supplied player and subtracts its cost from their money.  Contains the logic that increases a tech's cost for each unlocked within the current round.
	/// </summary>
	private void UnlockTech(ID<BuildBattleTechRules> tech, int playerIndex)
	{
		if (!_playerUnlockedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> playerUnlockedTechs))
		{
			_playerUnlockedTechs.Add(playerIndex, playerUnlockedTechs = new HashSet<ID<BuildBattleTechRules>>());
		}
		if (!playerUnlockedTechs.Add(tech))
		{
			return;
		}
		if (_playersStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> stashedTech) && stashedTech == tech)
		{
			if (_currentlyOfferedTechs[playerIndex].Contains(tech))
			{
				StashTech(null, playerIndex);
			}
			else
			{
				_playersUnlockedStashedTech[playerIndex] = tech;
			}
		}
		BuildBattleTechRules techRules = Rules.TechsByID[tech];
		int additionalCost = Init.AdditionalUnlockCost * _playerUnlockedTechsThisRound[playerIndex].Count;
		_playerTotalMoneyEarned[playerIndex] -= techRules.Cost + additionalCost;
		if (techRules.PartsUnlocked != null)
		{
			_playerLockedParts[playerIndex].RemoveRange(techRules.PartsUnlocked);
		}
		if (techRules.ResourcesUnlocked != null)
		{
			_playerLockedResources[playerIndex].RemoveRange(techRules.ResourcesUnlocked);
		}
		if (techRules.ToggleChoicesUnlocked != null)
		{
			_playerLockedToggleChoices[playerIndex].RemoveRange(techRules.ToggleChoicesUnlocked);
		}
		_playerUnlockedTechsThisRound[playerIndex].Add(tech);
		if (Sim != null)
		{
			foreach (Ship ship in Sim.Ships.GetShipsForPlayer(playerIndex))
			{
				ship.BlueprintParts.FlagAllForValidityUpdate();
			}
		}
		e_unlockedPartsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Refunds the supplied tech for the supplied player and adds its cost to their money.  Contains the logic that increases a tech's cost for each unlocked within the current round.
	/// </summary>
	private void RefundUnlockedTech(ID<BuildBattleTechRules> tech, int playerIndex)
	{
		if (!_playerUnlockedTechs[playerIndex].Remove(tech))
		{
			return;
		}
		if (_playersUnlockedStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> unlockedStashedTech) && unlockedStashedTech == tech)
		{
			_playersUnlockedStashedTech.Remove(playerIndex);
		}
		_playerUnlockedTechsThisRound[playerIndex].Remove(tech);
		BuildBattleTechRules techRules = Rules.TechsByID[tech];
		int additionalCost = Init.AdditionalUnlockCost * _playerUnlockedTechsThisRound[playerIndex].Count;
		_playerTotalMoneyEarned[playerIndex] += techRules.Cost + additionalCost;
		if (techRules.PartsUnlocked != null)
		{
			HashSet<ID<PartRules>> partsToLock = new HashSet<ID<PartRules>>(techRules.PartsUnlocked);
			foreach (ID<BuildBattleTechRules> unlockedTech in _playerUnlockedTechs[playerIndex])
			{
				HashSet<ID<PartRules>> unlockedParts = Rules.TechsByID[unlockedTech].PartsUnlocked;
				if (unlockedParts != null)
				{
					partsToLock.RemoveRange(unlockedParts);
				}
			}
			_playerLockedParts[playerIndex].AddRange(partsToLock);
		}
		if (techRules.ResourcesUnlocked != null)
		{
			HashSet<ID<ResourceRules>> resourcesToLock = new HashSet<ID<ResourceRules>>(techRules.ResourcesUnlocked);
			foreach (ID<BuildBattleTechRules> unlockedTech2 in _playerUnlockedTechs[playerIndex])
			{
				if (unlockedTech2 != tech)
				{
					HashSet<ID<ResourceRules>> unlockedResources = Rules.TechsByID[unlockedTech2].ResourcesUnlocked;
					if (unlockedResources != null)
					{
						resourcesToLock.RemoveRange(unlockedResources);
					}
				}
			}
			_playerLockedResources[playerIndex].AddRange(resourcesToLock);
		}
		if (techRules.ToggleChoicesUnlocked != null)
		{
			HashSet<BuildBattleTechRules.ToggleChoice> toggleChoicesToLock = new HashSet<BuildBattleTechRules.ToggleChoice>(techRules.ToggleChoicesUnlocked);
			foreach (ID<BuildBattleTechRules> unlockedTech3 in _playerUnlockedTechs[playerIndex])
			{
				if (unlockedTech3 != tech)
				{
					HashSet<BuildBattleTechRules.ToggleChoice> unlockedToggleChoices = Rules.TechsByID[unlockedTech3].ToggleChoicesUnlocked;
					if (unlockedToggleChoices != null)
					{
						toggleChoicesToLock.RemoveRange(unlockedToggleChoices);
					}
				}
			}
			_playerLockedToggleChoices[playerIndex].AddRange(techRules.ToggleChoicesUnlocked);
		}
		if (Sim != null)
		{
			foreach (Ship ship in Sim.Ships.GetShipsForPlayer(playerIndex))
			{
				ship.BlueprintParts.FlagAllForValidityUpdate();
			}
		}
		e_unlockedPartsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Checks that the player's ship doesn't contain any parts or resources the tech unlocks.
	/// </summary>
	public bool CanRefundTech(ID<BuildBattleTechRules> tech, int playerIndex, bool flashAndSoundOnError)
	{
		if (_playerUnlockedTechsThisRound.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> unlockedTechsThisRound) && unlockedTechsThisRound.Contains(tech) && _playerUnlockedTechs[playerIndex].Contains(tech))
		{
			bool cannotRefund = false;
			BuildBattleTechRules techRules = Rules.TechsByID[tech];
			if (techRules.PartsUnlocked != null)
			{
				HashSet<ID<PartRules>> partsToLock = new HashSet<ID<PartRules>>(techRules.PartsUnlocked);
				foreach (ID<BuildBattleTechRules> unlockedTech in _playerUnlockedTechs[playerIndex])
				{
					if (unlockedTech != tech)
					{
						HashSet<ID<PartRules>> unlockedParts = Rules.TechsByID[unlockedTech].PartsUnlocked;
						if (unlockedParts != null)
						{
							partsToLock.RemoveRange(unlockedParts);
						}
					}
				}
				foreach (Part part in SimMode.PlayersBuildPhaseShips[playerIndex].Parts)
				{
					if (partsToLock.Contains(part.Rules.ID))
					{
						cannotRefund = true;
						if (flashAndSoundOnError)
						{
							Game.Gui.FlashProhibitingPart(part, flashProhibitedZone: false, Game.Gui.ShipGui.BuildToolbox.IsEditingBlueprints);
						}
					}
				}
			}
			if (techRules.ResourcesUnlocked != null)
			{
				HashSet<ID<ResourceRules>> resourcesToLock = new HashSet<ID<ResourceRules>>(techRules.ResourcesUnlocked);
				foreach (ID<BuildBattleTechRules> unlockedTech2 in _playerUnlockedTechs[playerIndex])
				{
					if (unlockedTech2 != tech)
					{
						HashSet<ID<ResourceRules>> unlockedResources = Rules.TechsByID[unlockedTech2].ResourcesUnlocked;
						if (unlockedResources != null)
						{
							resourcesToLock.RemoveRange(unlockedResources);
						}
					}
				}
				foreach (ID<ResourceRules> resource in resourcesToLock)
				{
					if (SimMode.PlayersBuildPhaseShips[playerIndex].Resources.GetDesired(resource) > 0)
					{
						cannotRefund = true;
					}
				}
			}
			if (techRules.ToggleChoicesUnlocked != null)
			{
				HashSet<BuildBattleTechRules.ToggleChoice> toggleChoicesToLock = new HashSet<BuildBattleTechRules.ToggleChoice>(techRules.ToggleChoicesUnlocked);
				foreach (ID<BuildBattleTechRules> unlockedTech3 in _playerUnlockedTechs[playerIndex])
				{
					if (unlockedTech3 != tech)
					{
						HashSet<BuildBattleTechRules.ToggleChoice> unlockedToggleChoices = Rules.TechsByID[unlockedTech3].ToggleChoicesUnlocked;
						if (unlockedToggleChoices != null)
						{
							toggleChoicesToLock.RemoveRange(unlockedToggleChoices);
						}
					}
				}
				foreach (BuildBattleTechRules.ToggleChoice toggleChoice in toggleChoicesToLock)
				{
					HashSet<PartUIToggle> toggles = new HashSet<PartUIToggle>();
					PartUIToggle.GetAllOnShip(SimMode.PlayersBuildPhaseShips[playerIndex], toggleChoice.ToggleID, toggles);
					foreach (PartUIToggle toggle in toggles.Where((PartUIToggle partUIToggle) =>
					{
						if (partUIToggle.Mode == toggleChoice.Mode)
						{
							if (toggleChoice.PartID.HasValue)
							{
								ID<PartRules> iD = partUIToggle.Part.Rules.ID;
								ID<PartRules>? partID = toggleChoice.PartID;
								return iD == partID;
							}
							return true;
						}
						return false;
					}))
					{
						cannotRefund = true;
						if (flashAndSoundOnError && toggle.Part != null)
						{
							Game.Gui.FlashProhibitingPart(toggle.Part, flashProhibitedZone: false, Game.Gui.ShipGui.BuildToolbox.IsEditingBlueprints);
						}
					}
				}
			}
			if (cannotRefund)
			{
				if (flashAndSoundOnError)
				{
					Game.Gui.PlayErrorSound();
				}
				return false;
			}
		}
		return true;
	}

	/// <summary>
	/// Stashes a tech for unlocking in later rounds and updates the stash button to match.
	/// </summary>
	private void StashTech(ID<BuildBattleTechRules>? tech, int playerIndex)
	{
		if (!tech.HasValue && PlayersUnlockedStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> unlockedStashedTech))
		{
			_playersStashedTech[playerIndex] = unlockedStashedTech;
			tech = unlockedStashedTech;
		}
		else if (tech.HasValue)
		{
			ID<BuildBattleTechRules> techID = tech.GetValueOrDefault();
			_playersStashedTech[playerIndex] = techID;
		}
		else
		{
			_playersStashedTech.Remove(playerIndex);
		}
		if (playerIndex != Game.LocalPlayerIndex)
		{
			return;
		}
		_techButtonBox.Children.Remove(_stashedTechButton);
		_stashedTechButton = new BuildBattleTechButton(tech, this, Game.LocalPlayerIndex, isStash: true);
		if (tech.HasValue)
		{
			_stashedTechButton.Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(-20f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			})
			{
				InTime = 0.1f,
				OutTime = 0.1f,
				InEasingFunc = Mathx.EaseInOut,
				DontAnimateAtFull = true
			});
		}
		_techButtonBox.AddChild(_stashedTechButton);
	}

	/// <summary>
	/// Removes all of the ships and stranded space crew from the simulation in preparation for the build phase.
	/// </summary>
	private void CleanupAfterBattlePhase()
	{
		for (int i = Sim.Ships.Count - 1; i >= 0; i--)
		{
			if (!Sim.Ships[i].IsJunk)
			{
				Sim.Ships.Remove(Sim.Ships[i], dispose: true, handleLostShip: false);
			}
			else
			{
				Sim.Ships[i].Crew.DeleteAllOnShip();
			}
		}
		while (Sim.Crew.InSpace.Count > 0)
		{
			Sim.Crew.RemoveSpaceCrew(Sim.Crew.InSpace[0]);
		}
	}

	/// <summary>
	/// Resets all connected players back to the default state of indicating that they're not ready.
	/// </summary>
	private void ResetReadyPlayers()
	{
		foreach (int playerIndex in Players)
		{
			_playersReady[playerIndex] = Game.DisconnectedPlayersByID.Values.Contains(playerIndex) || HasPlayerForfeited(playerIndex);
		}
		if (!Init.MPPlayers[Game.LocalPlayerIndex].IsObserver)
		{
			_readyButton.SelfActive = true;
			_cancelReadyButton.SelfActive = false;
		}
	}

	/// <summary>
	/// Resets the count of techs each player has unlocked which is tracked for the purposes of raising the cost for each additional unlock.
	/// </summary>
	private void ResetPlayersUnlockedTechsThisPhase()
	{
		foreach (int playerIndex in _playerUnlockedTechsThisRound.Keys)
		{
			_playerUnlockedTechsThisRound[playerIndex].Clear();
		}
	}

	/// <summary>
	/// Fills the specified list with the information for each scoreboard column.
	/// </summary>
	protected override void GetScoreboardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetScoreboardColumns(columns);
		for (int rounds = 0; rounds < Init.GetMaxRoundsThisGame; rounds++)
		{
			int round = rounds;
			columns.Add(new Scoreboard.ColumnInfo(Strings.KeyStringFmt(GetKeyStringGroup() + "/Scoreboard/RoundsFmt", rounds + 1), (MessengerID playerID) => _IsWinningTeam(Game.GetPlayerState(playerID, deterministic: false).Team, round), (int team) => _IsWinningTeam(team, round))
			{
				FormatValue = _FormatWinnerText,
				GetShipTexture = (MessengerID playerID) => _VisibleShipTexture(GetPlayerIndex(playerID), round),
				ShowColumn = (bool isTeamRow) => _ShowColumn(round)
			});
		}
		string _FormatWinnerText(float value)
		{
			if (value == 0f)
			{
				return Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/RoundTie").Text;
			}
			if (value > 0f)
			{
				return Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/RoundWon").Text;
			}
			return Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/RoundLost").Text;
		}
		float _IsWinningTeam(int team, int num)
		{
			if (_winningTeamEachRound[num] != int.MaxValue)
			{
				if (team == _winningTeamEachRound[num])
				{
					return 1f;
				}
				return -1f;
			}
			return 0f;
		}
		bool _ShowColumn(int column)
		{
			return _currentRoundNumber > column;
		}
		Texture _VisibleShipTexture(int playerIndex, int num)
		{
			if (_currentRoundNumber <= num)
			{
				return GameApp.Rules.Menus.ShipLibraryIcon.Texture;
			}
			return _playerShipSnapshots[playerIndex][num];
		}
	}

	/// <summary>
	/// Fills the specified list with the information for each player board column.
	/// </summary>
	protected override void GetPlayerBoardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetPlayerBoardColumns(columns);
		if (Teams.Count != 2)
		{
			columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/VictoryPoints"), (MessengerID playerID) => _teamVictoryPoints[GetTeamIndex(GetPlayerIndex(playerID))], (int team) => _teamVictoryPoints[team])
			{
				IsVPColumn = true,
				VPIcon = new Image(Rules.VictoryPointIcon),
				VPWonIcon = new Image(Rules.VictoryPointWonIcon)
			});
		}
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/ReadyCheck"), (MessengerID playerID) => GetPlayerIndex(playerID), (int team) => 0f)
		{
			FormatValue = _FormatReadyText,
			XmlFormatting = true,
			ShowColumn = _ShowColumn
		});
		string _FormatReadyText(float playerIndex)
		{
			if (!_playersReady[(int)playerIndex])
			{
				return Strings.KeyString("GameSetupScreen/PlayerIsNotReady").Text;
			}
			return Strings.KeyString("GameSetupScreen/PlayerIsReady").Text;
		}
		bool _ShowColumn(bool isTeamRow)
		{
			if (IsBuildPhase)
			{
				return !isTeamRow;
			}
			return false;
		}
	}

	/// <summary>
	/// Returns the player board configuration object.
	/// </summary>
	protected override Scoreboard.ScoreboardConfig GetPlayerBoardConfig(string keyStringGroup)
	{
		Scoreboard.ScoreboardConfig ret = base.GetPlayerBoardConfig(GetKeyStringGroup());
		ret.VictoryPointLimit = Init.VictoryPointLimit;
		ret.NameWidth = (Init.HasTeams ? 150 : 125);
		return ret;
	}

	/// <summary>
	/// Removes techs unlocked on previous rounds from the supplied players stash.
	/// </summary>
	private void UpdateStashedTechForPlayer(int playerIndex)
	{
		if (!_playersStashedTech.TryGetValue(playerIndex, out ID<BuildBattleTechRules> techID) || (_playerUnlockedTechs.TryGetValue(playerIndex, out HashSet<ID<BuildBattleTechRules>> unlockedTechs) && unlockedTechs.Contains(techID)))
		{
			_playersStashedTech.Remove(playerIndex);
		}
	}

	/// <summary>
	/// Updates the buttons used to unlock new techs after the tech offerings have been selected and stored in _currentlyOfferedTechs.
	/// </summary>
	private void UpdateTechButtons(LayoutBox buttonBox)
	{
		buttonBox.Children.Clear();
		foreach (ID<BuildBattleTechRules> id in _currentlyOfferedTechs[Game.LocalPlayerIndex])
		{
			buttonBox.AddChild(new BuildBattleTechButton(id, this, Game.LocalPlayerIndex, isStash: false));
		}
		MenuSeparator dividerLine = new MenuSeparator();
		dividerLine.Width = 2f;
		dividerLine.Height = 92f;
		buttonBox.AddChild(dividerLine);
		_playersUnlockedStashedTech.Clear();
		if (!_playersStashedTech.TryGetValue(Game.LocalPlayerIndex, out ID<BuildBattleTechRules> techID))
		{
			_stashedTechButton = new BuildBattleTechButton(null, this, Game.LocalPlayerIndex, isStash: true);
		}
		else
		{
			_stashedTechButton = new BuildBattleTechButton(techID, this, Game.LocalPlayerIndex, isStash: true);
		}
		buttonBox.AddChild(_stashedTechButton);
		Game.Gui.AddOneTimePreDrawCallback(delegate
		{
			for (int i = 0; i < buttonBox.Children.Count; i++)
			{
				buttonBox.Children[i].Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
				{
					widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
					widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(0f, -100f), () => 1f - weightFunc(), forceWidgetRendering: true));
				})
				{
					InTime = 0.1f,
					OutTime = 0.1f,
					InEasingFunc = Mathx.EaseInOut,
					InDelay = 0.5 + 0.025 * (double)i,
					DontAnimateAtFull = true
				});
			}
		});
	}

	/// <summary>
	/// Animates a text label that announces the current round and phase.
	/// </summary>
	private async void AnimatePhaseAnnouncement()
	{
		_roundAnnouncementLbl.TextProvider = Strings.KeyStringFmt(GetKeyStringGroup() + "/RoundAnnouncementFmt", _currentRoundNumber + 1);
		_roundPhaseLbl.TextProvider = (IsBuildPhase ? Strings.KeyString(GetKeyStringGroup() + "/BuildPhaseAnnouncement") : Strings.KeyString(GetKeyStringGroup() + "/BattlePhaseAnnouncement"));
		await Task.Delay(500);
		if (!_battleVictoryDefeatLbl.SelfActive)
		{
			_roundAnnouncementLbl.SelfActive = true;
			_roundPhaseLbl.SelfActive = true;
			_roundPhaseLbl.TextRenderer.Color = Color.TransparentWhite;
			await _roundAnnouncementLbl.Animator.TweenColorFrom(Color.TransparentWhite, 0.25f, Mathx.EaseIn);
			await Task.Delay(500);
			_roundPhaseLbl.TextRenderer.Color = Label.Default.TextRenderer.Color;
			await _roundPhaseLbl.Animator.TweenColorFrom(Color.TransparentWhite, 0.25f, Mathx.EaseIn);
			await Task.Delay(2000);
			_roundAnnouncementLbl.Animator.TweenColorTo(Color.TransparentWhite, 0.25f, Mathx.EaseOut);
			await _roundPhaseLbl.Animator.TweenColorTo(Color.TransparentWhite, 0.25f, Mathx.EaseOut);
			_roundAnnouncementLbl.SelfActive = false;
			_roundPhaseLbl.SelfActive = false;
		}
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		GuiFeatures features = ~(GuiFeatures.TimeRemaining | GuiFeatures.DisableMoney | GuiFeatures.DisableBuild | GuiFeatures.DisablePaint);
		CreateModeSpecificGui(features);
		_timeBox = new LayoutBox();
		_timeBox.AnchorRect = AnchorPresets.TopCenter;
		_timeBox.Y = 10f;
		_timeBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_timeBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_timeBox.AutoSize.Anchor = new Vector2(0.5f, 0f);
		_timeBox.ToolTipDisplay = Game.Gui.ToolTipBelow;
		_timeBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
		_timeBox.NineSlice.Flags = NineSliceFlags.None;
		Game.Gui.RootWidget.AddChild(_timeBox);
		Game.Gui.IndicatorBlockers.Add(_timeBox);
		LayoutBox timeLabelBox = new LayoutBox();
		timeLabelBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		timeLabelBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_phaseTimeLbl = new Label();
		_phaseTimeLbl.Size = new Vector2(76f, 36f);
		_phaseTimeLbl.TextRenderer.FontSize = 24;
		_phaseTimeLbl.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/TimeRemainingTip");
		timeLabelBox.AddChild(_phaseTimeLbl);
		_timeBox.AddChild(timeLabelBox);
		if (Teams.Count == 2)
		{
			foreach (int team in Teams)
			{
				if (!_teamVictoryPointIcons.ContainsKey(team))
				{
					LayoutBox<Image, Widget> vpIcons = new LayoutBox<Image, Widget>();
					vpIcons.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
					vpIcons.AutoSize.AutoHeightMode = AutoSizeMode.Disable;
					vpIcons.Height = 36f;
					vpIcons.NineSlice.Flags = NineSliceFlags.None;
					vpIcons.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontal;
					_teamVictoryPointIcons.Add(team, vpIcons);
					_timeBox.AddChild(vpIcons);
				}
				for (int i = 0; i < Init.VictoryPointLimit; i++)
				{
					Image vpIcon = new Image(Rules.VictoryPointIcon);
					vpIcon.NineSlice.Flags = NineSliceFlags.None;
					vpIcon.Size = new Vector2(36f, 36f);
					_teamVictoryPointIcons[team].AddChild(vpIcon);
				}
				Label teamLabel = new Label();
				teamLabel.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				teamLabel.AutoSize.AutoHeightMode = AutoSizeMode.CalculateOnly;
				teamLabel.Height = 36f;
				teamLabel.TextRenderer.FontSize = 16;
				teamLabel.TextProvider = Strings.KeyStringFmt("Multiplayer/TeamFmt", team + 1);
				teamLabel.DockMode = ((team != 0) ? DockMode.Right : DockMode.Left);
				_teamVictoryPointIcons[team].DockedChildren.RemainderPadding = new Borders(5f, 0f, 5f, 0f);
				_teamVictoryPointIcons[team].DockedChildren.Add(teamLabel);
			}
			_timeBox.Children.WidgetPadding = new Vector2(5f, 0f);
			_timeBox.Children.BorderPadding = new Borders(0f, 0f, 5f, 0f);
			_timeBox.Children.MoveChild(timeLabelBox, 1);
		}
		_roundAnnouncementBox = new LayoutBox();
		_roundAnnouncementBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_roundAnnouncementBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_roundAnnouncementBox.AutoSize.Anchor = new Vector2(0.5f, 0.5f);
		_roundAnnouncementBox.AnchorRect = AnchorPresets.Center;
		_roundAnnouncementBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByColumn;
		_roundAnnouncementBox.NineSlice.Flags = NineSliceFlags.None;
		_roundAnnouncementBox.SelfActive = true;
		Game.Gui.RootWidget.AddChild(_roundAnnouncementBox);
		_roundAnnouncementLbl = new Label();
		_roundAnnouncementLbl.TextRenderer.FontSize = 48;
		_roundAnnouncementLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_roundAnnouncementLbl.Size = new Vector2(500f, 48f);
		_roundAnnouncementLbl.SelfActive = false;
		_roundAnnouncementBox.AddChild(_roundAnnouncementLbl);
		_roundPhaseLbl = new Label();
		_roundPhaseLbl.TextRenderer.FontSize = 64;
		_roundPhaseLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_roundPhaseLbl.TextRenderer.FontStyle = FontStyle.Bold;
		_roundPhaseLbl.Size = new Vector2(500f, 64f);
		_roundPhaseLbl.SelfActive = false;
		_roundAnnouncementBox.AddChild(_roundPhaseLbl);
		_battleVictoryDefeatLbl = new Label();
		_battleVictoryDefeatLbl.TextRenderer.FontSize = 48;
		_battleVictoryDefeatLbl.TextRenderer.Font = WidgetRules.Instance.GlowFont;
		_battleVictoryDefeatLbl.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_battleVictoryDefeatLbl.SelfActive = false;
		Game.Gui.RootWidget.AddChild(_battleVictoryDefeatLbl);
		Game.Gui.ShipGui.ShipsCard.AbandonButton.Unparent();
		Game.Gui.ShipGui.ShipsCard.DestructButton.Unparent();
		if (!Init.AllowShipLoading)
		{
			Game.Gui.ShipGui.BuildToolbox.LoadIntoButton.Unparent();
			Game.Gui.ShipGui.BuildToolbox.LoadReplaceButton.Unparent();
		}
		MPPlayerInit localPlayerInit = Init.MPPlayers[Game.LocalPlayerIndex];
		if (!localPlayerInit.IsObserver)
		{
			_timeBox.Y = 112f;
			Game.Gui.PausedLabel.Y += 112f;
			Game.Gui.GameSpeedBar.Y += 112f;
			_techButtonBox = new LayoutBox();
			_techButtonBox.NineSlice.Flags = NineSliceFlags.None;
			_techButtonBox.AnchorRect = AnchorPresets.TopCenter;
			_techButtonBox.Y = 10f;
			_techButtonBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_techButtonBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_techButtonBox.AutoSize.Anchor = new Vector2(0.5f, 0f);
			_techButtonBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterTop;
			_techButtonBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 0f);
			_techButtonBox.Children.WidgetPadding = new Vector2(10f, 10f);
			_techButtonBox.InputBlockMode = InputBlockMode.Auto;
			Game.Gui.RootWidget.AddChild(_techButtonBox);
			Game.Gui.IndicatorBlockers.Add(_techButtonBox);
			UpdateTechButtons(_techButtonBox);
			_readyBox = new LayoutBox();
			_readyBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_readyBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_readyBox.NineSlice.Flags = NineSliceFlags.None;
			Game.Gui.MenuBar.AddChild(_readyBox);
			_readyButton = new Button();
			_readyButton.CopySettingsFrom(WidgetRules.Instance.GoodButton);
			_readyButton.TextProvider = Strings.KeyString("GameSetupScreen/Ready");
			_readyButton.StateNormalTextRenderer.Padding = new Borders(12f, 0f, 12f, 0f);
			_readyButton.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_readyButton.Height = 40f;
			_readyBox.AddChild(_readyButton);
			_cancelReadyButton = new Button();
			_cancelReadyButton.CopySettingsFrom(WidgetRules.Instance.BadButton);
			_cancelReadyButton.SelfActive = false;
			_cancelReadyButton.TextProvider = Strings.KeyString("GameSetupScreen/CancelReady");
			_cancelReadyButton.StateNormalTextRenderer.Padding = new Borders(12f, 0f, 12f, 0f);
			_cancelReadyButton.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_cancelReadyButton.Height = 40f;
			_readyBox.AddChild(_cancelReadyButton);
			_readyButton.Clicked += delegate
			{
				Game.NetManager.EnqueueInput(new MPSetReadyInput(ready: true));
			};
			_readyButton.BeforeInputWhileActive(delegate
			{
				_readyButton.SelfInputActive = SimMode.PlayersBuildPhaseShips[Game.LocalPlayerIndex].Commands.CanExecuteCommands;
			});
			_cancelReadyButton.Clicked += delegate
			{
				Game.NetManager.EnqueueInput(new MPSetReadyInput(ready: false));
			};
			_cancelReadyButton.BeforeInputWhileActive(delegate
			{
				_cancelReadyButton.SelfInputActive = !SimMode.IsPreBattleCountdown;
			});
		}
	}

	/// <summary>
	/// Called when the player clicks to forfeit the battle.
	/// </summary>
	protected override async void OnForfeitClicked(object? sender, EventArgs e)
	{
		if (IsBuildPhase)
		{
			if (await TwoButtonDialog.Show(Strings.GetText(GetKeyStringGroup() + "/ForfeitConfirm"), Strings.GetText(GetKeyStringGroup() + "/ForfeitGame")) == TwoButtonDialog.DialogResponse.Option1)
			{
				Game.NetManager.EnqueueInput(new MPForfeitInput());
			}
			return;
		}
		switch (await ThreeButtonDialog.Show(Strings.GetText(GetKeyStringGroup() + "/ForfeitConfirm"), Strings.GetText(GetKeyStringGroup() + "/ForfeitRound"), Strings.GetText(GetKeyStringGroup() + "/ForfeitGame")))
		{
		case ThreeButtonDialog.DialogResponse.Option1:
			if (Init.AIControlledBattles)
			{
				Game.NetManager.EnqueueInput(new MPTeamSelfDestructInput(Sim.Ships.AllShips.Where((Ship s) => s.Metadata.PlayerIndex == Game.LocalPlayerIndex + 100)));
			}
			else
			{
				Game.NetManager.EnqueueInput(new MPTeamSelfDestructInput(Sim.Ships.AllShips.Where((Ship s) => s.Metadata.PlayerIndex == Game.LocalPlayerIndex)));
			}
			break;
		case ThreeButtonDialog.DialogResponse.Option2:
			Game.NetManager.EnqueueInput(new MPForfeitInput());
			break;
		case ThreeButtonDialog.DialogResponse.Option3:
			break;
		}
	}

	/// <summary>
	/// Returns the rules for this game mode.
	/// </summary>
	protected override PvpModeRules GetPvpModeRules()
	{
		return Rules;
	}

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected override string GetKeyStringGroup()
	{
		return "BuildBattleMode";
	}
}
