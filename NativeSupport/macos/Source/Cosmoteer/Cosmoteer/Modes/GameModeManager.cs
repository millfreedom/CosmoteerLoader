using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Creative;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Modes.Pvp;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Application;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes;

/// <summary>
/// The base class for an object that implements mode-specific functionality for a GameRoot.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, TypeFieldName = "Class", ValueFieldName = "")]
[SerialDerivedType(TypeName = "None")]
internal class GameModeManager : IDisposable, IGenericSerializable
{
	/// <summary>
	/// Implements IScoreboardDataProvider for the basic player board.
	/// </summary>
	private class SimplePlayerBoardDataProvider : Scoreboard.IScoreboardDataProvider
	{
		private readonly GameRoot _game;

		/// <summary>
		/// Gets the NetManager for the current game session.
		/// </summary>
		public NetManager NetManager => _game.NetManager;

		/// <summary>
		/// Creates a new SimplePlayerBoardDataProvider.
		/// </summary>
		public SimplePlayerBoardDataProvider(GameRoot game)
		{
			if (game == null)
			{
				throw new ArgumentNullException("game");
			}
			_game = game;
		}

		/// <summary>
		/// Returns whether the specified player has been defeated.
		/// </summary>
		public bool IsPlayerDefeated(MessengerID playerID)
		{
			return !_game.HumanPlayersByID.ContainsKey(playerID);
		}

		/// <summary>
		/// Returns whether the specified team has been defeated.
		/// </summary>
		public bool IsTeamDefeated(int team)
		{
			throw new NotSupportedException();
		}
	}

	protected Scoreboard? _playerBoard;

	[Serialize(Optional = true)]
	protected List<int> _colorSchemeIndexes;

	protected EventHandler<EventArgs>? e_unlockedPartsChanged;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	[Serialize(Optional = true, OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public GameInit Init { get; private set; }

	/// <summary>
	/// Gets the GameRoot that this GameModeManager controls.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the current game simulation.
	/// </summary>
	public SimRoot Sim => Game.Sim;

	/// <summary>
	/// Gets the galaxy map.
	/// </summary>
	public MapRoot Map => Game.Map;

	/// <summary>
	/// Gets the MetadataPlayerKey for the local player.
	/// </summary>
	public MetadataPlayerKey LocalMetadataPlayerKey => GetMetadataPlayerKey(Game.NetManager.LocalPlayerID);

	/// <summary>
	/// Gets whether the player should be able to save the game.
	/// </summary>
	public virtual bool AllowSaveGame => true;

	/// <summary>
	/// Gets whether the player should be allowed to start a new game from the game menu.
	/// </summary>
	public virtual bool AllowNewGame => true;

	/// <summary>
	/// Gets whether the player should be allowed to load a saved game from the game menu.
	/// </summary>
	public virtual bool AllowLoadGame => true;

	/// <summary>
	/// Gets whether the player should be allowed to quickload. Does not check AllowLoadGame
	/// </summary>
	public virtual bool AllowQuickLoad => true;

	/// <summary>
	/// Returns whether the player is allowed to go into debt.
	/// </summary>
	public virtual bool AllowDebt => false;

	/// <summary>
	/// Gets whether tutorials should be shown when playing this mode.
	/// </summary>
	public virtual bool ShowTutorials => true;

	/// <summary>
	/// Returns whether IronmanMode is enabled in this game mode
	/// </summary>
	public virtual bool IsIronmanModeEnabled => false;

	/// <summary>
	/// Gets or sets the path to the currently loaded save file (for ironman reload blocking).
	/// </summary>
	public virtual AbsolutePath IronmanSavePath
	{
		get
		{
			throw new NotSupportedException();
		}
		protected set
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Gets or sets the ship that is locally "cull locked" and won't be removed from the simulation even if it has no parts.
	/// </summary>
	public Ship? LocalCullLock { get; set; }

	/// <summary>
	/// Returns if ships can be teleported using the teleport hotkey to their current destinations in this game mode
	/// </summary>
	protected virtual bool CanTeleportShipsToDest => GameApp.IsDeveloperMode;

	/// <summary>
	/// Returns if ships can be deleted in this game mode
	/// </summary>
	protected virtual bool CanDeleteSelectedShips => GameApp.IsDeveloperMode;

	/// <summary>
	/// Invoked when parts are locked or unlocked for building.
	/// </summary>
	public event EventHandler<EventArgs>? LockedPartsChanged
	{
		add
		{
			e_unlockedPartsChanged = (EventHandler<EventArgs>)Delegate.Combine(e_unlockedPartsChanged, value);
		}
		remove
		{
			e_unlockedPartsChanged = (EventHandler<EventArgs>)Delegate.Remove(e_unlockedPartsChanged, value);
		}
	}

	/// <summary>
	/// Creates a new GameModeManager for the specified GameRoot.
	/// </summary>
	public GameModeManager(GameRoot game, GameInit init)
	{
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (init == null)
		{
			throw new ArgumentNullException("init");
		}
		Game = game;
		Init = init;
		InitHumanPlayerIndexes();
		_colorSchemeIndexes = new List<int>(Enumerable.Range(0, GameApp.Rules.Game.GameGui.MPPlayerColors.Length));
		new FastRand(Init.RandSeed).RandomizeOrder(_colorSchemeIndexes);
	}

	/// <summary>
	/// Creates a new GameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected GameModeManager(GenericSerialReader reader)
	{
		Game = SerialState.CurrentOperation.GetCustomObject<GameRoot>();
		using (SerialState state = SerialState.BeginOperation())
		{
			state.SetCustomObject(this);
			reader.ReflectiveRead(this);
		}
		if (DataStack.TryGetValue<GameInit>(out var init) && init.MPPlayers != null)
		{
			GameInit init2 = Init;
			if (init2.MPPlayers == null)
			{
				init2.MPPlayers = new List<MPPlayerInit>();
			}
			Init.MPPlayers.Clear();
			Init.MPPlayers.AddRange(init.MPPlayers);
		}
		InitHumanPlayerIndexes();
		if (_colorSchemeIndexes == null)
		{
			_colorSchemeIndexes = new List<int>(Enumerable.Range(0, GameApp.Rules.Game.GameGui.MPPlayerColors.Length));
			new FastRand(Init.RandSeed).RandomizeOrder(_colorSchemeIndexes);
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this game mode.
	/// </summary>
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Creates and initializes the galaxy map.
	/// </summary>
	public virtual MapRoot InitGalaxyMap(out MapNode initNode)
	{
		ulong seed = Init.RandSeed;
		if (GameApp.IsDeveloperMode)
		{
			Logger.Log($"Galaxy seed: {seed}");
		}
		FastRand rand = new FastRand(seed);
		MapRoot map = new MapRoot(Game, null);
		map.Nodes.AddNode(new MapNode(Game, Vector2.Zero, null, rand.UInt64()));
		initNode = map.Nodes.GetNodeClosestTo(Vector2.Zero);
		return map;
	}

	/// <summary>
	/// Creates and initializes a SimRoot that corresponds to the specified MapNode.
	/// </summary>
	public virtual SimRoot CreateSimRootForNode(MapNode mapNode)
	{
		if (mapNode == null)
		{
			throw new ArgumentNullException("mapNode");
		}
		FastRand rand = new FastRand(mapNode.SimSeed);
		return new SimRoot(Game, mapNode, GetNewSimBackgroundKey(mapNode, rand), (SimRoot sim) => CreateSimMode(sim, mapNode), mapNode.SimSeed);
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public virtual SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		return new SimModeManager(sim);
	}

	/// <summary>
	/// Called after the galaxy map and initial simulation are created to finish initializing a new game.
	/// </summary>
	public virtual void FinishInitNewGame()
	{
	}

	/// <summary>
	/// Called after a new game has started and has been initialized, or after a game has been loaded.
	/// </summary>
	/// <param name="loaded">True if the game was loaded from an existing saved game, otherwise false.</param>
	public virtual void OnGameStarting(bool loaded)
	{
		CreateModeSpecificGui();
	}

	/// <summary>
	/// Called immediately before the current simulation is switched to a new simulation.
	/// </summary>
	public virtual void OnSwitchingSimulation(SimRoot oldSim)
	{
	}

	/// <summary>
	/// Called immediately after the simulation was switched to a new simulation.
	/// </summary>
	public virtual void OnSwitchedSimulation()
	{
	}

	/// <summary>
	/// Called by the GameRoot to handle any mode-specific user input after the game handles user input.
	/// </summary>
	public virtual void Input()
	{
		Ship newCullLock = (Game.Gui.ShipGui.HasOpenToolbox ? Sim.PlayerInput.GetSingleSelectedShip() : null);
		if (LocalCullLock != newCullLock)
		{
			LocalCullLock = newCullLock;
			Game.NetManager.EnqueueInput(new MPSetCullLockInput(newCullLock));
		}
	}

	/// <summary>
	/// Called by the MapRoot to handle any mode-specific user input after the map handles user input.
	/// </summary>
	public virtual void InputMap()
	{
	}

	/// <summary>
	/// Called by the GameRoot once per network input tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	public virtual void OnInputTick(Time dt)
	{
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	/// <summary>
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public virtual void Update()
	{
		_playerBoard?.Update();
	}

	/// <summary>
	/// Called by the GameRoot to handle any mode-specific rendering after the game renders.
	/// </summary>
	public virtual void Draw()
	{
	}

	/// <summary>
	/// Called by the MapRoot to handle any mode-specific galaxy map rendering after the map itself renders.
	/// </summary>
	public virtual void DrawMap()
	{
	}

	/// <summary>
	/// Called for each map node to draw any extra graphics.
	/// </summary>
	public virtual void DrawMapNodeExtras(MapNode node, float scale, Direction rot)
	{
	}

	/// <summary>
	/// Adds any extra text that should be displayed next to the specified map node.
	/// </summary>
	public virtual void GetMapNodeText(MapNode node, StringBuilder sb)
	{
		sb.AppendLine(StringTools.EscapeForXml(node.Name));
		ID<FactionRules>? controllingFaction = node.ControllingFaction;
		if (controllingFaction.HasValue)
		{
			ID<FactionRules> faction = controllingFaction.GetValueOrDefault();
			FactionRules fr = GameApp.Rules.GetFactionRules(faction);
			string icon = fr.TextIconXml;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(24, 2, sb);
			handler.AppendFormatted(icon);
			handler.AppendLiteral("<s16><gray>");
			handler.AppendFormatted(fr.NameKey);
			handler.AppendLiteral("</gray></s16>");
			sb.Append(ref handler);
		}
	}

	/// <summary>
	/// Returns the string to display for the specified MapNode's tooltip, or null if no tooltip should be displayed.
	/// </summary>
	public virtual string? GetMapNodeToolTip(MapNode node)
	{
		return null;
	}

	/// <summary>
	/// Returns whether the specified MapNode should be shown as "not visited" by the player.
	/// </summary>
	public virtual bool ShowNodeUnvisited(MapNode node)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the player can make an FTL jump between the specified nodes.
	/// </summary>
	public virtual bool CanJumpBetween(MapNode fromNode, MapNode toNode)
	{
		return true;
	}

	/// <summary>
	/// Returns the amount of money that the specified player can currently spend.
	/// </summary>
	public virtual int GetSpendableMoney(int playerIndex)
	{
		return Game.GetPlayerState(playerIndex, deterministic: false).Money;
	}

	/// <summary>
	/// Returns whether the specified part is currently locked and cannot be built by the player.
	/// </summary>
	public virtual bool IsPartLocked(PartRules part, bool hasExisting, bool isRepair, out ITextProvider? tooltip, int? playerIndex = null)
	{
		tooltip = null;
		return false;
	}

	/// <summary>
	/// Returns whether the specified resource is currently locked and cannot be designated by the player.
	/// </summary>
	public virtual bool IsResourceLocked(ResourceRules resourceRules, int? playerIndex = null)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified door is currently locked and cannot be built by the player.
	/// </summary>
	public virtual bool IsDoorLocked(DoorRules door, bool hasExisting, bool isRepair, out ITextProvider? tooltip)
	{
		tooltip = null;
		return false;
	}

	/// <summary>
	/// Returns whether the specified part toggle choice is currently locked and cannot be selected by the player.
	/// </summary>
	public virtual bool IsToggleChoiceLocked(PartRules part, ID<PartToggleGuiRules> toggleID, int choice, Ship? ship)
	{
		return false;
	}

	/// <summary>
	/// Returns a toggle choice that is valid for the specified part toggle, given the specified preferred choice.
	/// </summary>
	public int GetValidToggleChoice(PartRules part, ID<PartToggleGuiRules> toggleID, int preferredChoice, Ship? ship)
	{
		if (!IsToggleChoiceLocked(part, toggleID, preferredChoice, ship))
		{
			return preferredChoice;
		}
		PartToggleGuiRules toggleRules = GameApp.Rules.Game.GameGui.ToggleGuisByID[toggleID];
		for (int i = 0; i < toggleRules.Choices.Length; i++)
		{
			int choice = toggleRules.Choices[i].ModeNum;
			if (!IsToggleChoiceLocked(part, toggleID, choice, ship))
			{
				return choice;
			}
		}
		return toggleRules.Choices[0].ModeNum;
	}

	/// <summary>
	/// Returns the color to use for ship indicators and minimap dots.
	/// </summary>
	public virtual Color GetShipIndicatorColor(Ship ship, bool brightenNeutral = false)
	{
		return ship.GetAllegianceColor(brightenNeutral);
	}

	/// <summary>
	/// Returns the color for the specified player.
	/// </summary>
	public Color GetPlayerColor(int playerIndex)
	{
		int i = _colorSchemeIndexes[Mathx.Wrap(playerIndex, _colorSchemeIndexes.Count)];
		return Game.Gui.Rules.MPPlayerColors[i];
	}

	/// <summary>
	/// Returns the color for the specified player.
	/// </summary>
	public Color GetPlayerColor(MessengerID playerID)
	{
		int originalIndex = Init.MPPlayers?.FindIndex((MPPlayerInit p) => p.PlayerID == playerID) ?? 0;
		int i = _colorSchemeIndexes[Mathx.Wrap(originalIndex, _colorSchemeIndexes.Count)];
		return Game.Gui.Rules.MPPlayerColors[i];
	}

	/// <summary>
	/// Returns the color to use for the specified player on the scoreboard.
	/// </summary>
	public Color GetPlayerScoreboardColor(MessengerID playerID)
	{
		GetPlayerColor(playerID).ToHSV(out var h, out var s, out var _);
		return Color.FromHSV(h, s, 1f);
	}

	/// <summary>
	/// Returns the name of the player at the specified index, or null if there is no name associated with that player.
	/// </summary>
	public string? GetPlayerName(int playerIndex)
	{
		if (playerIndex >= 0 && Init.MPPlayers != null && playerIndex < Init.MPPlayers.Count)
		{
			MPPlayerInit player = Init.MPPlayers[playerIndex];
			if (player.IsAIPlayer)
			{
				return Strings.FormatText("Multiplayer/AINameFmt", _CountPreviousAiPlayers() + 1);
			}
			return player.Name;
		}
		return null;
		int _CountPreviousAiPlayers()
		{
			int total = 0;
			for (int i = 0; i < playerIndex; i++)
			{
				if (Init.MPPlayers[i].IsAIPlayer)
				{
					total++;
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Fills the saveHeaderInfo for file saves with this game mode manager's info
	/// </summary>
	public virtual void FillSaveHeaderInfo(GameSaveHandler.SaveHeaderInfo saveHeaderInfo)
	{
	}

	/// <summary>
	/// Returns whether the specified index belongs to a human player.
	/// </summary>
	public virtual bool IsHumanPlayerIndex(int playerIndex)
	{
		return Game.HumanPlayersIndexes.Contains(playerIndex);
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public virtual bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (mpInput == null)
		{
			throw new ArgumentNullException("mpInput");
		}
		if (mpInput is MPClearTargetsInput || mpInput is MPEnqueueCommandsInput || mpInput is MPEnqueueTargetsInput || mpInput is MPMakeLeadShipInput || mpInput is MPMultiInput || mpInput is MPRemoveCommandInput || mpInput is MPRemoveTargetsInput || mpInput is MPReplaceCommandInput || mpInput is MPAbandonShipsInput || mpInput is MPSelfDestructShipsInput || mpInput is MPSetAttackDefaultsInput || mpInput is MPSetFlightDirectionInput || mpInput is MPSetUITogglesInput || mpInput is MPSetUIToggleMetadataInput || mpInput is MPSetUIColorsInput || mpInput is MPSetUIColorMetadataInput || mpInput is MPSetWeaponBindingsInput || mpInput is MPSetWeaponCoverageInput || mpInput is MPUITriggersInput || mpInput is MPSetClockScaleInput || mpInput is MPSetPausedInput || mpInput is MPPlayerLeftInput || mpInput is MPSetShipInfoInput || mpInput is MPSetCrewSourceInput || mpInput is MPSetCrewHomeShipInput || mpInput is MPUpdateRoleInput || mpInput is MPUpdateResourcesInput || mpInput is MPMoveResourcesInput || mpInput is MPCancelMoveResourcesInput || mpInput is MPSalvagePartInput || mpInput is MPCancelSalvagePartInput || mpInput is MPClearDestroyedInput || mpInput is MPSetResourceBannedInput || mpInput is MPSetStripSalvageInput || mpInput is MPSetPartGroupInput || mpInput is MPAddShipGroupInput || mpInput is MPRemoveShipGroupInput || mpInput is MPSetCrewNameInput || mpInput is MPSetCrewBodyTypeInput || mpInput is MPSetCrewHairColorInput || mpInput is MPSetCrewSkinColorInput || mpInput is MPSetCrewFavoriteInput || mpInput is MPSetCrewAppearanceSeedInput || mpInput is MPCancelRepairInput || mpInput is MPClearConstructionsInput || mpInput is MPSetCullLockInput || mpInput is MPRestockResourcesInput || mpInput is MPSetConstructionAssistanceInput || mpInput is MPTransformObjectsInput || mpInput is MPDeleteObjectsInput || mpInput is ResourceLimitsWindow.MPSetResourceLimitInput || mpInput is ResourceLimitsWindow.MPSetResourceDesireInput || mpInput is BaseMPManager.MPSignalInput || mpInput is VoteWindow.MPPlayerVoteInput)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the local player is allowed to automatically slow the game speed.
	/// </summary>
	public virtual bool AllowAutoSlow()
	{
		return false;
	}

	/// <summary>
	/// Returns an application state that displays the results of this game.
	/// </summary>
	public virtual IAppState? GetMatchResultsScreen(out Action? disposeMatchResults)
	{
		disposeMatchResults = null;
		return null;
	}

	/// <summary>
	/// Called deterministically when the specified player has left the game.
	/// </summary>
	public virtual void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
	}

	/// <summary>
	/// Called when the debug menus for the game mode should be added to the developer console.
	/// </summary>
	public virtual void OnDebugMenus(QuickGui gui)
	{
	}

	/// <summary>
	/// Returns a SettingsTab object that can be used to configure the in-progress game instance,
	/// or null if no configuration is available.
	/// </summary>
	public virtual SettingsTab? GetCurrentGameSettingsTab()
	{
		return null;
	}

	/// <summary>
	/// Returns the MetadataPlayerKey for the specified player.
	/// </summary>
	public virtual MetadataPlayerKey GetMetadataPlayerKey(MessengerID player)
	{
		int index = ((!Game.TryGetPlayerState(player, out PlayerState playerState, deterministic: false)) ? (-5) : playerState.Index);
		if (Init.MPPlayers != null)
		{
			int subIndex = 0;
			for (int i = 0; i < Init.MPPlayers.Count; i++)
			{
				MPPlayerInit p = Init.MPPlayers[i];
				if (p.PlayerID == player)
				{
					return new MetadataPlayerKey(index, subIndex);
				}
				if (Game.TryGetPlayerState(p.PlayerID, out PlayerState state, deterministic: false) && state.Index == index)
				{
					subIndex++;
				}
			}
		}
		return new MetadataPlayerKey(index, 0);
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer);
	}

	/// <summary>
	/// Writes the current state of this GameModeManager to the specified GenericSerialWriter.
	/// </summary>
	protected virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		if (Game.NetManager.IsViewingReplay && Init.MPPlayers != null)
		{
			List<MPPlayerInit> oldPlayers = Init.MPPlayers;
			Init.MPPlayers = new List<MPPlayerInit>();
			foreach (MPPlayerInit oldPlayer in oldPlayers)
			{
				if (!oldPlayer.IsObserver)
				{
					MPPlayerInit newPlayer = new MPPlayerInit(oldPlayer.PlayerID, oldPlayer.UniquePlayerKey, oldPlayer.Name, oldPlayer.Team, oldPlayer.IsHuman || oldPlayer.IsRecordedHuman, oldPlayer.IsHost, oldPlayer.IsAIPlayer, oldPlayer.AIType);
					newPlayer.Ships.AddRange(oldPlayer.Ships);
					Init.MPPlayers.Add(newPlayer);
				}
			}
			writer.ReflectiveWrite(this);
			Init.MPPlayers = oldPlayers;
		}
		else
		{
			writer.ReflectiveWrite(this);
		}
	}

	/// <summary>
	/// Initializes the GameRoot's HumanPlayerIndexes collection.
	/// </summary>
	protected virtual void InitHumanPlayerIndexes()
	{
		if (Init != null && Init.MPPlayers != null && Game.NetManager.IsMultiplayer)
		{
			for (int i = 0; i < Init.MPPlayers.Count; i++)
			{
				MPPlayerInit player = Init.MPPlayers[i];
				int? overridePlayerIndex = player.OverridePlayerIndex;
				if (overridePlayerIndex.HasValue)
				{
					int overridePlayerIndex2 = overridePlayerIndex.GetValueOrDefault();
					Game.SetHumanPlayerIndex(player.PlayerID, overridePlayerIndex2);
				}
				else if (player.IsObserver)
				{
					Game.SetObserverPlayerIndex(player.PlayerID, GetInitObserverPlayerIndex(player, i));
				}
				else if (player.IsHuman || player.IsRecordedHuman)
				{
					Game.SetHumanPlayerIndex(player.PlayerID, GetInitHumanPlayerIndex(player, i));
				}
			}
		}
		else
		{
			Game.SetHumanPlayerIndex(Game.NetManager.LocalPlayerID, GetInitHumanPlayerIndex(null, 0));
		}
	}

	/// <summary>
	/// Returns the initial player index to use for the specified player.
	/// </summary>
	protected virtual int GetInitHumanPlayerIndex(MPPlayerInit? playerInit, int rawIndex)
	{
		return rawIndex;
	}

	/// <summary>
	/// Returns the initial player index to use for the specified observer.
	/// </summary>
	protected virtual int GetInitObserverPlayerIndex(MPPlayerInit? playerInit, int rawIndex)
	{
		return rawIndex;
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected virtual void CreateModeSpecificGui()
	{
		Game.Gui.AfterFrameInput += OnHandlingHotkeys;
		if (Game.NetManager.ShowPlayerBoard)
		{
			_playerBoard = new Scoreboard(GetPlayerBoardDataProvider(), GetPlayerBoardConfig("Multiplayer"));
			_playerBoard.NineSlice.Flags = NineSliceFlags.None;
			Game.Gui.TopLeftHudBox.Children.InsertAbove(Game.Gui.CodexHudGui, _playerBoard);
			Game.Gui.IndicatorBlockers.Add(_playerBoard);
		}
		AddShipMenuItems(Game.Gui.ShipGui.ShipsCard.Menu);
	}

	/// <summary>
	/// Adds creative-mode-specific items to the ship dropdown menu.
	/// </summary>
	private void AddShipMenuItems(MenuCategory shipMenu)
	{
		MenuItem restockBtn = shipMenu.AddItem(Strings.KeyString("ResourcesBox/RestockResources"));
		shipMenu.MenuBox.Children.MoveChild(restockBtn, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.TransferCrewOrResourcesButton) + 1);
		restockBtn.ToolTips.TextProvider = Strings.KeyString("ResourcesBox/RestockResourcesTip");
		restockBtn.Clicked += delegate
		{
			if (Sim.PlayerInput.SelectedShips.Count > 0)
			{
				RestockShip();
			}
		};
		shipMenu.MenuBox.Activated += delegate
		{
			restockBtn.SelfActive = Sim.Mode.AllowFreeBuild && Sim.PlayerInput.SelectedCommandableShips.Any();
		};
	}

	/// <summary>
	/// Restocks the ship of its resources
	/// </summary>
	private void RestockShip()
	{
		App.Audio.Play(GameApp.Rules.Game.GameGui.Resources.SetResourceTypeSound, AudioGroups.Interface);
		Game.NetManager.EnqueueInput(new MPRestockResourcesInput(Sim.PlayerInput.SelectedShips));
	}

	/// <summary>
	/// Responds to various command hotkeys.
	/// </summary>
	private void OnHandlingHotkeys(object? sender, EventArgs e)
	{
		if (Inputs.Resources.RestockResources.WasPressed && Sim.Mode.AllowFreeBuild && Sim.PlayerInput.SelectedShips.Count > 0)
		{
			RestockShip();
		}
		if (Inputs.Crew.ResetCrew.WasPressed && Sim.Mode is CreativeSimModeManager && Sim.PlayerInput.SelectedShips.Count > 0)
		{
			ResetCrew();
		}
		if (!Game.Gui.ShipGui.HasOpenToolbox && Game.Gui.GetSelectionState() == null)
		{
			if (Inputs.CreativeMode.MoveShip.WasPressed && Sim.PlayerInput.SelectedShips.Count > 0 && CanTeleportShipsToDest)
			{
				MoveSelectedShipsToDests();
			}
			if (Inputs.CreativeMode.Delete.WasPressed && Sim.PlayerInput.SelectedShips.Count > 0 && CanDeleteSelectedShips)
			{
				DeleteSelectedShips();
			}
		}
	}

	/// <summary>
	/// Enqueues a reset crew input.
	/// </summary>
	protected void ResetCrew()
	{
		Game.NetManager.EnqueueInput(new MPResetCrewInput(Sim.PlayerInput.SelectedShips));
	}

	/// <summary>
	/// Instantly moves the selected ships to their respective destinations.
	/// </summary>
	protected void MoveSelectedShipsToDests()
	{
		MPTransformObjectsInput mpInput = new MPTransformObjectsInput();
		foreach (Ship ship in Sim.PlayerInput.SelectedShips)
		{
			Command cmd = ship.Commands.CurDisplayedCommand;
			if (cmd == null || !cmd.IsValid())
			{
				continue;
			}
			using TempList<(Vector2, Direction, Time, Color)> dests = TempList<(Vector2, Direction, Time, Color)>.Alloc();
			cmd.GetWorldDestinations(dests, ship.WorldCenter);
			if (dests.Count > 0)
			{
				var (loc, rot, _, _) = dests[dests.Count - 1];
				mpInput.Objects.Add((ship, loc, rot, ship.WorldUniformScale));
			}
		}
		Game.NetManager.EnqueueInput(mpInput);
	}

	/// <summary>
	/// Removes the selected ships, but not before requesting confirmation from the player.
	/// </summary>
	protected async void DeleteSelectedShips()
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("CreativeMode/ConfirmRemoveObject"), Strings.GetText("CreativeMode/RemoveObjectOkay")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			Game.NetManager.EnqueueInput(new MPDeleteObjectsInput(Sim.PlayerInput.SelectedShips.Where((Ship s) => Sim.Mode.AllowCullShip(s))));
		}
	}

	/// <summary>
	/// Creates a button that allows the player to create a new ship from scratch.
	/// </summary>
	protected void CreateNewShipButton(IEnumerable<ShipRules> allowedClasses)
	{
		List<ShipRules> classes = new List<ShipRules>(allowedClasses);
		ShipRules newShipClass = classes[0];
		ImageListItem newShipBtn = new ImageListItem(Game.Gui.Rules.NewShipIcon, WidgetRules.Instance.ToolButton);
		newShipBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		newShipBtn.Size = new Vector2(40f, 40f);
		newShipBtn.ToolTips.TextProvider = Strings.KeyString((classes.Count > 1) ? "Hud/NewShipMultipleClassesTip" : "Hud/NewShipTip");
		newShipBtn.SelectionController.SelectionManager = Game.Gui.StateSelectionManager;
		newShipBtn.SelectionController.DeselectWhenDeactivated = true;
		newShipBtn.SelectionController.EnableDeselect = true;
		newShipBtn.Components.Add(WidgetFader.ShowWhenMapHidden(Game, controlActiveState: true, controlOpacity: true, new Vector2(0f, -50f)));
		Game.Gui.MenuBar.AddChild(newShipBtn);
		Game.Gui.SelectionStates.Add(newShipBtn, new NewShipState(Game, () => newShipClass));
		Game.Gui.ShipGui.ToolboxOpened += delegate
		{
			newShipBtn.SelfInputActive = false;
			newShipBtn.ImageSprite.Shader = WidgetRules.Instance.DisabledIconShader;
		};
		Game.Gui.ShipGui.ToolboxClosed += delegate
		{
			newShipBtn.SelfInputActive = true;
			newShipBtn.ImageSprite.Shader = Game.Gui.Rules.NewShipIcon.Shader;
		};
		if (classes.Count <= 1)
		{
			return;
		}
		newShipBtn.ConfigureAltClick(Inputs.General.UIAltClick, delegate
		{
			ContextMenu contextMenu = new ContextMenu();
			foreach (ShipRules shipRules in allowedClasses)
			{
				MenuToggleItem menuToggleItem = contextMenu.AddToggleItem(ToggleButton.Style.Radio, shipRules.NameKey, shipRules == newShipClass);
				menuToggleItem.Clicked += delegate
				{
					newShipClass = shipRules;
					newShipBtn.IsSelected = true;
				};
			}
			contextMenu.ShowNear(Game.Gui, newShipBtn.ScreenRect);
		}, WidgetRules.Instance.RightClickCursor);
	}

	/// <summary>
	/// Returns the object that provides data to the player board.
	/// </summary>
	protected virtual Scoreboard.IScoreboardDataProvider GetPlayerBoardDataProvider()
	{
		return new SimplePlayerBoardDataProvider(Game);
	}

	/// <summary>
	/// Returns the player board configuration object.
	/// </summary>
	protected virtual Scoreboard.ScoreboardConfig GetPlayerBoardConfig(string keyStringGroup)
	{
		Scoreboard.ScoreboardConfig ret = new Scoreboard.ScoreboardConfig(keyStringGroup);
		ret.ShowColumnHeaders = false;
		ret.ShowLatency = true;
		ret.Font = WidgetRules.Instance.ShadowFont;
		ret.HeaderFontSize = 14;
		ret.TeamFontSize = 14;
		ret.PlayerFontSize = 14;
		ret.HeaderHeight = 20f;
		ret.TeamHeight = 20f;
		ret.PlayerHeight = 20f;
		ret.NameWidth = 175f;
		ret.ValueWidth = 75f;
		ret.ValueAlignment = HAlignment.Left;
		ret.Interactive = true;
		ret.LocalPlayerIsHost = Game.NetManager.IsHost;
		for (int i = 0; i < Init.MPPlayers.Count; i++)
		{
			MPPlayerInit player = Init.MPPlayers[i];
			Scoreboard.PlayerInfo pi = new Scoreboard.PlayerInfo(GetPlayerName(i) ?? Strings.GetText("Misc/Unknown"));
			pi.PlayerID = player.PlayerID;
			pi.UniquePlayerKey = player.UniquePlayerKey;
			pi.Color = GetPlayerScoreboardColor(player.PlayerID);
			pi.Team = player.Team;
			pi.IsLocalPlayer = player.PlayerID == Game.NetManager.LocalPlayerID;
			pi.IsHost = player.IsHost;
			pi.IsHuman = player.IsHuman;
			pi.IsAIPlayer = player.IsAIPlayer;
			pi.IsObserver = player.Team == -5;
			ret.Players.Add(pi);
		}
		return ret;
	}

	/// <summary>
	/// Returns the BackgroundKey to use for the SimRoot background of the specified MapNode.
	/// </summary>
	protected virtual BackgroundKey GetNewSimBackgroundKey(MapNode mapNode, Rand rand)
	{
		ID<BackgroundStyleRules> style = rand.SelectElement(GameApp.Rules.Game.Backgrounds.DefaultInGameStyles).ID;
		return new BackgroundKey(style, rand.UInt64());
	}
}
