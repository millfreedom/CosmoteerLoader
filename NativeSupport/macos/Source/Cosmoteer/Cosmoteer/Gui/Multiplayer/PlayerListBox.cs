using System;
using System.Collections.Generic;
using Cosmoteer.Localization;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Triggers.TweenTriggers;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Maintains a list of players that are updated by messages broadcast by the lobby server or other players.
/// </summary>
internal class PlayerListBox : ScrollBox
{
	/// <summary>
	/// Represents a single player in the lobby.
	/// </summary>
	private class PlayerItem : LayoutBox
	{
		private string? _uniquePlayerKey;

		private readonly Label _nameLbl;

		private readonly Image _inGameImg;

		private readonly MenuCategory _menu;

		private readonly MenuToggleItem _muteBtn;

		private readonly MenuToggleItem _banBtn;

		/// <summary>
		/// Creates a new PlayerItem from the specified LobbyPlayerUpdateMessage.
		/// </summary>
		public PlayerItem(LobbyPlayerInfo info)
		{
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			NineSlice.Flags = NineSliceFlags.None;
			_nameLbl = new Label();
			_nameLbl.AnchorRect = AnchorPresets.TopStretch;
			_nameLbl.TextRenderer.HAlignment = HAlignment.Left;
			_nameLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			_nameLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AddChild(_nameLbl);
			_inGameImg = new Image(GameApp.Rules.Menus.PlayerInGameSprite);
			_inGameImg.DockMode = DockMode.Left;
			_inGameImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			_inGameImg.Width = 20f;
			DockedChildren.Add(_inGameImg);
			_menu = new MenuCategory(WidgetRules.Instance.HamburgerFlatButtonDown);
			_menu.AnchorRect = AnchorPresets.TopRight;
			_menu.X = 0f - _menu.Width;
			_menu.AutoSize.IgnoreForParentAutoSize = true;
			_menu.SelfActive = false;
			MouseEntered += RefreshMenu;
			MouseLeft += RefreshMenu;
			_menu.DropTargetController.TargetShown += RefreshMenu;
			_menu.DropTargetController.TargetHidden += RefreshMenu;
			AddChild(_menu);
			string uniquePlayerKey = info.PlayerEP?.GetUniquePlayerKey();
			_muteBtn = _menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("LobbyScreen/Mute"));
			_muteBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/MuteTip");
			_muteBtn.IsSelected = uniquePlayerKey != null && Settings.MutedPlayers.Contains(uniquePlayerKey);
			_muteBtn.Selected += OnMuted;
			_muteBtn.Deselected += OnUnmuted;
			_muteBtn.CloseWhenClicked = false;
			_banBtn = _menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("LobbyScreen/Ban"));
			_banBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/BanTip");
			_banBtn.IsSelected = uniquePlayerKey != null && Settings.BannedPlayers.Contains(uniquePlayerKey);
			_banBtn.Selected += OnBanned;
			_banBtn.Deselected += OnUnbanned;
			_banBtn.CloseWhenClicked = false;
			if (uniquePlayerKey != null)
			{
				MenuItem copyIDBtn = _menu.AddItem(Strings.KeyString("LobbyScreen/CopyPlayerID"));
				copyIDBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/CopyPlayerIDTip");
				copyIDBtn.Clicked += delegate
				{
					App.Platform.SetClipboardText(uniquePlayerKey);
				};
			}
			WidgetRules.AddWidgetLocationTweens(this, 0.2f);
			Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
			{
				widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
				widget.Animator.AddActiveInfluencer(new OffsetInfluencer(new Vector2(-100f, 0f), () => 1f - weightFunc(), forceWidgetRendering: true));
			})
			{
				InTime = 0.2f,
				OutTime = 0.2f,
				DontAnimateAtFull = true
			});
			Update(info);
		}

		/// <summary>
		/// Updates this PlayerItem with info from the specified LobbyPlayerUpdateMessage.
		/// </summary>
		public void Update(LobbyPlayerInfo info)
		{
			_uniquePlayerKey = info.PlayerEP?.GetUniquePlayerKey();
			_nameLbl.Text = TextUtils.SanitizePlayerName(info.PlayerName);
			_nameLbl.TextRenderer.Padding = new Borders((info.GameName != null) ? 4 : 0, 0f, 0f, 0f);
			_inGameImg.SelfActive = info.GameName != null;
			_inGameImg.ToolTips.Text = ((info.GameName != null) ? StringTools.EscapeForXml(info.GameName) : null);
			_muteBtn.SelfInputActive = _uniquePlayerKey != null;
			_banBtn.SelfInputActive = _uniquePlayerKey != null;
		}

		/// <summary>
		/// Refreshes the UI state of the banned and muted toggles.
		/// </summary>
		public void RefreshBannedAndMuted()
		{
			_muteBtn.IsSelected = _uniquePlayerKey != null && Settings.MutedPlayers.Contains(_uniquePlayerKey);
			_banBtn.IsSelected = _uniquePlayerKey != null && Settings.BannedPlayers.Contains(_uniquePlayerKey);
		}

		/// <summary>
		/// Refreshes the visibility of the menu.
		/// </summary>
		private void RefreshMenu(object? sender, EventArgs eventArgs)
		{
			_menu.SelfActive = IsMouseOver || _menu.DropTargetController.IsShowingTarget;
		}

		/// <summary>
		/// Called when this player has been muted.
		/// </summary>
		private void OnMuted(object? sender, EventArgs e)
		{
			Settings.MutedPlayers.Add(_uniquePlayerKey);
		}

		/// <summary>
		/// Called when this player has been unmuted.
		/// </summary>
		private void OnUnmuted(object? sender, EventArgs e)
		{
			Settings.MutedPlayers.Remove(_uniquePlayerKey);
		}

		/// <summary>
		/// Called when this player has been banned from the local player's games.
		/// </summary>
		private void OnBanned(object? sender, EventArgs e)
		{
			Settings.BannedPlayers.Add(_uniquePlayerKey);
		}

		/// <summary>
		/// Called when this player has been unbanned from the local player's games.
		/// </summary>
		private void OnUnbanned(object? sender, EventArgs e)
		{
			Settings.BannedPlayers.Remove(_uniquePlayerKey);
		}
	}

	private readonly IDataSource<LobbyPlayerInfo> _players;

	private readonly List<PlayerItem> _playerItems = new List<PlayerItem>();

	/// <summary>
	/// Creates a new PlayerListBox that listens for player updates on the specified channel.
	/// </summary>
	public PlayerListBox(IDataSource<LobbyPlayerInfo> players, bool registerEventSubscribers)
	{
		if (players == null)
		{
			throw new ArgumentNullException("players");
		}
		_players = players;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.BorderPadding = new Borders(10f);
		Children.WidgetPadding = new Vector2(0f, 10f);
		ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		OnPlayersAdded(null, new DataRangeEventArgs(0, _players.Count));
		if (registerEventSubscribers)
		{
			RegisterEventSubscribers();
		}
	}

	/// <summary>
	/// Should be called to register the event subscribers.
	/// </summary>
	public void RegisterEventSubscribers()
	{
		_players.DataRangeAdded += OnPlayersAdded;
		_players.DataRangeUpdated += OnPlayersUpdated;
		_players.DataRangeRemoved += OnPlayersRemoved;
	}

	/// <summary>
	/// Should be called to unregister the event subscribers.
	/// </summary>
	public void UnregisterEventSubscribers()
	{
		_players.DataRangeAdded -= OnPlayersAdded;
		_players.DataRangeUpdated -= OnPlayersUpdated;
		_players.DataRangeRemoved -= OnPlayersRemoved;
	}

	/// <summary>
	/// Refreshes the UI state of the banned and muted toggles.
	/// </summary>
	public void RefreshBannedAndMuted()
	{
		foreach (PlayerItem item in _playerItems)
		{
			item.RefreshBannedAndMuted();
		}
	}

	/// <summary>
	/// Called when one or more players are added to the list of players.
	/// </summary>
	private void OnPlayersAdded(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			int index = i + e.StartIndex;
			PlayerItem item = new PlayerItem(_players[index]);
			_playerItems.Insert(index, item);
			AddChild(item);
		}
	}

	/// <summary>
	/// Called when one or more players are updated.
	/// </summary>
	private void OnPlayersUpdated(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			int index = i + e.StartIndex;
			PlayerItem item = _playerItems[index];
			item.Update(_players[index]);
		}
	}

	/// <summary>
	/// Called when one or more players are removed from the list of players.
	/// </summary>
	private void OnPlayersRemoved(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			int index = i + e.StartIndex;
			PlayerItem item = _playerItems[index];
			item.SelfRenderingDeactivated += delegate
			{
				Children.Remove(item);
			};
			item.SelfActive = false;
		}
		_playerItems.RemoveRange(e.StartIndex, e.Count);
	}
}
