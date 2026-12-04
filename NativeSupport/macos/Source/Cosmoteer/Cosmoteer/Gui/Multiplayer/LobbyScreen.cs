using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Net;
using System.Threading.Tasks;
using Cosmoteer.Gui.SettingsConfig;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.AutoSizing;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Dialogs;
using Halfling.Network;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Displays a list of joinable multiplayer games and allows players to chat.
/// </summary>
internal abstract class LobbyScreen : GuiRoot
{
	private ILobbyProvider? _lobbyProvider;

	protected readonly LayoutBox _topBox;

	protected readonly LayoutBox _centerColumn;

	private GameListBox? _gamesBox;

	private PlayerListBox? _playersBox;

	private ChatBox? _chatBox;

	/// <summary>
	/// Gets the menu rules.
	/// </summary>
	public MenuRules Rules => GameApp.Rules.Menus;

	/// <summary>
	/// Gets the MenuBackground displayed behind the user interface.
	/// </summary>
	public MenuBackground Background { get; }

	/// <summary>
	/// Gets whether this LobbyScreen is currently connected to a lobby.
	/// </summary>
	[MemberNotNullWhen(true, "_lobbyProvider")]
	[MemberNotNullWhen(true, "_gamesBox")]
	public bool IsConnected
	{
		[MemberNotNullWhen(true, "_lobbyProvider")]
		[MemberNotNullWhen(true, "_gamesBox")]
		get
		{
			return _lobbyProvider != null;
		}
	}

	/// <summary>
	/// Creates a new LobbyScreen.
	/// </summary>
	protected LobbyScreen(MenuBackground background)
	{
		if (background == null)
		{
			throw new ArgumentNullException("background");
		}
		AutoClear = false;
		Background = background;
		AddChild(Background);
		ToolTipBox toolTip = new ToolTipBox();
		AddDropTarget(toolTip);
		ToolTipDisplay = toolTip;
		LayoutBox layout = new LayoutBox();
		layout.AnchorRect = AnchorPresets.Fill;
		layout.NineSlice.Flags = NineSliceFlags.None;
		AddChild(layout);
		_topBox = new LayoutBox();
		_topBox.DockMode = DockMode.Top;
		_topBox.Height = 49f;
		_topBox.AnchorRect = AnchorPresets.TopStretch;
		_topBox.NineSlice.Flags = NineSliceFlags.Bottom | NineSliceFlags.Center;
		_topBox.DockedChildren.WidgetPadding = new Vector2(7f);
		WidgetRules.AddBlur(_topBox);
		layout.DockedChildren.Add(_topBox);
		ImageButton backBtn = new ImageButton(Rules.BackIcon, WidgetRules.Instance.MainMenuIconButton);
		backBtn.Hotkey = Inputs.General.Cancel;
		backBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		backBtn.DockMode = DockMode.Left;
		backBtn.TextProvider = Strings.KeyString("Misc/MenuBack");
		_topBox.DockedChildren.Add(backBtn);
		backBtn.Clicked += OnBackClicked;
		LayoutBox topCenterBox = new LayoutBox();
		topCenterBox.NineSlice.Flags = NineSliceFlags.None;
		topCenterBox.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
		topCenterBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		topCenterBox.AutoSize.Anchor = new Vector2(0.5f, 0f);
		topCenterBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		topCenterBox.DockedChildren.WidgetPadding = new Vector2(7f);
		_topBox.Components.Insert(_topBox.Components.IndexOf(_topBox.DockedChildren), new WidgetSingleChild<LayoutBox>(_topBox, topCenterBox));
		ImageButton steamBtn = new ImageButton(Rules.OnlineIcon, (this is SteamLobbyScreen) ? WidgetRules.Instance.SelectedMainMenuButton : WidgetRules.Instance.MainMenuIconButton);
		steamBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		steamBtn.TextProvider = Strings.KeyString("LobbyScreen/Online");
		steamBtn.AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, steamBtn.StateNormalNineSlice, steamBtn.ImageRectController);
		topCenterBox.AddChild(steamBtn);
		if (!(this is SteamLobbyScreen))
		{
			steamBtn.Clicked += delegate
			{
				App.Director.PopState(this);
				App.Director.PushState(new SteamLobbyScreen(null, Background.Clone(), Settings.PreferredLobbyType));
				Settings.PreferLAN = false;
			};
		}
		ImageButton lanBtn = new ImageButton(Rules.LanIcon, (this is LanLobbyScreen) ? WidgetRules.Instance.SelectedMainMenuButton : WidgetRules.Instance.MainMenuIconButton);
		lanBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		lanBtn.TextProvider = Strings.KeyString("LobbyScreen/LAN");
		lanBtn.AutoSize.DesiredSizeProvider = new DesiredSizeMultiProvider(DesiredSizeMultiOperation.Add, lanBtn.StateNormalNineSlice, lanBtn.ImageRectController);
		topCenterBox.AddChild(lanBtn);
		if (!(this is LanLobbyScreen))
		{
			lanBtn.Clicked += delegate
			{
				App.Director.PopState(this);
				App.Director.PushState(new LanLobbyScreen(Background.Clone()));
				Settings.PreferLAN = true;
			};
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
		settingsBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		settingsBtn.TextProvider = Strings.KeyString("TitleScreen/Settings");
		settingsBtn.Clicked += OnSettingsClicked;
		bottomBox.DockedChildren.Add(settingsBtn);
		ImageButton modsBtn = new ImageButton(Rules.ModsIcon, WidgetRules.Instance.MainMenuIconButton);
		modsBtn.DockMode = DockMode.Left;
		modsBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		modsBtn.TextProvider = Strings.KeyString("TitleScreen/Mods");
		modsBtn.Clicked += OnModsClicked;
		bottomBox.DockedChildren.Add(modsBtn);
		_centerColumn = new LayoutBox();
		_centerColumn.NineSlice.Flags = NineSliceFlags.None;
		_centerColumn.AnchorRect = new Rect(0.5f, 0f, 0f, 1f);
		_centerColumn.Left = -502f;
		_centerColumn.Right = 502f;
		_centerColumn.DockedChildren.BorderPadding = new Borders(10f);
		_centerColumn.DockedChildren.WidgetPadding = new Vector2(10f, 10f);
		layout.AddChild(_centerColumn);
	}

	/// <summary>
	/// Creates the default LobbyScreen to show to the player when going to multiplayer.
	/// </summary>
	public static LobbyScreen CreateDefault(MenuBackground background, ListDataSource<ChatRecord>? chatMessages = null)
	{
		if (!Settings.PreferLAN)
		{
			return new SteamLobbyScreen(SteamLobbyConnection.Current, background.Clone(showLogoShip: false), Settings.PreferredLobbyType, chatMessages);
		}
		return new LanLobbyScreen(background.Clone(showLogoShip: false), chatMessages);
	}

	/// <summary>
	/// Should be called by the derived class when it is connected to the server.
	/// </summary>
	protected virtual void OnConnected(ILobbyProvider lobbyProvider, ListDataSource<ChatRecord>? chatMessages = null)
	{
		if (lobbyProvider == null)
		{
			throw new ArgumentNullException("lobbyProvider");
		}
		_lobbyProvider = lobbyProvider;
		ImageButton directConnectBtn = new ImageButton(Rules.DirectConnectIcon, WidgetRules.Instance.MainMenuIconButton);
		directConnectBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		directConnectBtn.DockMode = DockMode.Right;
		directConnectBtn.TextProvider = Strings.KeyString("LobbyScreen/DirectConnect");
		directConnectBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/DirectConnectTip");
		_topBox.DockedChildren.Add(directConnectBtn);
		directConnectBtn.Clicked += OnDirectConnectClicked;
		_gamesBox = new GameListBox(_lobbyProvider);
		_gamesBox.JoinGameClicked += OnJoinGameClicked;
		_gamesBox.HostGameClicked += OnHostClicked;
		if (_lobbyProvider.Players != null || _lobbyProvider.Chat != null)
		{
			_gamesBox.DockMode = DockMode.Top;
			_gamesBox.PercentileHeight = 50f;
			_centerColumn.DockedChildren.Add(_gamesBox);
			_centerColumn.DockedChildren.RemainderPadding = new Borders(10f, 10f, 0f, 0f);
		}
		else
		{
			_gamesBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_centerColumn.AddChild(_gamesBox);
			_centerColumn.DockedChildren.RemainderPadding = new Borders(0f, 10f, 0f, 0f);
		}
		if (_lobbyProvider.Players != null)
		{
			_playersBox = new PlayerListBox(_lobbyProvider.Players, registerEventSubscribers: true);
			_playersBox.DockMode = DockMode.Left;
			_playersBox.PercentileWidth = 25f;
			WidgetRules.AddBlur(_playersBox);
			_centerColumn.DockedChildren.Add(_playersBox);
		}
		if (_lobbyProvider.Chat != null)
		{
			_chatBox = new ChatBox(_lobbyProvider.Chat, playSounds: false, registerEventSubscribers: true, chatMessages, null, rateLimit: true);
			_chatBox.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			_centerColumn.AddChild(_chatBox);
		}
		_lobbyProvider.Enable(LobbySubscriptions.Games | LobbySubscriptions.Players | LobbySubscriptions.Chat, LobbyPlayerInfo.CreateLocal());
	}

	/// <summary>
	/// Called when the application should update its logic.
	/// </summary>
	/// <param name="updateParent">Invoke this delegate to call the parent state's Update method.</param>
	protected override void Update(Action updateParent)
	{
		ILobbyProvider lobbyProvider = _lobbyProvider;
		if (lobbyProvider != null && lobbyProvider.IsEnabled)
		{
			_lobbyProvider.Update();
		}
	}

	/// <summary>
	/// Called when the back button is clicked.
	/// </summary>
	private void OnBackClicked(object? sender, EventArgs e)
	{
		App.Director.PopState(this);
	}

	/// <summary>
	/// Called when the player clicks to connect directly by I.P. address.
	/// </summary>
	private async void OnDirectConnectClicked(object? sender, EventArgs e)
	{
		string hostname = await TwoButtonTextEntryDialog.Show(Strings.GetText("LobbyScreen/DirectConnectMsg"), Settings.DefaultMPJoinHostname ?? "", null, null, (string s) => s.Length > 0);
		if (hostname != null)
		{
			Settings.DefaultMPJoinHostname = hostname;
			IPEndPoint endPoint;
			try
			{
				endPoint = GameApp.Messenger.ParseIPEndPoint(hostname, 35862);
			}
			catch (Exception ex)
			{
				OneButtonDialog.Show(ex.Message);
				return;
			}
			JoinGame(endPoint, sameServer: false);
		}
	}

	/// <summary>
	/// Called immediately when this state is pushed onto the stack.
	/// This will be called before the Director.PushState() method returns.
	/// </summary>
	protected override void Pushed()
	{
		base.Pushed();
		Settings.PlayerNameOverrideChanged += OnLocalPlayerNameChanged;
	}

	/// <summary>
	/// Called immediately when this state is popped off of the stack.
	/// This will be called before the Director.PopState() method returns.
	/// </summary>
	protected override void Popped()
	{
		Settings.PlayerNameOverrideChanged -= OnLocalPlayerNameChanged;
		_lobbyProvider?.DisableAndClear(clearEventSubscribers: true);
	}

	/// <summary>
	/// Called when this state is about to be popped because it's transitioning into hosting or joining a game on the same server.
	/// </summary>
	protected virtual void OnTransitioningSameServer()
	{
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
	/// Called when the player clicks to host a new game.
	/// </summary>
	private void OnHostClicked()
	{
		OnTransitioningSameServer();
		App.Director.PopState(this);
		App.Director.PushState(new GameSetupScreen(null, _lobbyProvider, Background.Clone(), _chatBox?.Messages));
	}

	/// <summary>
	/// Called when the player clicks to join the specified game.
	/// </summary>
	private void OnJoinGameClicked(EndPoint endPoint, bool askPassword)
	{
		JoinGame(endPoint, sameServer: true, askPassword);
	}

	/// <summary>
	/// Attempts to join the specified game.
	/// </summary>
	protected async void JoinGame(EndPoint endPoint, bool sameServer = true, bool askPassword = false)
	{
		string password = "";
		if (askPassword)
		{
			password = await TwoButtonTextEntryDialog.Show(TwoButtonTextEntryDialog.DefaultPassword, Strings.GetText("LobbyScreen/EnterPassword"), null, null, null, (string str) => str.Length > 0);
			if (password == null)
			{
				return;
			}
		}
		using MessageData data = MessageData.Alloc();
		GameJoinRequestMessage msg = new GameJoinRequestMessage(GameApp.Instance.GetLocalPlayerName(), password);
		App.BinarySerializer.Write(data.GetWriter(), msg);
		Task<ConnectionResult> joinTask = GameApp.Messenger.ConnectTo(endPoint, data);
		OneButtonDialog dialog = new OneButtonDialog(Strings.GetText("LobbyScreen/Joining"), Strings.GetText("Misc/Cancel"));
		dialog.ButtonClicked += delegate
		{
			GameApp.Messenger.CancelAllConnectionRequests();
		};
		App.Director.PushState(dialog);
		ConnectionResult result = await joinTask;
		if (!App.Director.ContainsState(this))
		{
			result.Connection?.Close();
			return;
		}
		switch (result.Response)
		{
		case ConnectionResponse.Accepted:
			if (sameServer)
			{
				OnTransitioningSameServer();
			}
			App.Director.PopState(dialog);
			App.Director.PopState(this);
			App.Director.PushState(new GameSetupScreen(result.Connection, _lobbyProvider, Background.Clone(), _chatBox?.Messages));
			break;
		case ConnectionResponse.Denied:
		{
			BinaryReader reader = result.Message.Data.GetReader();
			GameJoinDenyReason reason = ((reader.BaseStream.Length - reader.BaseStream.Position > 0) ? App.BinarySerializer.Read<GameJoinDenyReason>(reader) : GameJoinDenyReason.GameNotRunning);
			string version = ((reader.BaseStream.Length - reader.BaseStream.Position <= 0) ? "unknown" : reader.ReadString());
			if (reason == GameJoinDenyReason.IncorrectPassword && !askPassword)
			{
				App.Director.PopState(dialog);
				JoinGame(endPoint, sameServer, askPassword: true);
				break;
			}
			dialog.MessageLabel.Text = Strings.FormatText("LobbyScreen/GameJoinDenyReason/" + reason, Versions.MPGameVersion, version);
			dialog.Button.TextProvider = Strings.KeyString("Misc/Okay");
			break;
		}
		case ConnectionResponse.TimedOut:
			dialog.MessageLabel.Text = Strings.GetText("LobbyScreen/TimedOut");
			dialog.Button.TextProvider = Strings.KeyString("Misc/Okay");
			break;
		default:
			throw new ArgumentOutOfRangeException();
		case ConnectionResponse.Canceled:
			break;
		}
	}

	/// <summary>
	/// Called when the player changes their name.
	/// </summary>
	private void OnLocalPlayerNameChanged(object? sender, EventArgs eventArgs)
	{
		_lobbyProvider.SetLocalLobbyPlayerInfo(LobbyPlayerInfo.CreateLocal());
	}

	/// <summary>
	/// Called when the settings button is clicked.
	/// </summary>
	private static void OnSettingsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new SettingsDialog(null));
	}

	/// <summary>
	/// Called when the mods button is clicked.
	/// </summary>
	private static void OnModsClicked(object? sender, EventArgs e)
	{
		App.Director.PushState(new ModsDialog());
	}
}
