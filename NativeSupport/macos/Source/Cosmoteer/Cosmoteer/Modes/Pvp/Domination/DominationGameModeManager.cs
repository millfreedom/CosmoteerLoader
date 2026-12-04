using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Gui.ToolTips;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Pvp.Domination;

/// <summary>
/// The base class for PvP domination-style game modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DominationMode")]
internal class DominationGameModeManager : PvpGameModeManager
{
	/// <summary>
	/// Can be sent by a player to set a ship in their fleet.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetShip_Domination")]
	private class MPSetShipInput : MPInput
	{
		[Serialize]
		public int ShipIndex;

		[Serialize]
		public byte[] ShipData;

		[Serialize]
		public string ShipName;

		[Serialize]
		public byte[] IconData;

		public MPSetShipInput(int shipIndex, byte[] shipData, string shipName, byte[] iconData)
		{
			ShipIndex = shipIndex;
			ShipData = shipData;
			ShipName = shipName;
			IconData = iconData;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			DominationGameModeManager gameMode = (DominationGameModeManager)game.Mode;
			MPPlayerInit playerInit = gameMode.Init.MPPlayers[playerIndex];
			int firstOpenIndex = playerInit.Ships.Count;
			int index = Mathx.Min(ShipIndex, firstOpenIndex);
			if (index < 5)
			{
				int cost;
				using (MemoryStream ms = new MemoryStream(ShipData))
				{
					Ship.LoadMetrics(ms, out ShipRules _, out int _, out cost, out int _, out int _, out string _, out string _);
				}
				if (index < playerInit.Ships.Count)
				{
					playerInit.Ships[index] = new MPShipInit(ShipData, IconData, ShipName, cost);
				}
				else
				{
					playerInit.Ships.Add(new MPShipInit(ShipData, IconData, ShipName, cost));
				}
				gameMode.SimMode.RefreshCachedShip(playerIndex, index);
				if (playerIndex == game.LocalPlayerIndex)
				{
					gameMode.RefreshShipButtons();
				}
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to remove a ship from their fleet.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "RemoveShip_Domination")]
	private class MPRemoveShipInput : MPInput
	{
		[Serialize]
		public int ShipIndex;

		public MPRemoveShipInput(int shipIndex)
		{
			ShipIndex = shipIndex;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			DominationGameModeManager gameMode = (DominationGameModeManager)game.Mode;
			MPPlayerInit playerInit = gameMode.Init.MPPlayers[playerIndex];
			if (ShipIndex >= 0 && ShipIndex < playerInit.Ships.Count)
			{
				playerInit.Ships.RemoveAt(ShipIndex);
				gameMode.SimMode.OnShipRemoved(playerIndex, ShipIndex);
				if (playerIndex == game.LocalPlayerIndex)
				{
					gameMode.RefreshShipButtons();
				}
			}
		}
	}

	/// <summary>
	/// Can be sent by a player to buy a new ship for their fleet.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "BuyShip_Domination")]
	private class MPBuyShipInput : MPInput
	{
		[Serialize]
		public int ShipIndex;

		public MPBuyShipInput(int shipIndex)
		{
			ShipIndex = shipIndex;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			DominationGameModeManager gameMode = (DominationGameModeManager)game.Mode;
			MPPlayerInit playerInit = gameMode.Init.MPPlayers[playerIndex];
			if (ShipIndex < 0 || ShipIndex >= playerInit.Ships.Count)
			{
				return;
			}
			MPShipInit shipInit = playerInit.Ships[ShipIndex];
			PlayerState playerState = game.GetPlayerState(playerIndex, deterministic: true);
			if (shipInit.ShipCost > gameMode.GetSpendableMoney(playerIndex) || shipInit.ShipCost < gameMode.Init.MinShipValue)
			{
				return;
			}
			gameMode.SimMode.SpawnNewShip(playerIndex, ShipIndex, setControlGroup: false);
			if (gameMode.Init.ShareTeamFunds)
			{
				foreach (int player in gameMode.Players)
				{
					PlayerState ps = game.GetPlayerState(player, deterministic: true);
					if (ps.Team == playerState.Team && !gameMode.IsPlayerDefeated(player))
					{
						ps.AddMoney(-shipInit.ShipCost);
					}
				}
				return;
			}
			playerState.AddMoney(-shipInit.ShipCost);
		}
	}

	/// <summary>
	/// Restocks the resources of a ship when it is within the player's home spawn area at the cost of credits.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "RestockResources_Domination")]
	public class MPRestockResourcesInput : MPInput
	{
		[Serialize]
		public Ship? Ship { get; private set; }

		/// <summary>
		/// Creates a new MPRestockResourcesInput that restocks the specified ship's resources.
		/// </summary>
		public MPRestockResourcesInput(Ship ship)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			Ship = ship;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Ship == null || !Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) || !Ship.IsConstructionLegal || game.Sim.Mode.GetConstructionMode(Ship) != ConstructionMode.InstantCredits)
			{
				return;
			}
			int? restockCost = GetRestockCost(Ship, MPValueType.Confirmed);
			if (!restockCost.HasValue)
			{
				return;
			}
			int cost = restockCost.GetValueOrDefault();
			DominationGameModeManager gameMode = (DominationGameModeManager)game.Mode;
			if (cost > gameMode.GetSpendableMoney(playerIndex))
			{
				return;
			}
			using TempDictionary<ID<ResourceRules>, int> resourceCounts = TempDictionary<ID<ResourceRules>, int>.Alloc();
			GetRestockableResources(Ship, resourceCounts, MPValueType.Confirmed);
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules rr in resources)
			{
				int count = resourceCounts.GetCount(rr.ID);
				if (count > 0)
				{
					int added = Ship.Resources.AddResources(rr.ID, count, ignoreAllowManualReceiveToggles: true, excludeConstructionSinks: true);
				}
			}
			game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-cost);
		}

		/// <summary>
		/// Returns the cost to restock the specified ship's resources, or null if it doesn't need restocking.
		/// </summary>
		public static int? GetRestockCost(Ship ship, MPValueType valueType)
		{
			using TempDictionary<ID<ResourceRules>, int> resourceCounts = TempDictionary<ID<ResourceRules>, int>.Alloc();
			GetRestockableResources(ship, resourceCounts, valueType);
			if (resourceCounts.Count > 0)
			{
				int totalCost = 0;
				foreach (var (type, amount) in resourceCounts)
				{
					totalCost += type.GetResourceRules().BuyPrice * amount;
				}
				return totalCost;
			}
			return null;
		}

		/// <summary>
		/// Returns the total cost to restock all of the specified ships' resources, or null if none of them need restocking.
		/// </summary>
		public static int? GetRestockCost(IEnumerable<Ship> ships, MPValueType valueType)
		{
			if (ships == null)
			{
				throw new ArgumentNullException("ships");
			}
			int? totalCost = null;
			foreach (Ship ship in ships)
			{
				int? restockCost = GetRestockCost(ship, valueType);
				if (restockCost.HasValue)
				{
					int cost = restockCost.GetValueOrDefault();
					if (totalCost.HasValue)
					{
						int tc = totalCost.GetValueOrDefault();
						totalCost = tc + cost;
					}
					else
					{
						totalCost = cost;
					}
				}
			}
			return totalCost;
		}

		/// <summary>
		/// Fills the specified dictionary with the resources that can be restocked for the specified ship.
		/// </summary>
		public static void GetRestockableResources(Ship ship, Dictionary<ID<ResourceRules>, int> resourceCounts, MPValueType valueType)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			ResourceRules[] resources = GameApp.Rules.Resources;
			foreach (ResourceRules rr in resources)
			{
				if (rr.IsStackable)
				{
					int remainingCapacity = Mathx.Max(ship.Resources.GetRemainingCapacity(rr.ID, includeUntypedStorages: false, includeStored: true, includeCarried: true, includeOffShipCarried: false, includeAnticipatedDeliveries: false, includeAnticipatedPickups: false, applyResourceLimit: false, null, valueType), 0);
					resourceCounts.SetCount(rr.ID, remainingCapacity);
				}
			}
		}
	}

	/// <summary>
	/// Restocks the crew of a ship when it is within the player's home spawn area at the cost of credits.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "RestockCrew_Domination")]
	public class MPRestockCrewInput : MPInput
	{
		[Serialize]
		public Ship? Ship { get; private set; }

		/// <summary>
		/// Creates a new MPRestockCrewInput that restocks the specified ship's crew.
		/// </summary>
		public MPRestockCrewInput(Ship ship)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			Ship = ship;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			if (Ship == null || !Ship.Commands.CanExecuteCrewCommandsFrom(playerIndex) || !Ship.IsConstructionLegal)
			{
				return;
			}
			int? restockCost = GetRestockCost(Ship);
			if (restockCost.HasValue)
			{
				int cost = restockCost.GetValueOrDefault();
				DominationGameModeManager gameMode = (DominationGameModeManager)game.Mode;
				if (cost <= gameMode.GetSpendableMoney(playerIndex))
				{
					Ship.Crew.CreateCrewsAtRandomParts(Ship.Crew.RemainingCrewCapacity);
					game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-cost);
				}
			}
		}

		/// <summary>
		/// Returns the cost to restock all of the specified ship's crew, or null if it is full on crew.
		/// </summary>
		public static int? GetRestockCost(Ship ship)
		{
			int capacity = ship.Crew.RemainingCrewCapacity;
			if (capacity > 0)
			{
				return capacity * GameApp.Rules.Crew.CostPerCrew;
			}
			return null;
		}

		/// <summary>
		/// Returns the total cost to restock all of the specified ship's crews, or null if they are all full on crew.
		/// </summary>
		public static int? GetRestockCost(IEnumerable<Ship> ships)
		{
			if (ships == null)
			{
				throw new ArgumentNullException("ships");
			}
			int? totalCost = null;
			foreach (Ship ship in ships)
			{
				int? restockCost = GetRestockCost(ship);
				if (restockCost.HasValue)
				{
					int cost = restockCost.GetValueOrDefault();
					if (totalCost.HasValue)
					{
						int tc = totalCost.GetValueOrDefault();
						totalCost = tc + cost;
					}
					else
					{
						totalCost = cost;
					}
				}
			}
			return totalCost;
		}
	}

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, int> _totalTeamIncome = new Dictionary<int, int>();

	[Serialize(ReadContentOnly = true)]
	private readonly Dictionary<int, int> _totalPlayerIncome = new Dictionary<int, int>();

	private LayoutBox<ShipButton, Widget>? _shipButtons;

	private Label? _fleetValueLbl;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new DominationModeRules Rules => GameApp.Rules.DominationMode;

	/// <summary>
	/// Gets the DominationSimModeManager for the current simulation.
	/// </summary>
	public new DominationSimModeManager SimMode => (DominationSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new DominationInit Init => (DominationInit)base.Init;

	/// <summary>
	/// Creates a new DominationGameModeManager for the specified GameRoot.
	/// </summary>
	public DominationGameModeManager(GameRoot game, PvpInit init)
		: base(game, init)
	{
	}

	/// <summary>
	/// Creates a new DominationGameModeManager for the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected DominationGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this game mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		if (_shipButtons == null)
		{
			return;
		}
		foreach (ShipButton sb in _shipButtons.Children)
		{
			sb.Dispose();
		}
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public override SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		return new DominationSimModeManager(sim);
	}

	/// <summary>
	/// Called after the galaxy map and initial simulation are created to finish initializing a new game.
	/// </summary>
	public override void FinishInitNewGame()
	{
		foreach (int team in Teams)
		{
			AddTeamIncome(team, Init.TeamFunds);
		}
		_totalPlayerIncome.Clear();
		_totalTeamIncome.Clear();
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public override bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID))
		{
			return true;
		}
		if (!(mpInput is MPBuyShipInput) && !(mpInput is MPRestockResourcesInput) && !(mpInput is MPRestockCrewInput))
		{
			if (!(mpInput is MPSetShipInput))
			{
				if (mpInput is MPRemoveShipInput && Init.AllowChangeShips)
				{
					goto IL_0055;
				}
			}
			else if (Init.AllowChangeShips)
			{
				goto IL_0055;
			}
			return false;
		}
		goto IL_0055;
		IL_0055:
		return true;
	}

	/// <summary>
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public override void Update()
	{
		base.Update();
		if (_shipButtons != null)
		{
			int playerMoney = GetSpendableMoney(Game.LocalPlayerIndex);
			for (int i = 0; i < _shipButtons.Children.Count; i++)
			{
				ShipButton sb = _shipButtons.Children[i];
				if (sb.Mode == ShipButton.ShipButtonMode.HasShip)
				{
					MPShipInit shipInit = Init.MPPlayers[Game.LocalPlayerIndex].Ships[i];
					sb.ShipInputActive = shipInit.ShipCost <= playerMoney;
				}
			}
			if (IsPlayerDefeated(Game.LocalPlayerIndex) || IsBattleEnded)
			{
				_shipButtons.SelfInputActive = false;
			}
		}
		if (_fleetValueLbl != null)
		{
			int maxValue = GetPlayerMaxFleetValue(Game.LocalPlayerIndex);
			int curValue = (Init.ShareTeamFunds ? SimMode.GetTeamFleetValue(Game.LocalPlayerState.Team) : SimMode.GetPlayerFleetValue(Game.LocalPlayerIndex));
			_fleetValueLbl.Text = Strings.FormatText("DominationMode/FleetValueFmt", curValue.ToXmlShortMoneyString(), maxValue.ToXmlShortMoneyString());
		}
	}

	/// <summary>
	/// Returns the amount of money that the specified player can currently spend.
	/// </summary>
	public override int GetSpendableMoney(int playerIndex)
	{
		return Mathx.Min(base.GetSpendableMoney(playerIndex), SimMode.GetPlayerRemainingFleetValue(playerIndex));
	}

	/// <summary>
	/// Adds income for the specified team.
	/// </summary>
	public void AddTeamIncome(int team, int amount)
	{
		using TempList<PlayerState> players = TempList<PlayerState>.Alloc();
		foreach (int playerIndex in Players)
		{
			PlayerState ps = Game.GetPlayerState(playerIndex, deterministic: true);
			if (ps.Team == team && !IsPlayerDefeated(playerIndex))
			{
				players.Add(ps);
			}
		}
		if (players.Count == 0)
		{
			return;
		}
		if (!Init.ShareTeamFunds)
		{
			amount /= players.Count;
		}
		foreach (PlayerState ps2 in players)
		{
			ps2.AddMoney(amount);
			_totalPlayerIncome.TryGetValue(ps2.Index, out var totalPlayerIncome);
			_totalPlayerIncome[ps2.Index] = totalPlayerIncome + amount;
			_totalTeamIncome.TryGetValue(team, out var totalTeamIncome);
			_totalTeamIncome[team] = totalTeamIncome + amount;
		}
	}

	/// <summary>
	/// Returns the total income earned by the specified player over the course of the match.
	/// </summary>
	public int GetTotalPlayerIncome(int playerIndex)
	{
		_totalPlayerIncome.TryGetValue(playerIndex, out var total);
		return total;
	}

	/// <summary>
	/// Returns the total income earned by the specified team over the course of the match.
	/// </summary>
	public int GetTotalTeamIncome(int team)
	{
		_totalTeamIncome.TryGetValue(team, out var total);
		return total;
	}

	/// <summary>
	/// Returns the maximum value of the specified player's fleet.
	/// </summary>
	public int GetPlayerMaxFleetValue(int playerIndex)
	{
		if (IsPlayerDefeated(playerIndex))
		{
			return 0;
		}
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		int maxFleetValue = Init.MaxFleetValue;
		if (!Init.ShareTeamFunds)
		{
			int count = CountPlayersOnTeam(team, undefeated: true);
			maxFleetValue = ((count > 0) ? (maxFleetValue / count) : 0);
		}
		return maxFleetValue;
	}

	/// <summary>
	/// Returns whether the specified ship is legal to be spawned.
	/// </summary>
	public override bool IsShipLegal(int playerIndex, int shipIndex, Ship ship)
	{
		if (!Init.AllowIllegalShips)
		{
			return Rules.IsShipDesignLegal(ship);
		}
		return true;
	}

	/// <summary>
	/// Fills the specified list with the information for each scoreboard column.
	/// </summary>
	protected override void GetScoreboardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetScoreboardColumns(columns);
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/CapturePoints"), (MessengerID playerID) => SimMode.CountTeamCapturePoints(Game.GetPlayerState(playerID, deterministic: false).Team, requireUncontested: false), (int team) => SimMode.CountTeamCapturePoints(team, requireUncontested: false)));
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/CurrentIncome"), (MessengerID playerID) => SimMode.GetPlayerIncome(GetPlayerIndex(playerID)), (int team) => SimMode.GetTeamIncome(team))
		{
			FormatValue = (float value) => ((int)value).ToXmlMoneyString(),
			XmlFormatting = true
		});
		if (Game.LocalPlayerState.Team == -5)
		{
			columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/Credits"), (MessengerID playerID) => Game.GetPlayerState(playerID, deterministic: false).Money, (int team) => _GetTeamMoney(team))
			{
				FormatValue = (float value) => ((int)value).ToXmlMoneyString(),
				XmlFormatting = true
			});
			columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/FleetValue"), (MessengerID playerID) => SimMode.GetPlayerFleetValue(GetPlayerIndex(playerID)), (int team) => SimMode.GetTeamFleetValue(team))
			{
				FormatValue = (float value) => ((int)value).ToXmlMoneyString(),
				XmlFormatting = true
			});
		}
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/TotalIncome"), (MessengerID playerID) => GetTotalPlayerIncome(GetPlayerIndex(playerID)), (int team) => GetTotalTeamIncome(team))
		{
			FormatValue = (float value) => ((int)value).ToXmlMoneyString(),
			XmlFormatting = true
		});
		int _GetTeamMoney(int team)
		{
			int total = 0;
			foreach (int playerIndex in Players)
			{
				PlayerState ps = Game.GetPlayerState(playerIndex, deterministic: false);
				if (ps.Team == team)
				{
					total = ((!Init.ShareTeamFunds) ? (total + ps.Money) : Mathx.Max(total, ps.Money));
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Fills the specified list with the information for each player board column.
	/// </summary>
	protected override void GetPlayerBoardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetPlayerBoardColumns(columns);
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/CapturePoints"), (MessengerID playerID) => SimMode.CountTeamCapturePoints(Game.GetPlayerState(playerID, deterministic: false).Team, requireUncontested: false), (int team) => SimMode.CountTeamCapturePoints(team, requireUncontested: false)));
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		Game.Gui.AfterFrameInput += OnHandlingHotkeys;
		MPPlayerInit localPlayerInit = Init.MPPlayers[Game.LocalPlayerIndex];
		if (!localPlayerInit.IsObserver)
		{
			GuiFeatures features = ~GuiFeatures.DisableMoney;
			if (Init.ShipConstruction)
			{
				features &= ~(GuiFeatures.DisableBuild | GuiFeatures.DisablePaint);
			}
			CreateModeSpecificGui(features);
			_shipButtons = new LayoutBox<ShipButton, Widget>();
			_shipButtons.NineSlice.Flags = NineSliceFlags.None;
			_shipButtons.AnchorRect = AnchorPresets.TopCenter;
			_shipButtons.Y = 10f;
			_shipButtons.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_shipButtons.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_shipButtons.AutoSize.Anchor = new Vector2(0.5f, 0f);
			_shipButtons.Children.LayoutAlgorithm = LayoutAlgorithms.CenterTop;
			_shipButtons.Children.BorderPadding = new Borders(0f, 0f, 0f, 0f);
			_shipButtons.Children.WidgetPadding = new Vector2(10f, 10f);
			_shipButtons.InputBlockMode = InputBlockMode.Auto;
			Game.Gui.RootWidget.AddChild(_shipButtons);
			Game.Gui.IndicatorBlockers.Add(_shipButtons);
			for (int i = 0; i < 5; i++)
			{
				ShipButton sb = new ShipButton(Init.AllowChangeShips ? ShipButton.ChangeStyle.RightClick : ShipButton.ChangeStyle.None, showCost: true);
				if (i < localPlayerInit.Ships.Count)
				{
					sb.SetHasShip(localPlayerInit.Ships[i]);
				}
				else if (i == localPlayerInit.Ships.Count && Init.AllowChangeShips)
				{
					sb.SetEmptyAddable();
				}
				else
				{
					sb.SetEmpty();
				}
				_shipButtons.AddChild(sb);
				MultiToolTipBox toolTip = new MultiToolTipBox(Game.Gui.ToolTipBelow);
				toolTip.ToolTipDisplayController.Delay = 0f;
				Game.Gui.AddDropTarget(toolTip);
				sb.ToolTipDisplay = toolTip;
				sb.ShipClicked += OnBuyShipClicked;
				sb.AddOrChangeClicked += OnAddOrChangeShipClicked;
				sb.RemoveClicked += OnRemoveShipClicked;
			}
			_timeBox.Y += 74f;
			Game.Gui.GameSpeedBar.Y += 74f;
			Game.Gui.PausedLabel.Y += 74f;
			Game.Gui.PlayerMoneyLabel.TextRenderer.XmlFormatting = true;
			PlayerMoneyLabel playerMoneyLabel = Game.Gui.PlayerMoneyLabel;
			playerMoneyLabel.OverrideTextFormat = (Func<int, string>)Delegate.Combine(playerMoneyLabel.OverrideTextFormat, (Func<int, string>)((int money) =>
			{
				int playerIncome = SimMode.GetPlayerIncome(Game.LocalPlayerIndex);
				string text = Strings.FormatText("DominationMode/IncomeFmt", playerIncome, Rules.IncomeInterval / Sim.ClockScale.Confirmed);
				return money.ToXmlCostString() + "\n<s16>" + text + "</s16>";
			}));
			_fleetValueLbl = new Label();
			_fleetValueLbl.TextRenderer.XmlFormatting = true;
			_fleetValueLbl.TextRenderer.OversizeMode = OversizeMode.None;
			_fleetValueLbl.TextRenderer.HAlignment = HAlignment.Center;
			_fleetValueLbl.TextRenderer.VAlignment = VAlignment.Top;
			_fleetValueLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			_fleetValueLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			Game.Gui.CurrenciesBox.Children.Insert(0, _fleetValueLbl);
			MenuCategory shipMenu = Game.Gui.ShipGui.ShipsCard.Menu;
			MenuItem restockResources = shipMenu.AddItem("");
			restockResources.ToolTips.TextProvider = Strings.KeyString("DominationMode/RestockResourcesTip");
			restockResources.StateNormalTextRenderer.XmlFormatting = true;
			restockResources.StateHighlightedTextRenderer.XmlFormatting = true;
			restockResources.StatePressedTextRenderer.XmlFormatting = true;
			restockResources.StateDisabledTextRenderer.XmlFormatting = true;
			shipMenu.MenuBox.Children.MoveChild(restockResources, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.TransferCrewOrResourcesButton) + 1);
			restockResources.Clicked += delegate
			{
				OnRestockResources();
			};
			restockResources.BeforeDrawWhileActive(delegate
			{
				IEnumerable<Ship> selectedCrewCommandableShips = Sim.PlayerInput.SelectedCrewCommandableShips;
				int? restockCost = MPRestockResourcesInput.GetRestockCost(selectedCrewCommandableShips, MPValueType.Displayed);
				if (restockCost.HasValue)
				{
					int valueOrDefault = restockCost.GetValueOrDefault();
					restockResources.Text = Strings.FormatText("DominationMode/RestockResourcesFmt", valueOrDefault.ToXmlCostString(Game));
					bool flag = valueOrDefault <= GetSpendableMoney(Game.LocalPlayerIndex);
					bool flag2 = selectedCrewCommandableShips.All((Ship s) => s.IsConstructionLegal && SimMode.GetConstructionMode(s) == ConstructionMode.InstantCredits);
					restockResources.SelfInputActive = flag & flag2;
					restockResources.ToolTips.InputDisabledTextProvider = (flag2 ? null : Strings.KeyString("DominationMode/HomeCircleRequiredTip"));
				}
				else
				{
					restockResources.Text = Strings.GetText("DominationMode/NothingToRestock");
					restockResources.SelfInputActive = false;
					restockResources.ToolTips.InputDisabledTextProvider = null;
				}
			});
			MenuItem restockCrew = shipMenu.AddItem("");
			restockCrew.ToolTips.TextProvider = Strings.KeyString("DominationMode/RestockCrewTip");
			restockCrew.StateNormalTextRenderer.XmlFormatting = true;
			restockCrew.StateHighlightedTextRenderer.XmlFormatting = true;
			restockCrew.StatePressedTextRenderer.XmlFormatting = true;
			restockCrew.StateDisabledTextRenderer.XmlFormatting = true;
			shipMenu.MenuBox.Children.MoveChild(restockCrew, shipMenu.MenuBox.Children.IndexOf(Game.Gui.ShipGui.ShipsCard.TransferCrewOrResourcesButton) + 2);
			restockCrew.Clicked += OnRestockCrewClicked;
			restockCrew.BeforeDrawWhileActive(delegate
			{
				IEnumerable<Ship> selectedCrewCommandableShips = Sim.PlayerInput.SelectedCrewCommandableShips;
				int? restockCost = MPRestockCrewInput.GetRestockCost(selectedCrewCommandableShips);
				if (restockCost.HasValue)
				{
					int valueOrDefault = restockCost.GetValueOrDefault();
					restockCrew.Text = Strings.FormatText("DominationMode/RestockCrewFmt", valueOrDefault.ToXmlCostString(Game));
					bool flag = valueOrDefault <= GetSpendableMoney(Game.LocalPlayerIndex);
					bool flag2 = selectedCrewCommandableShips.All((Ship s) => s.IsConstructionLegal);
					restockCrew.SelfInputActive = flag & flag2;
					restockCrew.ToolTips.InputDisabledTextProvider = (flag2 ? null : Strings.KeyString("DominationMode/HomeCircleRequiredTip"));
				}
				else
				{
					restockCrew.Text = Strings.GetText("DominationMode/NoMissingCrew");
					restockCrew.SelfInputActive = false;
					restockCrew.ToolTips.InputDisabledTextProvider = null;
				}
			});
		}
		else
		{
			CreateModeSpecificGui(GuiFeatures.All);
		}
		_timeBox.Children.WidgetPadding = new Vector2(5f, 0f);
		_timeBox.Children.BorderPadding = new Borders(0f, 0f, 5f, 0f);
		foreach (CapturePoint cp in SimMode.CapturePoints.OrderBy((CapturePoint capturePoint) => capturePoint.Location.X))
		{
			CapturePointIcon icon = new CapturePointIcon(Game, cp);
			_timeBox.AddChild(icon);
		}
	}

	/// <summary>
	/// Called when the player clicks to buy a ship from their loadout.
	/// </summary>
	private void OnBuyShipClicked(object? sender, EventArgs e)
	{
		ShipButton sb = (ShipButton)sender;
		int shipIndex = _shipButtons.Children.IndexOf(sb);
		Game.NetManager.EnqueueInput(new MPBuyShipInput(shipIndex));
	}

	/// <summary>
	/// Called when the player clicks to add or change a ship in their fleet.
	/// </summary>
	private async void OnAddOrChangeShipClicked(object? sender, EventArgs e)
	{
		ShipButton sb = (ShipButton)sender;
		int shipIndex = ((sb.Mode == ShipButton.ShipButtonMode.HasShip) ? _shipButtons.Children.IndexOf(sb) : int.MaxValue);
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Load, null, Init.MinShipValue, GetPlayerMaxFleetValue(Game.LocalPlayerIndex));
		if (filename == null)
		{
			return;
		}
		_shipButtons.SelfInputActive = false;
		Ship ship = await Task.Run(() => Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: true));
		try
		{
			if (ship == null)
			{
				return;
			}
			if (!IsShipLegal(Game.LocalPlayerIndex, shipIndex, ship))
			{
				OneButtonDialog.Show(Strings.GetText("GameSetupScreen/InvalidShip"));
				_shipButtons.SelfInputActive = true;
				return;
			}
			byte[] shipData = null;
			byte[] iconData = null;
			await Task.Run(() =>
			{
				using MemoryStream memoryStream = new MemoryStream();
				ship.SaveDesign(memoryStream);
				shipData = memoryStream.ToArray();
				using TextureData textureData = TextureData.LoadFrom(filename);
				using MemoryStream memoryStream2 = new MemoryStream();
				textureData.Resize(64, 64, ResizeMode.Stretch);
				textureData.SaveTo(memoryStream2, ImageFileFormat.Png);
				iconData = memoryStream2.ToArray();
			});
			Game.NetManager.EnqueueInput(new MPSetShipInput(shipIndex, shipData, ship.Metadata.PlainShipName, iconData));
			_shipButtons.SelfInputActive = true;
		}
		finally
		{
			if (ship != null)
			{
				((IDisposable)ship).Dispose();
			}
		}
	}

	/// <summary>
	/// Responds to various command hotkeys.
	/// </summary>
	private void OnHandlingHotkeys(object? sender, EventArgs e)
	{
		if (!Inputs.Resources.RestockResources.WasPressed || Sim.PlayerInput.SelectedShips.Count <= 0)
		{
			return;
		}
		int? restockCost = MPRestockResourcesInput.GetRestockCost(Sim.PlayerInput.SelectedShips, MPValueType.Displayed);
		if (!restockCost.HasValue)
		{
			return;
		}
		int cost = restockCost.GetValueOrDefault();
		if (Sim.PlayerInput.SelectedShips.All((Ship s) => s.IsConstructionLegal))
		{
			if (cost <= GetSpendableMoney(Game.LocalPlayerIndex))
			{
				App.Audio.Play(GameApp.Rules.Game.GameGui.Resources.SetResourceTypeSound, AudioGroups.Interface);
				OnRestockResources();
			}
			else
			{
				Game.Gui.PlayErrorSound();
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to remove a ship in their fleet.
	/// </summary>
	private void OnRemoveShipClicked(object? sender, EventArgs e)
	{
		int shipIndex = _shipButtons.Children.IndexOf((ShipButton)sender);
		Game.NetManager.EnqueueInput(new MPRemoveShipInput(shipIndex));
	}

	/// <summary>
	/// Called when the player clicks to restock the resources of the selected ships.
	/// </summary>
	private void OnRestockResources()
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
		{
			Game.NetManager.EnqueueInput(new MPRestockResourcesInput(ship));
		}
	}

	/// <summary>
	/// Called when the player clicks to restock the crew of the selected ships.
	/// </summary>
	private void OnRestockCrewClicked(object? sender, EventArgs e)
	{
		foreach (Ship ship in Sim.PlayerInput.SelectedCrewCommandableShips)
		{
			Game.NetManager.EnqueueInput(new MPRestockCrewInput(ship));
		}
	}

	/// <summary>
	/// Refreshes the status of all of the ship buttons.
	/// </summary>
	private void RefreshShipButtons()
	{
		MPPlayerInit playerInit = Init.MPPlayers[Game.LocalPlayerIndex];
		for (int i = 0; i < _shipButtons.Children.Count; i++)
		{
			ShipButton sb = _shipButtons.Children[i];
			if (i < playerInit.Ships.Count)
			{
				sb.SetHasShip(playerInit.Ships[i]);
			}
			else if (i == playerInit.Ships.Count && Init.AllowChangeShips)
			{
				sb.SetEmptyAddable();
			}
			else
			{
				sb.SetEmpty();
			}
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
		return "DominationMode";
	}
}
