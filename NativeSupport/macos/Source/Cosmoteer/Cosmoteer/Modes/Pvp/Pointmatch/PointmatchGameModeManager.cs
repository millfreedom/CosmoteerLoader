using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch;

/// <summary>
/// The base class for PvP pointmatch-style game modes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PointmatchGameModeManager : PvpGameModeManager
{
	/// <summary>
	/// Can be sent by a player to turn auto-respawn on or off.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetAutoRespawn")]
	private class MPSetAutoRespawnInput : MPInput
	{
		[Serialize]
		public bool AutoRespawn;

		public MPSetAutoRespawnInput(bool autoRespawn)
		{
			AutoRespawn = autoRespawn;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			PointmatchSimModeManager simMode = (PointmatchSimModeManager)game.Sim.Mode;
			simMode.SetPlayerAutoRespawn(playerIndex, AutoRespawn);
		}
	}

	/// <summary>
	/// Can be sent by a player to set a ship in their fleet.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "SetShip_Pointmatch")]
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
			PointmatchGameModeManager gameMode = (PointmatchGameModeManager)game.Mode;
			MPPlayerInit playerInit = gameMode.Init.MPPlayers[playerIndex];
			int firstOpenIndex = playerInit.Ships.Count;
			int index = Mathx.Min(ShipIndex, firstOpenIndex);
			if (index >= gameMode.Init.MaxShipsPerPlayer)
			{
				return;
			}
			int cost;
			using (MemoryStream ms = new MemoryStream(ShipData))
			{
				Ship.LoadMetrics(ms, out ShipRules _, out int _, out cost, out int _, out int _, out string _, out string _);
			}
			int remaining = gameMode.GetPlayerRemainingFunds(playerIndex);
			if (index < playerInit.Ships.Count)
			{
				remaining += playerInit.Ships[index].ShipCost;
			}
			if (cost <= remaining && cost <= gameMode.Init.MaxShipValue)
			{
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
	[SerialDerivedType(TypeName = "RemoveShip_Pointmatch")]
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
			PointmatchGameModeManager gameMode = (PointmatchGameModeManager)game.Mode;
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

	private ScoreLabel? _scoreLbl;

	private Label? _rankLbl;

	private Label? _respawnCountdownLbl;

	private LayoutBox? _respawnBtnBox;

	private Button? _respawnBtn;

	private LayoutBox<ShipButton, Widget>? _shipButtons = new LayoutBox<ShipButton, Widget>();

	private Label? _remainingFundsLbl;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new PointmatchModeRules Rules => GetPointmatchModeRules();

	/// <summary>
	/// Gets the PointmatchSimModeManager for the current simulation.
	/// </summary>
	public new PointmatchSimModeManager SimMode => (PointmatchSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new PointmatchInit Init => (PointmatchInit)base.Init;

	/// <summary>
	/// Creates a new PointmatchGameModeManager for the specified GameRoot.
	/// </summary>
	protected PointmatchGameModeManager(GameRoot game, PointmatchInit init)
		: base(game, init)
	{
	}

	/// <summary>
	/// Creates a new PointmatchGameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected PointmatchGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this game mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		_scoreLbl?.Dispose();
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
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public override void Update()
	{
		base.Update();
		if (_rankLbl != null)
		{
			_rankLbl.TextProvider = Strings.KeyString($"{GetKeyStringGroup()}/Ranks/{SimMode.GetTeamRank(Game.LocalPlayerState.Team)}");
		}
		Time? respawnRemaining = SimMode.LocalPlayerRespawnDelayRemaining;
		if (respawnRemaining.HasValue)
		{
			bool autoRespawn = SimMode.GetPlayerAutoRespawn(Game.LocalPlayerIndex);
			if ((respawnRemaining.Value > 0f) | autoRespawn)
			{
				int seconds = (int)Mathx.Ceiling(respawnRemaining.Value / Sim.ClockScale.Confirmed);
				_respawnCountdownLbl.Text = (autoRespawn ? Strings.FormatText(GetKeyStringGroup() + "/RespawnCountdownFmt", seconds) : Strings.FormatText(GetKeyStringGroup() + "/CanRespawnCountdownFmt", seconds));
				_respawnCountdownLbl.SelfActive = true;
				_respawnBtnBox.SelfActive = false;
			}
			else
			{
				_respawnCountdownLbl.SelfActive = false;
				_respawnBtnBox.SelfActive = true;
				_respawnBtn.SelfInputActive = SimMode.CanPlayerRespawn(Game.LocalPlayerIndex);
			}
			if (_shipButtons != null)
			{
				_shipButtons.SelfActive = true;
			}
			if (_remainingFundsLbl != null)
			{
				int remaining = GetPlayerRemainingFunds(Game.LocalPlayerIndex);
				if (remaining >= 0)
				{
					_remainingFundsLbl.Text = Strings.FormatText("GameSetupScreen/FundsRemainingFmt", remaining);
				}
				else
				{
					_remainingFundsLbl.Text = Strings.FormatText("GameSetupScreen/InsFundsRemainingFmt", remaining);
				}
				_remainingFundsLbl.SelfActive = true;
			}
		}
		else
		{
			if (_respawnBtnBox != null)
			{
				_respawnBtnBox.SelfActive = false;
			}
			if (_respawnCountdownLbl != null)
			{
				_respawnCountdownLbl.SelfActive = false;
			}
			if (_shipButtons != null)
			{
				_shipButtons.SelfActive = false;
			}
			if (_remainingFundsLbl != null)
			{
				_remainingFundsLbl.SelfActive = false;
			}
		}
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public override bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (!base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID) && !(mpInput is MPSetAutoRespawnInput) && !(mpInput is MPSetShipInput))
		{
			return mpInput is MPRemoveShipInput;
		}
		return true;
	}

	/// <summary>
	/// Returns the amount of funds remaining for the player to choose ships.
	/// </summary>
	public int GetPlayerRemainingFunds(int playerIndex)
	{
		MPPlayerInit playerInit = Init.MPPlayers[playerIndex];
		if (Init.ShareTeamFunds)
		{
			int remaining = Init.TeamFunds;
			for (int i = 0; i < Init.MPPlayers.Count; i++)
			{
				if (Game.GetPlayerState(playerIndex, deterministic: false).Team != Game.GetPlayerState(i, deterministic: false).Team)
				{
					continue;
				}
				foreach (MPShipInit s in Init.MPPlayers[i].Ships)
				{
					remaining -= s.ShipCost;
				}
			}
			return remaining;
		}
		int remaining2 = Init.TeamFunds / _CountPlayersOnTeam();
		foreach (MPShipInit s2 in playerInit.Ships)
		{
			remaining2 -= s2.ShipCost;
		}
		return remaining2;
		int _CountPlayersOnTeam()
		{
			int total = 0;
			for (int j = 0; j < Init.MPPlayers.Count; j++)
			{
				if (Game.GetPlayerState(playerIndex, deterministic: false).Team == Game.GetPlayerState(j, deterministic: false).Team && !HasPlayerForfeited(j))
				{
					total++;
				}
			}
			return total;
		}
	}

	/// <summary>
	/// Returns whether the specified ship is legal for the specified ship slot of the specified player.
	/// </summary>
	public override bool IsShipLegal(int playerIndex, int shipIndex, Ship ship)
	{
		if (ship.GetTotalBlueprintCost() > Init.MaxShipValue)
		{
			return false;
		}
		if (!Init.AllowIllegalShips)
		{
			return Rules.IsShipDesignLegal(ship);
		}
		return true;
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		base.CreateModeSpecificGui();
		if (Init.MPPlayers[Game.LocalPlayerIndex].Team == -5)
		{
			return;
		}
		_scoreLbl = new ScoreLabel(this);
		_scoreLbl.AnchorRect = AnchorPresets.TopCenter;
		_scoreLbl.Location = new Vector2(-55f, 6f);
		_scoreLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_scoreLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_scoreLbl.AutoSize.Anchor = new Vector2(1f, 0f);
		_scoreLbl.TextRenderer.FontSize = 24;
		_scoreLbl.TextRenderer.HAlignment = HAlignment.Right;
		_scoreLbl.TextRenderer.VAlignment = VAlignment.Top;
		_scoreLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_scoreLbl.TextRenderer.OversizeMode = OversizeMode.None;
		_scoreLbl.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/PointsTip");
		_scoreLbl.ToolTipDisplay = Game.Gui.ToolTipBelow;
		Game.Gui.RootWidget.AddChild(_scoreLbl);
		Game.Gui.IndicatorBlockers.Add(_scoreLbl);
		Label pointsLbl = new Label();
		pointsLbl.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/Points");
		pointsLbl.AnchorRect = AnchorPresets.TopCenter;
		pointsLbl.Location = new Vector2(-55f, 34f);
		pointsLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		pointsLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		pointsLbl.AutoSize.Anchor = new Vector2(1f, 0f);
		pointsLbl.TextRenderer.FontSize = 12;
		pointsLbl.TextRenderer.HAlignment = HAlignment.Right;
		pointsLbl.TextRenderer.VAlignment = VAlignment.Top;
		pointsLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		pointsLbl.TextRenderer.OversizeMode = OversizeMode.None;
		pointsLbl.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/PointsTip");
		pointsLbl.ToolTipDisplay = Game.Gui.ToolTipBelow;
		Game.Gui.RootWidget.AddChild(pointsLbl);
		Game.Gui.IndicatorBlockers.Add(pointsLbl);
		_rankLbl = new Label();
		_rankLbl.AnchorRect = AnchorPresets.TopCenter;
		_rankLbl.Location = new Vector2(55f, 6f);
		_rankLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_rankLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_rankLbl.AutoSize.Anchor = new Vector2(0f, 0f);
		_rankLbl.TextRenderer.FontSize = 24;
		_rankLbl.TextRenderer.HAlignment = HAlignment.Left;
		_rankLbl.TextRenderer.VAlignment = VAlignment.Top;
		_rankLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_rankLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(_rankLbl);
		Game.Gui.IndicatorBlockers.Add(_rankLbl);
		Label placeLbl = new Label();
		placeLbl.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/Place");
		placeLbl.AnchorRect = AnchorPresets.TopCenter;
		placeLbl.Location = new Vector2(55f, 34f);
		placeLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		placeLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		placeLbl.AutoSize.Anchor = new Vector2(0f, 0f);
		placeLbl.TextRenderer.FontSize = 12;
		placeLbl.TextRenderer.HAlignment = HAlignment.Left;
		placeLbl.TextRenderer.VAlignment = VAlignment.Top;
		placeLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		placeLbl.TextRenderer.OversizeMode = OversizeMode.None;
		Game.Gui.RootWidget.AddChild(placeLbl);
		Game.Gui.IndicatorBlockers.Add(placeLbl);
		_respawnCountdownLbl = new Label();
		_respawnCountdownLbl.DockMode = DockMode.Top;
		_respawnCountdownLbl.Height = 64f;
		_respawnCountdownLbl.TextRenderer.FontSize = 24;
		_respawnCountdownLbl.TextRenderer.HAlignment = HAlignment.Center;
		_respawnCountdownLbl.TextRenderer.VAlignment = VAlignment.Center;
		_respawnCountdownLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_respawnCountdownLbl.TextRenderer.OversizeMode = OversizeMode.None;
		_respawnCountdownLbl.SelfActive = false;
		_scoreboardBox.DockedChildren.Add(_respawnCountdownLbl);
		_respawnBtnBox = new LayoutBox();
		_respawnBtnBox.NineSlice.Flags = NineSliceFlags.None;
		_respawnBtnBox.DockMode = DockMode.Top;
		_respawnBtnBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_respawnBtnBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByRow;
		_respawnBtnBox.Children.BorderPadding = new Borders(0f, 10f, 0f, 10f);
		_respawnBtnBox.SelfActive = false;
		_respawnBtnBox.InputBlockMode = InputBlockMode.Auto;
		_scoreboardBox.DockedChildren.Add(_respawnBtnBox);
		_respawnBtn = new Button();
		_respawnBtn.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/Respawn");
		_respawnBtn.Height = 44f;
		_respawnBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_respawnBtn.AutoSize.WidthPadding = 40f;
		_respawnBtn.StateNormalTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		_respawnBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_respawnBtn.StateNormalTextRenderer.FontSize = 24;
		_respawnBtn.StateHighlightedTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		_respawnBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_respawnBtn.StateHighlightedTextRenderer.FontSize = 24;
		_respawnBtn.StatePressedTextRenderer.Color = WidgetRules.Instance.GoodTextColor;
		_respawnBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_respawnBtn.StatePressedTextRenderer.FontSize = 24;
		_respawnBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_respawnBtn.StateDisabledTextRenderer.FontSize = 24;
		_respawnBtn.Clicked += OnRespawnClicked;
		_respawnBtnBox.AddChild(_respawnBtn);
		if (!Init.AllowChangeShips)
		{
			return;
		}
		_shipButtons = new LayoutBox<ShipButton, Widget>();
		_shipButtons.NineSlice.Flags = NineSliceFlags.None;
		_shipButtons.DockMode = DockMode.Top;
		_shipButtons.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_shipButtons.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByRow;
		_shipButtons.Children.BorderPadding = new Borders(0f, 10f, 0f, 0f);
		_shipButtons.Children.WidgetPadding = new Vector2(10f, 10f);
		_shipButtons.SelfActive = false;
		_shipButtons.InputBlockMode = InputBlockMode.Auto;
		_scoreboardBox.DockedChildren.Add(_shipButtons);
		MPPlayerInit localPlayerInit = Init.MPPlayers[Game.LocalPlayerIndex];
		for (int i = 0; i < Init.MaxShipsPerPlayer; i++)
		{
			ShipButton sb = new ShipButton(ShipButton.ChangeStyle.LeftClick, showCost: false);
			if (i < localPlayerInit.Ships.Count)
			{
				sb.SetHasShip(localPlayerInit.Ships[i]);
			}
			else if (i == localPlayerInit.Ships.Count)
			{
				sb.SetEmptyAddable();
			}
			else
			{
				sb.SetEmpty();
			}
			_shipButtons.AddChild(sb);
			sb.AddOrChangeClicked += OnAddOrChangeShipClicked;
			sb.RemoveClicked += OnRemoveShipClicked;
		}
		_remainingFundsLbl = new Label();
		_remainingFundsLbl.DockMode = DockMode.Top;
		_remainingFundsLbl.Height = 42f;
		_remainingFundsLbl.TextRenderer.XmlFormatting = true;
		_remainingFundsLbl.TextRenderer.VAlignment = VAlignment.Top;
		_remainingFundsLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_scoreboardBox.DockedChildren.Add(_remainingFundsLbl);
	}

	/// <summary>
	/// Called when the player clicks to add or change a ship in their fleet.
	/// </summary>
	private async void OnAddOrChangeShipClicked(object? sender, EventArgs e)
	{
		Game.NetManager.EnqueueInput(new MPSetAutoRespawnInput(autoRespawn: false));
		ShipButton sb = (ShipButton)sender;
		int shipIndex = ((sb.Mode == ShipButton.ShipButtonMode.HasShip) ? _shipButtons.Children.IndexOf(sb) : int.MaxValue);
		MPPlayerInit playerInit = Init.MPPlayers[Game.LocalPlayerIndex];
		int remaining = GetPlayerRemainingFunds(Game.LocalPlayerIndex);
		if (sb.Mode == ShipButton.ShipButtonMode.HasShip)
		{
			remaining += playerInit.Ships[shipIndex].ShipCost;
		}
		string filename = await ShipLibraryDialog.Show(ShipDialogMode.Buy, null, 0, Mathx.Min(remaining, Init.MaxShipValue));
		if (filename == null)
		{
			return;
		}
		_respawnBtnBox.SelfInputActive = false;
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
			_respawnBtnBox.SelfInputActive = true;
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
	/// Called when the player clicks to remove a ship in their fleet.
	/// </summary>
	private void OnRemoveShipClicked(object? sender, EventArgs e)
	{
		Game.NetManager.EnqueueInput(new MPSetAutoRespawnInput(autoRespawn: false));
		int shipIndex = _shipButtons.Children.IndexOf((ShipButton)sender);
		Game.NetManager.EnqueueInput(new MPRemoveShipInput(shipIndex));
	}

	/// <summary>
	/// Called when the player clicks to respawn.
	/// </summary>
	private void OnRespawnClicked(object? sender, EventArgs e)
	{
		Game.NetManager.EnqueueInput(new MPSetAutoRespawnInput(autoRespawn: true));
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
			else if (i == playerInit.Ships.Count)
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
	/// Fills the specified list with the information for each scoreboard column.
	/// </summary>
	protected override void GetScoreboardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetScoreboardColumns(columns);
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/Place"), (MessengerID playerID) => SimMode.GetPlayerRank(GetPlayerIndex(playerID)), (int team) => SimMode.GetTeamRank(team))
		{
			FormatValue = (float rank) => Strings.GetText($"{GetKeyStringGroup()}/Ranks/{rank}"),
			SortAscending = true
		});
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/Points"), (MessengerID playerID) => SimMode.GetPlayerScore(GetPlayerIndex(playerID)), (int team) => SimMode.GetTeamScore(team))
		{
			FormatValue = (float value) => ((int)value).ToString("n0")
		});
	}

	/// <summary>
	/// Fills the specified list with the information for each player board column.
	/// </summary>
	protected override void GetPlayerBoardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetPlayerBoardColumns(columns);
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/Points"), (MessengerID playerID) => SimMode.GetPlayerScore(GetPlayerIndex(playerID)), (int team) => SimMode.GetTeamScore(team))
		{
			FormatValue = (float value) => ((int)value).ToString("n0")
		});
	}

	/// <summary>
	/// Returns the rules for this game mode.
	/// </summary>
	protected sealed override PvpModeRules GetPvpModeRules()
	{
		return GetPointmatchModeRules();
	}

	/// <summary>
	/// Returns the rules for this game mode.
	/// </summary>
	protected abstract PointmatchModeRules GetPointmatchModeRules();

	/// <summary>
	/// Returns whether the scoreboard should be displayed even if the player isn't deliberately showing it.
	/// </summary>
	protected override bool ForceScoreboardDisplay()
	{
		return SimMode.LocalPlayerRespawnDelayRemaining.HasValue;
	}

	/// <summary>
	/// Turns on or off the updating of the score label.
	/// </summary>
	protected void EnableScoreLabelUpdating(bool updatingEnabled)
	{
		_scoreLbl.UpdatingEnabled = updatingEnabled;
	}
}
