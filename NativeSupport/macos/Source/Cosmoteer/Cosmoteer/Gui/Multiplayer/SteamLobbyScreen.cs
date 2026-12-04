using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Text;
using Steamworks;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Implements LobbyScreen using Steam's lobby features.
/// </summary>
internal class SteamLobbyScreen : LobbyScreen
{
	protected readonly LayoutBox _topRowBox;

	private SimpleBox? _connectingBox;

	private Widget? _connectingWidget;

	private Label? _connectionFailureLbl;

	private readonly DropList _lobbyList;

	private readonly ImageButton _refreshLobbiesBtn;

	private Label? _playerCountLbl;

	private SteamLobbyConnection? _lobbyConnection;

	private readonly CSteamID? _connectToLobby;

	private readonly LobbyType _activeLobbyType;

	private bool _transitioningSameServer;

	/// <summary>
	/// Creates a new LobbyScreen.
	/// </summary>
	public SteamLobbyScreen(SteamLobbyConnection? lobbyConnection, MenuBackground background, LobbyType lobbyType, ListDataSource<ChatRecord>? chatMessages = null, CSteamID? connectToLobby = null)
		: base(background)
	{
		_activeLobbyType = lobbyType;
		_topRowBox = new LayoutBox();
		_topRowBox.DockMode = DockMode.Top;
		_topRowBox.Height = 36f;
		_topRowBox.NineSlice.Flags = NineSliceFlags.None;
		_centerColumn.DockedChildren.Add(_topRowBox);
		if (lobbyConnection != null)
		{
			_lobbyConnection = lobbyConnection;
			_lobbyConnection.Closed += OnLobbyConnectionClosed;
			OnConnected(new SteamLobbyProvider(_lobbyConnection), chatMessages);
		}
		else
		{
			_connectToLobby = connectToLobby;
			_connectingBox = new SimpleBox();
			_connectingBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			WidgetRules.AddBlur(_connectingBox);
			_centerColumn.AddChild(_connectingBox);
			_centerColumn.DockedChildren.RemainderPadding = new Borders(0f, 10f, 0f, 0f);
			Spinner connectingSpinner = new Spinner();
			connectingSpinner.AnchorRect = AnchorPresets.Center;
			connectingSpinner.Location = -connectingSpinner.Size / 2f;
			_connectingBox.AddChild(connectingSpinner);
			_connectingWidget = connectingSpinner;
			Label connectingLabel = new Label();
			connectingLabel.AnchorRect = AnchorPresets.BottomCenter;
			connectingLabel.Location = new Vector2(0f, 10f);
			connectingLabel.TextRenderer.HAlignment = HAlignment.Center;
			connectingLabel.TextRenderer.VAlignment = VAlignment.Top;
			connectingLabel.TextRenderer.OversizeMode = OversizeMode.None;
			connectingLabel.TextProvider = Strings.KeyString("LobbyScreen/ConnectingToLobby");
			connectingSpinner.Components.Add(new WidgetSingleChild<Label>(connectingSpinner, connectingLabel));
			_connectionFailureLbl = new Label();
			_connectionFailureLbl.SelfActive = false;
			_connectionFailureLbl.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_connectionFailureLbl.TextRenderer.HAlignment = HAlignment.Center;
			_connectionFailureLbl.TextRenderer.VAlignment = VAlignment.Center;
			_connectionFailureLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
			_connectingBox.AddChild(_connectionFailureLbl);
		}
		LayoutBox lobbyBox = new LayoutBox();
		lobbyBox.DockMode = DockMode.Left;
		lobbyBox.PercentileWidth = 50f;
		lobbyBox.Left = 10f;
		lobbyBox.NineSlice.Flags = NineSliceFlags.None;
		lobbyBox.DockedChildren.WidgetPadding = new Vector2(5f, 0f);
		lobbyBox.DockedChildren.RemainderPadding = new Borders(0f, 0f, 5f, 0f);
		_topRowBox.DockedChildren.Add(lobbyBox);
		Label lobbyLbl = new Label();
		lobbyLbl.TextProvider = Strings.KeyString("LobbyScreen/Lobby");
		lobbyLbl.DockMode = DockMode.Left;
		lobbyLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		lobbyLbl.TextRenderer.FontSize = 24;
		lobbyLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
		lobbyBox.DockedChildren.Add(lobbyLbl);
		DropList lobbyListType = new DropList();
		lobbyListType.PercentileRect = new Rect(0f, 0f, 40f, 100f);
		lobbyBox.AddChild(lobbyListType);
		lobbyListType.Right = -5f;
		lobbyListType.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/LobbyTypeTip");
		_AddLobbyType(Strings.KeyString("LobbyScreen/LobbyTypes/Coop"), LobbyType.CoOp);
		_AddLobbyType(Strings.KeyString("LobbyScreen/LobbyTypes/PvP"), LobbyType.PvP);
		_lobbyList = new DropList();
		_lobbyList.PercentileRect = new Rect(40f, 0f, 60f, 100f);
		lobbyBox.AddChild(_lobbyList);
		_lobbyList.SelfInputActive = false;
		_lobbyList.MatchTextToSelection = false;
		_lobbyList.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/LobbiesTip");
		_lobbyList.ListBox.SelectionManager.WidgetSelected += OnLobbySelected;
		_refreshLobbiesBtn = new ImageButton(Rules.RefreshIcon);
		_refreshLobbiesBtn.DockMode = DockMode.Right;
		_refreshLobbiesBtn.Width = 36f;
		_refreshLobbiesBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/RefreshTip");
		_refreshLobbiesBtn.SelfInputActive = false;
		_refreshLobbiesBtn.Clicked += delegate
		{
			RefreshLobbyList();
		};
		lobbyBox.DockedChildren.Add(_refreshLobbiesBtn);
		void _AddLobbyType(ITextProvider name, LobbyType itemLobbyType)
		{
			ListItem li = new ListItem
			{
				TextProvider = name
			};
			lobbyListType.AddChild(li);
			if (itemLobbyType == _activeLobbyType)
			{
				li.IsSelected = true;
			}
			li.Selected += delegate
			{
				if (App.Director.PeekState() == this)
				{
					Settings.PreferredLobbyType = itemLobbyType;
					App.Director.PopState(this);
					App.Director.PushState(new SteamLobbyScreen(null, Background.Clone(), itemLobbyType));
				}
			};
		}
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override async void Pushed()
	{
		base.Pushed();
		if (_lobbyConnection == null)
		{
			await ConnectToLobby();
		}
		await RefreshLobbyList();
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		base.Popped();
		if (!_transitioningSameServer)
		{
			_lobbyConnection?.Leave();
		}
	}

	/// <summary>
	/// Called when this state is about to be popped because it's transitioning into hosting or joining a game on the same server.
	/// </summary>
	protected override void OnTransitioningSameServer()
	{
		_transitioningSameServer = true;
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		base.Update(updateParent);
		if (_playerCountLbl != null)
		{
			int cur = SteamMatchmaking.GetNumLobbyMembers(_lobbyConnection.LobbyID);
			int max = SteamMatchmaking.GetLobbyMemberLimit(_lobbyConnection.LobbyID);
			_playerCountLbl.Text = Strings.FormatText("LobbyScreen/PlayersFmt", cur, max);
		}
	}

	/// <summary>
	/// Connects to the desired or best Steam lobby.
	/// </summary>
	private async Task ConnectToLobby()
	{
		CSteamID? connectToLobby = _connectToLobby;
		SteamLobbyConnection slc;
		if (connectToLobby.HasValue)
		{
			CSteamID id = connectToLobby.GetValueOrDefault();
			slc = await SteamLobbyConnection.JoinLobby(id);
		}
		else
		{
			slc = await SteamLobbyConnection.JoinOrCreateBestLobby(_activeLobbyType);
		}
		if (slc != null)
		{
			if (!App.Director.States.Contains(this))
			{
				slc.Leave();
				return;
			}
			_centerColumn.Children.Remove(_connectingBox);
			_connectingBox = null;
			_connectingWidget = null;
			_connectionFailureLbl = null;
			_lobbyConnection = slc;
			SteamLobbyConnection.Current = _lobbyConnection;
			_lobbyConnection.Closed += OnLobbyConnectionClosed;
			OnConnected(new SteamLobbyProvider(_lobbyConnection));
		}
		else
		{
			_connectingWidget.SelfActive = false;
			_connectionFailureLbl.TextProvider = Strings.KeyString("LobbyScreen/LobbyJoinFailed");
			_connectionFailureLbl.SelfActive = true;
		}
	}

	/// <summary>
	/// Should be called by the derived class when it is connected to the server.
	/// </summary>
	protected override void OnConnected(ILobbyProvider lobbyProvider, ListDataSource<ChatRecord>? chatMessages = null)
	{
		base.OnConnected(lobbyProvider, chatMessages);
		_playerCountLbl = new Label();
		_playerCountLbl.DockMode = DockMode.Right;
		_playerCountLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_playerCountLbl.TextRenderer.Padding = new Borders(0f, 0f, 10f, 0f);
		_playerCountLbl.TextRenderer.VAlignment = VAlignment.Center;
		_playerCountLbl.TextRenderer.FontSize = 20;
		_playerCountLbl.TextRenderer.Color = Color.Gray;
		_topRowBox.DockedChildren.Add(_playerCountLbl);
	}

	/// <summary>
	/// Fetches the lobby list from Steam and populates the list of selectable lobbies.
	/// </summary>
	private async Task RefreshLobbyList()
	{
		_lobbyList.SelfInputActive = false;
		_lobbyList.ListBox.Children.Clear();
		_refreshLobbiesBtn.SelfInputActive = false;
		List<PublicLobbyInfo> lobbies = await SteamLobbyConnection.GetAllPublicLobbies(_lobbyConnection?.LobbyID, _activeLobbyType);
		lobbies.Sort((PublicLobbyInfo l1, PublicLobbyInfo l2) => string.Compare(l1.LobbyName, l2.LobbyName, StringComparison.CurrentCultureIgnoreCase));
		foreach (PublicLobbyInfo info in lobbies)
		{
			CSteamID lobbyID = info.LobbyID;
			CSteamID? cSteamID = _lobbyConnection?.LobbyID;
			int num;
			if (!(lobbyID == cSteamID))
			{
				lobbyID = info.LobbyID;
				CSteamID? connectToLobby = _connectToLobby;
				num = ((lobbyID == connectToLobby) ? 1 : 0);
			}
			else
			{
				num = 1;
			}
			bool isCurLobby = (byte)num != 0;
			ListItem li = new ListItem();
			li.Height = 32f;
			if (isCurLobby)
			{
				li.Text = info.LobbyName;
			}
			else
			{
				li.TextProvider = Strings.KeyStringFmt("LobbyScreen/LobbyItemFmt", info.LobbyName, info.CurMembers, info.MaxMembers);
			}
			li.StateNormalTextRenderer.XmlFormatting = true;
			li.StateHighlightedTextRenderer.XmlFormatting = true;
			li.StatePressedTextRenderer.XmlFormatting = true;
			li.StateDisabledTextRenderer.XmlFormatting = true;
			li.SelectedTextRenderer.XmlFormatting = true;
			li.UserData = info;
			_lobbyList.AddChild(li);
			if (isCurLobby)
			{
				li.IsSelected = true;
			}
		}
		_lobbyList.SelfInputActive = _lobbyList.ListBox.Children.Count > 0;
		_refreshLobbiesBtn.SelfInputActive = true;
	}

	/// <summary>
	/// Called when the player has left the Steam lobby.
	/// </summary>
	private void OnLobbyConnectionClosed(object? sender, EventArgs e)
	{
		SteamLobbyConnection.Current = null;
		_lobbyConnection = null;
		if (App.Director.ContainsState(this))
		{
			App.Director.PopStatesUntil(this, including: true);
			App.Director.PushState(new SteamLobbyScreen(null, Background.Clone(), Settings.PreferredLobbyType));
		}
	}

	/// <summary>
	/// Called when the player selects a lobby to join.
	/// </summary>
	private void OnLobbySelected(object? sender, WidgetEventArgs e)
	{
		if (App.Director.PeekState() == this)
		{
			PublicLobbyInfo info = (PublicLobbyInfo)_lobbyList.SelectedWidget.UserData;
			CSteamID lobbyID = info.LobbyID;
			CSteamID? cSteamID = _lobbyConnection?.LobbyID;
			if (lobbyID != cSteamID)
			{
				App.Director.PopState(this);
				App.Director.PushState(new SteamLobbyScreen(null, Background.Clone(), Settings.PreferredLobbyType, null, info.LobbyID));
			}
			string name = _lobbyConnection?.LobbyName ?? "failed";
			_lobbyList.Text = name;
		}
	}
}
