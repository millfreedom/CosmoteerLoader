using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Backgrounds;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Game.SelectionStates;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Gui;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Comms;
using Cosmoteer.Modes.Career.Map;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Modes.Career.TechTree;
using Cosmoteer.Modes.Creative.MPInputs;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Quick;
using Halfling.IO;
using Halfling.Input;
using Halfling.Logging;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;
using Microsoft.VisualBasic.FileIO;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Implements career-mode-specific functionality on top of the base game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CareerMode")]
internal class CareerGameModeManager : GameModeManager
{
	/// <summary>
	/// Contains career-mode-specific data tied to map nodes.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	public class MapNodeData
	{
		[Serialize]
		public ulong RandomSeed;

		[Serialize]
		public Range<int>? TierRange;

		[Serialize(Optional = true)]
		public ID<SectorTypeRules>? SectorTypeID;

		[Serialize(Optional = true)]
		public bool IsInitNode;

		[Serialize(Optional = true)]
		public Vector2 SpawnPoint;

		[Serialize(Optional = true)]
		public int NumFriendlyShips;

		[Serialize(Optional = true, ReadContentOnly = true)]
		public readonly Dictionary<int, int> HumanPlayerCrew = new Dictionary<int, int>();

		/// <summary>
		/// Gets the SectorTypeRules that govern this particular MapNode sector.
		/// </summary>
		public SectorTypeRules SectorType
		{
			get
			{
				ID<SectorTypeRules>? sectorTypeID = SectorTypeID;
				if (sectorTypeID.HasValue)
				{
					ID<SectorTypeRules> id = sectorTypeID.GetValueOrDefault();
					return GameApp.Rules.CareerMode.SectorTypesByID[id];
				}
				return GameApp.Rules.CareerMode.SectorTypes[0];
			}
		}
	}

	public const int HUMAN_PLAYER_TEAM = 0;

	public const int MAX_DEMO_FAME = 140;

	private static readonly ITextProvider s_lockedTooltip = Strings.KeyString("CareerMode/PartLocked");

	private ToggledImageButton _commsBtn;

	private MissionsHud _missionsHud;

	private CareerLogWindow? _missionLog;

	private GameOverGui? _gameOverGui;

	[Serialize(Alias = "NodeData", ReadContentOnly = true)]
	private readonly Dictionary<MapNode, MapNodeData> _nodeData = new Dictionary<MapNode, MapNodeData>();

	[Serialize(Alias = "FactionReputations", Optional = true, ReadContentOnly = true)]
	private readonly Dictionary<ID<FactionRules>, int> _factionReputations = new Dictionary<ID<FactionRules>, int>();

	[Serialize(Alias = "AccumulatedReputationLoss", Optional = true, ReadContentOnly = true)]
	private readonly Dictionary<ID<FactionRules>, float> _accumulatedReputationLoss = new Dictionary<ID<FactionRules>, float>();

	[Serialize(Alias = "IronmanModeEnabled", Optional = true)]
	private bool _ironmanModeEnabled;

	private Task _pendingMissionAnim = Task.CompletedTask;

	private int? _debugOriginalLocalPlayerIndex;

	/// <summary>
	/// Gets the CareerModeRules object.
	/// </summary>
	public CareerModeRules Rules => GameApp.Rules.CareerMode;

	/// <summary>
	/// Gets the CareerInit object used to initialize the game.
	/// </summary>
	public new CareerInit Init => (CareerInit)base.Init;

	/// <summary>
	/// Gets the rules for the current combat difficulty level.
	/// </summary>
	public CombatDifficultyRules CombatDifficulty { get; private set; }

	/// <summary>
	/// Gets the ID of the current combat difficulty level.
	/// </summary>
	public MPValue<ID<CombatDifficultyRules>> CombatDifficultyID { get; private set; }

	/// <summary>
	/// Gets the rules for the current economic difficulty level.
	/// </summary>
	public EconDifficultyRules EconDifficulty { get; private set; }

	/// <summary>
	/// Gets the ID of the current economic difficulty level.
	/// </summary>
	public MPValue<ID<EconDifficultyRules>> EconDifficultyID { get; private set; }

	/// <summary>
	/// Gets the rules for the current crew scarcity level.
	/// </summary>
	public CrewScarcityRules CrewScarcity { get; private set; }

	/// <summary>
	/// Gets the ID of the current crew scarcity level.
	/// </summary>
	public MPValue<ID<CrewScarcityRules>> CrewScarcityID { get; private set; }

	/// <summary>
	/// Gets or sets whether exploration mechanics should be disabled.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<bool> DisableCrewConstruction { get; set; } = new MPValue<bool>(value: true);

	/// <summary>
	/// Gets or sets whether exploration mechanics should be disabled.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<bool> DisableExploration { get; set; }

	/// <summary>
	/// Gets or sets whether ships should drop resources when destroyed or salvaged.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<bool> DisableSalvaging { get; set; }

	/// <summary>
	/// Gets or sets whether nebulas should be generated for new star systems.
	/// </summary>
	[Serialize(Optional = true)]
	public MPValue<bool> DisableNebulas { get; set; }

	/// <summary>
	/// Returns whether IronmanMode is enabled in this game mode
	/// </summary>
	public override bool IsIronmanModeEnabled => _ironmanModeEnabled;

	/// <summary>
	/// Gets the path to the currently loaded save file (for ironman reload blocking).
	/// </summary>
	public override AbsolutePath IronmanSavePath
	{
		get
		{
			return field ?? throw new InvalidOperationException("No ironman save path available.");
		}
		protected set;
	}

	/// <summary>
	/// Get whether salvaging should *actually* be disabled, which requires both the DisableCrewConstruction and DisableSalvaging settings to be true.
	/// </summary>
	public bool IsSalvagingDisabled
	{
		get
		{
			if (DisableSalvaging.Confirmed)
			{
				return DisableCrewConstruction.Confirmed;
			}
			return false;
		}
	}

	/// <summary>
	/// Gets the CareerSimModeManager for the current game.
	/// </summary>
	public CareerSimModeManager SimMode => (CareerSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the MapNodeData for the current MapNode.
	/// </summary>
	public MapNodeData CurrentMapNodeData => GetMapNodeData(Game.CurrentMapNode);

	/// <summary>
	/// Gets the SectorTypeRules for the current MapNode sector.
	/// </summary>
	public SectorTypeRules CurrentSectorType => CurrentMapNodeData.SectorType;

	/// <summary>
	/// Gets the MissionManager that manages all of the player's currently-active missions.
	/// </summary>
	public MissionManager Missions { get; }

	/// <summary>
	/// Gets the list of missions that are available throughout the whole galaxy.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public MissionList GameGlobalAvailableMissions { get; private set; } = new MissionList();

	/// <summary>
	/// Gets a modifiable list of missions that are pending reward delivery from any station in the galaxy.
	/// </summary>
	public MissionList GameGlobalPendingRewards { get; } = new MissionList();

	/// <summary>
	/// Gets the TechsManager that manages all of the techs that the player has unlocked.
	/// </summary>
	public TechManager Techs { get; }

	/// <summary>
	/// Gets or sets the player's current fame score.
	/// </summary>
	[Serialize(Optional = true)]
	public int PlayerFame
	{
		get;
		set
		{
			value = ((!GameApp.IsDemo) ? Mathx.Max(value, 0) : Mathx.Clamp(value, 0, 140));
			if (value != field)
			{
				int oldFame = field;
				FameTitleRules oldTitle = GetCurrentFameTitle();
				field = value;
				Game.EventHub.OnPlayerFameChanged(oldFame, value);
				FameTitleRules newTitle = GetCurrentFameTitle();
				if (value > oldFame && oldTitle != newTitle && SerialState.CurrentOperation == null)
				{
					DoFameLevelUpAnimation(newTitle, oldTitle);
				}
			}
		}
	}

	/// <summary>
	/// Gets the label that displays the player's current fame amount.
	/// </summary>
	public PlayerFameLabel PlayerFameLabel
	{
		get
		{
			return field ?? throw new InvalidOperationException("PlayerFameLabel not created yet.");
		}
		private set;
	}

	/// <summary>
	/// Gets the CommsToolbox that allows the player to hail nearby ships.
	/// </summary>
	public CommsToolbox CommsToolbox { get; private set; }

	/// <summary>
	/// Gets whether the player should be able to save the game.
	/// </summary>
	public override bool AllowSaveGame => _gameOverGui == null;

	/// <summary>
	/// Gets whether the player should be allowed to quickload. Does not check AllowLoadGame
	/// </summary>
	public override bool AllowQuickLoad => !IsIronmanModeEnabled;

	/// <summary>
	/// Returns whether the player is allowed to go into debt.
	/// </summary>
	public override bool AllowDebt => !IsIronmanModeEnabled;

	/// <summary>
	/// Creates a new CareerGameModeManager for the specified GameRoot.
	/// </summary>
	public CareerGameModeManager(GameRoot game, CareerInit init)
		: base(game, init)
	{
		SetCombatDifficulty(Rules.CombatDifficultyLevels[init.CombatDifficultyIndex].ID, confirmed: true);
		SetEconDifficulty(Rules.EconDifficultyLevels[init.EconDifficultyIndex].ID, confirmed: true);
		SetCrewScarcity(Rules.CrewScarcityLevels[init.CrewScarcityIndex].ID, confirmed: true);
		DisableCrewConstruction = new MPValue<bool>(init.DisableCrewConstruction);
		DisableExploration = new MPValue<bool>(init.DisableExploration);
		DisableSalvaging = new MPValue<bool>(init.DisableSalvaging);
		DisableNebulas = new MPValue<bool>(init.DisableNebulas);
		_ironmanModeEnabled = init.IronmanModeEnabled;
		if (init.IronmanSaveName != null && _ironmanModeEnabled)
		{
			IronmanSavePath = new AbsolutePath(init.IronmanSaveName);
		}
		Missions = new MissionManager(game);
		Techs = new TechManager(game);
		Techs.TechUnlocked += delegate
		{
			e_unlockedPartsChanged?.Invoke(this, EventArgs.Empty);
		};
	}

	/// <summary>
	/// Creates a new CareerGameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CareerGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
		if (reader.TryReadFromPath<ID<CombatDifficultyRules>>("CombatDifficulty", out var combatDifficultyId))
		{
			SetCombatDifficulty(combatDifficultyId, confirmed: true);
		}
		else
		{
			SetCombatDifficulty(Rules.CombatDifficultyLevels.First((CombatDifficultyRules cdr) => cdr.IsDefault).ID, confirmed: true);
		}
		if (reader.TryReadFromPath<ID<EconDifficultyRules>>("EconDifficulty", out var econDifficultyId))
		{
			SetEconDifficulty(econDifficultyId, confirmed: true);
		}
		else
		{
			SetEconDifficulty(Rules.EconDifficultyLevels.First((EconDifficultyRules edr) => edr.IsDefault).ID, confirmed: true);
		}
		if (reader.TryReadFromPath<ID<CrewScarcityRules>>("CrewScarcity", out var crewScarcityId))
		{
			SetCrewScarcity(crewScarcityId, confirmed: true);
		}
		else
		{
			SetCrewScarcity(Rules.CrewScarcityLevels.First((CrewScarcityRules csr) => csr.IsDefault).ID, confirmed: true);
		}
		Missions = new MissionManager(Game);
		Missions.ReadFrom(reader.GetReaderForPath("Missions"));
		Techs = new TechManager(Game);
		if (reader.TryGetReaderForPath("Techs", out GenericSerialReader techsReader))
		{
			Techs.ReadFrom(techsReader);
		}
	}

	/// <summary>
	/// Creates and initializes the galaxy map.
	/// </summary>
	public override MapRoot InitGalaxyMap([NotNull] out MapNode? initNode)
	{
		ulong seed = Init.RandSeed;
		if (GameApp.IsDeveloperMode)
		{
			Logger.Log($"Galaxy seed: {seed}");
		}
		FastRand rand = new FastRand(seed);
		MapRoot map = new MapRoot(Game, null);
		int index = Mathx.Clamp(Init.MapSizeIndex, 0, Rules.MapSizes.Length - 1);
		Rules.MapSizes[index].MapGenerator.Generate(map, rand, (MapNode node) =>
		{
			MapNodeData value = new MapNodeData
			{
				RandomSeed = rand.UInt64()
			};
			_nodeData.Add(node, value);
		});
		initNode = map.Nodes.FirstOrDefault((MapNode n) => GetMapNodeData(n).IsInitNode);
		if (initNode == null)
		{
			initNode = map.Nodes.GetNodeClosestTo(Vector2.Zero);
			GetMapNodeData(initNode).IsInitNode = true;
		}
		CreateVisitNodeMissions(map, initNode, rand);
		return map;
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public override SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		return new CareerSimModeManager(sim);
	}

	/// <summary>
	/// Called after the galaxy map and initial simulation are created to finish initializing a new game.
	/// </summary>
	public override void FinishInitNewGame()
	{
		PlayerFame = EconDifficulty.StartingFame;
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules fr in factions)
		{
			Game.GetPlayerState(fr.CivilianPlayerIndex, deterministic: true).Team = fr.MilitaryPlayerIndex;
		}
		Vector2 spawnPoint = CurrentMapNodeData.SpawnPoint;
		using (Sim.Stasis.ForceSpawnsNear(spawnPoint))
		{
			(string, byte[])? starterShip = Init.StarterShip;
			if (starterShip.HasValue)
			{
				(string, byte[]) valueOrDefault = starterShip.GetValueOrDefault();
				var (starterShipName, _) = valueOrDefault;
				if (starterShipName != null)
				{
					byte[] starterShipData = valueOrDefault.Item2;
					if (starterShipData != null)
					{
						Ship starterShip2 = Ship.Load(starterShipData, starterShipName, 0, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, initializeToMax: false, builtByPlayer: true, Sim.Rand.UInt64());
						_InitPlayer(starterShip2);
						return;
					}
				}
			}
			foreach (MPPlayerInit playerInit in Init.MPPlayers)
			{
				if (!playerInit.IsObserver && playerInit.Ships.Count == 1)
				{
					MPShipInit shipInit = playerInit.Ships[0];
					Ship starterShip3 = LoadSpawnShip(playerInit.Team, shipInit);
					_InitPlayer(starterShip3);
				}
			}
		}
		void _InitPlayer(Ship ship)
		{
			if (!Rules.IsShipDesignLegal(ship))
			{
				throw new Exception("The selected ship design is not legal.");
			}
			ship.Metadata.Author = "";
			ship.WorldCenter = ShipSpawner.GetSpawnLocation(Sim, spawnPoint, ship.WorldBoundingRadius, Sim.Rand);
			Sim.Ships.Add(ship);
			ship.InitializeToMax();
			ship.Metadata.AddControlGroupForCommandablePlayers(0, Init.MPPlayers, this);
			if (ship.IsLocalPlayerShip)
			{
				Sim.Camera.WorldLocation = ship.WorldCenter;
			}
			PlayerState playerState = Game.GetPlayerState(ship.Metadata.PlayerIndex, deterministic: true);
			if (SimMode.AllowFreeBuild)
			{
				playerState.Money = EconDifficulty.StartingMoney;
			}
			else
			{
				playerState.Money = EconDifficulty.StartingMoney - ship.GetTotalBlueprintCost();
			}
			using TempHashSet<TechRules> techsRequired = TempHashSet<TechRules>.Alloc();
			Rules.GetTechsRequired(ship, techsRequired);
			foreach (TechRules tech in techsRequired)
			{
				Techs.UnlockTech(tech.ID);
				if (!SimMode.AllowFreeBuild)
				{
					playerState.Money -= tech.Cost;
				}
			}
		}
	}

	/// <summary>
	/// Called after a new game has started and has been initialized, or after a game has been loaded.
	/// </summary>
	/// <param name="loaded">True if the game was loaded from an existing saved game, otherwise false.</param>
	public override void OnGameStarting(bool loaded)
	{
		base.OnGameStarting(loaded);
		if (GameApp.IsDeveloperMode)
		{
			Settings.DevModeStaticCareerSeed = Init.RandSeed;
		}
		for (int playerIndex = 0; playerIndex < Rules.MaxPlayers; playerIndex++)
		{
			Game.GetPlayerState(playerIndex, deterministic: true).Team = 0;
		}
		foreach (Ship ship in Sim.Ships)
		{
			int? originalPlayerIndex = ship.Metadata.OriginalPlayerIndex;
			if (originalPlayerIndex.HasValue)
			{
				int opi = originalPlayerIndex.GetValueOrDefault();
				if (Game.HumanPlayersIndexes.Contains(opi))
				{
					ship.Metadata.PlayerIndex = opi;
				}
			}
		}
		if (!loaded || Sim.PlayerInput.SelectedShips.Any((Ship s) => !s.IsLocalPlayerShip))
		{
			Sim.PlayerInput.ClearSelectedShips();
			Sim.PlayerInput.SelectShips(Sim.Ships.LocalPlayerShips.Where((Ship s) => s.IsSignificant));
		}
		foreach (Mission m in Missions)
		{
			m.HasObjective((Objective o) =>
			{
				(o as DiscoverPOIsObjective)?.FixMissingPOIDiscoveredStates();
				return false;
			});
		}
		if (IsIronmanModeEnabled)
		{
			if (((Game.LastSaveFile != null) & loaded) && Game.NetManager.IsHost)
			{
				IronmanSavePath = Game.LastSaveFile;
			}
			if (!loaded)
			{
				Game.PushingDelayed += OnNewGameOrExitingInIronmanMode;
			}
			Game.Popping += OnNewGameOrExitingInIronmanMode;
		}
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		Missions.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public override void Update()
	{
		base.Update();
		if (_gameOverGui == null && !Sim.Ships.IsDoingLocalJump && !Game.IsDoingNodeJump && Sim.Ships.HumanPlayerShips.None((Ship s) => s.Crew.Assigned.Count > 0) && (!SimMode.AllowFreeBuild || Sim.Ships.HumanPlayerShips.None((Ship s) => s.Parts.Count > 0)) && _nodeData.None((KeyValuePair<MapNode, MapNodeData> kvp) => kvp.Key != Game.CurrentMapNode && kvp.Value.NumFriendlyShips > 0))
		{
			if (IsIronmanModeEnabled && Game.NetManager.IsHost)
			{
				try
				{
					FileSystem.DeleteFile(IronmanSavePath);
				}
				catch (Exception ex)
				{
					OneButtonDialog.Show(StringTools.EscapeForXml(ex.Message));
				}
				Game.ClearLastSave();
			}
			_gameOverGui = new GameOverGui(Game);
			Game.Gui.RootWidget.Children.InsertBelow(Game.Gui.FloatingWindows, _gameOverGui);
		}
		else if (_gameOverGui != null && Sim.Ships.HumanPlayerShips.Any((Ship s) => s.Crew.Assigned.Count > 0))
		{
			_gameOverGui.Unparent();
			_gameOverGui = null;
		}
		Missions.ExpireMissionAssociationCaches();
	}

	/// <summary>
	/// Called immediately before the current simulation is switched to a new simulation.
	/// </summary>
	public override void OnSwitchingSimulation(SimRoot oldSim)
	{
		MapNodeData nodeData = CurrentMapNodeData;
		nodeData.NumFriendlyShips = Sim.Ships.HumanPlayerSignificantShips.Count();
		foreach (int playerIndex in Game.HumanPlayersIndexes)
		{
			nodeData.HumanPlayerCrew[playerIndex] = Sim.Crew.CountCrewForPlayer(playerIndex);
		}
	}

	/// <summary>
	/// Called immediately after the simulation was switched to a new simulation.
	/// </summary>
	public override void OnSwitchedSimulation()
	{
		MapNodeData nodeData = CurrentMapNodeData;
		nodeData.HumanPlayerCrew.Clear();
	}

	/// <summary>
	/// Returns whether the specified part is currently locked and cannot be built by the player.
	/// </summary>
	public override bool IsPartLocked(PartRules part, bool hasExisting, bool isRepair, out ITextProvider? tooltip, int? playerIndex = null)
	{
		tooltip = s_lockedTooltip;
		if (!hasExisting && !isRepair && EconDifficulty.ConstructionMode != ConstructionMode.InstantFree)
		{
			return Techs.IsPartLocked(part.ID);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified door is currently locked and cannot be built by the player.
	/// </summary>
	public override bool IsDoorLocked(DoorRules door, bool hasExisting, bool isRepair, out ITextProvider? tooltip)
	{
		tooltip = s_lockedTooltip;
		if (!hasExisting && !isRepair && EconDifficulty.ConstructionMode != ConstructionMode.InstantFree)
		{
			return Techs.IsDoorLocked(door.ID);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified part toggle choice is currently locked and cannot be selected by the player.
	/// </summary>
	public override bool IsToggleChoiceLocked(PartRules part, ID<PartToggleGuiRules> toggleID, int choice, Ship? ship)
	{
		if (EconDifficulty.ConstructionMode != ConstructionMode.InstantFree)
		{
			return Techs.IsToggleChoiceLocked(part.ID, toggleID, choice);
		}
		return false;
	}

	/// <summary>
	/// Returns the color to use for the specified difficulty tier.
	/// </summary>
	public static Color GetTierColor(int tier)
	{
		for (int i = 0; i < GameApp.Rules.CareerMode.Gui.DangerLevelColors.Length; i++)
		{
			DangerLevelColorRules dlcr = GameApp.Rules.CareerMode.Gui.DangerLevelColors[i];
			if (tier <= dlcr.Tier)
			{
				if (i == 0)
				{
					return dlcr.Color;
				}
				DangerLevelColorRules prev = GameApp.Rules.CareerMode.Gui.DangerLevelColors[i - 1];
				float t = Mathx.InverseLerp(prev.Tier, dlcr.Tier, tier);
				return Color.LerpHSVA(in prev.Color, in dlcr.Color, t);
			}
		}
		return GameApp.Rules.CareerMode.Gui.DangerLevelColors[^1].Color;
	}

	/// <summary>
	/// Returns the estimated danger tier for a ship or ships of the specified value.
	/// </summary>
	public int GetEstimatedTier(int shipValue)
	{
		for (int i = 0; i < Rules.Gui.TierValueMaximums.Length; i++)
		{
			if (shipValue <= Rules.Gui.TierValueMaximums[i])
			{
				return i + 1;
			}
		}
		return Rules.Gui.TierValueMaximums.Length + 1;
	}

	/// <summary>
	/// Adds any extra text that should be displayed next to the specified map node.
	/// </summary>
	public override void GetMapNodeText(MapNode node, StringBuilder sb)
	{
		sb.Append(StringTools.EscapeForXml(node.Name));
		MapNodeData data = GetMapNodeData(node);
		Range<int>? tierRange = data.TierRange;
		if (tierRange.HasValue)
		{
			Range<int> tierRange2 = tierRange.GetValueOrDefault();
			sb.Append(' ');
			sb.Append(tierRange2.ToXmlTierString());
		}
		ID<FactionRules>? controllingFaction = node.ControllingFaction;
		StringBuilder stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler;
		if (controllingFaction.HasValue)
		{
			ID<FactionRules> faction = controllingFaction.GetValueOrDefault();
			FactionRules fr = GameApp.Rules.GetFactionRules(faction);
			string icon = fr.TextIconXml;
			stringBuilder = sb;
			StringBuilder stringBuilder2 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(25, 2, stringBuilder);
			handler.AppendLiteral("\n");
			handler.AppendFormatted(icon);
			handler.AppendLiteral("<s16><gray>");
			handler.AppendFormatted(fr.NameKey);
			handler.AppendLiteral("</gray></s16>");
			stringBuilder2.Append(ref handler);
		}
		stringBuilder = sb;
		StringBuilder stringBuilder3 = stringBuilder;
		handler = new StringBuilder.AppendInterpolatedStringHandler(25, 1, stringBuilder);
		handler.AppendLiteral("<s16>\n<gray>");
		handler.AppendFormatted(data.SectorType.NameKey);
		handler.AppendLiteral("</gray></s16>");
		stringBuilder3.Append(ref handler);
	}

	/// <summary>
	/// Returns the string to display for the specified MapNode's tooltip, or null if no tooltip should be displayed.
	/// </summary>
	public override string? GetMapNodeToolTip(MapNode node)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			sb.Append(Strings.FormatText("CareerMode/StarSystemFmt", node.Name));
			MapNodeData data = GetMapNodeData(node);
			sb.AppendLine(Strings.FormatText("CareerMode/StarSystemTypeFmt", data.SectorType.NameKey));
			Range<int>? tierRange = data.TierRange;
			if (tierRange.HasValue)
			{
				Range<int> tierRange2 = tierRange.GetValueOrDefault();
				sb.AppendLine(Strings.FormatText("CareerMode/StarSystemTierFmt", tierRange2.ToXmlTierString()));
			}
			using TempList<(FactionRules, float)> strengths = TempList<(FactionRules, float)>.Alloc();
			GetOrderedFactionStrengths(node, strengths, out var totalStrength);
			if (strengths.Count > 0)
			{
				for (int i = 0; i < strengths.Count; i++)
				{
					(FactionRules, float) tuple = strengths[i];
					FactionRules fr = tuple.Item1;
					float str = tuple.Item2;
					float perc = str / totalStrength * 100f;
					sb.AppendLine(Strings.FormatText("CareerMode/StarSystemFactionLineFmt", fr.TextIconXml, fr.NameKey, perc));
				}
			}
			return sb.ToString().Trim();
		}
	}

	/// <summary>
	/// Returns whether the specified MapNode should be shown as "not visited" by the player.
	/// </summary>
	public override bool ShowNodeUnvisited(MapNode node)
	{
		if (node != Game.CurrentMapNode)
		{
			return !Game.SimArchive.ContainsSim(node);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the player can make an FTL jump between the specified nodes.
	/// </summary>
	public override bool CanJumpBetween(MapNode fromNode, MapNode toNode)
	{
		if (fromNode != Game.CurrentMapNode)
		{
			return Game.SimArchive.ContainsSim(toNode);
		}
		return true;
	}

	/// <summary>
	/// Called by the MapRoot to handle any mode-specific user input after the map handles user input.
	/// </summary>
	public override void InputMap()
	{
		if (!Game.Gui.Reacted && Game.Gui.GetSelectionState() == null && !Game.IsDoingNodeJump && !GameApp.IsDemo && Inputs.General.UIClick.WasPressed)
		{
			MapNode node = Map.Nodes.GetNodeUnderCursor();
			if (node != null && node != Game.CurrentMapNode && (GetMapNodeData(node).NumFriendlyShips > 0 || GameApp.IsDeveloperMode))
			{
				Game.NetManager.EnqueueInput(new MPJumpToNodeInput(node));
			}
		}
	}

	/// <summary>
	/// Called by the MapRoot to handle any mode-specific galaxy map rendering after the map itself renders.
	/// </summary>
	public override void DrawMap()
	{
		if (!GameApp.IsDemo && Game.Gui.GetSelectionState() == null && !Game.IsDoingNodeJump)
		{
			MapNode node = Map.Nodes.GetNodeUnderCursor();
			if (node != null && node != Game.CurrentMapNode && GetMapNodeData(node).NumFriendlyShips > 0)
			{
				BaseSelectionState.DrawTextUnderCursor(Strings.GetText("CareerMode/GotoNode"));
			}
		}
	}

	/// <summary>
	/// Called for each map node to draw any extra graphics.
	/// </summary>
	public override void DrawMapNodeExtras(MapNode node, float scale, Direction rot)
	{
		MapNodeData mnd = GetMapNodeData(node);
		if (mnd.NumFriendlyShips > 0 && node != Game.CurrentMapNode)
		{
			Rect r = Rect.CenteredOn(node.Location + Rules.Map.FriendliesPresentSpriteOffset.RotateAroundOrigin(rot) * scale, Rules.Map.FriendliesPresentSprite.Size * scale);
			App.Graphics.SetToMaterial(Rules.Map.FriendliesPresentSprite);
			App.Graphics.Draw<Quad>(new Quad(r, rot, Rules.Map.FriendliesPresentSprite));
		}
	}

	/// <summary>
	/// Returns the MapNodeData object for the specified node.
	/// </summary>
	public MapNodeData GetMapNodeData(MapNode node)
	{
		return _nodeData[node];
	}

	/// <summary>
	/// Outputs the list of factions that influence the specified node, ordered from highest to lowest strength.
	/// </summary>
	public void GetOrderedFactionStrengths(MapNode node, List<(FactionRules Faction, float Strength)> strengths, out float totalStrength)
	{
		totalStrength = 0f;
		FactionRules[] factions = GameApp.Rules.Factions;
		foreach (FactionRules fr in factions)
		{
			if (node.FactionStrengths.TryGetValue(fr.ID, out var str))
			{
				strengths.Add((fr, str));
				totalStrength += str;
			}
		}
		strengths.Sort(((FactionRules Faction, float Strength) a, (FactionRules Faction, float Strength) b) => b.Strength.CompareTo(a.Strength));
	}

	/// <summary>
	/// Called when the debug menus for the game mode should be added to the developer console.
	/// </summary>
	public override void OnDebugMenus(QuickGui gui)
	{
		if (Game.NetManager.IsViewingReplay)
		{
			return;
		}
		bool isAllPlayers = Game.LocalPlayerIndex == -4;
		if (gui.MenuToggleItem(ToggleButton.Style.Check, "All Players", isAllPlayers))
		{
			if (!isAllPlayers)
			{
				int valueOrDefault = _debugOriginalLocalPlayerIndex.GetValueOrDefault();
				if (!_debugOriginalLocalPlayerIndex.HasValue)
				{
					valueOrDefault = Game.LocalPlayerIndex;
					_debugOriginalLocalPlayerIndex = valueOrDefault;
				}
				Game.SetHumanPlayerIndex(Game.NetManager.LocalPlayerID, -4);
			}
		}
		else if (isAllPlayers)
		{
			Game.SetHumanPlayerIndex(Game.NetManager.LocalPlayerID, _debugOriginalLocalPlayerIndex.GetValueOrDefault());
		}
	}

	/// <summary>
	/// Fills the saveHeaderInfo for file saves with this game mode manager's info
	/// </summary>
	public override void FillSaveHeaderInfo(GameSaveHandler.SaveHeaderInfo saveHeaderInfo)
	{
		if (Sim.MapNode != null)
		{
			Range<int>? tierRange = CurrentMapNodeData.TierRange;
			if (tierRange.HasValue)
			{
				Range<int> tierRange2 = tierRange.GetValueOrDefault();
				saveHeaderInfo.Tier = tierRange2;
			}
		}
		saveHeaderInfo.Credits = Game.LocalPlayerMoney;
		saveHeaderInfo.Fame = PlayerFame;
		saveHeaderInfo.IronmanMode = IsIronmanModeEnabled;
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
		if (base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID))
		{
			return true;
		}
		if (!(mpInput is MPUpdateShipInput) && !(mpInput is MPUpdatePaintInput) && !(mpInput is MPOpenCommsInput) && !(mpInput is MPCloseCommsInput) && !(mpInput is MPTransferShipControlInput) && !(mpInput is MPTransferMoneyInput) && !(mpInput is MissionLogTab.MPAbandonMissionInput) && !(mpInput is CommHireTab.MPHireCrewInput) && !(mpInput is CommMissionsTab.MPAcceptMissionInput) && !(mpInput is CommMissionsTab.MPDeclineMissionInput) && !(mpInput is CommMissionsTab.MPMissionPaymentInput) && !(mpInput is CommTechsTab.MPBuyTechInput) && !(mpInput is PlaceCustomMarkerState.MPCreateCustomMarkerInput) && !(mpInput is PlaceCustomMarkerState.MPRenameCustomMarkerInput) && !(mpInput is PlaceCustomMarkerState.MPDeleteCustomMarkerInput) && !(mpInput is CareerModeSettingsTab.MPSetCombatDifficultyInput) && !(mpInput is CareerModeSettingsTab.MPSetEconDifficultyInput) && !(mpInput is CareerModeSettingsTab.MPSetCrewScarcityInput) && !(mpInput is CareerModeSettingsTab.MPSetExplorationDisabledInput) && !(mpInput is CareerModeSettingsTab.MPSetSalvagingDisabledInput) && !(mpInput is CareerModeSettingsTab.MPSetCrewConstructionDisabledInput) && !(mpInput is CareerModeSettingsTab.MPSetNebulasDisabledInput) && !(mpInput is MPNewShipInput) && !(mpInput is MPShipSurrenderedInput) && !(mpInput is CommsToolbox.MPRemoveHailerInput))
		{
			if (!(mpInput is MPJumpToNodeInput jump))
			{
				if (!(mpInput is MPSetDestinationMapNodeInput))
				{
					if (mpInput is MPReadyFtlJumpInput && !GameApp.IsDemo)
					{
						goto IL_017d;
					}
				}
				else if (!GameApp.IsDemo)
				{
					goto IL_017d;
				}
			}
			else if (jump.Destination != Game.CurrentMapNode && (GetMapNodeData(jump.Destination).NumFriendlyShips > 0 || GameApp.IsDeveloperMode))
			{
				goto IL_017d;
			}
			return false;
		}
		goto IL_017d;
		IL_017d:
		return true;
	}

	/// <summary>
	/// Returns whether the local player is allowed to automatically slow the game speed.
	/// </summary>
	public override bool AllowAutoSlow()
	{
		return Game.NetManager.IsHost;
	}

	/// <summary>
	/// Called deterministically when the specified player has left the game.
	/// </summary>
	public override void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
		SimMode.RedistributeOrphanedPlayerShips();
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this game mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		if (IsIronmanModeEnabled)
		{
			Game.Popping -= OnNewGameOrExitingInIronmanMode;
			Game.PushingDelayed -= OnNewGameOrExitingInIronmanMode;
		}
	}

	/// <summary>
	/// Performs a "new mission" animation for the specified mission.
	/// </summary>
	public async void DoNewMissionAnimation(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		Label newMissionLbl = new Label();
		newMissionLbl.TextProvider = Strings.KeyString("CareerMode/NewMission");
		newMissionLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		newMissionLbl.Y = 48f;
		newMissionLbl.TextRenderer.FontSize = 36;
		newMissionLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		newMissionLbl.TextRenderer.Color = Color.White;
		newMissionLbl.TextRenderer.HAlignment = HAlignment.Center;
		newMissionLbl.TextRenderer.VAlignment = VAlignment.Top;
		newMissionLbl.TextRenderer.Clip = false;
		newMissionLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(newMissionLbl);
		Label nameLbl = new Label();
		nameLbl.Text = m.Name.Text.ToUpper();
		nameLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		nameLbl.Y = 89f;
		nameLbl.TextRenderer.FontSize = 20;
		nameLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		nameLbl.TextRenderer.HAlignment = HAlignment.Center;
		nameLbl.TextRenderer.VAlignment = VAlignment.Top;
		nameLbl.TextRenderer.Clip = false;
		nameLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(nameLbl);
		App.Audio.Play(Rules.Gui.Missions.NewMissionSound, AudioGroups.Interface);
		InlineArray2<Task> buffer = default;
		buffer[0] = newMissionLbl.Animator.DoColorAnimation(Rules.Gui.Missions.NewMissionColorAnim);
		buffer[1] = nameLbl.Animator.DoColorAnimation(Rules.Gui.Missions.NewMissionNameColorAnim);
		await Task.WhenAll(buffer);
		Game.Gui.RootWidget.Children.Remove(newMissionLbl);
		Game.Gui.RootWidget.Children.Remove(nameLbl);
		ourTaskSource.SetResult();
	}

	/// <summary>
	/// Performs a "mission completed" animation for the specified mission.
	/// </summary>
	public async void DoMissionCompletedAnimation(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		using TempDictionary<Reward, object?> animInfos = TempDictionary<Reward, object>.Alloc();
		foreach (Reward r in m.Rewards)
		{
			r.OnRewardPreAnimation(Game, out object animInfo);
			animInfos.Add(r, animInfo);
		}
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		Label completedLbl = new Label();
		completedLbl.TextProvider = m.Metatype.OverrideMissionCompletedKey ?? Strings.KeyString("CareerMode/MissionCompleted");
		completedLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		completedLbl.Y = 48f;
		completedLbl.TextRenderer.FontSize = 36;
		completedLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		completedLbl.TextRenderer.Color = Color.White;
		completedLbl.TextRenderer.HAlignment = HAlignment.Center;
		completedLbl.TextRenderer.VAlignment = VAlignment.Top;
		completedLbl.TextRenderer.Clip = false;
		completedLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(completedLbl);
		Label nameLbl = new Label();
		nameLbl.Text = m.Name.Text.ToUpper();
		nameLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		nameLbl.Y = 89f;
		nameLbl.TextRenderer.FontSize = 20;
		nameLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		nameLbl.TextRenderer.HAlignment = HAlignment.Center;
		nameLbl.TextRenderer.VAlignment = VAlignment.Top;
		nameLbl.TextRenderer.Clip = false;
		nameLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(nameLbl);
		App.Audio.Play(Rules.Gui.Missions.MissionCompletedSound, AudioGroups.Interface);
		List<Task> tasks = new List<Task>
		{
			completedLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionCompletedColorAnimIn),
			nameLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionCompletedNameColorAnimIn)
		};
		List<Label> rewardLabels = new List<Label>();
		foreach (Reward reward in m.Rewards)
		{
			Reward r2 = reward;
			Label rewardLbl;
			if (r2.GetRewardText(1f, Game) != null)
			{
				if (rewardLabels.Count != 0)
				{
					await App.Clock.UntilElapsed(Rules.Gui.Missions.MissionCompletedAdditionalRewardAnimDelayIn);
				}
				else
				{
					await App.Clock.UntilElapsed(Rules.Gui.Missions.MissionCompletedFirstRewardAnimDelayIn);
				}
				r2.OnRewardAnimation(Game, animInfos[r2]);
				rewardLbl = new Label();
				rewardLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
				rewardLbl.Y = 116 + 21 * rewardLabels.Count;
				rewardLbl.TextRenderer.FontSize = 14;
				rewardLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
				rewardLbl.TextRenderer.HAlignment = HAlignment.Center;
				rewardLbl.TextRenderer.VAlignment = VAlignment.Top;
				rewardLbl.TextRenderer.Clip = false;
				rewardLbl.TextRenderer.OversizeMode = OversizeMode.None;
				rewardLbl.TextRenderer.XmlFormatting = true;
				Game.Gui.RootWidget.AddChild(rewardLbl);
				rewardLabels.Add(rewardLbl);
				tasks.Add(rewardLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionCompletedRewardColorAnimIn));
				_OnRewardAnimation();
			}
			async void _OnRewardAnimation()
			{
				Time clockStart = App.Clock.Time;
				Time clockEnd = clockStart + Rules.Gui.Missions.MissionCompletedRewardTickDuration;
				while (App.Clock.Time < clockEnd)
				{
					float t = Mathx.InverseLerp(clockStart, clockEnd, App.Clock.Time);
					rewardLbl.Text = r2.GetRewardText(t, Game);
					await Game.UntilDraw();
				}
				rewardLbl.Text = r2.GetRewardText(1f, Game);
			}
		}
		await App.Clock.UntilElapsed(Rules.Gui.Missions.MissionCompletedDelayAfterLastReward);
		tasks.Add(completedLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionCompletedColorAnimOut));
		tasks.Add(nameLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionCompletedNameColorAnimOut));
		for (int i = 0; i < rewardLabels.Count; i++)
		{
			if (i == 0)
			{
				await App.Clock.UntilElapsed(Rules.Gui.Missions.MissionCompletedFirstRewardAnimDelayOut);
			}
			else
			{
				await App.Clock.UntilElapsed(Rules.Gui.Missions.MissionCompletedAdditionalRewardAnimDelayOut);
			}
			tasks.Add(rewardLabels[i].Animator.DoColorAnimation(Rules.Gui.Missions.MissionCompletedRewardColorAnimOut));
		}
		await Task.WhenAll(tasks);
		Game.Gui.RootWidget.Children.Remove(completedLbl);
		Game.Gui.RootWidget.Children.Remove(nameLbl);
		foreach (Label lbl in rewardLabels)
		{
			Game.Gui.RootWidget.Children.Remove(lbl);
		}
		ourTaskSource.SetResult();
	}

	/// <summary>
	/// Performs a "mission failed" animation for the specified mission.
	/// </summary>
	public async void DoMissionFailedAnimation(Mission m)
	{
		if (m == null)
		{
			throw new ArgumentNullException("m");
		}
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		Label failedLbl = new Label();
		failedLbl.TextProvider = Strings.KeyString("CareerMode/MissionFailed");
		failedLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		failedLbl.Y = 48f;
		failedLbl.TextRenderer.FontSize = 36;
		failedLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		failedLbl.TextRenderer.Color = Color.White;
		failedLbl.TextRenderer.HAlignment = HAlignment.Center;
		failedLbl.TextRenderer.VAlignment = VAlignment.Top;
		failedLbl.TextRenderer.Clip = false;
		failedLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(failedLbl);
		Label nameLbl = new Label();
		nameLbl.Text = m.Name.Text.ToUpper();
		nameLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		nameLbl.Y = 89f;
		nameLbl.TextRenderer.FontSize = 20;
		nameLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		nameLbl.TextRenderer.HAlignment = HAlignment.Center;
		nameLbl.TextRenderer.VAlignment = VAlignment.Top;
		nameLbl.TextRenderer.Clip = false;
		nameLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(nameLbl);
		App.Audio.Play(Rules.Gui.Missions.MissionFailedSound, AudioGroups.Interface);
		InlineArray2<Task> buffer = default;
		buffer[0] = failedLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionFailedColorAnim);
		buffer[1] = nameLbl.Animator.DoColorAnimation(Rules.Gui.Missions.MissionFailedNameColorAnim);
		await Task.WhenAll(buffer);
		Game.Gui.RootWidget.Children.Remove(failedLbl);
		Game.Gui.RootWidget.Children.Remove(nameLbl);
		ourTaskSource.SetResult();
	}

	/// <summary>
	/// Performs a "fame level up" animation for the specified fame title.
	/// </summary>
	public async void DoFameLevelUpAnimation(FameTitleRules ftr, FameTitleRules oldFtr)
	{
		if (ftr == null)
		{
			throw new ArgumentNullException("ftr");
		}
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		Label levelUpLbl = new Label();
		levelUpLbl.TextProvider = Strings.KeyString("CareerMode/FameLevelUp");
		levelUpLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		levelUpLbl.Y = 48f;
		levelUpLbl.TextRenderer.FontSize = 36;
		levelUpLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		levelUpLbl.TextRenderer.Color = Color.White;
		levelUpLbl.TextRenderer.HAlignment = HAlignment.Center;
		levelUpLbl.TextRenderer.VAlignment = VAlignment.Top;
		levelUpLbl.TextRenderer.Clip = false;
		levelUpLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(levelUpLbl);
		Label titleLbl = new Label();
		titleLbl.Text = ftr.NameKey.Text.ToUpper();
		titleLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		titleLbl.Y = 89f;
		titleLbl.TextRenderer.FontSize = 20;
		titleLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		titleLbl.TextRenderer.HAlignment = HAlignment.Center;
		titleLbl.TextRenderer.VAlignment = VAlignment.Top;
		titleLbl.TextRenderer.Clip = false;
		titleLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(titleLbl);
		List<Task> tasks = new List<Task>
		{
			levelUpLbl.Animator.DoColorAnimation(Rules.Gui.Missions.FameLevelUpColorAnim),
			titleLbl.Animator.DoColorAnimation(Rules.Gui.Missions.FameLevelUpNameColorAnim)
		};
		App.Audio.Play(Rules.Gui.Missions.FameLevelUpSound, AudioGroups.Interface);
		int gainedCrew = GetMaxCrew(ftr.Fame, considerFreeBuild: true) - GetMaxCrew(oldFtr.Fame, considerFreeBuild: true);
		if (gainedCrew > 0)
		{
			await App.Clock.UntilElapsed(Rules.Gui.Missions.FameLevelUpCrewAnimDelayIn);
			Label crewLbl = new Label();
			crewLbl.Text = Strings.FormatText("CareerMode/FameLevelUpCrewGained", gainedCrew);
			crewLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
			crewLbl.Y = 110f;
			crewLbl.TextRenderer.FontSize = 14;
			crewLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
			crewLbl.TextRenderer.HAlignment = HAlignment.Center;
			crewLbl.TextRenderer.VAlignment = VAlignment.Top;
			crewLbl.TextRenderer.Clip = false;
			crewLbl.TextRenderer.OversizeMode = OversizeMode.None;
			Game.Gui.RootWidget.AddChild(crewLbl);
			tasks.Add(crewLbl.Animator.DoColorAnimation(Rules.Gui.Missions.FameLevelUpCrewColorAnim));
		}
		await Task.WhenAll(tasks);
		Game.Gui.RootWidget.Children.Remove(levelUpLbl);
		Game.Gui.RootWidget.Children.Remove(titleLbl);
		ourTaskSource.SetResult();
		if (ftr.IsVictory)
		{
			OneButtonDialog.Show(Strings.GetText("CareerMode/Victory"));
		}
	}

	/// <summary>
	/// Performs a "reputation level up" animation for the specified reputation title and faction.
	/// </summary>
	public async void DoReputationLevelUpAnimation(ReputationTitleRules rtr, ID<FactionRules> faction)
	{
		if (rtr == null)
		{
			throw new ArgumentNullException("rtr");
		}
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		FactionRules fr = GameApp.Rules.GetFactionRules(faction);
		Label levelUpLbl = new Label();
		levelUpLbl.TextProvider = Strings.KeyString("CareerMode/ReputationLevelUp");
		levelUpLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		levelUpLbl.Y = 48f;
		levelUpLbl.TextRenderer.FontSize = 36;
		levelUpLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		levelUpLbl.TextRenderer.Color = Color.White;
		levelUpLbl.TextRenderer.HAlignment = HAlignment.Center;
		levelUpLbl.TextRenderer.VAlignment = VAlignment.Top;
		levelUpLbl.TextRenderer.Clip = false;
		levelUpLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(levelUpLbl);
		Label titleLbl = new Label();
		titleLbl.Text = Strings.FormatText("CareerMode/ReputationLevelTitleFmt", fr.TextIconXml, fr.NameKey.Text.ToUpper(), rtr.NameKey.Text.ToUpper());
		titleLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		titleLbl.Y = 89f;
		titleLbl.TextRenderer.FontSize = 20;
		titleLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		titleLbl.TextRenderer.HAlignment = HAlignment.Center;
		titleLbl.TextRenderer.VAlignment = VAlignment.Top;
		titleLbl.TextRenderer.Clip = false;
		titleLbl.TextRenderer.OversizeMode = OversizeMode.None;
		titleLbl.TextRenderer.XmlFormatting = true;
		Game.Gui.RootWidget.AddChild(titleLbl);
		App.Audio.Play(Rules.Gui.Missions.ReputationLevelUpSound, AudioGroups.Interface);
		InlineArray2<Task> buffer = default;
		buffer[0] = levelUpLbl.Animator.DoColorAnimation(Rules.Gui.Missions.ReputationLevelUpColorAnim);
		buffer[1] = titleLbl.Animator.DoColorAnimation(Rules.Gui.Missions.ReputationLevelUpNameColorAnim);
		await Task.WhenAll(buffer);
		Game.Gui.RootWidget.Children.Remove(levelUpLbl);
		Game.Gui.RootWidget.Children.Remove(titleLbl);
		ourTaskSource.SetResult();
	}

	/// <summary>
	/// Performs a "reputation level down" animation for the specified reputation title and faction.
	/// </summary>
	public async void DoReputationLevelDownAnimation(ReputationTitleRules rtr, ID<FactionRules> faction)
	{
		if (rtr == null)
		{
			throw new ArgumentNullException("rtr");
		}
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		FactionRules fr = GameApp.Rules.GetFactionRules(faction);
		Label levelUpLbl = new Label();
		levelUpLbl.TextProvider = Strings.KeyString("CareerMode/ReputationLevelDown");
		levelUpLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		levelUpLbl.Y = 48f;
		levelUpLbl.TextRenderer.FontSize = 36;
		levelUpLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		levelUpLbl.TextRenderer.Color = Color.White;
		levelUpLbl.TextRenderer.HAlignment = HAlignment.Center;
		levelUpLbl.TextRenderer.VAlignment = VAlignment.Top;
		levelUpLbl.TextRenderer.Clip = false;
		levelUpLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(levelUpLbl);
		Label titleLbl = new Label();
		titleLbl.Text = Strings.FormatText("CareerMode/ReputationLevelTitleFmt", fr.TextIconXml, fr.NameKey.Text.ToUpper(), rtr.NameKey.Text.ToUpper());
		titleLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		titleLbl.Y = 89f;
		titleLbl.TextRenderer.FontSize = 20;
		titleLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		titleLbl.TextRenderer.HAlignment = HAlignment.Center;
		titleLbl.TextRenderer.VAlignment = VAlignment.Top;
		titleLbl.TextRenderer.Clip = false;
		titleLbl.TextRenderer.OversizeMode = OversizeMode.None;
		titleLbl.TextRenderer.XmlFormatting = true;
		Game.Gui.RootWidget.AddChild(titleLbl);
		App.Audio.Play(Rules.Gui.Missions.ReputationLevelDownSound, AudioGroups.Interface);
		InlineArray2<Task> buffer = default;
		buffer[0] = levelUpLbl.Animator.DoColorAnimation(Rules.Gui.Missions.ReputationLevelDownColorAnim);
		buffer[1] = titleLbl.Animator.DoColorAnimation(Rules.Gui.Missions.ReputationLevelDownNameColorAnim);
		await Task.WhenAll(buffer);
		Game.Gui.RootWidget.Children.Remove(levelUpLbl);
		Game.Gui.RootWidget.Children.Remove(titleLbl);
		ourTaskSource.SetResult();
	}

	/// <summary>
	/// Performs a "truce broken" animation
	/// </summary>
	public async void DoTruceBrokenAnimation(int fameLost)
	{
		PlayerFameLabel.DisplayDelta += fameLost;
		Task pending = _pendingMissionAnim;
		TaskCompletionSource ourTaskSource = new TaskCompletionSource();
		_pendingMissionAnim = ourTaskSource.Task;
		await pending;
		Label titleLabel = new Label();
		titleLabel.TextProvider = Strings.KeyString("CareerMode/TruceBroken");
		titleLabel.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		titleLabel.Y = 48f;
		titleLabel.TextRenderer.FontSize = 36;
		titleLabel.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		titleLabel.TextRenderer.Color = Color.White;
		titleLabel.TextRenderer.HAlignment = HAlignment.Center;
		titleLabel.TextRenderer.VAlignment = VAlignment.Top;
		titleLabel.TextRenderer.Clip = false;
		titleLabel.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(titleLabel);
		Label infoLabel = new Label();
		infoLabel.TextProvider = Strings.KeyString("CareerMode/TruceBrokenResults");
		infoLabel.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		infoLabel.Y = 89f;
		infoLabel.TextRenderer.FontSize = 20;
		infoLabel.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		infoLabel.TextRenderer.HAlignment = HAlignment.Center;
		infoLabel.TextRenderer.VAlignment = VAlignment.Top;
		infoLabel.TextRenderer.Clip = false;
		infoLabel.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(infoLabel);
		App.Audio.Play(Rules.Gui.Comms.TruceBrokenSound, AudioGroups.Interface);
		List<Task> tasks = new List<Task>
		{
			titleLabel.Animator.DoColorAnimation(Rules.Gui.Comms.TruceBrokenTitleColorAnim),
			infoLabel.Animator.DoColorAnimation(Rules.Gui.Comms.TruceBrokenInfoColorAnim)
		};
		await App.Clock.UntilElapsed(Rules.Gui.Comms.TruceBrokenDelayBeforeFameDuration);
		PlayerFameLabel.DisplayDelta -= fameLost;
		Label rewardLbl = new Label();
		rewardLbl.PercentileRect = new Rect(50f, 0f, 0f, 0f);
		rewardLbl.Y = 116f;
		rewardLbl.TextRenderer.FontSize = 14;
		rewardLbl.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		rewardLbl.TextRenderer.HAlignment = HAlignment.Center;
		rewardLbl.TextRenderer.VAlignment = VAlignment.Top;
		rewardLbl.TextRenderer.Clip = false;
		rewardLbl.TextRenderer.OversizeMode = OversizeMode.None;
		rewardLbl.TextRenderer.XmlFormatting = true;
		Game.Gui.RootWidget.AddChild(rewardLbl);
		tasks.Add(rewardLbl.Animator.DoColorAnimation(Rules.Gui.Comms.TruceBrokenFameAnimIn));
		Time clockStart = App.Clock.Time;
		Time clockEnd = clockStart + Rules.Gui.Comms.TruceBrokenFameTickDuration;
		while (App.Clock.Time < clockEnd)
		{
			float t = Mathx.InverseLerp(clockStart, clockEnd, App.Clock.Time);
			int remainingFame = Mathx.Lerp(0, -fameLost, t);
			rewardLbl.Text = WidgetRules.Instance.InsufficientFameTextColor.FormatWithXml($"<img name='fame' colored='true'/> {remainingFame:n0}");
			await Game.UntilDraw();
		}
		rewardLbl.Text = WidgetRules.Instance.InsufficientFameTextColor.FormatWithXml($"<img name='fame' colored='true'/> {-fameLost:n0}");
		await App.Clock.UntilElapsed(Rules.Gui.Comms.TruceBrokenHoldAnimDelayOut);
		tasks.Add(rewardLbl.Animator.DoColorAnimation(Rules.Gui.Comms.TruceBrokenFameAnimOut));
		await Task.WhenAll(tasks);
		Game.Gui.RootWidget.Children.Remove(titleLabel);
		Game.Gui.RootWidget.Children.Remove(infoLabel);
		Game.Gui.RootWidget.Children.Remove(rewardLbl);
		ourTaskSource.SetResult();
	}

	/// <summary>
	/// Returns the player's current fame title.
	/// </summary>
	public FameTitleRules GetCurrentFameTitle()
	{
		FameTitleRules[] titles = Rules.FameTitles;
		FameTitleRules ret = titles[0];
		for (int i = 1; i < titles.Length && PlayerFame >= titles[i].Fame; i++)
		{
			ret = titles[i];
		}
		return ret;
	}

	/// <summary>
	/// Returns the amount of fame that the player needs to have the specified total amount of crew, or null if that amount of crew can never be hired.
	/// </summary>
	public int? GetFamePrereq(int totalCrew, bool considerFreeBuild = true)
	{
		if (totalCrew > CrewScarcity.CrewFamePrereqCountRange.Max)
		{
			return null;
		}
		if (considerFreeBuild && SimMode.AllowFreeBuild)
		{
			return 0;
		}
		return GetFameTitleFromCrew(totalCrew, considerFreeBuild).Fame;
	}

	/// <summary>
	/// Returns the amount of fame that the player needs to have the specified total amount of crew, or null if that amount of crew can never be hired.
	/// </summary>
	public int? GetNextFamePrereq(int totalCrew, bool considerFreeBuild = true)
	{
		if (totalCrew > CrewScarcity.CrewFamePrereqCountRange.Max)
		{
			return null;
		}
		if (considerFreeBuild && SimMode.AllowFreeBuild)
		{
			return 0;
		}
		FameTitleRules fameTitleFromCrew = GetFameTitleFromCrew(totalCrew, considerFreeBuild);
		int index = Rules.FameTitles.IndexOf(fameTitleFromCrew, null);
		if (index == Rules.FameTitles.Length - 1)
		{
			return fameTitleFromCrew.Fame;
		}
		return Rules.FameTitles[index + 1].Fame;
	}

	/// <summary>
	/// Returns the player's current fame title.
	/// </summary>
	public FameTitleRules GetFameTitleFromCrew(int totalCrew, bool considerFreeBuild = true)
	{
		float t = Mathx.InverseLerp(CrewScarcity.CrewFamePrereqCountRange.Min, CrewScarcity.CrewFamePrereqCountRange.Max, totalCrew);
		int fame = (int)Mathx.Ceiling(Mathx.Lerp((float)CrewScarcity.CrewFamePrereqFameRange.Min, (float)CrewScarcity.CrewFamePrereqFameRange.Max, t));
		int famePrereq = (int)(Mathx.Round((float)fame / (float)CrewScarcity.CrewFamePrereqFameRoundToMultiple) * (float)CrewScarcity.CrewFamePrereqFameRoundToMultiple);
		return Rules.FameTitles.First((FameTitleRules fameTitleRules) => fameTitleRules.Fame >= famePrereq);
	}

	/// <summary>
	/// Returns the maximum amount of crew that the player can hire given the specified amount of fame.
	/// </summary>
	public int GetMaxCrew(int playerFame, bool considerFreeBuild)
	{
		Range<int> crewRange = CrewScarcity.CrewFamePrereqCountRange;
		if (considerFreeBuild && SimMode.AllowFreeBuild)
		{
			return CrewScarcity.CrewFamePrereqCountRange.Max;
		}
		while (crewRange.IsRanged)
		{
			int testCount = (crewRange.Min + crewRange.Max + 1) / 2;
			if (playerFame >= GetFamePrereq(testCount, considerFreeBuild))
			{
				crewRange.Min = testCount;
			}
			else
			{
				crewRange.Max = testCount - 1;
			}
		}
		return crewRange.Min;
	}

	/// <summary>
	/// Returns the maximum amount of crew that the player can hire given their current fame.
	/// </summary>
	public int GetCurrentMaxCrew()
	{
		return GetMaxCrew(PlayerFame, considerFreeBuild: true);
	}

	/// <summary>
	/// Returns the total number of crew belonging to the specified player.
	/// </summary>
	public int GetTotalPlayerCrew(int playerIndex)
	{
		int total = Sim.Crew.CountCrewForPlayer(playerIndex);
		foreach (MapNode node in Game.Map.Nodes)
		{
			if (node != Game.CurrentMapNode)
			{
				MapNodeData data = GetMapNodeData(node);
				total += data.HumanPlayerCrew.GetCount(playerIndex);
			}
		}
		return total;
	}

	/// <summary>
	/// Returns the player's reputation with the specified faction.
	/// </summary>
	public int GetFactionReputation(ID<FactionRules> faction)
	{
		return _factionReputations.GetCount(faction);
	}

	/// <summary>
	/// Sets the player's reputation with the specified faction.
	/// </summary>
	public void SetFactionReputation(ID<FactionRules> faction, int reputation)
	{
		int old = _factionReputations.GetCount(faction);
		if (old == reputation)
		{
			return;
		}
		ReputationTitleRules oldTitle = GetCurrentReputationTitle(faction);
		_factionReputations.SetCount(faction, reputation);
		Game.EventHub.OnFactionReputationChanged(faction, old, reputation);
		ReputationTitleRules newTitle = GetCurrentReputationTitle(faction);
		if (oldTitle != newTitle)
		{
			if (reputation > old)
			{
				DoReputationLevelUpAnimation(newTitle, faction);
			}
			else
			{
				DoReputationLevelDownAnimation(newTitle, faction);
			}
		}
	}

	/// <summary>
	/// Adds the specified amount to the player's current reputation with the specified faction.
	/// </summary>
	public int AddFactionReputation(ID<FactionRules> faction, int amount)
	{
		amount += _factionReputations.GetCount(faction);
		SetFactionReputation(faction, amount);
		return amount;
	}

	/// <summary>
	/// Accumulates an amount of value damage towards reputation loss with the specified faction.
	/// </summary>
	public void AccumulateReputationLoss(int valueDamage, ID<FactionRules> faction, bool isCivilian)
	{
		float factor = (isCivilian ? Rules.ReputationLossPerValueDamageCivilian : Rules.ReputationLossPerValueDamageMilitary);
		float repLoss = (float)valueDamage * factor;
		_accumulatedReputationLoss.TryGetValue(faction, out var accumulatedRepLoss);
		accumulatedRepLoss += repLoss * EconDifficulty.ReputationRewardFactor;
		int actualRepLoss = (int)Mathx.Ceiling(accumulatedRepLoss);
		AddFactionReputation(faction, -actualRepLoss);
		accumulatedRepLoss -= (float)actualRepLoss;
		_accumulatedReputationLoss[faction] = accumulatedRepLoss;
	}

	/// <summary>
	/// Returns the player's current reputation title with the specified faction.
	/// </summary>
	public ReputationTitleRules GetCurrentReputationTitle(ID<FactionRules> faction)
	{
		int rep = GetFactionReputation(faction);
		ReputationTitleRules[] titles = Rules.ReputationTitles;
		ReputationTitleRules ret = titles[0];
		for (int i = 1; i < titles.Length && rep >= titles[i].Reputation; i++)
		{
			ret = titles[i];
		}
		return ret;
	}

	/// <summary>
	/// Returns a SettingsTab object that can be used to configure the in-progress game instance,
	/// or null if no configuration is available.
	/// </summary>
	public override SettingsTab GetCurrentGameSettingsTab()
	{
		return new CareerModeSettingsTab(this);
	}

	/// <summary>
	/// Sets the combat difficulty level.
	/// </summary>
	public void SetCombatDifficulty(ID<CombatDifficultyRules> id, bool confirmed)
	{
		if (confirmed)
		{
			CombatDifficulty = Rules.CombatDifficultyLevels.First((CombatDifficultyRules cdr) => cdr.ID == id);
			CombatDifficultyID = new MPValue<ID<CombatDifficultyRules>>(id);
		}
		else
		{
			CombatDifficultyID = new MPValue<ID<CombatDifficultyRules>>(id, CombatDifficultyID.Confirmed);
		}
	}

	/// <summary>
	/// Sets the economic difficulty level.
	/// </summary>
	public void SetEconDifficulty(ID<EconDifficultyRules> id, bool confirmed)
	{
		if (confirmed)
		{
			EconDifficultyRules old = EconDifficulty;
			EconDifficulty = Rules.EconDifficultyLevels.First((EconDifficultyRules edr) => edr.ID == id);
			EconDifficultyID = new MPValue<ID<EconDifficultyRules>>(id);
			if (old == EconDifficulty || Sim == null)
			{
				return;
			}
			{
				foreach (Ship ship in Sim.Ships.HumanPlayerShips)
				{
					ship.BlueprintParts.FlagAllForValidityUpdate();
				}
				return;
			}
		}
		EconDifficultyID = new MPValue<ID<EconDifficultyRules>>(id, EconDifficultyID.Confirmed);
	}

	/// <summary>
	/// Sets the crew scarcity level.
	/// </summary>
	public void SetCrewScarcity(ID<CrewScarcityRules> id, bool confirmed)
	{
		if (confirmed)
		{
			CrewScarcity = Rules.CrewScarcityLevels.First((CrewScarcityRules csr) => csr.ID == id);
			CrewScarcityID = new MPValue<ID<CrewScarcityRules>>(id);
		}
		else
		{
			CrewScarcityID = new MPValue<ID<CrewScarcityRules>>(id, CrewScarcityID.Confirmed);
		}
	}

	/// <summary>
	/// Returns whether the specified index belongs to a human player.
	/// </summary>
	public override bool IsHumanPlayerIndex(int playerIndex)
	{
		if (playerIndex >= 0)
		{
			return playerIndex < Rules.MaxPlayers;
		}
		return false;
	}

	/// <summary>
	/// Writes the current state of this GameModeManager to the specified GenericSerialWriter.
	/// </summary>
	protected override void WriteTo(GenericSerialWriter writer)
	{
		base.WriteTo(writer);
		writer.WriteToPath("CombatDifficulty", CombatDifficulty.ID);
		writer.WriteToPath("EconDifficulty", EconDifficulty.ID);
		writer.WriteToPath("CrewScarcity", CrewScarcity.ID);
		Missions.WriteTo(writer.GetWriterForPath("Missions"));
		Techs.WriteTo(writer.GetWriterForPath("Techs"));
	}

	/// <summary>
	/// Creates the missions for the player to go visit all of the map nodes.
	/// </summary>
	private void CreateVisitNodeMissions(MapRoot map, MapNode initNode, Rand rand)
	{
		foreach (MapNode node in map.Nodes)
		{
			if (node == initNode)
			{
				continue;
			}
			Mission m = new Mission(Game, Rules.SystemVisitMissions.Metatype);
			List<Objective> objectives = new List<Objective>();
			objectives.Add(new GotoNodeObjective(node));
			objectives.Add(new ReceiveRewardsObjective(node.UniqueID));
			m.AddObjective(new SequentialObjective(objectives));
			SpawnedObjectCollection fakeSpawnedObjects = new SpawnedObjectCollection();
			Range<int>? tierRange = GetMapNodeData(node).TierRange;
			foreach (RewardSpawner rs in Rules.SystemVisitMissions.Rewards)
			{
				Reward r = rs.CreateReward(m, rand, fakeSpawnedObjects, Vector2.Zero, tierRange, null);
				if (r != null)
				{
					m.AddReward(r);
				}
			}
			if (tierRange.HasValue)
			{
				Range<int> tr = tierRange.GetValueOrDefault();
				m.FamePrereq = Rules.SystemVisitMissions.FamePrereqPerLowTier[tr.Min];
				if (GameApp.IsDemo)
				{
					m.FamePrereq = Mathx.Min(m.FamePrereq, 140);
				}
			}
			m.AvailableInMapNodes = new List<ObjectID>(node.Connections.Select((MapNode n) => n.UniqueID));
			GameGlobalAvailableMissions.AddMission(m);
		}
	}

	/// <summary>
	/// Returns the initial player index to use for the specified player.
	/// </summary>
	protected override int GetInitHumanPlayerIndex(MPPlayerInit? playerInit, int rawIndex)
	{
		return playerInit?.Team ?? 0;
	}

	/// <summary>
	/// Loads and returns a ship to spawn for the specified player.
	/// </summary>
	protected Ship LoadSpawnShip(int playerIndex, MPShipInit shipInit)
	{
		if (shipInit == null)
		{
			throw new ArgumentNullException("shipInit");
		}
		using MemoryStream ms = new MemoryStream(shipInit.ShipData);
		try
		{
			return Ship.Load(ms, shipInit.ShipName, playerIndex, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, initializeToMax: false, builtByPlayer: true, Sim.Rand.UInt64());
		}
		catch
		{
			ErrorReporter.AttachFilesOnCrash.Add((shipInit.ShipData, shipInit.ShipName + ".ship"));
			throw;
		}
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		base.CreateModeSpecificGui();
		ImageButton missionLogBtn = new ImageButton(Rules.Gui.Missions.LogIcon);
		missionLogBtn.CopySettingsFrom(WidgetRules.Instance.FlatButton);
		missionLogBtn.Size = new Vector2(40f, 40f);
		missionLogBtn.ToolTips.TextProvider = Strings.KeyString("CareerMode/MissionLogTip");
		missionLogBtn.Hotkey = Inputs.Game.MissionLog;
		Game.Gui.MenuBar.AddChild(missionLogBtn);
		missionLogBtn.Clicked += OnMissionLogClicked;
		CreateNewShipButton(GameApp.Rules.Ships.Where((ShipRules r) => Rules.AllowedShipClasses.Contains(r.ID)));
		_commsBtn = new ToggledImageButton(Rules.Gui.Comms.ToolIcon, ShipGui.SHIP_UI_MODE_BUTTON);
		_commsBtn.ToolTips.TextProvider = Strings.KeyString("CareerMode/CommsTip");
		_commsBtn.InputStateController.Hotkey = Inputs.Comms.OpenClose;
		CommsToolbox = new CommsToolbox(Game);
		Game.Gui.ShipGui.AddToolbox(Game.Gui, _commsBtn, CommsToolbox);
		_missionsHud = new MissionsHud(Game, Missions);
		if (_playerBoard != null)
		{
			Game.Gui.TopLeftHudBox.Children.InsertAbove(_playerBoard, _missionsHud);
		}
		else
		{
			Game.Gui.TopLeftHudBox.Children.InsertAbove(Game.Gui.CodexHudGui, _missionsHud);
		}
		PlayerFameLabel = new PlayerFameLabel(this);
		PlayerFameLabel.TextRenderer.Font = WidgetRules.Instance.ShadowGlowFont;
		PlayerFameLabel.TextRenderer.Color = WidgetRules.Instance.FameTextColor;
		PlayerFameLabel.TextRenderer.OversizeMode = OversizeMode.None;
		PlayerFameLabel.TextRenderer.HAlignment = HAlignment.Right;
		PlayerFameLabel.TextRenderer.VAlignment = VAlignment.Top;
		PlayerFameLabel.TextRenderer.InternalLineAlignment = VAlignment.Center;
		PlayerFameLabel.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		PlayerFameLabel.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		Game.Gui.CurrenciesBox.AddChild(PlayerFameLabel);
		Game.Gui.CurrenciesBox.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopRightVertical;
		Game.Gui.CurrenciesBox.Children.WidgetPadding = new Vector2(0f);
		Game.Gui.PlayerResourcesDisplay.Y += 26f;
		Game.Gui.RootWidget.AddChild(new WantedLabel(this));
		ImageListItem customMarkerBtn = new ImageListItem(Rules.CustomMarkerIcon, WidgetRules.Instance.ToolButton);
		customMarkerBtn.ToolTips.TextProvider = Strings.KeyString("CareerMode/CustomMarkerTip");
		customMarkerBtn.ToolTipDisplay = Game.Gui.ToolTipAbove;
		customMarkerBtn.Hotkey = Inputs.Game.CustomMarker;
		customMarkerBtn.AnchorRect = AnchorPresets.BottomRight;
		customMarkerBtn.Size = new Vector2(24f, 24f);
		customMarkerBtn.X = -10f - customMarkerBtn.Size.X;
		customMarkerBtn.Y = Game.Gui.Minimap.Top - 5f - customMarkerBtn.Size.Y;
		customMarkerBtn.SelectionController.SelectionManager = Game.Gui.StateSelectionManager;
		customMarkerBtn.SelectionController.DeselectWhenDeactivated = true;
		customMarkerBtn.SelectionController.EnableDeselect = true;
		customMarkerBtn.Components.Add(WidgetFader.ShowWhenMapHidden(Game, controlActiveState: false, controlOpacity: true, new Vector2(0f, 200f)));
		Game.Gui.RootWidget.Children.InsertBelow(Game.Gui.Minimap, customMarkerBtn);
		PlaceCustomMarkerState customMarkerState = new PlaceCustomMarkerState(Game);
		Game.Gui.SelectionStates.Add(customMarkerBtn, customMarkerState);
		List<MPPlayerInit> players = Init.MPPlayers;
		if (players != null && players.Count > 1)
		{
			MenuCategory shipMenu = Game.Gui.ShipGui.ShipsCard.Menu;
			MenuCategory transferShipMenu = shipMenu.AddSubCategory(Strings.KeyString("CareerMode/TransferShipControl"));
			shipMenu.MenuBox.Children.MoveChild(transferShipMenu, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.TransferCrewOrResourcesButton) + 1);
			foreach (MPPlayerInit player in players)
			{
				if (player.PlayerID == Game.NetManager.LocalPlayerID)
				{
					continue;
				}
				MenuItem item = transferShipMenu.AddItem(player.Name, null, async delegate
				{
					bool flag = Inputs.General.SuppressConfirmation;
					bool flag2 = flag;
					if (!flag2)
					{
						flag2 = await TwoButtonDialog.Show(Strings.FormatText("CareerMode/TransferShipControlConfirmFmt", player.Name)) == TwoButtonDialog.DialogResponse.Option1;
					}
					if (flag2)
					{
						foreach (Ship ship in Sim.PlayerInput.SelectedCommandableShips)
						{
							Game.NetManager.EnqueueInput(new MPTransferShipControlInput(ship, player.PlayerID));
						}
					}
				});
				if (!Game.TryGetPlayerState(player.PlayerID, out PlayerState _, deterministic: false))
				{
					item.SelfInputActive = false;
				}
			}
			Game.Gui.PlayerMoneyLabel.InputBlockMode = InputBlockMode.Always;
			Game.Gui.PlayerMoneyLabel.ConfigureAltClick(Inputs.General.UIAltClick, delegate
			{
				ContextMenu contextMenu = new ContextMenu();
				MenuSubCategory menuSubCategory = contextMenu.AddSubCategory(Strings.GetText("CareerMode/TransferMoney"));
				foreach (MPPlayerInit player2 in players)
				{
					if (!(player2.PlayerID == Game.NetManager.LocalPlayerID))
					{
						MenuItem menuItem = menuSubCategory.AddItem(player2.Name, null, async delegate
						{
							string text = Strings.FormatText("CareerMode/TransferMoneyFmt", player2.Name);
							TwoButtonTextEntryDialog dialog = new TwoButtonTextEntryDialog(text, 0.ToString(), null, null, _Validate);
							dialog.TextEditField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
							await App.Director.PushState(dialog);
							if (dialog.Text != null && _ValidateAndGet(dialog.Text, out var toSend))
							{
								Game.NetManager.EnqueueInput(new MPTransferMoneyInput(toSend, player2.PlayerID));
							}
						});
						if (!Game.TryGetPlayerState(player2.PlayerID, out PlayerState _, deterministic: false))
						{
							menuItem.SelfInputActive = false;
						}
					}
				}
				contextMenu.ShowNearCursor(Game.Gui);
			}, WidgetRules.Instance.RightClickCursor);
		}
		Game.Gui.ShipGui.UpdatingToolboxButtons += UpdateToolboxButtons;
		Game.Gui.BeforeFrameInput += delegate
		{
			customMarkerBtn.SelfActive = Game.Gui.Minimap.SelfActive;
		};
		bool _Validate(string str)
		{
			int amount;
			return _ValidateAndGet(str, out amount);
		}
		bool _ValidateAndGet(string str, out int amount)
		{
			if (int.TryParse(str, out amount) && amount > 0)
			{
				return amount <= Game.LocalPlayerMoney;
			}
			return false;
		}
	}

	/// <summary>
	/// Called when the player clicks to view the mission log.
	/// </summary>
	private void OnMissionLogClicked(object? sender, EventArgs e)
	{
		if (_missionLog == null)
		{
			_missionLog = new CareerLogWindow(Game);
			Game.Gui.FloatingWindows.AddChild(_missionLog);
		}
		else if (_missionLog.SelfActive)
		{
			_missionLog.SelfActive = false;
		}
		else
		{
			_missionLog.SelfActive = true;
			Game.Gui.FloatingWindows.Children.RaiseToFront(_missionLog);
		}
	}

	/// <summary>
	/// Called when game is exiting in Ironman Mode
	/// </summary>
	private void OnNewGameOrExitingInIronmanMode(object? sender, EventArgs e)
	{
		if (!Game.IsGameSavingBlocked && Game.Mode.AllowSaveGame && Game.NetManager.IsHost && !Game.HasSavedOnExiting)
		{
			Game.SaveAs(IronmanSavePath);
		}
	}

	/// <summary>
	/// Called every frame to update the state of the custom toolbox buttons.
	/// </summary>
	private void UpdateToolboxButtons(bool showShipButtons)
	{
		_commsBtn.SelfActive = showShipButtons;
		_commsBtn.SelfInputActive = Sim.PlayerInput.SelectedShips.Any((Ship s) => s.Commands.CanExecuteCrewCommandsFromLocalPlayer) || SimMode.ShipsHailingPlayer.ContainsKey(Game.LocalPlayerIndex);
		if (showShipButtons && !CommsToolbox.SelfActive && SimMode.ShipsHailingPlayer.ContainsKey(Game.LocalPlayerIndex))
		{
			Color blinkColor = Color.Lerp(in Color.White, new Color(2f, 2f, 2f, 2f), Mathx.Blink(App.Clock.Time, 0.5f, 0.5f));
			_commsBtn.RenderSettings.ColorScale = blinkColor;
		}
		else
		{
			_commsBtn.RenderSettings.ColorScale = Color.White;
		}
	}

	/// <summary>
	/// Returns the BackgroundKey to use for the SimRoot background of the specified MapNode.
	/// </summary>
	protected override BackgroundKey GetNewSimBackgroundKey(MapNode mapNode, Rand rand)
	{
		MapNodeData data = GetMapNodeData(mapNode);
		ID<BackgroundStyleRules>[] styles = data.SectorType.BackgroundStyles;
		ID<BackgroundStyleRules> style = ((styles != null) ? rand.SelectElement(styles) : rand.SelectElement(GameApp.Rules.Game.Backgrounds.DefaultInGameStyles).ID);
		return new BackgroundKey(style, rand.UInt64());
	}
}
