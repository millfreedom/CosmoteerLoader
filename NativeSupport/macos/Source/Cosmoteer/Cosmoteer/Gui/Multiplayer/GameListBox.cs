using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Net;
using System.Text;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Multiplayer;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Children;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Pooling;
using Halfling.Timing;

namespace Cosmoteer.Gui.Multiplayer;

/// <summary>
/// Maintains a list of games that are updated by messages broadcast by the lobby server or game hosts.
/// </summary>
internal class GameListBox : SimpleBox
{
	/// <summary>
	/// Represents a single joinable game.
	/// </summary>
	private class GameItem : ListItem
	{
		private readonly Image _icon;

		private readonly Image _lockImg;

		private readonly Label _rulesetLbl;

		private readonly Image _latencyImg;

		private readonly Label _playersLbl;

		private readonly Label _unjoinableLbl;

		/// <summary>
		/// Gets the LobbyGameInfo containing the information for this game.
		/// </summary>
		public LobbyGameInfo Info { get; private set; }

		/// <summary>
		/// Gets whether this game is joinable.
		/// </summary>
		public bool IsJoinable { get; private set; }

		/// <summary>
		/// Gets whether this game is compatible with the local player.
		/// </summary>
		public bool IsCompatible { get; private set; }

		/// <summary>
		/// Gets the ping to this game's host.
		/// </summary>
		public Time Ping { get; private set; } = Time.MaxValue;

		/// <summary>
		/// Gets whether this game uses mods that are incompatible with the local player.
		/// </summary>
		public bool HasIncompatibleMods => !Info.Mods.SetEquals(GameApp.Assets.LoadedGameplayMods);

		/// <summary>
		/// Creates a new GameItem from the specified LobbyGameUpdateMessage.
		/// </summary>
		public GameItem(LobbyGameInfo info)
		{
			if (info == null)
			{
				throw new ArgumentNullException("info");
			}
			Height = 40f;
			SelectionController.DeselectWhenDeactivated = true;
			LayoutBox box = new LayoutBox();
			box.NineSlice.Flags = NineSliceFlags.None;
			box.PercentileRect = new Rect(0f, 0f, 100f, 100f);
			box.DockedChildren.BorderPadding = new Borders(5f, 0f, 0f, 0f);
			box.DockedChildren.RemainderPadding = new Borders(0f, 0f, 5f, 0f);
			Components.Add(new WidgetSingleChild<LayoutBox>(this, box));
			StateNormalTextRenderer.FontSize = 24;
			StateNormalTextRenderer.HAlignment = HAlignment.Left;
			StateNormalTextRenderer.RectProvider = ((IWidgetParent)box.Children).RectProvider;
			StateNormalTextRenderer.Clip = true;
			StateHighlightedTextRenderer.FontSize = 24;
			StateHighlightedTextRenderer.HAlignment = HAlignment.Left;
			StateHighlightedTextRenderer.RectProvider = ((IWidgetParent)box.Children).RectProvider;
			StateHighlightedTextRenderer.Clip = true;
			StatePressedTextRenderer.FontSize = 24;
			StatePressedTextRenderer.HAlignment = HAlignment.Left;
			StatePressedTextRenderer.RectProvider = ((IWidgetParent)box.Children).RectProvider;
			StatePressedTextRenderer.Clip = true;
			StateDisabledTextRenderer.FontSize = 24;
			StateDisabledTextRenderer.HAlignment = HAlignment.Left;
			StateDisabledTextRenderer.RectProvider = ((IWidgetParent)box.Children).RectProvider;
			StateDisabledTextRenderer.Clip = true;
			SelectedTextRenderer.FontSize = 24;
			SelectedTextRenderer.HAlignment = HAlignment.Left;
			SelectedTextRenderer.RectProvider = ((IWidgetParent)box.Children).RectProvider;
			SelectedTextRenderer.Clip = true;
			_playersLbl = new Label();
			_playersLbl.DockMode = DockMode.Left;
			_playersLbl.TextRenderer.FontSize = 20;
			_playersLbl.TextRenderer.HAlignment = HAlignment.Center;
			_playersLbl.TextRenderer.XmlFormatting = true;
			WidgetTextRenderer textRenderer = _playersLbl.TextRenderer;
			textRenderer.Color *= new Color(1f, 1f, 1f, 0.5f);
			_playersLbl.Width = 40f;
			box.DockedChildren.Add(_playersLbl);
			_icon = new Image();
			_icon.DockMode = DockMode.Left;
			_icon.Width = 32f;
			_icon.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			box.DockedChildren.Add(_icon);
			_rulesetLbl = new Label();
			_rulesetLbl.DockMode = DockMode.Left;
			_rulesetLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_rulesetLbl.TextRenderer.Padding = new Borders(5f, 0f, 5f, 0f);
			_rulesetLbl.TextRenderer.FontSize = 12;
			_rulesetLbl.TextRenderer.Color = WidgetRules.Instance.GoodTextColor;
			_rulesetLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			box.DockedChildren.Add(_rulesetLbl);
			_lockImg = new Image(GameApp.Rules.Menus.LockIcon);
			_lockImg.DockMode = DockMode.Left;
			_lockImg.Width = 32f;
			_lockImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			_lockImg.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/PasswordTip");
			box.DockedChildren.Add(_lockImg);
			_latencyImg = new Image();
			_latencyImg.SelfActive = false;
			_latencyImg.DockMode = DockMode.Right;
			_latencyImg.Width = 40f;
			_latencyImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
			box.DockedChildren.Add(_latencyImg);
			_unjoinableLbl = new Label();
			_unjoinableLbl.DockMode = DockMode.Right;
			_unjoinableLbl.TextRenderer.FontSize = 20;
			_unjoinableLbl.TextRenderer.XmlFormatting = true;
			_unjoinableLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_unjoinableLbl.TextRenderer.Padding = new Borders(0f, 0f, 10f, 0f);
			_unjoinableLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_unjoinableLbl.AutoSize.WidthPadding = 10f;
			box.DockedChildren.Add(_unjoinableLbl);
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
		/// Updates this GameItem with info from the specified LobbyGameUpdateMessage.
		/// </summary>
		[MemberNotNull("Info")]
		public void Update(LobbyGameInfo info)
		{
			if (info == null)
			{
				throw new ArgumentNullException("info");
			}
			Info = info;
			Text = TextUtils.SanitizeMPGameName(info.GameName);
			_playersLbl.Text = Strings.FormatText("LobbyScreen/PlayersFmt", info.CurPlayers, info.MaxPlayers);
			if (MPModes.ModesByID.TryGetValue(info.Mode, out var modeInfo))
			{
				_icon.Sprite.CopySpriteFrom(modeInfo.ConfigGuiPrototype.Icon);
				_icon.ToolTips.TextProvider = new ReloadableFuncString(() => $"<b>{StringTools.EscapeForXml(modeInfo.Metadata.NameKey.Text)}</b>\n{modeInfo.Metadata.DescriptionKey}");
				_icon.SelfActive = true;
				if (info.OfficialRuleset.HasValue)
				{
					ITextProvider name = modeInfo.ConfigGuiPrototype.GetOfficialRulesetShortName(info.OfficialRuleset.Value);
					if (name != null)
					{
						_rulesetLbl.TextProvider = name;
						_rulesetLbl.ToolTips.TextProvider = modeInfo.ConfigGuiPrototype.GetOfficialRulesetName(info.OfficialRuleset.Value);
						_rulesetLbl.SelfActive = true;
					}
					else
					{
						_rulesetLbl.SelfActive = false;
					}
				}
				else
				{
					_rulesetLbl.SelfActive = false;
				}
			}
			else
			{
				_icon.Sprite.CopySpriteFrom(null);
				_icon.ToolTips.TextProvider = null;
				_icon.SelfActive = false;
				_rulesetLbl.SelfActive = false;
			}
			_lockImg.SelfActive = info.HasPassword;
			bool isFull = info.CurPlayers >= info.MaxPlayers;
			bool isIncompatible = GetIncompatibleReasons(info).Any();
			IsJoinable = !isIncompatible && !isFull && !info.IsInProgress && !info.IsClosed;
			IsCompatible = !isIncompatible;
			if (info.IsInProgress)
			{
				if (info.CurrentRound.HasValue)
				{
					_unjoinableLbl.TextProvider = Strings.KeyStringFmt("LobbyScreen/RoundsRemainingFmt", info.CurrentRound, info.MaxTotalRounds);
				}
				else
				{
					TimeSpan? timeRemaining = info.TimeRemaining;
					if (timeRemaining.HasValue)
					{
						TimeSpan timeRemaining2 = timeRemaining.GetValueOrDefault();
						_unjoinableLbl.TextProvider = Strings.KeyStringFmt("LobbyScreen/TimeRemainingFmt", timeRemaining2);
					}
					else
					{
						_unjoinableLbl.TextProvider = Strings.KeyString("LobbyScreen/InProgress");
					}
				}
				_unjoinableLbl.SelfActive = true;
			}
			else if (isIncompatible)
			{
				_unjoinableLbl.TextProvider = Strings.KeyString("LobbyScreen/Incompatible");
				_unjoinableLbl.SelfActive = true;
			}
			else if (info.IsClosed)
			{
				_unjoinableLbl.TextProvider = Strings.KeyString("LobbyScreen/Closed");
				_unjoinableLbl.SelfActive = true;
			}
			else if (isFull)
			{
				_unjoinableLbl.TextProvider = Strings.KeyString("LobbyScreen/Full");
				_unjoinableLbl.SelfActive = true;
			}
			else
			{
				_unjoinableLbl.SelfActive = false;
			}
		}

		/// <summary>
		/// Populates the specified box with information about this game.
		/// </summary>
		public void PopulateGameInfo(ScrollBox infoBox)
		{
			Label nameLbl = new Label();
			nameLbl.Text = Info.GameName;
			nameLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			nameLbl.TextRenderer.HAlignment = HAlignment.Left;
			nameLbl.TextRenderer.FontSize = 24;
			nameLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			nameLbl.TextRenderer.FontStyle = FontStyle.Bold;
			infoBox.AddChild(nameLbl);
			infoBox.AddChild(new MenuSeparator());
			if (Info.IsInProgress)
			{
				_AddBigLabel(Strings.KeyString("LobbyScreen/GameInfo/InProgress"));
				if (Info.CurrentRound.HasValue)
				{
					_AddBigLabel(Strings.KeyStringFmt("LobbyScreen/GameInfo/RoundsRemainingFmt", Info.CurrentRound, Info.MaxTotalRounds));
				}
				else
				{
					TimeSpan? timeRemaining = Info.TimeRemaining;
					if (timeRemaining.HasValue)
					{
						TimeSpan timeRemaining2 = timeRemaining.GetValueOrDefault();
						_AddBigLabel(Strings.KeyStringFmt("LobbyScreen/GameInfo/TimeRemainingFmt", timeRemaining2));
					}
				}
			}
			else if (GetIncompatibleReasons(Info).Any())
			{
				_AddBigLabel(Strings.KeyString("LobbyScreen/GameInfo/Incompatible"));
				foreach (string str in GetIncompatibleReasonsText())
				{
					_AddInfoLabel(str, WidgetRules.Instance.BadTextColor);
				}
			}
			else if (Info.IsClosed)
			{
				_AddBigLabel(Strings.KeyString("LobbyScreen/GameInfo/Closed"));
			}
			else if (Info.CurPlayers >= Info.MaxPlayers)
			{
				_AddBigLabel(Strings.KeyString("LobbyScreen/GameInfo/Full"));
			}
			bool hasMode = MPModes.ModesByID.TryGetValue(Info.Mode, out var modeInfo);
			if (hasMode)
			{
				_AddInfoLabel(Strings.FormatText("LobbyScreen/GameInfo/GameModeFmt", StringTools.EscapeForXml(modeInfo.Metadata.NameKey.Text)));
				if (Info.OfficialRuleset.HasValue)
				{
					ITextProvider name = modeInfo.ConfigGuiPrototype.GetOfficialRulesetName(Info.OfficialRuleset.Value);
					if (name != null)
					{
						_AddInfoLabel(Strings.FormatText("LobbyScreen/GameInfo/RulesetFmt", name.Text));
					}
					else
					{
						_AddInfoLabel(Strings.GetText("LobbyScreen/GameInfo/CustomRuleset"));
					}
				}
				else
				{
					_AddInfoLabel(Strings.GetText("LobbyScreen/GameInfo/CustomRuleset"));
				}
			}
			_AddInfoLabel(Strings.FormatText("LobbyScreen/GameInfo/HostFmt", StringTools.EscapeForXml(Info.HostName)));
			_AddInfoLabel(Strings.FormatText("LobbyScreen/GameInfo/PlayersFmt", Info.CurPlayers, Info.MaxPlayers));
			if (Info.HasPassword)
			{
				_AddInfoLabel(Strings.GetText("LobbyScreen/GameInfo/PasswordYes"));
			}
			else
			{
				_AddInfoLabel(Strings.GetText("LobbyScreen/GameInfo/PasswordNo"));
			}
			if (!hasMode)
			{
				return;
			}
			foreach (var modeSetting in Info.ModeSettings)
			{
				string key = modeSetting.Key;
				int value = modeSetting.Value;
				string text = modeInfo.ConfigGuiPrototype.GetModeSettingText(key, value);
				if (text != null)
				{
					_AddInfoLabel(text);
				}
			}
			void _AddBigLabel(ITextProvider textProvider)
			{
				Label lbl = new Label();
				lbl.TextProvider = textProvider;
				lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				lbl.TextRenderer.FontSize = 24;
				lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
				lbl.TextRenderer.XmlFormatting = true;
				lbl.TextRenderer.HAlignment = HAlignment.Left;
				infoBox.AddChild(lbl);
			}
			void _AddInfoLabel(string text2, Color? color = null)
			{
				Label lbl = new Label();
				lbl.Text = text2;
				lbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				lbl.TextRenderer.FontSize = 16;
				lbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
				lbl.TextRenderer.HAlignment = HAlignment.Left;
				lbl.TextRenderer.XmlFormatting = true;
				if (color.HasValue)
				{
					lbl.TextRenderer.Color = color.Value;
				}
				infoBox.AddChild(lbl);
			}
		}

		/// <summary>
		/// Sends a handful of pings to this host to measure the latency.
		/// </summary>
		public async void SendPings(GameListBox gameListBox, ILobbyProvider lobby)
		{
			Time? time = await lobby.EstimatePing(Info.EndPoint);
			if (time.HasValue)
			{
				Time latency = time.GetValueOrDefault();
				_latencyImg.Sprite.CopySpriteFrom(GameApp.Rules.Menus.GetLatencyLevel(latency).Sprite);
				_latencyImg.SelfActive = true;
				_latencyImg.ToolTips.Text = Strings.FormatText("LobbyScreen/LatencyFmt", (int)latency.Milliseconds);
				_unjoinableLbl.TextRenderer.Padding = Borders.Zero;
				Ping = latency;
				gameListBox.UpdateVisibilityAndPosition(this);
			}
		}

		/// <summary>
		/// Returns the text that describes why the game is incompatible.
		/// </summary>
		private IEnumerable<string> GetIncompatibleReasonsText()
		{
			foreach (GameJoinDenyReason reason in GetIncompatibleReasons(Info))
			{
				yield return Strings.FormatText("LobbyScreen/GameJoinDenyReason/" + reason, Versions.MPGameVersion, Info.GameVersion);
				if (reason != GameJoinDenyReason.ModsIncompatible)
				{
					continue;
				}
				using TempList<ModData> hostMods = TempList<ModData>.Alloc();
				foreach (ModData mod in Info.Mods)
				{
					if (!GameApp.Assets.LoadedGameplayMods.Contains(mod))
					{
						hostMods.Add(mod);
					}
				}
				if (hostMods.Count > 0)
				{
					using TempStringBuilder tsb = TempStringBuilder.Alloc();
					tsb.StringBuilder.Append(Strings.GetText("LobbyScreen/GameInfo/HostMods"));
					foreach (ModData mod2 in hostMods)
					{
						StringBuilder stringBuilder = tsb.StringBuilder;
						StringBuilder stringBuilder2 = stringBuilder;
						StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(6, 2, stringBuilder);
						handler.AppendLiteral("\n● ");
						handler.AppendFormatted(mod2.Name);
						handler.AppendLiteral(" (");
						handler.AppendFormatted(mod2.Version);
						handler.AppendLiteral(")");
						stringBuilder2.Append(ref handler);
					}
					yield return tsb.ToString();
				}
				using TempList<ModData> ourMods = TempList<ModData>.Alloc();
				foreach (ModData mod3 in GameApp.Assets.LoadedGameplayMods)
				{
					if (!Info.Mods.Contains(mod3))
					{
						ourMods.Add(mod3);
					}
				}
				if (ourMods.Count <= 0)
				{
					continue;
				}
				StringBuilder sb;
				using (TempStringBuilder.Alloc(out sb))
				{
					sb.Append(Strings.GetText("LobbyScreen/GameInfo/YourMods"));
					foreach (ModData mod4 in ourMods)
					{
						StringBuilder stringBuilder = sb;
						StringBuilder stringBuilder3 = stringBuilder;
						StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(6, 2, stringBuilder);
						handler.AppendLiteral("\n● ");
						handler.AppendFormatted(mod4.Name);
						handler.AppendLiteral(" (");
						handler.AppendFormatted(mod4.Version);
						handler.AppendLiteral(")");
						stringBuilder3.Append(ref handler);
					}
					yield return sb.ToString();
				}
			}
		}

		/// <summary>
		/// Returns the reasons, if any, that this computer is not compatible with the specified game.
		/// </summary>
		private static IEnumerable<GameJoinDenyReason> GetIncompatibleReasons(LobbyGameInfo info)
		{
			if (info.GameVersion != Versions.MPGameVersion)
			{
				yield return GameJoinDenyReason.VersionIncompatible;
			}
			else if (!info.Mods.SetEquals(GameApp.Assets.LoadedGameplayMods))
			{
				yield return GameJoinDenyReason.ModsIncompatible;
			}
			else if (info.RulesHash != GameApp.Rules.RulesHash)
			{
				yield return GameJoinDenyReason.DataIncompatible;
			}
		}
	}

	private readonly ILobbyProvider _lobby;

	private readonly List<GameItem> _gameItems = new List<GameItem>();

	private readonly ListBox<GameItem> _gamesBox;

	private readonly ToggleButton _reverseSort;

	private readonly TextSearchField _search;

	private readonly DropButton _filtersDropper;

	private readonly LayoutBox _filtersBox;

	private readonly ToggleButton _filterJoinable;

	private readonly ToggleButton _filterCompatible;

	private readonly ToggleButton _filterNoPassword;

	private readonly List<ToggleButton> _modeFilters = new List<ToggleButton>();

	private readonly IntEditField _filterMinValue;

	private readonly IntEditField _filterMaxValue;

	private readonly ToggleButton _filterOfficialRuleset;

	private readonly ListBox _pingFilters;

	private readonly Button _clearFiltersBtn;

	private readonly ScrollBox _infoBox;

	private readonly Button _joinBtn;

	private readonly Button _syncBtn;

	private Comparison<GameItem> _sortComparison;

	/// <summary>
	/// Invoked when the player has clicked to join a game.
	/// </summary>
	public event Action<EndPoint, bool>? JoinGameClicked;

	/// <summary>
	/// Invoked when the player has clicked to host a game.
	/// </summary>
	public event Action? HostGameClicked;

	/// <summary>
	/// Creates a new GameListBox that listens for game updates on the specified channel.
	/// </summary>
	public GameListBox(ILobbyProvider lobbyProvider)
	{
		if (lobbyProvider == null)
		{
			throw new ArgumentNullException("lobbyProvider");
		}
		_lobby = lobbyProvider;
		NineSlice.Flags = NineSliceFlags.None;
		_gamesBox = new ListBox<GameItem>();
		_gamesBox.PercentileRect = new Rect(0f, 0f, 65f, 100f);
		_gamesBox.Right = -5f;
		_gamesBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_gamesBox.Children.BorderPadding = new Borders(4f);
		_gamesBox.Children.WidgetPadding = new Vector2(4f, 4f);
		_gamesBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_gamesBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		_gamesBox.SelectionManager.WidgetSelected += OnGameSelected;
		_gamesBox.SelectionManager.WidgetDeselected += OnGameDeselected;
		WidgetRules.AddBlur(_gamesBox);
		AddChild(_gamesBox);
		SimpleBox gameBar = new SimpleBox();
		gameBar.CopySettingsFrom(WidgetRules.Instance.HollowWidget);
		gameBar.NineSlice.Flags = NineSliceFlags.Bottom;
		gameBar.Height = 38f;
		gameBar.DockMode = DockMode.Top;
		gameBar.Children.BorderPadding = new Borders(5f);
		_gamesBox.DockedChildren.Insert(0, gameBar);
		DropList sortList = new DropList();
		sortList.PercentileRect = new Rect(0f, 0f, 33f, 100f);
		sortList.Right = -5f;
		sortList.StateNormalTextRenderer.XmlFormatting = true;
		sortList.StateHighlightedTextRenderer.XmlFormatting = true;
		sortList.StatePressedTextRenderer.XmlFormatting = true;
		sortList.StateDisabledTextRenderer.XmlFormatting = true;
		gameBar.AddChild(sortList);
		_AddSort(Strings.KeyString("LobbyScreen/SortStatus"), StatusComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortName"), NameComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortPing"), PingComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortMode"), ModeComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortRuleset"), RulesetComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortFunds"), FundsComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortCurPlayers"), CurPlayersComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortMaxPlayers"), MaxPlayersComparison);
		_AddSort(Strings.KeyString("LobbyScreen/SortTeams"), TeamsComparison);
		sortList.ListBox.Children[App.Preferences.Get("DefaultGameSort", 0)].IsSelected = true;
		sortList.ListBox.DockedChildren.Insert(0, new MenuSeparator
		{
			DockMode = DockMode.Bottom
		});
		_reverseSort = new ToggleButton(ToggleButton.Style.Check);
		_reverseSort.Height = 28f;
		_reverseSort.TextProvider = Strings.KeyString("LobbyScreen/ReverseSort");
		_reverseSort.DockMode = DockMode.Bottom;
		_reverseSort.IsSelected = App.Preferences.Get("DefaultGameSortReverse", defaultValue: false);
		sortList.ListBox.DockedChildren.Insert(0, _reverseSort);
		_reverseSort.SelectionChanged += delegate
		{
			App.Preferences.Set("DefaultGameSortReverse", _reverseSort.IsSelected);
			_gamesBox.Children.Sort(_sortComparison);
		};
		_filtersDropper = new DropButton();
		_filtersDropper.PercentileRect = new Rect(33f, 0f, 33f, 100f);
		_filtersDropper.Right = -5f;
		_filtersDropper.StateNormalTextRenderer.XmlFormatting = true;
		_filtersDropper.StateHighlightedTextRenderer.XmlFormatting = true;
		_filtersDropper.StatePressedTextRenderer.XmlFormatting = true;
		_filtersDropper.StateDisabledTextRenderer.XmlFormatting = true;
		gameBar.AddChild(_filtersDropper);
		_filtersBox = new LayoutBox();
		_filtersBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_filtersBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		WidgetRules.AddBlur(_filtersBox);
		_filtersDropper.DropTargetController.DropTarget = _filtersBox;
		_filterJoinable = new MenuToggleItem(ToggleButton.Style.Check);
		_filterJoinable.TextProvider = Strings.KeyString("LobbyScreen/FilterJoinable");
		_filterJoinable.IsSelected = App.Preferences.Get("DefaultGameFilterJoinable", defaultValue: false);
		_filtersBox.AddChild(_filterJoinable);
		_filterJoinable.SelectionChanged += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterJoinable", _filterJoinable.IsSelected);
			_filterCompatible.SelfInputActive = !_filterJoinable.IsSelected;
		};
		_filterCompatible = new MenuToggleItem(ToggleButton.Style.Check);
		_filterCompatible.DeselectedDisabledNineSlice.CopySettingsFrom(_filterCompatible.SelectedDisabledNineSlice);
		_filterCompatible.SelfInputActive = !_filterJoinable.IsSelected;
		_filterCompatible.TextProvider = Strings.KeyString("LobbyScreen/FilterCompatible");
		_filterCompatible.IsSelected = App.Preferences.Get("DefaultGameFilterCompatible", defaultValue: false);
		_filtersBox.AddChild(_filterCompatible);
		_filterCompatible.SelectionChanged += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterCompatible", _filterCompatible.IsSelected);
		};
		_filtersBox.AddChild(new MenuSeparator());
		_filterNoPassword = new MenuToggleItem(ToggleButton.Style.Check);
		_filterNoPassword.TextProvider = Strings.KeyString("LobbyScreen/FilterNoPassword");
		_filterNoPassword.IsSelected = App.Preferences.Get("DefaultGameFilterNoPassword", defaultValue: false);
		_filtersBox.AddChild(_filterNoPassword);
		_filterNoPassword.SelectionChanged += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterNoPassword", _filterNoPassword.IsSelected);
		};
		_filtersBox.AddChild(new MenuSeparator());
		foreach (MPModes.ModeInfo mode in MPModes.ModesInOrder)
		{
			if (mode.Metadata.LobbyType == lobbyProvider.LobbyType || !lobbyProvider.LobbyType.HasValue)
			{
				ToggleButton modeFilter = new MenuToggleItem(ToggleButton.Style.Check);
				modeFilter.TextProvider = mode.Metadata.NameKey;
				modeFilter.IsSelected = App.Preferences.Get("DefaultGameFilterMode" + mode.Metadata.ID, defaultValue: false);
				_filtersBox.AddChild(modeFilter);
				_modeFilters.Add(modeFilter);
				modeFilter.SelectionChanged += delegate
				{
					OnFilterChanged();
					App.Preferences.Set("DefaultGameFilterMode" + mode.Metadata.ID, modeFilter.IsSelected);
				};
			}
		}
		_filtersBox.AddChild(new MenuSeparator());
		_filterOfficialRuleset = new MenuToggleItem(ToggleButton.Style.Check);
		_filterOfficialRuleset.TextProvider = Strings.KeyString("LobbyScreen/FilterOfficialRuleset");
		_filterOfficialRuleset.IsSelected = App.Preferences.Get("DefaultGameFilterOfficialRuleset", defaultValue: false);
		_filtersBox.AddChild(_filterOfficialRuleset);
		_filterOfficialRuleset.SelectionChanged += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterOfficialRuleset", _filterOfficialRuleset.IsSelected);
		};
		_filtersBox.AddChild(new MenuSeparator());
		_filterMinValue = new IntEditField();
		_filterMinValue.MinValue = 0;
		_filterMinValue.MaxValue = 999999999;
		_filterMinValue.Value = App.Preferences.Get("DefaultGameFilterMinValue", 0);
		_filtersBox.AddChild(UITools.WrapInLabeledBox(_filterMinValue, Strings.KeyString("LobbyScreen/FilterMinValue"), 40f, 26f, xmlFormatting: true));
		_filterMinValue.ValueChanged += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterMinValue", _filterMinValue.Value);
		};
		_filterMaxValue = new IntEditField();
		_filterMaxValue.MinValue = 0;
		_filterMaxValue.MaxValue = 999999999;
		_filterMaxValue.Value = App.Preferences.Get("DefaultGameFilterMaxValue", 999999999);
		_filtersBox.AddChild(UITools.WrapInLabeledBox(_filterMaxValue, Strings.KeyString("LobbyScreen/FilterMaxValue"), 40f, 26f, xmlFormatting: true));
		_filterMaxValue.ValueChanged += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterMaxValue", _filterMaxValue.Value);
		};
		_filtersBox.AddChild(new MenuSeparator());
		_pingFilters = new ListBox();
		_pingFilters.NineSlice.Flags = NineSliceFlags.None;
		_pingFilters.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
		_pingFilters.ChildMask.SelfActive = false;
		for (int i = GameApp.Rules.Menus.LatencyLevels.Length - 1; i >= 0; i--)
		{
			LatencyLevel ll = GameApp.Rules.Menus.LatencyLevels[i];
			ImageListItem ili = new ImageListItem(ll.Sprite)
			{
				Width = 32f,
				UserData = ll
			};
			_pingFilters.AddChild(ili);
		}
		_pingFilters.Children[App.Preferences.Get("DefaultGameFilterPing", 0)].IsSelected = true;
		_filtersBox.AddChild(UITools.WrapInLabeledBox(_pingFilters, Strings.KeyString("LobbyScreen/FilterPing"), 33f));
		_pingFilters.SelectionManager.WidgetSelected += delegate
		{
			OnFilterChanged();
			App.Preferences.Set("DefaultGameFilterPing", _pingFilters.Children.IndexOf(_pingFilters.SelectedWidget));
		};
		_filtersBox.AddChild(new MenuSeparator());
		_clearFiltersBtn = new Button();
		_clearFiltersBtn.TextProvider = Strings.KeyString("LobbyScreen/ClearFilters");
		_clearFiltersBtn.Height = 32f;
		_filtersBox.AddChild(_clearFiltersBtn);
		_clearFiltersBtn.Clicked += delegate
		{
			_filterJoinable.IsSelected = false;
			_filterCompatible.IsSelected = false;
			_filterNoPassword.IsSelected = false;
			foreach (ToggleButton current in _modeFilters)
			{
				current.IsSelected = false;
			}
			_filterOfficialRuleset.IsSelected = false;
			_filterMinValue.Value = _filterMinValue.MinValue;
			_filterMaxValue.Value = _filterMaxValue.MaxValue;
			_pingFilters.Children[0].IsSelected = true;
		};
		_search = new TextSearchField();
		_search.PercentileRect = new Rect(66f, 0f, 34f, 100f);
		_search.TextChanged += delegate
		{
			RefreshDisplayedGames();
		};
		gameBar.AddChild(_search);
		_infoBox = new ScrollBox();
		_infoBox.PercentileRect = new Rect(65f, 0f, 35f, 100f);
		_infoBox.Left = 5f;
		_infoBox.Bottom = -50f;
		_infoBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_infoBox.Children.BorderPadding = new Borders(10f, 5f, 10f, 5f);
		_infoBox.Children.WidgetPadding = new Vector2(5f, 5f);
		_infoBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_infoBox.ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
		WidgetRules.AddBlur(_infoBox);
		AddChild(_infoBox);
		LayoutBox buttonsBox = new LayoutBox();
		buttonsBox.NineSlice.Flags = NineSliceFlags.None;
		buttonsBox.PercentileRect = new Rect(65f, 100f, 35f, 0f);
		buttonsBox.Left = 5f;
		buttonsBox.Top = -40f;
		AddChild(buttonsBox);
		_joinBtn = new Button(WidgetRules.Instance.OkayButton);
		_joinBtn.SelfInputActive = _gamesBox.SelectedWidget != null;
		_joinBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_joinBtn.Right = -2f;
		_joinBtn.TextProvider = Strings.KeyString("LobbyScreen/Join");
		_joinBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/JoinTip");
		_joinBtn.StateNormalTextRenderer.FontSize = 24;
		_joinBtn.StateHighlightedTextRenderer.FontSize = 24;
		_joinBtn.StatePressedTextRenderer.FontSize = 24;
		_joinBtn.StateDisabledTextRenderer.FontSize = 24;
		_joinBtn.Clicked += OnJoinClicked;
		buttonsBox.AddChild(_joinBtn);
		_syncBtn = new Button();
		_syncBtn.SelfActive = false;
		_syncBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_syncBtn.Right = -2f;
		_syncBtn.TextProvider = Strings.KeyString("LobbyScreen/SyncMods");
		_syncBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/SyncModsTip");
		_syncBtn.StateNormalTextRenderer.FontSize = 24;
		_syncBtn.StateHighlightedTextRenderer.FontSize = 24;
		_syncBtn.StatePressedTextRenderer.FontSize = 24;
		_syncBtn.StateDisabledTextRenderer.FontSize = 24;
		_syncBtn.Clicked += OnSyncModsClicked;
		buttonsBox.AddChild(_syncBtn);
		Button hostBtn = new Button(WidgetRules.Instance.OkayButton);
		hostBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		hostBtn.Left = 2f;
		hostBtn.TextProvider = Strings.KeyString("LobbyScreen/Host");
		hostBtn.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/HostTip");
		hostBtn.StateNormalTextRenderer.FontSize = 24;
		hostBtn.StateHighlightedTextRenderer.FontSize = 24;
		hostBtn.StatePressedTextRenderer.FontSize = 24;
		hostBtn.StateDisabledTextRenderer.FontSize = 24;
		buttonsBox.AddChild(hostBtn);
		hostBtn.Clicked += delegate
		{
			HostGameClicked?.Invoke();
		};
		Spinner searchingSpinner = new Spinner();
		searchingSpinner.AnchorRect = AnchorPresets.Center;
		searchingSpinner.Location = -searchingSpinner.Size / 2f;
		_gamesBox.Components.Add(new WidgetSingleChild<Spinner>(_gamesBox.NineSlice, searchingSpinner));
		_gamesBox.Children.ChildAdded += _OnChildAdded;
		_gamesBox.Children.ChildRemoved += _OnChildAdded;
		Label searchingLabel = new Label();
		searchingLabel.AnchorRect = AnchorPresets.BottomCenter;
		searchingLabel.Location = new Vector2(0f, 10f);
		searchingLabel.TextRenderer.HAlignment = HAlignment.Center;
		searchingLabel.TextRenderer.VAlignment = VAlignment.Top;
		searchingLabel.TextRenderer.OversizeMode = OversizeMode.None;
		searchingLabel.TextProvider = Strings.KeyString("LobbyScreen/NoGamesFound");
		searchingSpinner.Components.Add(new WidgetSingleChild<Label>(searchingSpinner, searchingLabel));
		OnFilterChanged();
		OnGamesAdded(null, new DataRangeEventArgs(0, _lobby.Games.Count));
		_lobby.Games.DataRangeAdded += OnGamesAdded;
		_lobby.Games.DataRangeUpdated += OnGamesUpdated;
		_lobby.Games.DataRangeRemoving += OnGamesRemoving;
		void _AddSort(ITextProvider name, Comparison<GameItem> comparison)
		{
			ListItem li = new ListItem();
			li.TextProvider = name;
			li.StateNormalTextRenderer.XmlFormatting = true;
			li.StateHighlightedTextRenderer.XmlFormatting = true;
			li.StatePressedTextRenderer.XmlFormatting = true;
			li.StateDisabledTextRenderer.XmlFormatting = true;
			li.SelectedTextRenderer.XmlFormatting = true;
			li.Selected += delegate
			{
				_sortComparison = _ReversibleComparison;
				_gamesBox.Children.Sort(_sortComparison);
				App.Preferences.Set("DefaultGameSort", sortList.ListBox.Children.IndexOf(li));
				int _ReversibleComparison(GameItem a, GameItem b)
				{
					if (_reverseSort.IsSelected)
					{
						return comparison(b, a);
					}
					return comparison(a, b);
				}
			};
			sortList.AddChild(li);
		}
		void _OnChildAdded(object? sender, ChildEventArgs<GameItem> eventArgs)
		{
			searchingSpinner.SelfActive = _gamesBox.Children.Count == 0;
		}
	}

	/// <summary>
	/// Called when one or more games are added to the list of games.
	/// </summary>
	private void OnGamesAdded(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			LobbyGameInfo info = _lobby.Games[i + e.StartIndex];
			GameItem item = new GameItem(info);
			_gameItems.Add(item);
			if (ShouldShowGame(item))
			{
				_gamesBox.Children.Insert(FindInsertIndex(item), item);
			}
			item.SendPings(this, _lobby);
			item.DoubleClicked += delegate
			{
				if (item.IsJoinable)
				{
					JoinGameClicked?.Invoke(item.Info.EndPoint, item.Info.HasPassword);
				}
				else if (item.HasIncompatibleMods)
				{
					SynchronizeModsWith(item.Info);
				}
			};
		}
	}

	/// <summary>
	/// Called when one or more games are updated.
	/// </summary>
	private void OnGamesUpdated(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			LobbyGameInfo info = _lobby.Games[i + e.StartIndex];
			GameItem item = _gameItems.Find((GameItem gi) => object.Equals(gi.Info.EndPoint, info.EndPoint));
			item.Update(info);
			UpdateVisibilityAndPosition(item);
			if (item.IsSelected)
			{
				_infoBox.Children.Clear();
				item.PopulateGameInfo(_infoBox);
				_joinBtn.SelfInputActive = item.IsJoinable;
				bool syncMods = !item.IsJoinable && item.HasIncompatibleMods;
				_joinBtn.SelfActive = !syncMods;
				_syncBtn.SelfActive = syncMods;
			}
		}
	}

	/// <summary>
	/// Updates the visibility and sort position of the specified game.
	/// </summary>
	private void UpdateVisibilityAndPosition(GameItem item)
	{
		if (ShouldShowGame(item))
		{
			if (item.Parent == null)
			{
				_gamesBox.Children.Insert(FindInsertIndex(item), item);
			}
			else
			{
				ResortGameItem(item);
			}
		}
		else if (item.Parent != null)
		{
			_gamesBox.Children.Remove(item);
		}
	}

	/// <summary>
	/// Called when one or more games are removed from the list of games.
	/// </summary>
	private void OnGamesRemoving(object? sender, DataRangeEventArgs e)
	{
		for (int i = 0; i < e.Count; i++)
		{
			LobbyGameInfo info = _lobby.Games[i + e.StartIndex];
			GameItem item = _gameItems.Find((GameItem gi) => object.Equals(gi.Info.EndPoint, info.EndPoint));
			_gameItems.Remove(item);
			if (item.Parent != null)
			{
				item.SelfRenderingDeactivated += delegate
				{
					_gamesBox.Children.Remove(item);
				};
				item.SelfActive = false;
			}
		}
	}

	/// <summary>
	/// Called when a game is selected.
	/// </summary>
	private void OnGameSelected(object? sender, WidgetEventArgs e)
	{
		GameItem item = _gamesBox.SelectedWidget;
		_joinBtn.SelfInputActive = item.IsJoinable;
		item.PopulateGameInfo(_infoBox);
		bool syncMods = !item.IsJoinable && item.HasIncompatibleMods;
		_joinBtn.SelfActive = !syncMods;
		_syncBtn.SelfActive = syncMods;
	}

	/// <summary>
	/// Called when a game is deselected.
	/// </summary>
	private void OnGameDeselected(object? sender, WidgetEventArgs e)
	{
		_joinBtn.SelfInputActive = false;
		_joinBtn.SelfActive = true;
		_syncBtn.SelfActive = false;
		_infoBox.Children.Clear();
	}

	/// <summary>
	/// Called when the player clicks to join a game.
	/// </summary>
	private void OnJoinClicked(object? sender, EventArgs e)
	{
		GameItem item = _gamesBox.SelectedWidget;
		if (item != null)
		{
			JoinGameClicked?.Invoke(item.Info.EndPoint, item.Info.HasPassword);
		}
	}

	/// <summary>
	/// Called when the player clicks to synchronize mods with the host.
	/// </summary>
	private void OnSyncModsClicked(object? sender, EventArgs e)
	{
		GameItem item = _gamesBox.SelectedWidget;
		if (item != null)
		{
			SynchronizeModsWith(item.Info);
		}
	}

	/// <summary>
	/// Synchronizes mods with the specified game.
	/// </summary>
	private static void SynchronizeModsWith(LobbyGameInfo info)
	{
		ModsSyncDialog dlg = new ModsSyncDialog(info.Mods, ModsSyncDialog.ModsSyncMode.SyncWithHost, allowSkip: false);
		App.Director.PushState(dlg);
	}

	/// <summary>
	/// Called when a filter has changed.
	/// </summary>
	private void OnFilterChanged()
	{
		int count = _filtersBox.Children.OfType<SelectableButton>().Count((SelectableButton b) => b.IsSelected);
		if (_filterMinValue.Value > _filterMinValue.MinValue)
		{
			count++;
		}
		if (_filterMaxValue.Value < _filterMaxValue.MaxValue)
		{
			count++;
		}
		if (!_pingFilters.Children[0].IsSelected)
		{
			count++;
		}
		DropButton filtersDropper = _filtersDropper;
		ITextProvider textProvider2;
		if (count <= 0)
		{
			ITextProvider textProvider = Strings.KeyString("LobbyScreen/FiltersNone");
			textProvider2 = textProvider;
		}
		else
		{
			ITextProvider textProvider = Strings.KeyStringFmt("LobbyScreen/FiltersFmt", count);
			textProvider2 = textProvider;
		}
		filtersDropper.TextProvider = textProvider2;
		_clearFiltersBtn.SelfInputActive = count > 0;
		RefreshDisplayedGames();
	}

	/// <summary>
	/// Refreshes the list of displayed games.
	/// </summary>
	private void RefreshDisplayedGames()
	{
		foreach (GameItem item in _gameItems)
		{
			UpdateVisibilityAndPosition(item);
		}
	}

	/// <summary>
	/// Returns whether the specified game should be shown in the list.
	/// </summary>
	private bool ShouldShowGame(GameItem item)
	{
		if (_filterJoinable.IsSelected && !item.IsJoinable)
		{
			return false;
		}
		if (_filterCompatible.IsSelected && !item.IsCompatible)
		{
			return false;
		}
		if (_filterNoPassword.IsSelected && item.Info.HasPassword)
		{
			return false;
		}
		if (_filterOfficialRuleset.IsSelected && !item.Info.OfficialRuleset.HasValue)
		{
			return false;
		}
		if (_modeFilters.Any((ToggleButton toggleButton) => toggleButton.IsSelected))
		{
			for (int i = 0; i < _modeFilters.Count; i++)
			{
				MPModes.ModeInfo mode = MPModes.ModesInOrder[i];
				ToggleButton tb = _modeFilters[i];
				if (!tb.IsSelected && item.Info.Mode == mode.Metadata.ID)
				{
					return false;
				}
			}
		}
		if (item.Info.ModeSettings.Any(((string Key, int Value) kvp) => kvp.Key == "TeamFunds"))
		{
			int teamFunds = item.Info.ModeSettings.First(((string Key, int Value) kvp) => kvp.Key == "TeamFunds").Value;
			if (teamFunds < _filterMinValue.Value || teamFunds > _filterMaxValue.Value)
			{
				return false;
			}
		}
		LatencyLevel ll = (LatencyLevel)_pingFilters.SelectedWidget.UserData;
		if (item.Ping > ll.MaxLatency)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(_search.Text) && item.Info.GameName.IndexOf(_search.Text, StringComparison.CurrentCultureIgnoreCase) < 0 && item.Info.HostName.IndexOf(_search.Text, StringComparison.CurrentCultureIgnoreCase) < 0)
		{
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns the insertion index for the specified game.
	/// </summary>
	private int FindInsertIndex(GameItem item)
	{
		int i;
		for (i = 0; i < _gamesBox.Children.Count && _sortComparison(item, _gamesBox.Children[i]) >= 0; i++)
		{
		}
		return i;
	}

	/// <summary>
	/// Moves the specified game to its proper place in the sorted list.
	/// </summary>
	private void ResortGameItem(GameItem item)
	{
		int i = _gamesBox.Children.IndexOf(item);
		while (i > 0 && _sortComparison(item, _gamesBox.Children[i - 1]) < 0)
		{
			i--;
		}
		for (; i < _gamesBox.Children.Count - 1 && _sortComparison(item, _gamesBox.Children[i + 1]) > 0; i++)
		{
		}
		_gamesBox.Children.MoveChild(item, i);
	}

	/// <summary>
	/// Sorts games by their status.
	/// </summary>
	private static int StatusComparison(GameItem x, GameItem y)
	{
		int ret = _GetStatusCode(x).CompareTo(_GetStatusCode(y));
		if (ret != 0)
		{
			return ret;
		}
		TimeSpan? timeRemaining = x.Info.TimeRemaining;
		if (timeRemaining.HasValue)
		{
			TimeSpan xRemaining = timeRemaining.GetValueOrDefault();
			timeRemaining = y.Info.TimeRemaining;
			if (timeRemaining.HasValue)
			{
				TimeSpan yRemaining = timeRemaining.GetValueOrDefault();
				return xRemaining.CompareTo(yRemaining);
			}
			return -1;
		}
		if (y.Info.TimeRemaining.HasValue)
		{
			return 1;
		}
		return 0;
		static int _GetStatusCode(GameItem item)
		{
			int status = 0;
			if (item.Info.HasPassword)
			{
				status |= 1;
			}
			if (item.Info.IsInProgress)
			{
				status |= 2;
			}
			if (item.Info.CurPlayers >= item.Info.MaxPlayers)
			{
				status |= 4;
			}
			if (item.Info.IsClosed)
			{
				status |= 8;
			}
			if (item.Info.RulesHash != GameApp.Rules.RulesHash)
			{
				status |= 0x10;
			}
			if (status == 0 && !item.IsJoinable)
			{
				status |= 0x20;
			}
			return status;
		}
	}

	/// <summary>
	/// Sorts games by their name.
	/// </summary>
	private static int NameComparison(GameItem x, GameItem y)
	{
		return StringComparer.CurrentCultureIgnoreCase.Compare(x.Info.GameName, y.Info.GameName);
	}

	/// <summary>
	/// Sorts games by their ping.
	/// </summary>
	private static int PingComparison(GameItem x, GameItem y)
	{
		return x.Ping.CompareTo(y.Ping);
	}

	/// <summary>
	/// Sorts games by their game mode.
	/// </summary>
	private static int ModeComparison(GameItem x, GameItem y)
	{
		return _GetMode(x).CompareTo(_GetMode(y));
		static int _GetMode(GameItem item)
		{
			return MPModes.ModesInOrder.FindIndex((MPModes.ModeInfo m) => m.Metadata.ID == item.Info.Mode);
		}
	}

	/// <summary>
	/// Sorts games by their ruleset.
	/// </summary>
	private static int RulesetComparison(GameItem x, GameItem y)
	{
		int xx = ((!x.Info.OfficialRuleset.HasValue) ? 1 : 0);
		int yy = ((!y.Info.OfficialRuleset.HasValue) ? 1 : 0);
		int res = xx.CompareTo(yy);
		if (res != 0)
		{
			return res;
		}
		res = ModeComparison(x, y);
		if (res != 0)
		{
			return res;
		}
		xx = x.Info.OfficialRuleset ?? int.MaxValue;
		yy = y.Info.OfficialRuleset ?? int.MaxValue;
		return xx.CompareTo(yy);
	}

	/// <summary>
	/// Sorts games with lowest current players first.
	/// </summary>
	private static int CurPlayersComparison(GameItem x, GameItem y)
	{
		return x.Info.CurPlayers.CompareTo(y.Info.CurPlayers);
	}

	/// <summary>
	/// Sorts games with lowest max players first.
	/// </summary>
	private static int MaxPlayersComparison(GameItem x, GameItem y)
	{
		return x.Info.MaxPlayers.CompareTo(y.Info.MaxPlayers);
	}

	/// <summary>
	/// Sorts games with fewest number of teams first.
	/// </summary>
	private static int TeamsComparison(GameItem x, GameItem y)
	{
		return GetTeams(x).CompareTo(GetTeams(y));
	}

	/// <summary>
	/// Sorts games with the lowest funds first.
	/// </summary>
	private static int FundsComparison(GameItem x, GameItem y)
	{
		return GetFunds(x).CompareTo(GetFunds(y));
	}

	/// <summary>
	/// Returns the number of teams in the specified game.
	/// </summary>
	private static int GetTeams(GameItem item)
	{
		if (item.Info.ModeSettings.Any(((string Key, int Value) kvp) => kvp.Key == "TeamCount"))
		{
			return item.Info.ModeSettings.First(((string Key, int Value) kvp) => kvp.Key == "TeamCount").Value;
		}
		return 0;
	}

	/// <summary>
	/// Returns the amount of funds available in the specified game.
	/// </summary>
	private static int GetFunds(GameItem item)
	{
		if (item.Info.ModeSettings.Any(((string Key, int Value) kvp) => kvp.Key == "TeamFunds"))
		{
			return item.Info.ModeSettings.First(((string Key, int Value) kvp) => kvp.Key == "TeamFunds").Value;
		}
		return int.MaxValue;
	}
}
