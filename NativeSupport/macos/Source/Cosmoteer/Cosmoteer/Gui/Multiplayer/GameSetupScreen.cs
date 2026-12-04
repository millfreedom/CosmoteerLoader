using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Gui;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Pvp;
using Cosmoteer.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Halfling;
using Halfling.Application;
using Halfling.Collections;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.IO;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Timing;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Allows the host to set up a game that other players can join.
/// </summary>
internal class GameSetupScreen : GuiRoot, MPModeConfigGui.IGameInfo
{
	/// <summary>
	/// The team header which that allows the local player to switch teams.
	/// </summary>
	private class TeamWidget : LayoutBox
	{
		private readonly GameSetupScreen _gss;

		private readonly Halfling.Gui.Label _nameLbl;

		private readonly Halfling.Gui.Button _joinBtn;

		private readonly int _team;

		/// <summary>
		/// Creates a new TeamWidget for the specified team.
		/// </summary>
		public TeamWidget(GameSetupScreen gss, int team)
		{
			if (gss == null)
			{
				throw new ArgumentNullException("gss");
			}
			_gss = gss;
			_team = team;
			Height = 32f;
			NineSlice.Flags = NineSliceFlags.None;
			Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
			_nameLbl = new Halfling.Gui.Label();
			if (team == -5)
			{
				_nameLbl.TextProvider = Strings.KeyString("GameSetupScreen/Observers");
			}
			else
			{
				_nameLbl.TextProvider = gss._curModeConfigGui?.GetTeamName(team);
			}
			_nameLbl.TextRenderer.HAlignment = HAlignment.Left;
			_nameLbl.TextRenderer.FontSize = 24;
			_nameLbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			_nameLbl.AutoSize.WidthPadding = 10f;
			AddChild(_nameLbl);
			_joinBtn = new Halfling.Gui.Button();
			_joinBtn.SelfActive = false;
			_joinBtn.TextProvider = Strings.KeyString("GameSetupScreen/JoinTeam");
			_joinBtn.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			_joinBtn.AutoSize.WidthPadding = 20f;
			_joinBtn.Clicked += OnJoinClicked;
			AddChild(_joinBtn);
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
		}

		/// <summary>
		/// Refreshes the status of this TeamWidget.
		/// </summary>
		public void Refresh()
		{
			SelfActive = _gss._curModeConfigGui.CanSeeTeam(_team);
			if (_team != -5)
			{
				_nameLbl.TextProvider = _gss._curModeConfigGui.GetTeamName(_team);
			}
			if (_gss._playersByID.TryGetValue(GameApp.Messenger.UniqueID, out PlayerWidget pw))
			{
				_joinBtn.SelfActive = pw.Team != _team && _gss._curModeConfigGui.CanPlayerJoinTeam(pw, _team, _gss._isHost);
				_joinBtn.SelfInputActive = !pw.IsReady;
			}
		}

		/// <summary>
		/// Called when the local player clicks to join this team.
		/// </summary>
		private void OnJoinClicked(object? sender, EventArgs e)
		{
			_gss._requestJoinTeamRpc(_team, RpcReceivers.Server);
		}
	}

	/// <summary>
	/// Displays information and options for a specified player in the game.
	/// </summary>
	private class PlayerWidget : LayoutBox, MPModeConfigGui.IPlayerInfo, IDisposable
	{
		private readonly GameSetupScreen _gss;

		private readonly Halfling.Gui.Label _nameLbl;

		private readonly Halfling.Gui.Label? _readyLbl;

		private readonly Halfling.Gui.Label _fundsLbl;

		private readonly Image? _latencyImg;

		private readonly Dictionary<int, MenuToggleItem>? _teamToggles;

		private readonly MenuSeparator? _teamToggleSeparator;

		private readonly DropList? _aiDropList;

		private string p_playerName;

		/// <summary>
		/// Gets the unique ID of this player.
		/// </summary>
		public MessengerID PlayerID { get; }

		/// <summary>
		/// Gets a string key that uniquely identifies this player across sessions.
		/// </summary>
		public string? UniquePlayerKey { get; }

		/// <summary>
		/// Gets whether this player is the "host".
		/// </summary>
		public bool IsHostPlayer { get; }

		/// <summary>
		/// Gets whether this player is the local player.
		/// </summary>
		public bool IsLocalPlayer { get; }

		/// <summary>
		/// Gets whether this player is an AI player.
		/// </summary>
		[MemberNotNullWhen(true, "_aiDropList")]
		public bool IsAIPlayer
		{
			[MemberNotNullWhen(true, "_aiDropList")]
			get;
		}

		/// <summary>
		/// Gets whether this player is a client (non-host &amp; non-AI) player.
		/// </summary>
		[MemberNotNullWhen(true, new string[] { "_latencyImg", "_readyLbl" })]
		public bool IsClientPlayer
		{
			[MemberNotNullWhen(true, new string[] { "_latencyImg", "_readyLbl" })]
			get
			{
				if (!IsHostPlayer)
				{
					return !IsAIPlayer;
				}
				return false;
			}
		}

		/// <summary>
		/// Gets or sets the name of this player.
		/// </summary>
		public string PlayerName
		{
			get
			{
				return p_playerName;
			}
			[MemberNotNull("p_playerName")]
			set
			{
				if (value == null)
				{
					throw new ArgumentNullException("value");
				}
				p_playerName = value;
				if (IsLocalPlayer)
				{
					_nameLbl.TextProvider = Strings.KeyStringFmt("GameSetupScreen/PlayerYouFmt", StringTools.EscapeForXml(value));
				}
				else
				{
					_nameLbl.Text = StringTools.EscapeForXml(value);
				}
			}
		}

		/// <summary>
		/// Gets or sets this player's team.
		/// </summary>
		public int Team
		{
			get;
			set
			{
				if (value == field)
				{
					return;
				}
				field = value;
				if (_teamToggles != null)
				{
					foreach (var (team, item) in _teamToggles)
					{
						item.IsSelected = team == value;
					}
				}
				TeamChanged?.Invoke(this, EventArgs.Empty);
			}
		}

		/// <summary>
		/// Gets the index of this player within its team.
		/// </summary>
		public int IndexOnTeam
		{
			get
			{
				List<PlayerWidget> list = _gss._playersByTeam[Team];
				int index = list.IndexOf(this);
				if (index < 0)
				{
					return list.Count;
				}
				return index;
			}
		}

		/// <summary>
		/// Gets or sets the ID of the type of AI to use for this AI player.
		/// </summary>
		public ID<ShipAIRules>? AIType
		{
			get;
			set
			{
				field = value;
				_aiDropList.ListBox.Children.First((SelectableButton w) =>
				{
					ID<ShipAIRules>? iD = (ID<ShipAIRules>?)w.UserData;
					ID<ShipAIRules>? iD2 = field;
					if (iD.HasValue != iD2.HasValue)
					{
						return false;
					}
					return !iD.HasValue || iD.GetValueOrDefault() == iD2.GetValueOrDefault();
				}).IsSelected = true;
			}
		}

		/// <summary>
		/// Gets or sets whether this player is currently "ready" for the game to start.
		/// </summary>
		public bool IsReady
		{
			get;
			set
			{
				field = value;
				_readyLbl.TextProvider = (field ? Strings.KeyString("GameSetupScreen/PlayerIsReady") : Strings.KeyString("GameSetupScreen/PlayerIsNotReady"));
				Ships.SelfInputActive = !field;
			}
		}

		/// <summary>
		/// Gets whether this player is currently able to declare themselves ready to start the game.
		/// </summary>
		public bool CanReady => _gss._curModeConfigGui.CanPlayerReady(this);

		/// <summary>
		/// Gets the box containing the ship buttons.
		/// </summary>
		public LayoutBox<ShipButton, Widget> Ships { get; }

		/// <summary>
		/// Gets the number of ships that this player has selected.
		/// </summary>
		int MPModeConfigGui.IPlayerInfo.ShipCount => Enumerable.Count(Ships.Children, (ShipButton sb) => sb.HasShip);

		/// <summary>
		/// Gets the total value of all selected ships combined.
		/// </summary>
		int MPModeConfigGui.IPlayerInfo.TotalShipValue
		{
			get
			{
				int total = 0;
				for (int i = 0; i < _gss._curModeConfigGui.GetMaxShipsForPlayer(this); i++)
				{
					ShipButton sb = Ships.Children[i];
					if (sb.HasShip)
					{
						total += sb.ShipCost;
					}
				}
				return total;
			}
		}

		/// <summary>
		/// Invoked when this player's team has been changed.
		/// </summary>
		public event EventHandler<EventArgs>? TeamChanged;

		/// <summary>
		/// Creates a new PlayerWidget.
		/// </summary>
		public PlayerWidget(GameSetupScreen gss, MessengerID playerID, string? uniquePlayerKey, string name, int team, bool isLocalMachineHost, bool isLocalPlayer, bool isHostPlayer, bool isAIPlayer)
		{
			PlayerWidget playerWidget = this;
			if (gss == null)
			{
				throw new ArgumentNullException("gss");
			}
			_gss = gss;
			PlayerID = playerID;
			UniquePlayerKey = uniquePlayerKey;
			IsLocalPlayer = isLocalPlayer;
			IsHostPlayer = isHostPlayer;
			IsAIPlayer = isAIPlayer;
			Team = team;
			Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			Children.BorderPadding = new Borders(10f);
			Children.WidgetPadding = new Vector2(5f, 5f);
			AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			_nameLbl = new Halfling.Gui.Label();
			_nameLbl.TextRenderer.FontSize = 24;
			_nameLbl.TextRenderer.HAlignment = HAlignment.Left;
			_nameLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_nameLbl.TextRenderer.XmlFormatting = true;
			_nameLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			AddChild(_nameLbl);
			PlayerName = name;
			SimpleBox infoBox = new SimpleBox();
			infoBox.NineSlice.Flags = NineSliceFlags.None;
			infoBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			AddChild(infoBox);
			if (isHostPlayer)
			{
				Halfling.Gui.Label hostLbl = new Halfling.Gui.Label();
				hostLbl.TextProvider = Strings.KeyString("GameSetupScreen/PlayerIsHost");
				hostLbl.TextRenderer.HAlignment = HAlignment.Left;
				hostLbl.TextRenderer.XmlFormatting = true;
				hostLbl.PercentileRect = new Rect(0f, 0f, 40f, 0f);
				hostLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				infoBox.AddChild(hostLbl);
			}
			else if (isAIPlayer)
			{
				Halfling.Gui.Label aiLbl = new Halfling.Gui.Label();
				aiLbl.TextProvider = Strings.KeyString("GameSetupScreen/PlayerIsAI");
				aiLbl.TextRenderer.HAlignment = HAlignment.Left;
				aiLbl.TextRenderer.XmlFormatting = true;
				aiLbl.PercentileRect = new Rect(0f, 0f, 40f, 0f);
				aiLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				infoBox.AddChild(aiLbl);
			}
			else
			{
				_readyLbl = new Halfling.Gui.Label();
				_readyLbl.TextRenderer.HAlignment = HAlignment.Left;
				_readyLbl.TextRenderer.XmlFormatting = true;
				_readyLbl.PercentileRect = new Rect(0f, 0f, 40f, 0f);
				_readyLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
				infoBox.AddChild(_readyLbl);
			}
			_fundsLbl = new Halfling.Gui.Label();
			_fundsLbl.TextRenderer.HAlignment = HAlignment.Right;
			_fundsLbl.TextRenderer.XmlFormatting = true;
			_fundsLbl.PercentileRect = new Rect(40f, 0f, 60f, 0f);
			_fundsLbl.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			infoBox.AddChild(_fundsLbl);
			MenuCategory menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonDown);
			menu.IgnoreInLayout = true;
			menu.AnchorRect = AnchorPresets.TopRight;
			menu.Location = new Vector2(0f - menu.Width, 0f);
			AddChild(menu);
			Image iconImg;
			if (isHostPlayer)
			{
				iconImg = new Image(GameApp.Rules.Menus.HostIcon);
				iconImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/Host");
			}
			else if (isAIPlayer)
			{
				iconImg = new Image(GameApp.Rules.Menus.AiIcon);
				iconImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/AI");
			}
			else
			{
				iconImg = (_latencyImg = new Image());
			}
			iconImg.IgnoreInLayout = true;
			iconImg.AnchorRect = AnchorPresets.TopRight;
			iconImg.Rect = new Rect(menu.Left - 5f - 32f, -5f, 32f, 32f);
			AddChild(iconImg);
			_nameLbl.TextRenderer.Padding = new Borders(0f, 0f, iconImg.Left - 10f, 0f);
			if (isLocalMachineHost)
			{
				_teamToggles = new Dictionary<int, MenuToggleItem>();
				for (int i = 0; i < 8; i++)
				{
					_AddTeamToggle(i);
				}
				if (!isAIPlayer)
				{
					_AddTeamToggle(-5);
				}
				_teamToggleSeparator = menu.AddSeparator();
			}
			MenuToggleItem banToggle;
			if (!isLocalPlayer)
			{
				if (!isAIPlayer)
				{
					if (uniquePlayerKey != null)
					{
						MenuToggleItem mute = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("LobbyScreen/Mute"));
						mute.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/MuteTip");
						mute.IsSelected = Settings.MutedPlayers.Contains(uniquePlayerKey);
						mute.Selected += OnMuted;
						mute.Deselected += OnUnmuted;
						mute.CloseWhenClicked = false;
					}
					if (isLocalMachineHost)
					{
						menu.AddItem(Strings.KeyString("GameSetupScreen/KickPlayer"), null, OnKickPlayerClicked);
						if (uniquePlayerKey != null)
						{
							menu.AddItem(Strings.KeyString("GameSetupScreen/BanPlayerHost"), null, OnBanPlayerHostClicked);
						}
					}
					else if (uniquePlayerKey != null)
					{
						banToggle = null;
						banToggle = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("GameSetupScreen/BanPlayerClient"), Settings.BannedPlayers.Contains(uniquePlayerKey), null, _ToggleBanPlayer);
					}
				}
				else if (isLocalMachineHost)
				{
					menu.AddItem(Strings.KeyString("GameSetupScreen/RemoveAIPlayer"), null, OnRemoveAIClicked);
				}
			}
			if (uniquePlayerKey != null)
			{
				Halfling.Gui.MenuItem copyIDBtn = menu.AddItem(Strings.KeyString("LobbyScreen/CopyPlayerID"));
				copyIDBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/CopyPlayerIDTip");
				copyIDBtn.Clicked += delegate
				{
					App.Platform.SetClipboardText(uniquePlayerKey);
				};
			}
			menu.SelfActive = menu.MenuBox.Children.Count > 0;
			if (isAIPlayer)
			{
				_aiDropList = new DropList();
				_aiDropList.IgnoreInLayout = true;
				_aiDropList.PercentileWidth = 70f;
				_aiDropList.Right = menu.Left - 10f;
				_aiDropList.Height = 28f;
				_aiDropList.SelfInputActive = isLocalMachineHost;
				AddChild(_aiDropList);
				ID<ShipAIRules>? defaultAI = null;
				foreach (KeyValuePair<ID<ShipAIRules>, ShipAIRules> item in GameApp.Rules.ShipAIs.Where((KeyValuePair<ID<ShipAIRules>, ShipAIRules> kvp) => kvp.Value.IsAvailableInMultiplayer))
				{
					ID<ShipAIRules> aiID;
					ShipAIRules ai;
					(aiID, ai) = item;
					ListItem li = new ListItem
					{
						TextProvider = ai.NameKey,
						UserData = aiID
					};
					_aiDropList.AddChild(li);
					if (ai.IsMultiplayerDefault)
					{
						li.IsSelected = true;
						defaultAI = aiID;
					}
					if (isLocalMachineHost)
					{
						li.Selected += delegate
						{
							playerWidget._gss._setAITypeRpc(playerWidget.PlayerID, aiID);
						};
					}
				}
				AIType = defaultAI;
			}
			Ships = new LayoutBox<ShipButton, Widget>();
			Ships.NineSlice.Flags = NineSliceFlags.None;
			Ships.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			Ships.Children.LayoutAlgorithm = LayoutAlgorithms.TileTopLeftHorizontalWrap;
			Ships.Children.WidgetPadding = new Vector2(10f, 10f);
			AddChild(Ships);
			for (int i2 = 0; i2 < 5; i2++)
			{
				ShipButton sb = new ShipButton(gss, this);
				Ships.AddChild(sb);
			}
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
			Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(100f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			})
			{
				InTime = 0.2f,
				OutTime = 0.2f,
				DontAnimateAtFull = true
			});
			if (!isHostPlayer && !isAIPlayer)
			{
				IsReady = false;
			}
			RefreshMaxShips();
			RefreshPreviewShips();
			RefreshAssignableShips();
			RefreshAddShipButton();
			RefreshFundsLabel();
			RefreshTeamToggles();
			void _AddTeamToggle(int t)
			{
				MenuToggleItem toggle = menu.AddToggleItem(ToggleButton.Style.Radio, "");
				toggle.IsSelected = t == playerWidget.Team;
				toggle.SelectionController.EnableSelect = false;
				toggle.SelectionController.EnableDeselect = false;
				toggle.Clicked += delegate
				{
					if (t != playerWidget.Team)
					{
						playerWidget._gss._setTeamRpc(playerWidget.PlayerID, t);
					}
				};
				playerWidget._teamToggles.Add(t, toggle);
			}
			void _ToggleBanPlayer(object? sender, EventArgs e)
			{
				if (banToggle.IsSelected)
				{
					Settings.BannedPlayers.Add(playerWidget.UniquePlayerKey);
				}
				else
				{
					Settings.BannedPlayers.Remove(playerWidget.UniquePlayerKey);
				}
			}
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this GameSetupScreen.
		/// </summary>
		public void Dispose()
		{
			foreach (ShipButton sb in Ships.Children)
			{
				sb.Dispose();
			}
		}

		/// <summary>
		/// Refreshes whether the ships and funds remaining can be seen.
		/// </summary>
		public void RefreshPreviewShips()
		{
			bool show = Team != -5 && _gss._curModeConfigGui.CanSeePlayerShips(this);
			Ships.SelfActive = show;
			_fundsLbl.SelfActive = show;
		}

		/// <summary>
		/// Refreshes whether the ships of this player can be assigned by the local player.
		/// </summary>
		public void RefreshAssignableShips()
		{
			bool assignable = _gss._curModeConfigGui.CanAssignPlayerShips(this);
			foreach (ShipButton sb in Ships.Children)
			{
				sb.AllowAssignment = assignable;
			}
		}

		/// <summary>
		/// Refreshes how many ship buttons are displayed.
		/// </summary>
		public void RefreshMaxShips()
		{
			int maxShips = _gss._curModeConfigGui.GetMaxShipsForPlayer(this);
			for (int i = 0; i < Ships.Children.Count; i++)
			{
				Ships.Children[i].SelfActive = i < maxShips;
			}
			RefreshFundsLabel();
		}

		/// <summary>
		/// Updates the position and availability of the add ship button.
		/// </summary>
		public void RefreshAddShipButton()
		{
			int index = Ships.Children.FindLastIndex((ShipButton sb) => sb.HasShip) + 1;
			for (int i = 0; i < Ships.Children.Count; i++)
			{
				Ships.Children[i].IsFirstEmpty = i == index;
			}
		}

		/// <summary>
		/// Refreshes the label that displays the player's remaining funds.
		/// </summary>
		public void RefreshFundsLabel()
		{
			if (Team != -5)
			{
				_fundsLbl.Text = _gss._curModeConfigGui.GetPlayerRemainingFundsText(this, out ITextProvider tooltip);
				_fundsLbl.ToolTips.TextProvider = tooltip;
			}
		}

		/// <summary>
		/// Refreshes the availability of the team toggles.
		/// </summary>
		public void RefreshTeamToggles()
		{
			if (_teamToggles == null)
			{
				return;
			}
			foreach (var (team, item) in _teamToggles)
			{
				item.SelfActive = _gss._curModeConfigGui.CanSeeTeam(team);
				item.SelfInputActive = _gss._curModeConfigGui.CanPlayerJoinTeam(this, team, requestedByHost: true);
				if (team == -5)
				{
					item.TextProvider = Strings.KeyString("GameSetupScreen/Observers");
				}
				else
				{
					item.TextProvider = _gss._curModeConfigGui.GetTeamName(team);
				}
			}
			WidgetChildren<Widget> separatorParent = (WidgetChildren<Widget>)_teamToggleSeparator.Parent;
			_teamToggleSeparator.SelfActive = separatorParent[separatorParent.Count - 1] != _teamToggleSeparator && _teamToggles.Values.Any((MenuToggleItem tt) => tt.SelfActive);
		}

		/// <summary>
		/// Displays the latency for this player.
		/// </summary>
		public void DisplayLatency(Time latency)
		{
			_latencyImg.Sprite.CopySpriteFrom(GameApp.Rules.Menus.GetLatencyLevel(latency).Sprite);
			_latencyImg.ToolTips.Text = Strings.FormatText("LobbyScreen/LatencyFmt", (int)latency.Milliseconds);
		}

		/// <summary>
		/// Returns the cost of the ship at the specified index.
		/// </summary>
		int MPModeConfigGui.IPlayerInfo.GetShipCost(int shipIndex)
		{
			return Ships.Children[shipIndex].ShipCost;
		}

		/// <summary>
		/// Called when the host clicks to kick this player out of the game.
		/// </summary>
		private void OnKickPlayerClicked(object? sender, EventArgs? e)
		{
			if (!_gss._connections.Contains(PlayerID))
			{
				return;
			}
			using MessageData data = MessageData.Alloc();
			App.BinarySerializer.Write(data.GetWriter(), HostDisconnectReason.Kicked);
			_gss._connections.CloseConnection(PlayerID, data);
		}

		/// <summary>
		/// Called when the host clicks to kick and ban a player from the game.
		/// </summary>
		private async void OnBanPlayerHostClicked(object? sender, EventArgs e)
		{
			if (await TwoButtonDialog.Show(Strings.GetText("GameSetupScreen/BanConfirmHost")) == TwoButtonDialog.DialogResponse.Option1)
			{
				OnKickPlayerClicked(null, null);
				Settings.BannedPlayers.Add(UniquePlayerKey);
				_gss._lobbyPlayersBox?.RefreshBannedAndMuted();
			}
		}

		/// <summary>
		/// Called when the host clicks to remove this A.I. player from the game.
		/// </summary>
		private void OnRemoveAIClicked(object? sender, EventArgs e)
		{
			_gss._removePlayerRpc(PlayerID, PlayerLeaveCause.Kicked, arg3: false, arg4: true);
		}

		/// <summary>
		/// Called when this player has been muted.
		/// </summary>
		private void OnMuted(object? sender, EventArgs e)
		{
			Settings.MutedPlayers.Add(UniquePlayerKey);
			_gss._lobbyPlayersBox?.RefreshBannedAndMuted();
		}

		/// <summary>
		/// Called when this player has been unmuted.
		/// </summary>
		private void OnUnmuted(object? sender, EventArgs e)
		{
			Settings.MutedPlayers.Remove(UniquePlayerKey);
			_gss._lobbyPlayersBox?.RefreshBannedAndMuted();
		}
	}

	/// <summary>
	/// Allows the local player to select a ship and displays the selected ship to all players.
	/// </summary>
	private class ShipButton : SimpleBox, IDisposable
	{
		private readonly GameSetupScreen _gss;

		private readonly PlayerWidget _pw;

		private readonly ImageButton _shipBtn;

		private readonly Halfling.Gui.Button _addBtn;

		private readonly ImageButton _delBtn;

		private Texture? _iconTex;

		private int _index => _pw.Ships.Children.IndexOf(this);

		/// <summary>
		/// Gets or sets whether this button can be used to assign ships for the local player.
		/// </summary>
		public bool AllowAssignment
		{
			private get;
			set
			{
				field = value;
				if (HasShip)
				{
					_shipBtn.SelfInputActive = value;
					_delBtn.SelfActive = value;
				}
				else if (value)
				{
					_addBtn.SelfActive = IsFirstEmpty;
					_shipBtn.SelfActive = !IsFirstEmpty;
				}
				else
				{
					_addBtn.SelfActive = false;
					_shipBtn.SelfActive = true;
				}
			}
		}

		/// <summary>
		/// Gets or sets whether this is the first empty ship button.
		/// </summary>
		public bool IsFirstEmpty
		{
			private get;
			set
			{
				field = value;
				if (!HasShip && AllowAssignment)
				{
					_addBtn.SelfActive = value;
					_shipBtn.SelfActive = !value;
				}
			}
		}

		/// <summary>
		/// Gets whether this ShipButton currently has a ship set on it.
		/// </summary>
		public bool HasShip { get; private set; }

		/// <summary>
		/// Gets the name of the ship shown on this ShipButton.
		/// </summary>
		public string? ShipName { get; private set; }

		/// <summary>
		/// Gets the cost of the ship shown on this ShipButton.
		/// </summary>
		public int ShipCost { get; private set; }

		/// <summary>
		/// Gets or sets the data for the ship set on this ShipButton.
		/// </summary>
		public byte[]? ShipData { get; set; }

		/// <summary>
		/// Gets or sets the actual loaded ship for the ship set on this ShipButton.
		/// </summary>
		public Ship? LoadedShip { get; set; }

		/// <summary>
		/// Gets or sets the key that uniquely identifies the chosen ship.
		/// </summary>
		public uint? ShipKey { get; private set; }

		/// <summary>
		/// Gets or sets the data for the ship's icon.
		/// </summary>
		public byte[]? IconData { get; set; }

		/// <summary>
		/// Creates a new ShipButton.
		/// </summary>
		public ShipButton(GameSetupScreen gss, PlayerWidget pw)
		{
			if (gss == null)
			{
				throw new ArgumentNullException("gss");
			}
			if (pw == null)
			{
				throw new ArgumentNullException("pw");
			}
			_gss = gss;
			_pw = pw;
			NineSlice.Flags = NineSliceFlags.None;
			Size = new Vector2(64f, 64f);
			_shipBtn = new ImageButton();
			_shipBtn.SelfInputActive = false;
			_shipBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_shipBtn.Clicked += OnAddOrChangeClicked;
			AddChild(_shipBtn);
			_addBtn = new Halfling.Gui.Button();
			_addBtn.SelfActive = false;
			_addBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_addBtn.TextProvider = Strings.KeyString("GameSetupScreen/AddShip");
			_addBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/AddShipTip");
			_addBtn.StateNormalTextRenderer.FontSize = 32;
			_addBtn.StateHighlightedTextRenderer.FontSize = 32;
			_addBtn.StatePressedTextRenderer.FontSize = 32;
			_addBtn.StateDisabledTextRenderer.FontSize = 32;
			_addBtn.Clicked += OnAddOrChangeClicked;
			AddChild(_addBtn);
			_delBtn = new ImageButton(WidgetRules.Instance.WindowBox.CloseButton);
			_delBtn.SelfActive = false;
			_delBtn.AnchorRect = AnchorPresets.TopRight;
			_delBtn.Rect = new Rect(-26f, 2f, 24f, 24f);
			_delBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/RemoveShipTip");
			_delBtn.Clicked += OnRemoveClicked;
			_delBtn.InputDeactivated += delegate
			{
				_delBtn.ImageSprite.SelfActive = false;
			};
			_delBtn.InputActivated += delegate
			{
				_delBtn.ImageSprite.SelfActive = true;
			};
			AddChild(_delBtn);
		}

		/// <summary>
		/// Releases the unmanaged resources allocated by this ShipButton.
		/// </summary>
		public void Dispose()
		{
			_iconTex?.Dispose();
			LoadedShip?.Dispose();
		}

		/// <summary>
		/// Sets the ship to be shown on this ShipButton.
		/// </summary>
		public void SetShip(TextureData shipIcon, string shipName, int shipCost, uint shipKey)
		{
			if (shipIcon == null)
			{
				throw new ArgumentNullException("shipIcon");
			}
			if (shipName == null)
			{
				throw new ArgumentNullException("shipName");
			}
			_iconTex?.Dispose();
			_iconTex = App.Graphics.Textures.Create(shipIcon, TextureSampleMode.Point);
			_shipBtn.ImageSprite.CopySpriteFrom(_iconTex);
			_shipBtn.ToolTips.Text = "<b>" + StringTools.EscapeForXml(shipName) + "</b>\n" + shipCost.ToXmlCostString();
			_shipBtn.ToolTips.InputDisabledText = _shipBtn.ToolTips.Text;
			_shipBtn.SelfActive = true;
			_shipBtn.SelfInputActive = AllowAssignment;
			_delBtn.SelfActive = AllowAssignment;
			_addBtn.SelfActive = false;
			HasShip = true;
			ShipName = shipName;
			ShipCost = shipCost;
			ShipKey = shipKey;
			LoadedShip?.Dispose();
			LoadedShip = null;
			IsFirstEmpty = false;
		}

		/// <summary>
		/// Clears the ship shown on this ShipButton, if any.
		/// </summary>
		public void ClearShip()
		{
			if (HasShip)
			{
				_shipBtn.ImageSprite.CopySpriteFrom(null);
				_iconTex?.Dispose();
				_iconTex = null;
				_shipBtn.ToolTips.Text = null;
				_shipBtn.ToolTips.InputDisabledText = null;
				_shipBtn.SelfInputActive = false;
				_delBtn.SelfActive = false;
				ShipKey = null;
				HasShip = false;
				LoadedShip?.Dispose();
				LoadedShip = null;
				if (AllowAssignment && IsFirstEmpty)
				{
					_shipBtn.SelfActive = false;
					_addBtn.SelfActive = true;
				}
			}
		}

		/// <summary>
		/// Called when the local player clicks to add or change a ship.
		/// </summary>
		private async void OnAddOrChangeClicked(object? sender, EventArgs e)
		{
			int remaining = _gss._curModeConfigGui.GetPlayerRemainingFunds(_pw);
			if (HasShip && remaining < int.MaxValue)
			{
				remaining += ShipCost;
			}
			uint? shipKey = (HasShip ? ShipKey : ((uint?)null));
			Range<int> valueRange = _gss._curModeConfigGui.GetShipValueRange(_pw, _index);
			string filename = await ShipLibraryDialog.Show((remaining < int.MaxValue) ? ShipDialogMode.Buy : ShipDialogMode.Load, null, valueRange.Min, Mathx.Min(remaining, valueRange.Max), _gss._curModeConfigGui.IncludeShipTechsCost());
			if (filename == null)
			{
				return;
			}
			_gss._shipLoadsInProgress++;
			Ship ship = await Task.Run(() => Ship.TryLoad(filename, showErrorDialog: true, 0, blueprintsOnly: true));
			try
			{
				_gss._shipLoadsInProgress--;
				if (ship == null)
				{
					return;
				}
				if (!_gss._curModeConfigGui.IsShipLegal(_pw, _index, ship))
				{
					OneButtonDialog.Show(Strings.GetText("GameSetupScreen/InvalidShip"));
					return;
				}
				byte[] shipData = null;
				byte[] iconData = null;
				_gss._shipLoadsInProgress++;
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
				_gss._shipLoadsInProgress--;
				_gss._requestAddShipRpc(_pw.PlayerID, shipKey, shipData, iconData, ship.Metadata.PlainShipName, RpcReceivers.Server);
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
		/// Called when the player clicks to remove this ship.
		/// </summary>
		private void OnRemoveClicked(object? sender, EventArgs e)
		{
			_gss._requestRemoveShipRpc(_pw.PlayerID, ShipKey.Value, RpcReceivers.Server);
		}
	}

	/// <summary>
	/// Indicates why the client was disconnected from the host.
	/// </summary>
	private enum HostDisconnectReason : byte
	{
		/// <summary>
		/// The host canceled the game.
		/// </summary>
		Canceled,
		/// <summary>
		/// The host kicked the player out of the game.
		/// </summary>
		Kicked,
		/// <summary>
		/// The connection with the host was lost.
		/// </summary>
		ConnectionLost
	}

	private const float LATENCY_UPDATE_SECONDS = 1f;

	private static readonly Time HOST_COUNTDOWN = 15f;

	private const int MAX_FAILED_PASSWORD_ATTEMPTS = 5;

	private readonly ConnectionSet<RemoteConnection> _connections = new ConnectionSet<RemoteConnection>();

	private readonly ILobbyProvider _lobbyProvider;

	private readonly ChannelCombiner _combiner;

	private readonly ChannelSplitter8 _splitter;

	private readonly RpcReflector _rpcReflector;

	private readonly Halfling.Gui.Button _matchResultsBtn;

	private readonly Image _modeIcon;

	private readonly Halfling.Gui.Label _gameName;

	private readonly Halfling.Gui.Label _playersLbl;

	private readonly ChatBox _gameChatBox;

	private readonly ChatBox? _lobbyChatBox;

	private readonly PlayerListBox? _lobbyPlayersBox;

	private readonly Halfling.Gui.Button? _startBtn;

	private readonly Halfling.Gui.Button? _readyBtn;

	private readonly Halfling.Gui.Button? _cancelReadyBtn;

	private readonly Halfling.Gui.Button? _countdownBtn;

	private readonly Halfling.Gui.Button? _cancelCountdownBtn;

	private readonly Halfling.Gui.Label _countdownLbl;

	private readonly ToggleButton _closeBtn;

	private readonly ScrollBox _optionsBox;

	private readonly TextEditField? _password;

	private readonly Halfling.Gui.Button? _addAIBtn;

	private readonly Wrapper<string?> _gameMode;

	private MPModeConfigGui? _curModeConfigGui;

	private readonly ScrollBox _playersBox;

	private readonly Dictionary<int, TeamWidget> _teamWidgets = new Dictionary<int, TeamWidget>();

	private readonly Dictionary<MessengerID, PlayerWidget> _playersByID = new Dictionary<MessengerID, PlayerWidget>();

	private readonly Dictionary<int, List<PlayerWidget>> _playersByTeam = new Dictionary<int, List<PlayerWidget>>();

	private readonly HashSet<(MessengerID PlayerID, PlayerLeaveCause Cause)> _removePlayersWhenPushed = new HashSet<(MessengerID, PlayerLeaveCause)>();

	private bool _startingGame;

	private bool _startedGame;

	private Time? _hostCountdown;

	private Time _nextLatencyUpdateTime;

	private uint _nextShipKey;

	private Action<MessengerID>? _onSendingInitGameState;

	private IAppState? _matchResults;

	private Action? _disposeMatchResults;

	private bool _needsUpdateLobbyGameInfo;

	private int _shipLoadsInProgress;

	private bool _disposed;

	private bool _fullyPushed;

	private readonly Dictionary<string, int> _failedPasswordAttempts = new Dictionary<string, int>();

	private EventHandler<MPModeConfigGui.PlayerEventArgs>? e_playerAdded;

	private EventHandler<MPModeConfigGui.PlayerEventArgs>? e_playerRemoved;

	/// <summary>
	/// Starts the multiplayer game.
	/// </summary>
	[RpcInvoker("LaunchGameRpc")]
	private RpcActionInvoker _launchGameRpc;

	/// <summary>
	/// Sets or clears the number of seconds remaining in the countdown.
	/// </summary>
	[RpcInvoker("SetCountdownRpc")]
	private RpcActionInvoker<int?> _setCountdownRpc;

	/// <summary>
	/// Starts a replay using the specified replay file.
	/// </summary>
	[RpcInvoker("StartReplayRpc")]
	private RpcActionInvoker<byte[], bool> _startReplayRpc;

	/// <summary>
	/// Sets the name of the game.
	/// </summary>
	[RpcInvoker("SetGameNameRpc")]
	private RpcActionInvoker<string> _setGameNameRpc;

	/// <summary>
	/// Adds a player to the game.
	/// </summary>
	[RpcInvoker("AddPlayerRpc")]
	private RpcActionInvoker<MessengerID, string, string, int, bool, bool> _addPlayerRpc;

	/// <summary>
	/// Removes the specified player from the game.
	/// </summary>
	[RpcInvoker("RemovePlayerRpc")]
	private RpcActionInvoker<MessengerID, PlayerLeaveCause, bool, bool> _removePlayerRpc;

	/// <summary>
	/// Makes a request to the server to change the calling player's name.
	/// </summary>
	[RpcInvoker("RequestNameChangeRpc")]
	private RpcActionInvoker<string> _requestNameChangeRpc;

	/// <summary>
	/// Sets the name of the specified player.
	/// </summary>
	[RpcInvoker("SetPlayerNameRpc")]
	private RpcActionInvoker<MessengerID, string> _setPlayerNameRpc;

	/// <summary>
	/// Makes a request to the server to set the ready status of the calling player.
	/// </summary>
	[RpcInvoker("RequestSetReadyRpc")]
	private RpcActionInvoker<bool> _requestSetReadyRpc;

	/// <summary>
	/// Sets whether the specified player is ready to start the game.
	/// </summary>
	[RpcInvoker("SetReadyRpc")]
	private RpcActionInvoker<MessengerID, bool> _setReadyRpc;

	/// <summary>
	/// Changes the ready state of all players to not ready.
	/// </summary>
	[RpcInvoker("SetAllPlayersNotReadyRpc")]
	private RpcActionInvoker<bool> _setAllPlayersNotReadyRpc;

	/// <summary>
	/// Called after the game mode has been changed and all new mode settings have been sent.
	/// </summary>
	[RpcInvoker("OnAfterGameModeChangedRpc")]
	private RpcActionInvoker _onAfterGameModeChangedRpc;

	/// <summary>
	/// Makes a request to the server to add the specified ship for the calling player.
	/// </summary>
	[RpcInvoker("RequestAddShipRpc")]
	private RpcActionInvoker<MessengerID, uint?, byte[], byte[], string> _requestAddShipRpc;

	/// <summary>
	/// Sets the ship shown in the specified slot for the specified player.
	/// </summary>
	[RpcInvoker("SetShipRpc")]
	private RpcActionInvoker<MessengerID, int, byte[], string, int, uint> _setShipRpc;

	/// <summary>
	/// Makes a request to the server to remove the specified ship for the calling player.
	/// </summary>
	[RpcInvoker("RequestRemoveShipRpc")]
	private RpcActionInvoker<MessengerID, uint> _requestRemoveShipRpc;

	/// <summary>
	/// Removes the ship shown in the specified slot of the specified player.
	/// </summary>
	[RpcInvoker("RemoveShipRpc")]
	private RpcActionInvoker<MessengerID, int> _removeShipRpc;

	/// <summary>
	/// Makes a request to the server for the calling player to join the specified team.
	/// </summary>
	[RpcInvoker("RequestJoinTeamRpc")]
	private RpcActionInvoker<int> _requestJoinTeamRpc;

	/// <summary>
	/// Sets the team to which the specified player belongs.
	/// </summary>
	[RpcInvoker("SetTeamRpc")]
	private RpcActionInvoker<MessengerID, int> _setTeamRpc;

	/// <summary>
	/// Sets the type of AI that an AI player uses.
	/// </summary>
	[RpcInvoker("SetAITypeRpc")]
	private RpcActionInvoker<MessengerID, ID<ShipAIRules>?> _setAITypeRpc;

	/// <summary>
	/// Displays the latency for the specified player.
	/// </summary>
	[RpcInvoker("DisplayLatencyRpc")]
	private RpcActionInvoker<MessengerID, Time> _displayLatencyRpc;

	[MemberNotNullWhen(true, new string[] { "_startBtn", "_countdownBtn", "_cancelCountdownBtn", "_password", "_addAIBtn" })]
	[MemberNotNullWhen(false, new string[] { "_readyBtn", "_cancelReadyBtn" })]
	private bool _isHost
	{
		[MemberNotNullWhen(true, new string[] { "_startBtn", "_countdownBtn", "_cancelCountdownBtn", "_password", "_addAIBtn" })]
		[MemberNotNullWhen(false, new string[] { "_readyBtn", "_cancelReadyBtn" })]
		get;
	}

	/// <summary>
	/// Gets the menu rules.
	/// </summary>
	public MenuRules Rules => GameApp.Rules.Menus;

	/// <summary>
	/// Gets the MenuBackground displayed behind the user interface.
	/// </summary>
	public MenuBackground Background { get; }

	/// <summary>
	/// Gets the ListDataSource that stores the chat messages.
	/// </summary>
	public ListDataSource<ChatRecord> ChatMessages => _gameChatBox.Messages;

	/// <summary>
	/// Gets whether the local player is the game host.
	/// </summary>
	bool MPModeConfigGui.IGameInfo.IsHost => _isHost;

	/// <summary>
	/// Gets whether the mode is only be created for prototype purposes.
	/// </summary>
	bool MPModeConfigGui.IGameInfo.IsPrototype => false;

	/// <summary>
	/// Gets the RpcManager that can be used to register custom RPC calls.
	/// </summary>
	RpcManager MPModeConfigGui.IGameInfo.RpcManager => _rpcReflector.Manager;

	/// <summary>
	/// Gets the IPlayerInfo object that provides information about the local player.
	/// </summary>
	MPModeConfigGui.IPlayerInfo? MPModeConfigGui.IGameInfo.LocalPlayer
	{
		get
		{
			_playersByID.TryGetValue(GameApp.Messenger.UniqueID, out PlayerWidget pw);
			return pw;
		}
	}

	/// <summary>
	/// Gets all of the players currently in the multiplayer game.
	/// </summary>
	IEnumerable<MPModeConfigGui.IPlayerInfo> MPModeConfigGui.IGameInfo.Players => _playersByID.Values;

	/// <summary>
	/// Called when a player has been added to the game.
	/// </summary>
	event EventHandler<MPModeConfigGui.PlayerEventArgs> MPModeConfigGui.IGameInfo.PlayerAdded
	{
		add
		{
			e_playerAdded = (EventHandler<MPModeConfigGui.PlayerEventArgs>)Delegate.Combine(e_playerAdded, value);
		}
		remove
		{
			e_playerAdded = (EventHandler<MPModeConfigGui.PlayerEventArgs>)Delegate.Remove(e_playerAdded, value);
		}
	}

	/// <summary>
	/// Called when a player has been removed from the game.
	/// </summary>
	event EventHandler<MPModeConfigGui.PlayerEventArgs> MPModeConfigGui.IGameInfo.PlayerRemoved
	{
		add
		{
			e_playerRemoved = (EventHandler<MPModeConfigGui.PlayerEventArgs>)Delegate.Combine(e_playerRemoved, value);
		}
		remove
		{
			e_playerRemoved = (EventHandler<MPModeConfigGui.PlayerEventArgs>)Delegate.Remove(e_playerRemoved, value);
		}
	}

	/// <summary>
	/// Creates a new GameSetupScreen.
	/// </summary>
	public GameSetupScreen(RemoteConnection? hostConnection, ILobbyProvider lobbyProvider, MenuBackground background, ListDataSource<ChatRecord>? lobbyChatMessages)
	{
		GameSetupScreen gameSetupScreen = this;
		if (background == null)
		{
			throw new ArgumentNullException("background");
		}
		Settings.PlayerNameOverrideChanged += OnLocalPlayerNameChanged;
		AutoClear = false;
		_lobbyProvider = lobbyProvider;
		_isHost = hostConnection == null;
		if (hostConnection != null)
		{
			_connections.Add(hostConnection);
		}
		_combiner = new ChannelCombiner();
		_splitter = new ChannelSplitter8(_combiner);
		_splitter.ThrowIfChannelNotOpen = false;
		_rpcReflector = new RpcReflector(GameApp.Messenger, _splitter.OpenChannel(4), App.BinarySerializer, _isHost);
		_rpcReflector.RegisterRpcsFor(this);
		Background = background;
		AddChild(background);
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		ToolTipBox toolTipAbove = new ToolTipBox(toolTip);
		toolTipAbove.TooltipLabel.ToolTipDisplayController.SourceCorner = Corner.TopLeft;
		toolTipAbove.TooltipLabel.ToolTipDisplayController.ToolTipCorner = Corner.BottomLeft;
		toolTipAbove.TooltipLabel.ToolTipDisplayController.PositionOffset = new Vector2(0f, -5f);
		AddDropTarget(toolTipAbove);
		LayoutBox layout = new LayoutBox();
		layout.AnchorRect = AnchorPresets.Fill;
		layout.NineSlice.Flags = NineSliceFlags.None;
		AddChild(layout);
		LayoutBox topBox = new LayoutBox();
		topBox.DockMode = DockMode.Top;
		topBox.Height = 49f;
		topBox.AnchorRect = AnchorPresets.TopStretch;
		topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		topBox.DockedChildren.WidgetPadding = new Vector2(7f);
		WidgetRules.AddBlur(topBox);
		layout.DockedChildren.Add(topBox);
		ImageButton backBtn = new ImageButton(Rules.BackIcon, WidgetRules.Instance.MainMenuIconButton);
		backBtn.Hotkey = Inputs.General.Cancel;
		backBtn.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		backBtn.DockMode = DockMode.Left;
		backBtn.TextProvider = (_isHost ? Strings.KeyString("GameSetupScreen/CancelGame") : Strings.KeyString("GameSetupScreen/LeaveGame"));
		topBox.DockedChildren.Add(backBtn);
		backBtn.Clicked += OnBackClicked;
		_matchResultsBtn = new Halfling.Gui.Button(WidgetRules.Instance.MainMenuButton);
		_matchResultsBtn.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		_matchResultsBtn.DockMode = DockMode.Right;
		_matchResultsBtn.TextProvider = Strings.KeyString("GameSetupScreen/MatchResults");
		_matchResultsBtn.SelfActive = false;
		topBox.DockedChildren.Add(_matchResultsBtn);
		_matchResultsBtn.Clicked += OnMatchResultsClicked;
		string lobbyName = lobbyProvider.LobbyName;
		if (lobbyName != null)
		{
			Halfling.Gui.Label lobbyNameLbl = new Halfling.Gui.Label();
			lobbyNameLbl.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
			lobbyNameLbl.Text = lobbyName;
			lobbyNameLbl.TextRenderer.FontSize = 28;
			lobbyNameLbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			lobbyNameLbl.AutoSize.Anchor = new Vector2(0.5f);
			topBox.Components.Add(new WidgetSingleChild<Halfling.Gui.Label>(topBox.DockedChildren.RectProvider, lobbyNameLbl));
		}
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 49f;
		bottomBox.NineSlice.Flags = NineSliceFlags.Top | NineSliceFlags.Center;
		bottomBox.DockedChildren.WidgetPadding = new Vector2(7f);
		WidgetRules.AddBlur(bottomBox);
		layout.DockedChildren.Add(bottomBox);
		ImageButton settingsBtn = new ImageButton(Rules.SettingsIcon, WidgetRules.Instance.MainMenuIconButton);
		settingsBtn.DockMode = DockMode.Left;
		settingsBtn.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		settingsBtn.TextProvider = Strings.KeyString("TitleScreen/Settings");
		settingsBtn.Clicked += OnSettingsClicked;
		bottomBox.DockedChildren.Add(settingsBtn);
		LayoutBox centerColumn = new LayoutBox();
		centerColumn.NineSlice.Flags = NineSliceFlags.None;
		centerColumn.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
		centerColumn.Left = -502f;
		centerColumn.Right = 502f;
		centerColumn.DockedChildren.BorderPadding = new Borders(10f);
		centerColumn.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		centerColumn.DockedChildren.RemainderPadding = new Borders(0f, 10f, 10f, 0f);
		layout.AddChild(centerColumn);
		LayoutBox nameBox = new LayoutBox();
		nameBox.NineSlice.Flags = NineSliceFlags.None;
		nameBox.DockMode = DockMode.Top;
		nameBox.Height = 36f;
		nameBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		nameBox.Children.WidgetPadding = new Vector2(10f, 10f);
		nameBox.DockedChildren.BorderPadding = new Borders(0f, 0f, 10f, 0f);
		centerColumn.DockedChildren.Add(nameBox);
		_modeIcon = new Image();
		_modeIcon.Width = 32f;
		_modeIcon.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		nameBox.AddChild(_modeIcon);
		_gameName = new Halfling.Gui.Label();
		string localPlayerName = GameApp.Instance.GetLocalPlayerName();
		_gameName.Text = (_isHost ? Strings.FormatText("Multiplayer/DefaultGameNameFmt", localPlayerName) : "");
		_gameName.TextRenderer.FontSize = 28;
		_gameName.TextRenderer.FontStyle = FontStyle.Bold;
		_gameName.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_gameName.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		nameBox.AddChild(_gameName);
		if (_isHost)
		{
			Halfling.Gui.Button changeNameBtn = new Halfling.Gui.Button();
			changeNameBtn.TextProvider = Strings.KeyString("GameSetupScreen/ChangeGameName");
			changeNameBtn.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
			changeNameBtn.AutoSize.WidthPadding = 20f;
			changeNameBtn.Clicked += OnChangeGameNameClicked;
			nameBox.AddChild(changeNameBtn);
			if (GameApp.IsDeveloperMode)
			{
				Halfling.Gui.Button loadReplayBtn = new Halfling.Gui.Button();
				loadReplayBtn.Text = "Load Replay (Debug)";
				loadReplayBtn.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
				loadReplayBtn.AutoSize.WidthPadding = 20f;
				loadReplayBtn.Clicked += OnLoadReplayClicked;
				nameBox.AddChild(loadReplayBtn);
			}
		}
		_playersLbl = new Halfling.Gui.Label();
		_playersLbl.TextRenderer.HAlignment = HAlignment.Right;
		_playersLbl.TextRenderer.VAlignment = VAlignment.Bottom;
		_playersLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_playersLbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		_playersLbl.DockMode = DockMode.Right;
		nameBox.DockedChildren.Add(_playersLbl);
		LayoutBox rightBox = new LayoutBox();
		rightBox.DockMode = DockMode.Right;
		rightBox.Width = 432f;
		rightBox.NineSlice.Flags = NineSliceFlags.None;
		rightBox.DockedChildren.RemainderPadding = new Borders(0f, 0f, 0f, 10f);
		rightBox.DockedChildren.WidgetPadding = new Vector2(0f, 10f);
		centerColumn.DockedChildren.Add(rightBox);
		LayoutBox rightBottomBox = new LayoutBox();
		rightBottomBox.DockMode = DockMode.Bottom;
		rightBottomBox.Height = 64f;
		rightBottomBox.NineSlice.Flags = NineSliceFlags.None;
		rightBox.DockedChildren.Add(rightBottomBox);
		_countdownLbl = new Halfling.Gui.Label();
		_countdownLbl.SelfActive = false;
		_countdownLbl.DockMode = DockMode.Right;
		_countdownLbl.AutoSize.AutoWidthMode = Halfling.Gui.AutoSizeMode.Enable;
		_countdownLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		_countdownLbl.TextRenderer.XmlFormatting = true;
		_countdownLbl.TextRenderer.Padding = new Borders(10f, 0f, 0f, 0f);
		rightBottomBox.DockedChildren.Add(_countdownLbl);
		if (_isHost)
		{
			_startBtn = new Halfling.Gui.Button(WidgetRules.Instance.GoodButton);
			_startBtn.SelfActive = false;
			_startBtn.AnchorRect = AnchorPresets.Fill;
			_startBtn.TextProvider = Strings.KeyString("GameSetupScreen/Start");
			_startBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/StartTip");
			_startBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("GameSetupScreen/CantStartTip");
			_startBtn.ToolTipDisplay = toolTipAbove;
			_startBtn.StateNormalTextRenderer.FontSize = 28;
			_startBtn.StateHighlightedTextRenderer.FontSize = 28;
			_startBtn.StatePressedTextRenderer.FontSize = 28;
			_startBtn.StateDisabledTextRenderer.FontSize = 28;
			_startBtn.Clicked += OnStartClicked;
			rightBottomBox.AddChild(_startBtn);
			_countdownBtn = new Halfling.Gui.Button();
			_countdownBtn.SelfInputActive = false;
			_countdownBtn.AnchorRect = AnchorPresets.Fill;
			_countdownBtn.TextProvider = Strings.KeyString("GameSetupScreen/StartCountdown");
			_countdownBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/StartCountdownTip");
			_countdownBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("GameSetupScreen/CantStartCountdownTip");
			_countdownBtn.ToolTipDisplay = toolTipAbove;
			_countdownBtn.StateNormalTextRenderer.FontSize = 28;
			_countdownBtn.StateHighlightedTextRenderer.FontSize = 28;
			_countdownBtn.StatePressedTextRenderer.FontSize = 28;
			_countdownBtn.StateDisabledTextRenderer.FontSize = 28;
			_countdownBtn.Clicked += OnStartCountdownClicked;
			rightBottomBox.AddChild(_countdownBtn);
			_cancelCountdownBtn = new Halfling.Gui.Button(WidgetRules.Instance.BadButton);
			_cancelCountdownBtn.SelfActive = false;
			_cancelCountdownBtn.AnchorRect = AnchorPresets.Fill;
			_cancelCountdownBtn.TextProvider = Strings.KeyString("GameSetupScreen/CancelCountdown");
			_cancelCountdownBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/CancelCountdownTip");
			_cancelCountdownBtn.ToolTipDisplay = toolTipAbove;
			_cancelCountdownBtn.StateNormalTextRenderer.FontSize = 28;
			_cancelCountdownBtn.StateHighlightedTextRenderer.FontSize = 28;
			_cancelCountdownBtn.StatePressedTextRenderer.FontSize = 28;
			_cancelCountdownBtn.StateDisabledTextRenderer.FontSize = 28;
			_cancelCountdownBtn.Clicked += OnCancelCountdownClicked;
			rightBottomBox.AddChild(_cancelCountdownBtn);
		}
		else
		{
			_readyBtn = new Halfling.Gui.Button(WidgetRules.Instance.GoodButton);
			_readyBtn.SelfInputActive = false;
			_readyBtn.AnchorRect = AnchorPresets.Fill;
			_readyBtn.TextProvider = Strings.KeyString("GameSetupScreen/Ready");
			_readyBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/ReadyTip");
			_readyBtn.ToolTips.InputDisabledTextProvider = Strings.KeyString("GameSetupScreen/CantReadyTip");
			_readyBtn.ToolTipDisplay = toolTipAbove;
			_readyBtn.StateNormalTextRenderer.FontSize = 28;
			_readyBtn.StateHighlightedTextRenderer.FontSize = 28;
			_readyBtn.StatePressedTextRenderer.FontSize = 28;
			_readyBtn.StateDisabledTextRenderer.FontSize = 28;
			_readyBtn.Clicked += OnReadyClicked;
			rightBottomBox.AddChild(_readyBtn);
			_cancelReadyBtn = new Halfling.Gui.Button(WidgetRules.Instance.BadButton);
			_cancelReadyBtn.SelfActive = false;
			_cancelReadyBtn.AnchorRect = AnchorPresets.Fill;
			_cancelReadyBtn.TextProvider = Strings.KeyString("GameSetupScreen/CancelReady");
			_cancelReadyBtn.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/CancelReadyTip");
			_cancelReadyBtn.ToolTipDisplay = toolTipAbove;
			_cancelReadyBtn.StateNormalTextRenderer.FontSize = 28;
			_cancelReadyBtn.StateHighlightedTextRenderer.FontSize = 28;
			_cancelReadyBtn.StatePressedTextRenderer.FontSize = 28;
			_cancelReadyBtn.StateDisabledTextRenderer.FontSize = 28;
			_cancelReadyBtn.Clicked += OnCancelReadyClicked;
			rightBottomBox.AddChild(_cancelReadyBtn);
		}
		_closeBtn = new ToggleButton(ToggleButton.Style.Check);
		_closeBtn.DockMode = DockMode.Bottom;
		_closeBtn.Height = 48f;
		_closeBtn.StateNormalNineSlice.Flags = NineSliceFlags.All;
		_closeBtn.StateHighlightedNineSlice.Flags = NineSliceFlags.All;
		_closeBtn.StatePressedNineSlice.Flags = NineSliceFlags.All;
		_closeBtn.StateDisabledNineSlice.Flags = NineSliceFlags.All;
		_closeBtn.StateNormalTextRenderer.XmlFormatting = true;
		_closeBtn.StateHighlightedTextRenderer.XmlFormatting = true;
		_closeBtn.StatePressedTextRenderer.XmlFormatting = true;
		_closeBtn.StateDisabledTextRenderer.XmlFormatting = true;
		_closeBtn.TextProvider = _GetCloseBtnText();
		_closeBtn.ToggleRectController.BorderPadding = new Borders(5f, 0f, 0f, 0f);
		_closeBtn.ToggleRectController.RemainderPadding = new Borders(5f, 0f, 0f, 0f);
		WidgetRules.AddBlur(_closeBtn);
		rightBox.DockedChildren.Add(_closeBtn);
		SyncToggleButton(_closeBtn, "game_closed", causesUnready: false);
		_closeBtn.SelectionChanged += delegate
		{
			gameSetupScreen._closeBtn.TextProvider = _GetCloseBtnText();
			gameSetupScreen.SetNeedsUpdateLobbyGameInfo();
		};
		_playersBox = new ScrollBox();
		_playersBox.AnchorRect = AnchorPresets.Fill;
		_playersBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_playersBox.Children.BorderPadding = new Borders(10f);
		_playersBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_playersBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_playersBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		WidgetRules.AddBlur(_playersBox);
		rightBox.AddChild(_playersBox);
		for (int team = 0; team < 8; team++)
		{
			_playersByTeam.Add(team, new List<PlayerWidget>());
			TeamWidget tw = new TeamWidget(this, team);
			_playersBox.AddChild(tw);
			_teamWidgets.Add(team, tw);
		}
		_playersByTeam.Add(-5, new List<PlayerWidget>());
		TeamWidget observers = new TeamWidget(this, -5);
		_playersBox.AddChild(observers);
		_teamWidgets.Add(-5, observers);
		if (_isHost)
		{
			SimpleBox addAIBox = new SimpleBox();
			addAIBox.DockMode = DockMode.Bottom;
			addAIBox.AutoSize.AutoHeightMode = Halfling.Gui.AutoSizeMode.Enable;
			addAIBox.NineSlice.Flags = NineSliceFlags.None;
			addAIBox.Children.BorderPadding = new Borders(10f);
			_playersBox.DockedChildren.Insert(0, addAIBox);
			_addAIBtn = new Halfling.Gui.Button();
			_addAIBtn.DockMode = DockMode.Bottom;
			_addAIBtn.Height = 32f;
			_addAIBtn.PercentileWidth = 100f;
			_addAIBtn.TextProvider = Strings.KeyString("GameSetupScreen/AddAI");
			_addAIBtn.Clicked += OnAddAIClicked;
			addAIBox.AddChild(_addAIBtn);
		}
		_optionsBox = new ScrollBox();
		_optionsBox.PercentileRect = new Rect(0f, 0f, 100f, 50f);
		_optionsBox.Bottom = -5f;
		_optionsBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_optionsBox.Children.WidgetPadding = new Vector2(10f, 10f);
		_optionsBox.Children.BorderPadding = new Borders(10f);
		_optionsBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_optionsBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		WidgetRules.AddBlur(_optionsBox);
		centerColumn.AddChild(_optionsBox);
		if (_isHost)
		{
			SimpleBox pwdBox = new SimpleBox();
			pwdBox.Height = 32f;
			pwdBox.NineSlice.Flags = NineSliceFlags.None;
			pwdBox.ToolTips.TextProvider = Strings.KeyString("GameSetupScreen/PasswordTip");
			_optionsBox.AddChild(pwdBox);
			pwdBox.AddChild(new Halfling.Gui.Label
			{
				TextProvider = Strings.KeyString("GameSetupScreen/Password"),
				PercentileRect = new Rect(0f, 0f, 50f, 100f)
			});
			_password = new TextEditField(TextEditField.Style.SingleLinePassword);
			_password.PercentileRect = new Rect(50f, 0f, 50f, 100f);
			pwdBox.AddChild(_password);
			_password.TextChanged += (object? sender, ValueChangedEventArgs<string> args) =>
			{
				bool flag = args.OldValue == "";
				bool flag2 = args.NewValue == "";
				if (flag != flag2)
				{
					gameSetupScreen.SetNeedsUpdateLobbyGameInfo();
				}
				gameSetupScreen._failedPasswordAttempts.Clear();
			};
		}
		List<string?> selectableValues = new List<string>(from m in MPModes.ModesInOrder
			where !lobbyProvider.LobbyType.HasValue || m.Metadata.LobbyType == lobbyProvider.LobbyType
			select m.Metadata.ID);
		_gameMode = CreateSyncedDropList(_optionsBox, Strings.KeyString("GameSetupScreen/GameMode"), Strings.KeyString("GameSetupScreen/GameModeTip"), new List<string>(MPModes.ModesInOrder.Select((MPModes.ModeInfo m) => m.Metadata.ID)), _isHost ? selectableValues[0] : null, (string id) => MPModes.ModesByID[id].Metadata.NameKey, (string id) => MPModes.ModesByID[id].Metadata.DescriptionKey, "GameMode", (string id) => selectableValues.Contains(id), unreadyObservers: true, OnGameModeChanged, Strings.KeyString("GameSetupScreen/CannotSelectGameMode"));
		OnGameModeChanged(null, new ValueChangedEventArgs<string>(null, _gameMode));
		TabBox<Widget> chatTabBox = new TabBox<Widget>();
		chatTabBox.PercentileRect = new Rect(0f, 50f, 100f, 50f);
		chatTabBox.Top = 5f;
		chatTabBox.NineSlice.Flags = NineSliceFlags.None;
		chatTabBox.TabsListBox.Children.BorderPadding = new Borders(0f, 0f, 0f, 3f);
		centerColumn.AddChild(chatTabBox);
		IChatProvider gameChatProvider = new ChannelChatProvider(_splitter.OpenChannel(3), TransmitMode.Reliable, _isHost);
		_gameChatBox = new ChatBox(gameChatProvider, playSounds: true, registerEventSubscribers: true, null, () => gameSetupScreen._playersByID[GameApp.Messenger.UniqueID].Team, rateLimit: false, flashWindow: true);
		_gameChatBox.AnchorRect = AnchorPresets.Fill;
		_gameChatBox.Activated += delegate
		{
			gameSetupScreen.AddOneTimePreDrawCallback((IGuiRoot _) =>
			{
				gameSetupScreen._gameChatBox.ScrollToBottom();
			}, int.MaxValue);
		};
		chatTabBox.AddTab(Strings.KeyString("GameSetupScreen/GameChat"), _gameChatBox, out ListItem gameChatBtn);
		gameChatBtn.SelectedTextRenderer.RectProvider = gameChatBtn.StateNormalNineSlice;
		if (_lobbyProvider.Chat != null)
		{
			_lobbyChatBox = new ChatBox(_lobbyProvider.Chat, playSounds: false, registerEventSubscribers: false, lobbyChatMessages, null, rateLimit: true);
			_lobbyChatBox.AnchorRect = AnchorPresets.Fill;
			_lobbyChatBox.DockedChildren.RemainderPadding += new Borders(0f, 0f, 4f, 0f);
			_lobbyChatBox.DockedChildren.WidgetPadding = new Vector2(4f, 4f);
			_lobbyChatBox.Activated += delegate
			{
				gameSetupScreen.AddOneTimePreDrawCallback((IGuiRoot _) =>
				{
					gameSetupScreen._lobbyChatBox.ScrollToBottom();
				}, int.MaxValue);
			};
			chatTabBox.AddTab(Strings.KeyString("GameSetupScreen/LobbyChat"), _lobbyChatBox, out ListItem lobbyChatBtn);
			lobbyChatBtn.SelectedTextRenderer.RectProvider = lobbyChatBtn.StateNormalNineSlice;
			if (_lobbyProvider.Players != null)
			{
				_lobbyPlayersBox = new PlayerListBox(_lobbyProvider.Players, registerEventSubscribers: false);
				_lobbyPlayersBox.DockMode = DockMode.Right;
				_lobbyPlayersBox.Width = 200f;
				_lobbyPlayersBox.UserData = "Test";
				_lobbyChatBox.DockedChildren.Add(_lobbyPlayersBox);
			}
		}
		if (_isHost)
		{
			if (GameApp.Assets.LoadedGameplayMods.Count > 0)
			{
				_gameChatBox.DisplaySystemMessage(Strings.GetText("GameSetupScreen/ModsEnabledMsg"), WidgetRules.Instance.BadTextColor);
			}
			_addPlayerRpc(GameApp.Messenger.UniqueID, lobbyProvider.LocalUniquePlayerKey ?? "", localPlayerName, 0, arg5: false, arg6: false);
			_connections.ConnectionRemoved += OnClientLeft;
		}
		else
		{
			_connections.ConnectionRemoved += OnHostLeft;
		}
		ITextProvider _GetCloseBtnText()
		{
			if (!gameSetupScreen._closeBtn.IsSelected)
			{
				return Strings.KeyString("GameSetupScreen/GameOpen");
			}
			return Strings.KeyString("GameSetupScreen/GameClosed");
		}
	}

	/// <summary>
	/// Finalizer to make sure Dispose() is called.
	/// </summary>
	~GameSetupScreen()
	{
		throw new Exception("GameSetupScreen.Dispose() not called.");
	}

	/// <summary>
	/// Releases the unmanaged resources allocated by this GameSetupScreen.
	/// </summary>
	public void Dispose()
	{
		if (_disposed)
		{
			throw new ObjectDisposedException("GameSetupScreen is already disposed.");
		}
		GC.SuppressFinalize(this);
		_curModeConfigGui.Dispose();
		Settings.PlayerNameOverrideChanged -= OnLocalPlayerNameChanged;
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			pw.Dispose();
		}
		_disposeMatchResults?.Invoke();
		if (_isHost)
		{
			_connections.ConnectionRemoved -= OnClientLeft;
		}
		else
		{
			_connections.ConnectionRemoved -= OnHostLeft;
		}
		_disposed = true;
	}

	/// <summary>
	/// Sets the specified application state to be displayed as the match results, or null to not display any match results.
	/// </summary>
	public void SetMatchResults(IAppState? matchResults, Action? disposeMatchResults)
	{
		_matchResults = matchResults;
		_matchResultsBtn.SelfActive = matchResults != null;
		_disposeMatchResults = disposeMatchResults;
	}

	/// <summary>
	/// Creates a LobbyGameInfo for this game.
	/// </summary>
	public LobbyGameInfo CreateLobbyGameInfo()
	{
		List<(string, int)> modeSettings = new List<(string, int)>();
		_curModeConfigGui.GetModeSettingsForLobbyGameUpdate(modeSettings, out var officialRuleset);
		return new LobbyGameInfo(TextUtils.SanitizeMPGameName(_gameName.Text), GameApp.Instance.GetLocalPlayerName(), _playersByID.Count, _curModeConfigGui.MaxPlayers, _gameMode.Value, officialRuleset, modeSettings, Versions.MPGameVersion, GameApp.Rules.RulesHash, new HashSet<ModData>(GameApp.Assets.LoadedGameplayMods), _closeBtn.IsSelected, _startingGame || _startedGame, null, null, null, _password.Text != "");
	}

	/// <summary>
	/// Creates a DropList that is synced on client and server.
	/// </summary>
	/// <typeparam name="TValue">The type of value that the DropList modifies.</typeparam>
	/// <param name="parent">The parent LayoutBox.</param>
	/// <param name="name">The name of the value.</param>
	/// <param name="tooltip">The tool tip to display when the player hovers the mouse cursor over the widget.</param>
	/// <param name="values">The list of values available.</param>
	/// <param name="getValueName">Maps each value to its name.</param>
	/// <param name="getValueToolTip">Maps each value to its tooltip.</param>
	/// <param name="syncName">A string key that is used to synchronize the value over the network.</param>
	/// <param name="isValueEnabled">Maps each value to if it is enabled.</param>
	/// <param name="onValueChanged">If not null, a callback that will be invoked when the selected value changes.</param>
	/// <returns>A Wrapper object that stores the actual value.</returns>
	private Wrapper<TValue> CreateSyncedDropList<TValue>(ScrollBox parent, KeyString name, KeyString tooltip, IList<TValue> values, TValue defaultValue, Func<TValue, ITextProvider> getValueName, Func<TValue, ITextProvider> getValueToolTip, string syncName, Func<TValue, bool>? isValueEnabled = null, bool unreadyObservers = true, EventHandler<ValueChangedEventArgs<TValue>>? onValueChanged = null, KeyString? inputDisabledText = null)
	{
		string prefKey = "Multiplayer." + syncName;
		if (_isHost && App.Preferences.ContainsKey(prefKey))
		{
			int index = App.Preferences.Get<int>(prefKey);
			if (index >= 0 && index < values.Count && (isValueEnabled == null || isValueEnabled(values[index])))
			{
				defaultValue = values[index];
			}
		}
		SimpleBox box = new SimpleBox();
		box.Height = 32f;
		box.NineSlice.Flags = NineSliceFlags.None;
		box.ToolTips.TextProvider = tooltip;
		parent.AddChild(box);
		Halfling.Gui.Label lbl = new Halfling.Gui.Label();
		lbl.TextProvider = name;
		lbl.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		box.AddChild(lbl);
		DropList<ListItem> dropList = new DropList<ListItem>();
		dropList.SelfInputActive = _isHost;
		dropList.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		dropList.StateDisabledTextRenderer.CopySettingsFrom(dropList.StateNormalTextRenderer);
		box.AddChild(dropList);
		DataBinder<ListItem, TValue> binder = dropList.ListBox.Children.BindToData(values, (TValue value) =>
		{
			ListItem listItem = new ListItem();
			listItem.TextProvider = getValueName(value);
			listItem.ToolTips.TextProvider = getValueToolTip(value);
			listItem.ToolTips.InputDisabledTextProvider = inputDisabledText;
			listItem.SelfInputActive = isValueEnabled?.Invoke(value) ?? true;
			return listItem;
		});
		if (defaultValue != null)
		{
			binder.GetWidgetForData(defaultValue).IsSelected = true;
		}
		Wrapper<TValue> ret = new Wrapper<TValue>(defaultValue);
		RpcActionInvoker<int> setSelected = _rpcReflector.Manager.RegisterRpc<int>(_SetSelected, syncName, TransmitMode.Reliable, 0, RpcAccessibility.Server);
		if (_isHost)
		{
			dropList.ListBox.SelectionManager.WidgetSelected += delegate
			{
				ret.Value = binder.GetDataForWidget(dropList.SelectedWidget);
			};
			ret.ValueChanged += delegate
			{
				int num = dropList.ListBox.Children.IndexOf(binder.GetWidgetForData(ret.Value));
				setSelected(num, RpcReceivers.Others);
				App.Preferences.Set(prefKey, num);
				_setAllPlayersNotReadyRpc(unreadyObservers);
			};
			_onSendingInitGameState = (Action<MessengerID>)Delegate.Combine(_onSendingInitGameState, (Action<MessengerID>)((MessengerID playerID) =>
			{
				int arg = dropList.ListBox.Children.IndexOf(dropList.SelectedWidget);
				setSelected(arg, RpcReceivers.Single(playerID));
			}));
		}
		if (onValueChanged != null)
		{
			ret.ValueChanged += onValueChanged;
		}
		return ret;
		void _SetSelected(int index2)
		{
			dropList.ListBox.Children[index2].IsSelected = true;
			ret.Value = binder.GetDataForWidget(dropList.SelectedWidget);
		}
	}

	/// <summary>
	/// Syncs the state of an existing ToggleButton.
	/// The ToggleButton will be modifiable by the host but only visible to the clients.
	/// </summary>
	/// <param name="syncName">A string key that is used to synchronize the value over the network.</param>
	/// <param name="causesUnready">If true, toggling the button will reset all players to not ready.</param>
	private void SyncToggleButton(ToggleButton toggle, string syncName, bool causesUnready, bool unreadyObservers = true)
	{
		toggle.SelfInputActive = _isHost;
		RpcActionInvoker<bool> setSelected = _rpcReflector.Manager.RegisterRpc<bool>(_SetSelected, syncName, TransmitMode.Reliable, 0, RpcAccessibility.Server);
		if (!_isHost)
		{
			return;
		}
		toggle.SelectionChanged += delegate
		{
			setSelected(toggle.IsSelected, RpcReceivers.Others);
			if (causesUnready)
			{
				_setAllPlayersNotReadyRpc(unreadyObservers);
			}
		};
		_onSendingInitGameState = (Action<MessengerID>)Delegate.Combine(_onSendingInitGameState, (Action<MessengerID>)((MessengerID playerID) =>
		{
			setSelected(toggle.IsSelected, RpcReceivers.Single(playerID));
		}));
		void _SetSelected(bool selected)
		{
			toggle.IsSelected = selected;
		}
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		_startingGame = false;
		_startedGame = false;
		_combiner.AddRange(_connections);
		_lobbyProvider.Disconnected += OnLobbyDisconnected;
		_lobbyChatBox?.RegisterEventSubscribers();
		_lobbyPlayersBox?.RegisterEventSubscribers();
		_lobbyProvider.Enable(LobbySubscriptions.Players | LobbySubscriptions.Chat, LobbyPlayerInfo.CreateLocal(_gameName.Text));
		if (!_lobbyProvider.IsConnected)
		{
			OnLobbyDisconnected(null, null);
		}
		SetNeedsUpdateLobbyGameInfo();
		if (_isHost)
		{
			foreach (var (playerID, cause) in _removePlayersWhenPushed)
			{
				_removePlayerRpc(playerID, cause, arg3: false, arg4: false);
			}
			_removePlayersWhenPushed.Clear();
			GameApp.Messenger.ConnectionRequested += OnJoinRequested;
			_setAllPlayersNotReadyRpc(arg: true);
		}
		_curModeConfigGui?.OnPushed();
		AddOneTimePreDrawCallback(delegate
		{
			_gameChatBox.ScrollToBottom();
			_lobbyChatBox?.ScrollToBottom();
		}, int.MaxValue);
	}

	/// <summary>
	/// Called soon after this state is pushed onto the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PushedDelayed()
	{
		_fullyPushed = true;
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		_combiner.Clear();
		if (_isHost)
		{
			GameApp.Messenger.ConnectionRequested -= OnJoinRequested;
			_lobbyProvider.SetLocalLobbyGameInfo(null);
		}
		_lobbyProvider.Disconnected -= OnLobbyDisconnected;
		_lobbyProvider.DisableAndClear(clearEventSubscribers: true);
		_lobbyPlayersBox?.Children.Clear();
		if (!_startedGame)
		{
			using MessageData data = MessageData.Alloc();
			App.BinarySerializer.Write(data.GetWriter(), HostDisconnectReason.Canceled);
			_connections.CloseAllConnections(data);
		}
		_gameChatBox.ScrollToBottom();
		_lobbyChatBox?.ScrollToBottom();
		if (!_fullyPushed && !_startedGame)
		{
			Dispose();
		}
		_fullyPushed = false;
	}

	/// <summary>
	/// Called soon after this state is popped off of the stack, sometime before the next input, update, or draw operation.
	/// </summary>
	protected override void PoppedDelayed()
	{
		base.PoppedDelayed();
		if (!_startedGame)
		{
			Dispose();
		}
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		if (_lobbyProvider.IsEnabled)
		{
			_lobbyProvider.Update();
		}
		if (!_isHost)
		{
			return;
		}
		if (App.Clock.Time >= _nextLatencyUpdateTime)
		{
			UpdatePlayerLatencies();
			_nextLatencyUpdateTime = App.Clock.Time + 1f;
		}
		if (_hostCountdown.HasValue)
		{
			int prevSeconds = (int)Mathx.Ceiling(_hostCountdown.Value);
			_hostCountdown = Mathx.Max(_hostCountdown.Value - App.Clock.DeltaTime, 0f);
			if ((_hostCountdown <= 0f || _AllPlayersReady()) && _shipLoadsInProgress == 0)
			{
				_launchGameRpc(RpcReceivers.All);
				_setCountdownRpc(null, RpcReceivers.All);
				SetNeedsUpdateLobbyGameInfo();
				_hostCountdown = null;
			}
			else
			{
				int newSeconds = (int)Mathx.Ceiling(_hostCountdown.Value);
				if (newSeconds != prevSeconds)
				{
					_setCountdownRpc(newSeconds, RpcReceivers.All);
				}
			}
		}
		if (_needsUpdateLobbyGameInfo && _lobbyProvider.IsEnabled)
		{
			_lobbyProvider.SetLocalLobbyGameInfo(CreateLobbyGameInfo());
			_needsUpdateLobbyGameInfo = false;
		}
		bool _AllPlayersReady()
		{
			return _playersByID.Values.All((PlayerWidget pw) => pw.IsHostPlayer || pw.IsAIPlayer || (pw.CanReady && pw.IsReady));
		}
	}

	/// <summary>
	/// Sets a flag indicating that the LobbyGameInfo for this game should be updated.
	/// </summary>
	private void SetNeedsUpdateLobbyGameInfo()
	{
		if (_isHost)
		{
			_needsUpdateLobbyGameInfo = true;
		}
	}

	/// <summary>
	/// Displays the latest latencies for all players and sends those updated latencies to all connected players.
	/// </summary>
	private void UpdatePlayerLatencies()
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			if (!pw.IsHostPlayer && !pw.IsAIPlayer)
			{
				RemoteConnection rc = _connections[pw.PlayerID];
				if (!double.IsNaN(rc.Latency))
				{
					_displayLatencyRpc(pw.PlayerID, rc.Latency);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this state should always be updated even when it's not the top state on the stack and isn't explicitly updated by its parent state.
	/// This is primarily used to keep gameplay logic running even when dialogs are displayed.
	/// </summary>
	protected override bool AlwaysUpdate()
	{
		return true;
	}

	/// <summary>
	/// Refreshes the availability of the ready and launch buttons.
	/// </summary>
	private void RefreshReadyLaunchButtons()
	{
		PlayerWidget pw;
		if (_isHost)
		{
			if (!_hostCountdown.HasValue)
			{
				bool hostReady = _playersByID[GameApp.Messenger.UniqueID].CanReady;
				bool allOthersReady = _playersByID.Values.All((PlayerWidget playerWidget) => playerWidget.IsHostPlayer || playerWidget.IsAIPlayer || (playerWidget.CanReady && playerWidget.IsReady));
				bool canUseCountdown = _curModeConfigGui.CanUseCountdown;
				bool showStartBtn = allOthersReady || !canUseCountdown;
				_startBtn.SelfActive = showStartBtn;
				_startBtn.SelfInputActive = allOthersReady & hostReady;
				_startBtn.ToolTips.InputDisabledTextProvider = ((hostReady && !canUseCountdown) ? Strings.KeyString("GameSetupScreen/CantStartOthersNotReadyTip") : Strings.KeyString("GameSetupScreen/CantStartTip"));
				_countdownBtn.SelfActive = !showStartBtn;
				_countdownBtn.SelfInputActive = !allOthersReady & hostReady;
				_cancelCountdownBtn.SelfActive = false;
			}
			else
			{
				_startBtn.SelfActive = false;
				_countdownBtn.SelfActive = false;
				_cancelCountdownBtn.SelfActive = true;
			}
		}
		else if (_playersByID.TryGetValue(GameApp.Messenger.UniqueID, out pw))
		{
			_readyBtn.SelfInputActive = pw.CanReady;
		}
		else
		{
			_readyBtn.SelfInputActive = false;
		}
	}

	/// <summary>
	/// Called when the back button is clicked.
	/// </summary>
	private async void OnBackClicked(object? sender, EventArgs e)
	{
		string msg = Strings.GetText(_isHost ? "GameSetupScreen/CancelConfirm" : "GameSetupScreen/LeaveConfirm");
		bool flag = !Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (flag2)
		{
			flag2 = await TwoButtonDialog.Show(msg) != TwoButtonDialog.DialogResponse.Option1;
		}
		if (!flag2)
		{
			App.Director.PopState(this);
			App.Director.PushState(LobbyScreen.CreateDefault(Background, _lobbyChatBox?.Messages));
		}
	}

	/// <summary>
	/// Called when the player clicks to view the match results.
	/// </summary>
	private void OnMatchResultsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(_matchResults);
	}

	/// <summary>
	/// Called when the host clicks to add an A.I. player.
	/// </summary>
	private void OnAddAIClicked(object? sender, EventArgs e)
	{
		if (_playersByID.Count < _curModeConfigGui.MaxPlayers)
		{
			MessengerID id;
			do
			{
				id = MessengerID.NewRandom();
			}
			while (_playersByID.ContainsKey(id));
			_addPlayerRpc(id, "", "", _curModeConfigGui.GetNewPlayerTeam(), arg5: true, arg6: true);
		}
	}

	/// <summary>
	/// Called when the host clicks to start the game.
	/// </summary>
	private async void OnStartClicked(object? sender, EventArgs e)
	{
		MPModeConfigGui curModeConfigGui = _curModeConfigGui;
		if (curModeConfigGui is CareerMPModeConfigGui { IsIronmanModeEnabled: not false } careerMpModeConfigGui && !_curModeConfigGui.IsGameLoaded)
		{
			string filename = await LoadSaveGameDialog.Show(LoadSaveGameDialogMode.IronmanInit);
			if (filename == null)
			{
				return;
			}
			careerMpModeConfigGui.IronmanSavePath = new AbsolutePath(filename);
		}
		await WaitForShipLoads();
		if (!_startingGame && _curModeConfigGui.ValidateGameLaunch())
		{
			_launchGameRpc(RpcReceivers.All);
			SetNeedsUpdateLobbyGameInfo();
		}
	}

	/// <summary>
	/// Called when the host clicks to start the countdown timer.
	/// </summary>
	private void OnStartCountdownClicked(object? sender, EventArgs e)
	{
		_hostCountdown = HOST_COUNTDOWN;
		int seconds = (int)Mathx.Ceiling(_hostCountdown.Value);
		_setCountdownRpc(seconds, RpcReceivers.All);
		SetNeedsUpdateLobbyGameInfo();
		RefreshReadyLaunchButtons();
	}

	/// <summary>
	/// Called when the host clicks to cancel the countdown timer.
	/// </summary>
	private void OnCancelCountdownClicked(object? sender, EventArgs e)
	{
		_hostCountdown = null;
		_setCountdownRpc(null, RpcReceivers.All);
		SetNeedsUpdateLobbyGameInfo();
		RefreshReadyLaunchButtons();
	}

	/// <summary>
	/// Called when the local client clicks the ready button.
	/// </summary>
	private async void OnReadyClicked(object? sender, EventArgs e)
	{
		await WaitForShipLoads();
		_requestSetReadyRpc(arg: true, RpcReceivers.Server);
	}

	/// <summary>
	/// Called when the local client clicks the not ready button.
	/// </summary>
	private void OnCancelReadyClicked(object? sender, EventArgs e)
	{
		_requestSetReadyRpc(arg: false, RpcReceivers.Server);
	}

	/// <summary>
	/// Called when the host clicks to change the name of the game.
	/// </summary>
	private async void OnChangeGameNameClicked(object? sender, EventArgs e)
	{
		TwoButtonTextEntryDialog dlg = new TwoButtonTextEntryDialog(Strings.GetText("GameSetupScreen/ChangeGameNameMsg"), _gameName.Text);
		dlg.TextEditField.MaxTextLength = 30;
		await App.Director.PushState(dlg);
		if (dlg.Response == TwoButtonTextEntryDialog.DialogResponse.Option1)
		{
			string newName = TextUtils.SanitizeMPGameName(dlg.Text);
			_setGameNameRpc(newName, RpcReceivers.All);
			SetNeedsUpdateLobbyGameInfo();
		}
	}

	/// <summary>
	/// Called when the host clicks to load a replay file.
	/// </summary>
	private async void OnLoadReplayClicked(object? sender, EventArgs e)
	{
		string? selectedPath = DesktopFileDialog.Open("Recording files (*.rec)|*.rec", restoreDirectory: true);
		if (selectedPath == null)
		{
			return;
		}
		byte[] bytes = File.ReadAllBytes(selectedPath);
		MemoryStream stream = new MemoryStream(bytes);
		BinaryReader reader = new BinaryReader(stream);
		string recordingVersion = reader.ReadString();
		if (recordingVersion != "0.30.5a" && await TwoButtonDialog.Show("That recording was made for a different game version (" + recordingVersion + "). Really replay it?") != TwoButtonDialog.DialogResponse.Option1)
		{
			return;
		}
		HashSet<ModData> replayMods = App.BinarySerializer.Read<HashSet<ModData>>(reader);
		if (!replayMods.SetEquals(GameApp.Assets.LoadedGameplayMods))
		{
			ModsSyncDialog modsDlg = new ModsSyncDialog(replayMods, ModsSyncDialog.ModsSyncMode.SyncWithHost, allowSkip: true);
			await App.Director.PushState(modsDlg);
			if (!modsDlg.Continue)
			{
				return;
			}
		}
		bool viewAsPlayer;
		switch (await ThreeButtonDialog.Show("View replay as observer (no local inputs) or player (with local inputs)?", "Observer", "Player"))
		{
		case ThreeButtonDialog.DialogResponse.Option1:
			viewAsPlayer = false;
			break;
		case ThreeButtonDialog.DialogResponse.Option2:
			viewAsPlayer = true;
			break;
		case ThreeButtonDialog.DialogResponse.Option3:
			return;
		default:
			throw new ArgumentOutOfRangeException();
		}
		_startReplayRpc(bytes, viewAsPlayer);
	}

	/// <summary>
	/// Called when the settings button is clicked.
	/// </summary>
	private static void OnSettingsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new SettingsDialog(null));
	}

	/// <summary>
	/// Called when a client attempts to join this game.
	/// </summary>
	private void OnJoinRequested(object? sender, ConnectionRequestedEventArgs e)
	{
		GameJoinRequestMessage msg;
		try
		{
			msg = App.BinarySerializer.Read<GameJoinRequestMessage>(e.Message.Data.GetReader());
		}
		catch
		{
			_Deny(GameJoinDenyReason.VersionIncompatible);
			return;
		}
		string uniquePlayerKey = e.Message.SenderEP.GetUniquePlayerKey();
		if (msg.GameVersion != Versions.MPGameVersion)
		{
			_Deny(GameJoinDenyReason.VersionIncompatible);
			return;
		}
		if (Settings.BannedPlayers.Contains(uniquePlayerKey) || GlobalBanMuteListManager.IsPlayerBanned(uniquePlayerKey))
		{
			_Deny(GameJoinDenyReason.Banned);
			return;
		}
		if (!msg.Mods.SetEquals(GameApp.Assets.LoadedGameplayMods))
		{
			_Deny(GameJoinDenyReason.ModsIncompatible);
			return;
		}
		if (msg.RulesHash != GameApp.Rules.RulesHash)
		{
			_Deny(GameJoinDenyReason.DataIncompatible);
			return;
		}
		if (_closeBtn.IsSelected || _startedGame || _startingGame || _hostCountdown.HasValue)
		{
			_Deny(GameJoinDenyReason.GameClosed);
			return;
		}
		if (_failedPasswordAttempts.GetCount(uniquePlayerKey) > 5)
		{
			_Deny(GameJoinDenyReason.TooManyPasswordAttempts);
			return;
		}
		if (msg.Password != _password.Text)
		{
			_failedPasswordAttempts.AddCount(uniquePlayerKey, 1);
			_Deny(GameJoinDenyReason.IncorrectPassword);
			return;
		}
		if (_playersByID.Count >= _curModeConfigGui.MaxPlayers)
		{
			_Deny(GameJoinDenyReason.GameFull);
			return;
		}
		if (_playersByID.ContainsKey(e.Connection.TargetID))
		{
			_Deny(GameJoinDenyReason.Unknown);
			return;
		}
		e.Accept();
		_connections.Add(e.Connection);
		_combiner.Add(e.Connection);
		_failedPasswordAttempts.Remove(uniquePlayerKey);
		_setGameNameRpc(_gameName.Text, RpcReceivers.Single(e.Connection.TargetID));
		_onSendingInitGameState?.Invoke(e.Connection.TargetID);
		_curModeConfigGui.SendInitialGameState(e.Connection.TargetID);
		foreach (var (team, players) in _playersByTeam)
		{
			foreach (PlayerWidget pw in players)
			{
				_addPlayerRpc(pw.PlayerID, pw.UniquePlayerKey ?? "", pw.PlayerName, team, pw.IsAIPlayer, arg6: false, RpcReceivers.Single(e.Connection.TargetID));
				for (int i = 0; i < pw.Ships.Children.Count; i++)
				{
					ShipButton sb = pw.Ships.Children[i];
					if (sb.HasShip)
					{
						_setShipRpc(pw.PlayerID, i, sb.IconData, sb.ShipName, sb.ShipCost, sb.ShipKey.Value, RpcReceivers.Single(e.Connection.TargetID));
					}
				}
			}
		}
		int newPlayerTeam = _curModeConfigGui.GetNewPlayerTeam();
		_addPlayerRpc(e.Connection.TargetID, e.Message.SenderEP.GetUniquePlayerKey(), msg.PlayerName, newPlayerTeam, arg5: false, arg6: true);
		SetNeedsUpdateLobbyGameInfo();
		if (!App.Window.IsFocused)
		{
			App.Window.FlashNotif();
		}
		void _Deny(GameJoinDenyReason reason)
		{
			using MessageData denyMsg = MessageData.Alloc();
			BinaryWriter writer = denyMsg.GetWriter();
			App.BinarySerializer.Write(writer, reason);
			writer.Write(Versions.MPGameVersion);
			e.Deny(denyMsg);
		}
	}

	/// <summary>
	/// Called when a client has left the game.
	/// </summary>
	private void OnClientLeft(object? sender, ConnectionClosedEventArgs<RemoteConnection> e)
	{
		_combiner.Remove(e.Connection);
		PlayerLeaveCause cause = e.Cause switch
		{
			DisconnectionCause.DeliberateLocal => PlayerLeaveCause.Kicked, 
			DisconnectionCause.DeliberateRemote => PlayerLeaveCause.Left, 
			DisconnectionCause.NotResponding => PlayerLeaveCause.Disconnected, 
			_ => throw new ArgumentOutOfRangeException(), 
		};
		if (_startedGame)
		{
			_removePlayersWhenPushed.Add((e.Connection.TargetID, cause));
		}
		else
		{
			_removePlayerRpc(e.Connection.TargetID, cause, arg3: true, arg4: true);
		}
		SetNeedsUpdateLobbyGameInfo();
	}

	/// <summary>
	/// Called when the host has abandoned the game.
	/// </summary>
	private void OnHostLeft(object? sender, ConnectionClosedEventArgs<RemoteConnection> e)
	{
		if (App.Director.States.Contains(this))
		{
			HostDisconnectReason reason;
			switch (e.Cause)
			{
			case DisconnectionCause.DeliberateLocal:
				return;
			case DisconnectionCause.DeliberateRemote:
				reason = App.BinarySerializer.Read<HostDisconnectReason>(e.Message.Data.GetReader());
				break;
			case DisconnectionCause.NotResponding:
				reason = HostDisconnectReason.ConnectionLost;
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			App.Director.PopStatesUntil(this, including: true);
			App.Director.PushState(LobbyScreen.CreateDefault(Background, _lobbyChatBox?.Messages));
			OneButtonDialog.Show(Strings.GetText("GameSetupScreen/HostDisconnectReason/" + reason));
		}
	}

	/// <summary>
	/// Called when the game mode has been changed.
	/// </summary>
	private void OnGameModeChanged(object? sender, ValueChangedEventArgs<string?> e)
	{
		bool invokeChangedEvents = _curModeConfigGui != null;
		if (_curModeConfigGui != null)
		{
			_curModeConfigGui.ReadySettingChanged -= _OnReadySettingChanged;
			_curModeConfigGui.InfoPanelSettingChanged -= _OnInfoPanelSettingChanged;
			_curModeConfigGui.MaxPlayersChanged -= OnMaxPlayersChanged;
			_curModeConfigGui.MaxShipsChanged -= OnMaxShipsChanged;
			_curModeConfigGui.PlayerFundsChanged -= OnPlayerFundsChanged;
			_curModeConfigGui.ShipValueRangeChanged -= OnShipValueRangeChanged;
			_curModeConfigGui.ShipPreviewChanged -= OnShipPreviewChanged;
			_curModeConfigGui.ShipAssignabilityChanged -= OnShipAssignabilityChanged;
			_curModeConfigGui.TeamsChanged -= OnTeamsChanged;
			_curModeConfigGui.TeamJoinabilityChanged -= OnTeamJoinabilityChanged;
			_curModeConfigGui.ShipLegalityChanged -= OnShipLegalityChanged;
			_optionsBox.Children.Remove(_curModeConfigGui);
			_curModeConfigGui.Dispose();
		}
		Type configGuiType = ((e.NewValue != null) ? MPModes.ModesByID[e.NewValue].ConfigGuiType : typeof(UnsetMPModeConfigGui));
		using (DataStack.PushStackFrame(_rpcReflector.Manager))
		{
			_curModeConfigGui = (MPModeConfigGui)Activator.CreateInstance(configGuiType, this);
		}
		_optionsBox.AddChild(_curModeConfigGui);
		if (e.NewValue != null)
		{
			_modeIcon.Sprite.CopySpriteFrom(_curModeConfigGui.Icon);
			MPModes.ModeInfo modeInfo = MPModes.ModesByID[e.NewValue];
			_modeIcon.ToolTips.TextProvider = new ReloadableFuncString(() => $"<b>{StringTools.EscapeForXml(modeInfo.Metadata.NameKey.Text)}</b>\n{modeInfo.Metadata.DescriptionKey}");
		}
		_curModeConfigGui.ReadySettingChanged += _OnReadySettingChanged;
		_curModeConfigGui.InfoPanelSettingChanged += _OnInfoPanelSettingChanged;
		_curModeConfigGui.MaxPlayersChanged += OnMaxPlayersChanged;
		_curModeConfigGui.MaxShipsChanged += OnMaxShipsChanged;
		_curModeConfigGui.PlayerFundsChanged += OnPlayerFundsChanged;
		_curModeConfigGui.ShipValueRangeChanged += OnShipValueRangeChanged;
		_curModeConfigGui.ShipPreviewChanged += OnShipPreviewChanged;
		_curModeConfigGui.ShipAssignabilityChanged += OnShipAssignabilityChanged;
		_curModeConfigGui.TeamsChanged += OnTeamsChanged;
		_curModeConfigGui.TeamJoinabilityChanged += OnTeamJoinabilityChanged;
		_curModeConfigGui.ShipLegalityChanged += OnShipLegalityChanged;
		if (!_curModeConfigGui.AllowAIPlayers)
		{
			List<MessengerID> toRemove = new List<MessengerID>();
			foreach (PlayerWidget pw in _playersByID.Values)
			{
				if (pw.IsAIPlayer)
				{
					toRemove.Add(pw.PlayerID);
				}
			}
			foreach (MessengerID id in toRemove)
			{
				RemovePlayerRpc(id, PlayerLeaveCause.Left, showMessage: false, playSound: false);
			}
		}
		if (invokeChangedEvents && _isHost)
		{
			_onAfterGameModeChangedRpc();
		}
		SetNeedsUpdateLobbyGameInfo();
		void _OnInfoPanelSettingChanged(object? obj, EventArgs e2)
		{
			SetNeedsUpdateLobbyGameInfo();
		}
		void _OnReadySettingChanged(object? obj, EventArgs e2)
		{
			_setAllPlayersNotReadyRpc(arg: false);
		}
	}

	/// <summary>
	/// Called when the maximum number of players has changed.
	/// </summary>
	private void OnMaxPlayersChanged(object? sender, EventArgs? e)
	{
		RefreshPlayerCount();
		SetNeedsUpdateLobbyGameInfo();
	}

	/// <summary>
	/// Called when the maximum number of ships has changed.
	/// </summary>
	private void OnMaxShipsChanged(object? sender, EventArgs? e)
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			pw.RefreshMaxShips();
		}
	}

	/// <summary>
	/// Called when a player's total funds has changed.
	/// </summary>
	private void OnPlayerFundsChanged(object? sender, EventArgs? e)
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			pw.RefreshFundsLabel();
		}
		RefreshReadyLaunchButtons();
	}

	/// <summary>
	/// Called when the range of possible values per ship has changed.
	/// </summary>
	private void OnShipValueRangeChanged(object? sender, EventArgs? e)
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			for (int i = pw.Ships.Children.Count - 1; i >= 0; i--)
			{
				ShipButton sb = pw.Ships.Children[i];
				if (sb.HasShip)
				{
					Range<int> valueRange = _curModeConfigGui.GetShipValueRange(pw, i);
					if (sb.ShipCost < valueRange.Min || sb.ShipCost > valueRange.Max)
					{
						RemoveShipRpc(pw.PlayerID, i);
					}
				}
			}
		}
		RefreshReadyLaunchButtons();
	}

	/// <summary>
	/// Called when the ship preview for a player has changed.
	/// </summary>
	private void OnShipPreviewChanged(object? sender, EventArgs? e)
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			pw.RefreshPreviewShips();
		}
	}

	/// <summary>
	/// Called when the ship assignability for a player has changed.
	/// </summary>
	private void OnShipAssignabilityChanged(object? sender, EventArgs? e)
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			pw.RefreshPreviewShips();
			pw.RefreshAssignableShips();
		}
	}

	/// <summary>
	/// Called when the team joinability rules have been changed.
	/// </summary>
	private void OnTeamJoinabilityChanged(object? sender, EventArgs? e)
	{
		RefreshTeamWidgets();
	}

	/// <summary>
	/// Called when the existence or visibility of teams has been changed.
	/// </summary>
	private void OnTeamsChanged(object? sender, EventArgs? e)
	{
		if (_isHost)
		{
			foreach (PlayerWidget pw in _playersByID.Values)
			{
				if (!_curModeConfigGui.IsCurrentTeamValid(pw))
				{
					_setTeamRpc(pw.PlayerID, _curModeConfigGui.GetNewPlayerTeam());
				}
			}
		}
		RefreshTeamWidgets();
		RefreshReadyLaunchButtons();
		foreach (PlayerWidget pw2 in _playersByID.Values)
		{
			pw2.RefreshPreviewShips();
			pw2.RefreshAssignableShips();
			pw2.RefreshFundsLabel();
		}
	}

	/// <summary>
	/// Called when the ship legality rules been changed.
	/// </summary>
	private void OnShipLegalityChanged(object? sender, EventArgs? e)
	{
		if (!_isHost)
		{
			return;
		}
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			for (int i = pw.Ships.Children.Count - 1; i >= 0; i--)
			{
				ShipButton sb = pw.Ships.Children[i];
				if (sb.HasShip && !_curModeConfigGui.IsShipLegal(pw, i, sb.LoadedShip))
				{
					_removeShipRpc(pw.PlayerID, i);
				}
			}
		}
	}

	/// <summary>
	/// Called when we have been disconnected from the lobby.
	/// </summary>
	private void OnLobbyDisconnected(object? sender, EventArgs? e)
	{
		if (_lobbyChatBox != null)
		{
			_lobbyChatBox.SelfInputActive = false;
		}
	}

	/// <summary>
	/// Returns the index into which a new player on the specified team should be inserted.
	/// </summary>
	private int GetTeamInsertIndex(int team)
	{
		int index;
		for (index = _playersBox.Children.IndexOf(_teamWidgets[team]) + 1; index < _playersBox.Children.Count && !(_playersBox.Children[index] is TeamWidget); index++)
		{
		}
		return index;
	}

	/// <summary>
	/// Refreshes all of the team widgets and toggles.
	/// </summary>
	private void RefreshTeamWidgets()
	{
		foreach (TeamWidget tw in _teamWidgets.Values)
		{
			tw.Refresh();
		}
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			pw.RefreshTeamToggles();
		}
	}

	/// <summary>
	/// Refreshes the player count display and availability of features that depend on the number of players.
	/// </summary>
	private void RefreshPlayerCount()
	{
		_playersLbl.Text = Strings.FormatText("GameSetupScreen/PlayersFmt", _playersByID.Count, _curModeConfigGui.MaxPlayers);
		if (_isHost)
		{
			_addAIBtn.SelfActive = _curModeConfigGui.AllowAIPlayers;
			_addAIBtn.SelfInputActive = _playersByID.Count < _curModeConfigGui.MaxPlayers;
		}
		SetNeedsUpdateLobbyGameInfo();
	}

	/// <summary>
	/// Returns a list of MPPlayerInit objects for the current player/team setup.
	/// </summary>
	private List<MPPlayerInit> GetMPPlayerInitList(bool includeAIPlayers)
	{
		List<MPPlayerInit> players = new List<MPPlayerInit>();
		foreach (var (t, playersInTeam) in _playersByTeam.OrderBy((KeyValuePair<int, List<PlayerWidget>> kvp) => _GetSortKey(kvp.Key)))
		{
			foreach (PlayerWidget pw in playersInTeam)
			{
				if (pw.IsAIPlayer && (!includeAIPlayers || !pw.CanReady))
				{
					continue;
				}
				int team = t;
				if (!pw.CanReady)
				{
					team = _curModeConfigGui.GetNotReadyTeam(pw);
				}
				MPPlayerInit player = new MPPlayerInit(pw.PlayerID, pw.UniquePlayerKey, pw.PlayerName, team, !pw.IsAIPlayer, pw.IsHostPlayer, pw.IsAIPlayer, pw.IsAIPlayer ? pw.AIType : ((ID<ShipAIRules>?)null));
				if (team != -5 && pw.CanReady)
				{
					foreach (ShipButton sb in pw.Ships.Children)
					{
						if (sb.HasShip && player.Ships.Count < _curModeConfigGui.GetMaxShipsForPlayer(pw))
						{
							player.Ships.Add(new MPShipInit(sb.ShipData, sb.IconData, sb.ShipName, sb.ShipCost));
						}
					}
				}
				players.Add(player);
			}
		}
		return players;
		static int _GetSortKey(int num2)
		{
			if (num2 == -5)
			{
				return int.MaxValue;
			}
			return num2;
		}
	}

	/// <summary>
	/// Spin-waits for all ship loads to complete.
	/// </summary>
	private async Task WaitForShipLoads()
	{
		while (_shipLoadsInProgress > 0)
		{
			await UntilInput();
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private async void LaunchGameRpc()
	{
		if (_startingGame)
		{
			throw new Exception("Already starting game.");
		}
		_startingGame = true;
		GameRoot game;
		using (IChannel rpcChannel = _splitter.OpenChannel(5))
		{
			using IChannel streamChannel = _splitter.OpenChannel(6);
			if (_isHost)
			{
				GameInit init = _curModeConfigGui.CreateMPGameInit(GetMPPlayerInitList(includeAIPlayers: true), App.Rand.UInt64());
				game = await GameLaunchFlow.StartHostLaunchFlow(_connections, _lobbyProvider, rpcChannel, streamChannel, init, this, recordInputs: true, Settings.EnableDesyncDebugging);
				if (game == null)
				{
					return;
				}
			}
			else
			{
				game = await GameLaunchFlow.StartClientLaunchFlow(_connections, rpcChannel, streamChannel, this, recordInputs: true);
				if (game == null)
				{
					return;
				}
			}
		}
		_combiner.Clear();
		_startedGame = true;
		App.Director.PopStatesUntil(this, including: true);
		App.Director.PushState(game);
		((BaseMPManager)game.NetManager).ChatBox.PendingText = _gameChatBox.PendingText;
		_gameChatBox.PendingText = "";
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetCountdownRpc(int? seconds)
	{
		if (seconds.HasValue)
		{
			_countdownLbl.SelfActive = true;
			_countdownLbl.Text = Strings.FormatText("GameSetupScreen/CountdownFmt", seconds.Value);
			App.Audio.Play(GameApp.Rules.Menus.CountdownBeepSound, AudioGroups.Interface);
		}
		else
		{
			_countdownLbl.SelfActive = false;
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private async void StartReplayRpc(byte[] replayFile, bool viewAsPlayer)
	{
		if (!GameApp.IsDeveloperMode)
		{
			throw new InvalidOperationException("Attempting to start replay when not in developer mode.");
		}
		_startingGame = true;
		MemoryStream stream = new MemoryStream(replayFile);
		BinaryReader reader = new BinaryReader(stream);
		reader.ReadString();
		App.BinarySerializer.Read<HashSet<ModData>>(reader);
		int recordingPlayerIndex = reader.ReadInt32();
		bool desyncDebuggingEnabled = reader.ReadBoolean();
		GameInit init = App.BinarySerializer.Read<GameInit>(reader);
		if (init is PvpInit pvpInit)
		{
			pvpInit.GameSpeedControl = GameSpeedControl.Everyone;
		}
		if (init.MPPlayers != null)
		{
			init.MPPlayers.RemoveAll((MPPlayerInit p) => p.IsObserver);
			foreach (MPPlayerInit player in init.MPPlayers)
			{
				player.IsHost = false;
				player.IsRecordedHuman = player.IsHuman || player.IsRecordedHuman;
				player.IsHuman = false;
			}
		}
		else
		{
			init.MPPlayers = new List<MPPlayerInit>
			{
				new MPPlayerInit(MessengerID.Zero, "", "Player", 0, isHuman: false, isHost: false, isAIPlayer: false, null)
				{
					IsRecordedHuman = true
				}
			};
		}
		foreach (MPPlayerInit player2 in GetMPPlayerInitList(includeAIPlayers: false))
		{
			player2.Ships.Clear();
			if (viewAsPlayer)
			{
				player2.OverridePlayerIndex = recordingPlayerIndex;
			}
			else
			{
				player2.Team = -5;
			}
			init.MPPlayers.Add(player2);
		}
		GameRoot game;
		using (IChannel rpcChannel = _splitter.OpenChannel(5))
		{
			using IChannel streamChannel = _splitter.OpenChannel(6);
			if (_isHost)
			{
				game = await GameLaunchFlow.StartHostLaunchFlow(_connections, _lobbyProvider, rpcChannel, streamChannel, init, this, recordInputs: true, desyncDebuggingEnabled);
				if (game == null)
				{
					return;
				}
			}
			else
			{
				game = await GameLaunchFlow.StartClientLaunchFlow(_connections, rpcChannel, streamChannel, this, recordInputs: true);
				if (game == null)
				{
					return;
				}
			}
			((BaseMPManager)game.NetManager).LoadReplayedInputs(reader, stream, viewAsPlayer);
		}
		if (game.DebugTools != null)
		{
			game.DebugTools.FullThrottle = true;
		}
		_combiner.Clear();
		_startedGame = true;
		App.Director.PopStatesUntil(this, including: true);
		App.Director.PushState(game);
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetGameNameRpc(string newName)
	{
		_gameName.Text = TextUtils.SanitizeMPGameName(newName);
		_lobbyProvider.SetLocalLobbyPlayerInfo(LobbyPlayerInfo.CreateLocal(_gameName.Text));
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void AddPlayerRpc(MessengerID playerID, string? uniquePlayerKey, string name, int team, bool isAIPlayer, bool playSound, RpcInfo rpcInfo)
	{
		if (uniquePlayerKey == "")
		{
			uniquePlayerKey = null;
		}
		PlayerWidget pw = new PlayerWidget(this, playerID, uniquePlayerKey, name, team, _isHost, playerID == GameApp.Messenger.UniqueID, playerID == rpcInfo.SenderID, isAIPlayer);
		_playersBox.Children.Insert(GetTeamInsertIndex(team), pw);
		_playersByID.Add(playerID, pw);
		_playersByTeam[team].Add(pw);
		e_playerAdded?.Invoke(this, new MPModeConfigGui.PlayerEventArgs(pw));
		if (playerID == GameApp.Messenger.UniqueID)
		{
			RefreshTeamWidgets();
		}
		if (!isAIPlayer)
		{
			_gameChatBox.DisplaySystemMessage(Strings.FormatText("GameSetupScreen/PlayerJoinedFmt", name));
		}
		foreach (PlayerWidget pw2 in _playersByID.Values)
		{
			pw2.RefreshFundsLabel();
		}
		RefreshReadyLaunchButtons();
		RefreshPlayerCount();
		if ((playerID != GameApp.Messenger.UniqueID) & playSound)
		{
			App.Audio.Play(Rules.MultiplayerJoinedSound, AudioGroups.Interface);
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void RemovePlayerRpc(MessengerID playerID, PlayerLeaveCause cause, bool showMessage, bool playSound)
	{
		PlayerWidget pw = _playersByID[playerID];
		_playersByID.Remove(playerID);
		_playersByTeam[pw.Team].Remove(pw);
		pw.SelfActive = false;
		pw.RenderingDeactivated += delegate
		{
			_playersBox.Children.Remove(pw);
			pw.Dispose();
		};
		e_playerRemoved?.Invoke(this, new MPModeConfigGui.PlayerEventArgs(pw));
		if (showMessage && !_startedGame && !pw.IsAIPlayer)
		{
			_gameChatBox.DisplaySystemMessage(MPTools.GetPlayerLeaveMessage(pw.PlayerName, cause));
		}
		foreach (PlayerWidget pw2 in _playersByID.Values)
		{
			pw2.RefreshFundsLabel();
		}
		RefreshReadyLaunchButtons();
		RefreshPlayerCount();
		if (playSound)
		{
			App.Audio.Play(Rules.MultiplayerLeftSound, AudioGroups.Interface);
		}
	}

	/// <summary>
	/// Called when a player renames themselves.
	/// </summary>
	private void OnLocalPlayerNameChanged(object? sender, EventArgs e)
	{
		_requestNameChangeRpc(GameApp.Instance.GetLocalPlayerName(), RpcReceivers.Server);
	}

	[Rpc(Accessibility = RpcAccessibility.All)]
	private void RequestNameChangeRpc(string name, RpcInfo rpcInfo)
	{
		if (!_startingGame)
		{
			_setPlayerNameRpc(rpcInfo.SenderID, TextUtils.SanitizePlayerName(name));
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetPlayerNameRpc(MessengerID playerID, string name)
	{
		PlayerWidget pw = _playersByID[playerID];
		pw.PlayerName = TextUtils.SanitizePlayerName(name);
		if (playerID == GameApp.Messenger.UniqueID)
		{
			SetNeedsUpdateLobbyGameInfo();
			_lobbyProvider.SetLocalLobbyPlayerInfo(LobbyPlayerInfo.CreateLocal(_gameName.Text));
		}
	}

	[Rpc(Accessibility = RpcAccessibility.All)]
	private async void RequestSetReadyRpc(bool isReady, RpcInfo rpcInfo)
	{
		if (!_startingGame)
		{
			await WaitForShipLoads();
			if (_playersByID.TryGetValue(rpcInfo.SenderID, out PlayerWidget pw) && pw.CanReady)
			{
				_setReadyRpc(rpcInfo.SenderID, isReady);
			}
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetReadyRpc(MessengerID playerID, bool isReady)
	{
		PlayerWidget pw = _playersByID[playerID];
		pw.IsReady = isReady;
		RefreshReadyLaunchButtons();
		if (playerID == GameApp.Messenger.UniqueID)
		{
			_readyBtn.SelfActive = !isReady;
			_cancelReadyBtn.SelfActive = isReady;
			RefreshTeamWidgets();
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetAllPlayersNotReadyRpc(bool unreadyObservers)
	{
		foreach (PlayerWidget pw in _playersByID.Values)
		{
			if (!pw.IsHostPlayer && !pw.IsAIPlayer && ((pw.Team != -5) | unreadyObservers))
			{
				pw.IsReady = false;
				if (pw.IsLocalPlayer)
				{
					_readyBtn.SelfActive = true;
					_cancelReadyBtn.SelfActive = false;
					RefreshTeamWidgets();
				}
			}
		}
		RefreshReadyLaunchButtons();
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void OnAfterGameModeChangedRpc()
	{
		OnMaxPlayersChanged(null, null);
		OnMaxShipsChanged(null, null);
		OnShipValueRangeChanged(null, null);
		OnPlayerFundsChanged(null, null);
		OnShipPreviewChanged(null, null);
		OnShipAssignabilityChanged(null, null);
		OnTeamsChanged(null, null);
		OnTeamJoinabilityChanged(null, null);
		OnShipLegalityChanged(null, null);
	}

	[Rpc(Accessibility = RpcAccessibility.All)]
	private async void RequestAddShipRpc(MessengerID playerID, uint? replaceShipKey, byte[] shipData, byte[] iconData, string shipName, RpcInfo rpcInfo)
	{
		if (_startingGame)
		{
			return;
		}
		_shipLoadsInProgress++;
		Ship ship = await Task.Run(() =>
		{
			using MemoryStream stream = new MemoryStream(shipData);
			return Ship.Load(stream, shipName, 0, blueprintsOnly: true);
		});
		_shipLoadsInProgress--;
		if (!_playersByID.TryGetValue(rpcInfo.SenderID, out PlayerWidget from) || !_playersByID.TryGetValue(playerID, out PlayerWidget pw) || !_curModeConfigGui.CanPlayerAssignShips(from, pw))
		{
			return;
		}
		int index = -1;
		if (replaceShipKey.HasValue)
		{
			index = pw.Ships.Children.FindIndex((ShipButton b) => b.ShipKey == replaceShipKey.Value);
		}
		if (index < 0)
		{
			index = pw.Ships.Children.FindIndex((ShipButton s) => !s.HasShip);
			if (index < 0)
			{
				return;
			}
		}
		if (_curModeConfigGui.IsShipLegal(pw, index, ship))
		{
			int cost = ship.GetTotalBlueprintCost();
			if (_curModeConfigGui.IncludeShipTechsCost())
			{
				cost += GameApp.Rules.CareerMode.GetTotalTechsCost(ship);
			}
			_setShipRpc(playerID, index, iconData, shipName, cost, replaceShipKey ?? _nextShipKey++, RpcReceivers.All);
			ShipButton sb = pw.Ships.Children[index];
			sb.ShipData = shipData;
			sb.IconData = iconData;
			sb.LoadedShip = ship;
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetShipRpc(MessengerID playerID, int index, byte[] iconData, string shipName, int cost, uint shipKey)
	{
		PlayerWidget pw = _playersByID[playerID];
		using MemoryStream ms = new MemoryStream(iconData);
		using TextureData icon = TextureData.LoadFrom(ms);
		pw.Ships.Children[index].SetShip(icon, shipName, cost, shipKey);
		foreach (PlayerWidget pw2 in _playersByTeam[pw.Team])
		{
			pw2.RefreshFundsLabel();
		}
		if (!pw.IsHostPlayer && !pw.IsAIPlayer)
		{
			SetReadyRpc(playerID, isReady: false);
		}
		pw.RefreshAddShipButton();
		RefreshReadyLaunchButtons();
		if (!pw.IsHostPlayer && !pw.IsAIPlayer)
		{
			pw.IsReady = false;
		}
	}

	[Rpc(Accessibility = RpcAccessibility.All)]
	private void RequestRemoveShipRpc(MessengerID playerID, uint shipKey, RpcInfo rpcInfo)
	{
		if (_startingGame)
		{
			return;
		}
		PlayerWidget from = _playersByID[rpcInfo.SenderID];
		PlayerWidget pw = _playersByID[playerID];
		if (_curModeConfigGui.CanPlayerAssignShips(from, pw))
		{
			ShipButton sb = pw.Ships.Children.FirstOrDefault((ShipButton b) => b.ShipKey == shipKey);
			if (sb != null)
			{
				sb.ShipData = null;
				sb.IconData = null;
				_removeShipRpc(playerID, pw.Ships.Children.IndexOf(sb));
			}
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void RemoveShipRpc(MessengerID playerID, int index)
	{
		PlayerWidget pw = _playersByID[playerID];
		for (int i = _curModeConfigGui.GetMaxShipsForPlayer(pw); i < pw.Ships.Children.Count; i++)
		{
			pw.Ships.Children[i].ClearShip();
		}
		ShipButton sb = pw.Ships.Children[index];
		pw.Ships.Children.RaiseToFront(sb);
		sb.ClearShip();
		pw.RefreshMaxShips();
		foreach (PlayerWidget pw2 in _playersByTeam[pw.Team])
		{
			pw2.RefreshFundsLabel();
		}
		if (!pw.IsHostPlayer && !pw.IsAIPlayer)
		{
			SetReadyRpc(playerID, isReady: false);
		}
		pw.RefreshAddShipButton();
		RefreshReadyLaunchButtons();
	}

	[Rpc(Accessibility = RpcAccessibility.All)]
	private void RequestJoinTeamRpc(int team, RpcInfo rpcInfo)
	{
		if (!_startingGame && _curModeConfigGui.CanPlayerJoinTeam(_playersByID[rpcInfo.SenderID], team, rpcInfo.SenderID == GameApp.Messenger.UniqueID))
		{
			_setTeamRpc(rpcInfo.SenderID, team);
		}
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetTeamRpc(MessengerID playerID, int team)
	{
		PlayerWidget pw = _playersByID[playerID];
		_playersByTeam[pw.Team].Remove(pw);
		_playersByTeam[team].Add(pw);
		pw.Team = team;
		int newIndex = GetTeamInsertIndex(team);
		if (newIndex > _playersBox.Children.IndexOf(pw))
		{
			newIndex--;
		}
		_playersBox.Children.MoveChild(pw, newIndex);
		RefreshTeamWidgets();
		foreach (PlayerWidget pw2 in _playersByID.Values)
		{
			pw2.RefreshPreviewShips();
			pw2.RefreshAssignableShips();
			pw2.RefreshFundsLabel();
		}
		RefreshReadyLaunchButtons();
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void SetAITypeRpc(MessengerID playerID, ID<ShipAIRules>? aiType)
	{
		PlayerWidget pw = _playersByID[playerID];
		pw.AIType = aiType;
	}

	[Rpc(Accessibility = RpcAccessibility.Server)]
	private void DisplayLatencyRpc(MessengerID playerID, Time latency)
	{
		PlayerWidget pw = _playersByID[playerID];
		pw.DisplayLatency(latency);
	}
}
