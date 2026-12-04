using System;
using Cosmoteer.Game.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Text;
using Halfling.Input;
using Halfling.Timing;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Allows players to chat with each other by typing messages.
/// </summary>
internal class ChatBox : LayoutBox
{
	private const int MAX_MESSAGES = 200;

	private const int MAX_MESSAGE_LENGTH = 200;

	private const int MESSAGE_COOLDOWN_MAX = 5;

	private const float MESSAGE_COOLDOWN_SECONDS = 10f;

	private readonly IChatProvider _chatProvider;

	private ITextProvider _nameProvider;

	private readonly Func<int>? _getTeam;

	private readonly bool _playSounds;

	private readonly bool _flashWindow;

	protected readonly ScrollBox<Label> _messagesBox;

	protected readonly TextEditField _textField;

	protected readonly Button _sendBtn;

	protected readonly ToggleButton? _teamToggle;

	protected readonly WidgetDelegatedRenderer _blurRenderer;

	private Time _inputActivatedAt;

	private static float s_sendableMessages = 5f;

	/// <summary>
	/// Gets the list of chat messages.
	/// </summary>
	public ListDataSource<ChatRecord> Messages { get; }

	/// <summary>
	/// Gets or sets the text currently typed into the text box for sending.
	/// </summary>
	public string PendingText
	{
		get
		{
			return _textField.Text;
		}
		set
		{
			_textField.Text = value;
		}
	}

	/// <summary>
	/// Gets whether this ChatBox has a team-only chat toggle.
	/// </summary>
	public bool HasTeamToggle => _teamToggle != null;

	/// <summary>
	/// Creates a new ChatBox that uses the specified channel to chat.
	/// </summary>
	public ChatBox(IChatProvider chatProvider, bool playSounds, bool registerEventSubscribers, ListDataSource<ChatRecord>? messages = null, Func<int>? getTeam = null, bool rateLimit = false, bool flashWindow = false)
	{
		ChatBox chatBox = this;
		if (chatProvider == null)
		{
			throw new ArgumentNullException("chatProvider");
		}
		Messages = messages ?? new ListDataSource<ChatRecord>();
		_chatProvider = chatProvider;
		_nameProvider = new SimpleTextProvider(GameApp.Instance.GetLocalPlayerName(), null);
		WeakEventHandler.SubscribeStatic<EventArgs>(typeof(Settings), "PlayerNameOverrideChanged", RefreshName);
		_getTeam = getTeam;
		_playSounds = playSounds;
		_flashWindow = flashWindow;
		NineSlice.Flags = NineSliceFlags.None;
		DockedChildren.RemainderPadding = new Borders(0f, 0f, 0f, 4f);
		LayoutBox bottomBox = new LayoutBox();
		bottomBox.DockMode = DockMode.Bottom;
		bottomBox.Height = 28f;
		bottomBox.NineSlice.Flags = NineSliceFlags.None;
		bottomBox.DockedChildren.RemainderPadding = new Borders((getTeam != null) ? 4 : 0, 0f, 4f, 0f);
		DockedChildren.Add(bottomBox);
		_sendBtn = new Button();
		_sendBtn.TextProvider = Strings.KeyString("ChatBox/Send");
		_sendBtn.DockMode = DockMode.Right;
		_sendBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
		_sendBtn.AutoSize.WidthPadding = 10f;
		_sendBtn.SelfInputActive = false;
		_sendBtn.Clicked += OnSendClicked;
		bottomBox.DockedChildren.Add(_sendBtn);
		if (getTeam != null)
		{
			_teamToggle = new ToggleButton(ToggleButton.Style.Check);
			_teamToggle.TextProvider = Strings.KeyString("ChatBox/ToggleTeam");
			_teamToggle.ToolTips.TextProvider = Strings.KeyString("ChatBox/ToggleTeamTip");
			_teamToggle.DockMode = DockMode.Left;
			_teamToggle.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_teamToggle.AutoSize.WidthPadding = 5f;
			_teamToggle.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_teamToggle.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_teamToggle.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_teamToggle.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			bottomBox.DockedChildren.Add(_teamToggle);
		}
		_textField = new TextEditField(TextEditField.Style.SingleLine);
		_textField.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_textField.MaxTextLength = 200;
		bottomBox.AddChild(_textField);
		_textField.TextChanged += delegate
		{
			chatBox._sendBtn.SelfInputActive = !string.IsNullOrWhiteSpace(chatBox._textField.Text);
		};
		_textField.BeforeInputWhileFocused(delegate
		{
			IInputFilter inputFilter = App.Input.InputFilter;
			App.Input.InputFilter = null;
			if (Inputs.Multiplayer.SendChat.WasPressed && App.Clock.Time > chatBox._inputActivatedAt)
			{
				chatBox._sendBtn.ClickController.InvokeClicked();
			}
			if (chatBox._teamToggle != null && Inputs.Multiplayer.ToggleTeamChat.WasPressed)
			{
				chatBox._teamToggle.ClickController.InvokeClicked();
			}
			App.Input.InputFilter = inputFilter;
		});
		_messagesBox = new ScrollBox<Label>();
		_messagesBox.AnchorRect = AnchorPresets.Fill;
		_messagesBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_messagesBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Always;
		_messagesBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_messagesBox.Children.BorderPadding = new Borders(4f);
		_messagesBox.Children.WidgetPadding = new Vector2(4f, 4f);
		_blurRenderer = WidgetRules.AddBlur(_messagesBox);
		AddChild(_messagesBox);
		_messagesBox.Children.BindToData((IDataSource<ChatRecord>)Messages, (DataBinder<Label, ChatRecord>.WidgetCreator)((ChatRecord cr) =>
		{
			Label label = new Label();
			label.TextRenderer.XmlFormatting = true;
			label.TextRenderer.HAlignment = HAlignment.Left;
			label.TextRenderer.OversizeMode = OversizeMode.Wrap;
			label.Text = cr.Text;
			label.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			if (cr.UniquePlayerKey != null)
			{
				label.ConfigureAltClick(Inputs.General.UIAltClick, _OnMsgRightClicked);
			}
			return label;
			void _OnMsgRightClicked(object? sender, EventArgs e)
			{
				ContextMenu menu = new ContextMenu();
				MenuItem copyIDBtn = menu.AddItem(Strings.KeyString("LobbyScreen/CopyPlayerID"));
				copyIDBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/CopyPlayerIDTip");
				copyIDBtn.Clicked += delegate
				{
					App.Platform.SetClipboardText(cr.UniquePlayerKey);
				};
				menu.ShowNearCursor(chatBox.Root);
			}
		}), (DataBinder<Label, ChatRecord>.WidgetUpdater?)null);
		_messagesBox.VerticalScrollBar.Value = float.MaxValue;
		this.BeforeInputWhileActive(delegate
		{
			if (rateLimit)
			{
				s_sendableMessages = Mathx.Min(s_sendableMessages + App.Clock.DeltaTime / 10f, 5f);
			}
			else
			{
				s_sendableMessages = float.MaxValue;
			}
		});
		SelfInputActivated += delegate
		{
			chatBox._inputActivatedAt = App.Clock.Time;
			chatBox._textField.TextSelection.PutCaretAtEndOfText();
		};
		if (registerEventSubscribers)
		{
			RegisterEventSubscribers();
		}
	}

	/// <summary>
	/// Displays the specified system message to the player.
	/// </summary>
	public void DisplaySystemMessage(string message, Color? color = null)
	{
		AddMessage((color ?? new Color(1f, 1f, 1f, 0.5f)).FormatWithXml(StringTools.EscapeForXml(message)), playSound: false, null);
	}

	/// <summary>
	/// Displays the specified unescaped message to the player.
	/// </summary>
	public void DisplayRawMessage(string message)
	{
		AddMessage(message, playSound: false, null);
	}

	/// <summary>
	/// Should be called to register the event subscribers.
	/// </summary>
	public void RegisterEventSubscribers()
	{
		_chatProvider.ChatReceived += OnChatReceived;
	}

	/// <summary>
	/// Should be called to unregister the event subscribers.
	/// </summary>
	public void UnregisterEventSubscribers()
	{
		_chatProvider.ChatReceived -= OnChatReceived;
	}

	/// <summary>
	/// Scrolls the chat box to the most recent message.
	/// </summary>
	public void ScrollToBottom()
	{
		_messagesBox.VerticalScrollBar.Value = _messagesBox.VerticalScrollBar.MaxValue;
	}

	/// <summary>
	/// Adds the specified message (with any XML formatting) to the list of messages.
	/// </summary>
	private void AddMessage(string formattedMessage, bool playSound, string? uniquePlayerKey)
	{
		Messages.Add(new ChatRecord(formattedMessage, App.Clock.Time, uniquePlayerKey));
		while (Messages.Count > 200)
		{
			Messages.RemoveAt(0);
		}
		if (_messagesBox.VerticalScrollBar.Value >= _messagesBox.VerticalScrollBar.MaxValue - 1f)
		{
			Root?.AddOneTimePreInputOrDrawCallback(_Callback, int.MaxValue);
		}
		if (playSound)
		{
			App.Audio.Play(GameApp.Rules.Menus.ChatMessageSound, AudioGroups.Interface);
		}
		void _Callback(IGuiRoot root)
		{
			_messagesBox.VerticalScrollBar.Value = _messagesBox.VerticalScrollBar.MaxValue;
		}
	}

	/// <summary>
	/// Adds the specified message as received from the specified player.
	/// </summary>
	private void AddMessage(string fromPlayer, string message, bool teamOnly, bool playSound, string? uniquePlayerKey)
	{
		if (teamOnly)
		{
			AddMessage(Strings.FormatText("ChatBox/TeamChatFmt", StringTools.EscapeForXml(fromPlayer), StringTools.EscapeForXml(message)), playSound, uniquePlayerKey);
		}
		else
		{
			AddMessage(Strings.FormatText("ChatBox/ChatFmt", StringTools.EscapeForXml(fromPlayer), StringTools.EscapeForXml(message)), playSound, uniquePlayerKey);
		}
	}

	/// <summary>
	/// Called when the send button is clicked.
	/// </summary>
	private void OnSendClicked(object? sender, EventArgs e)
	{
		if (_chatProvider.CanSendChat && !string.IsNullOrWhiteSpace(_textField.Text))
		{
			if (s_sendableMessages >= 1f)
			{
				string name = TextUtils.SanitizePlayerName(_nameProvider.Text);
				int? team = ((_getTeam != null && _teamToggle.IsSelected) ? new int?(_getTeam()) : ((int?)null));
				string text = TextUtils.SanitizeChatText(_textField.Text);
				ChatMessage msg = new ChatMessage(name, text, team);
				_chatProvider.SendChat(msg);
				_textField.Text = "";
				_textField.ScrollBarController.HorizontalScrollBar.Value = 0f;
				s_sendableMessages--;
			}
			else
			{
				DisplaySystemMessage(Strings.GetText("ChatBox/SendingTooFast"));
			}
		}
	}

	/// <summary>
	/// Called when a chat message is received.
	/// </summary>
	private void OnChatReceived(ChatMessage msg)
	{
		if ((msg.UniquePlayerKey == null || (!Settings.MutedPlayers.Contains(msg.UniquePlayerKey) && !GlobalBanMuteListManager.IsPlayerMuted(msg.UniquePlayerKey))) && (!msg.Team.HasValue || (_getTeam != null && _getTeam() == msg.Team)) && msg.Text.Length > 0)
		{
			AddMessage(msg.PlayerName, msg.Text, msg.Team.HasValue, _playSounds, msg.UniquePlayerKey);
			if (_flashWindow && !App.Window.IsFocused)
			{
				App.Window.FlashNotif();
			}
		}
	}

	/// <summary>
	/// Refreshes the player's name to what it's supposed to be.
	/// </summary>
	private void RefreshName(object? sender, EventArgs e)
	{
		_nameProvider = new SimpleTextProvider(GameApp.Instance.GetLocalPlayerName(), null);
	}
}
