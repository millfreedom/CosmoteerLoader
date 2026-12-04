using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Pvp;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Halfling;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui;
using Halfling.Gui.Components.DataBinding;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Components.Toggles;
using Halfling.Input;
using Halfling.Network;
using Halfling.Network.Rpc;
using Halfling.Pooling;

namespace Cosmoteer.Modes;

/// <summary>
/// The base class for GUIs that configure multiplayer games for a particular game mode.
/// </summary>
internal abstract class MPModeConfigGui : LayoutBox, IDisposable
{
	/// <summary>
	/// Exposes information about the multiplayer game being setup.
	/// </summary>
	public interface IGameInfo
	{
		/// <summary>
		/// Gets whether the local player is the game host.
		/// </summary>
		bool IsHost { get; }

		/// <summary>
		/// Gets whether the mode is only be created for prototype purposes.
		/// </summary>
		bool IsPrototype { get; }

		/// <summary>
		/// Gets the RpcManager that can be used to register custom RPC calls.
		/// </summary>
		RpcManager RpcManager { get; }

		/// <summary>
		/// Gets the IPlayerInfo object that provides information about the local player.
		/// </summary>
		IPlayerInfo? LocalPlayer { get; }

		/// <summary>
		/// Gets all of the players currently in the multiplayer game.
		/// </summary>
		IEnumerable<IPlayerInfo> Players { get; }

		/// <summary>
		/// Called when a player has been added to the game.
		/// </summary>
		event EventHandler<PlayerEventArgs> PlayerAdded;

		/// <summary>
		/// Called when a player has been removed from the game.
		/// </summary>
		event EventHandler<PlayerEventArgs> PlayerRemoved;
	}

	/// <summary>
	/// Exposes information about a player in the multiplayer game.
	/// </summary>
	public interface IPlayerInfo
	{
		/// <summary>
		/// Gets the unique ID of this player.
		/// </summary>
		MessengerID PlayerID { get; }

		/// <summary>
		/// Gets whether this player is the local player.
		/// </summary>
		bool IsLocalPlayer { get; }

		/// <summary>
		/// Gets whether this player is the "host".
		/// </summary>
		bool IsHostPlayer { get; }

		/// <summary>
		/// Gets whether this player is an AI player.
		/// </summary>
		bool IsAIPlayer { get; }

		/// <summary>
		/// Gets this player's team.
		/// </summary>
		int Team { get; }

		/// <summary>
		/// Gets the index of this player within its team.
		/// </summary>
		int IndexOnTeam { get; }

		/// <summary>
		/// Gets the ID of the type of AI to use for this AI player.
		/// </summary>
		ID<ShipAIRules>? AIType { get; }

		/// <summary>
		/// Gets the number of ships that this player has selected.
		/// </summary>
		int ShipCount { get; }

		/// <summary>
		/// Gets the total value of all selected ships combined.
		/// </summary>
		int TotalShipValue { get; }

		/// <summary>
		/// Invoked when this player's team has been changed.
		/// </summary>
		event EventHandler<EventArgs> TeamChanged;

		/// <summary>
		/// Returns the cost of the ship at the specified index.
		/// </summary>
		int GetShipCost(int shipIndex);
	}

	/// <summary>
	/// Stores information about a player-related event.
	/// </summary>
	public class PlayerEventArgs : EventArgs
	{
		/// <summary>
		/// Gets the player that is the subject of the event.
		/// </summary>
		public IPlayerInfo Player { get; }

		/// <summary>
		/// Creates a new PlayerEventArgs.
		/// </summary>
		public PlayerEventArgs(IPlayerInfo player)
		{
			if (player == null)
			{
				throw new ArgumentNullException("player");
			}
			Player = player;
		}
	}

	protected readonly IGameInfo _gameInfo;

	private Action? _onDisposing;

	private Action<MessengerID>? _onSendingInitGameState;

	private Action<List<(string Key, int Value, int SortOrder)>>? _onGettingModeSettings;

	private Action<Ruleset>? _onSettingToRuleset;

	private Predicate<Ruleset>? _onMatchesRuleset;

	private Action<Ruleset>? _onSaveToRuleset;

	private readonly List<Func<string, int, string?>>? _onGettingModeSettingTextHandlers;

	private readonly Dictionary<Widget, int> _sortValues = new Dictionary<Widget, int>();

	protected readonly LayoutBox _rulesBox;

	/// <summary>
	/// Gets the icon for this game mode.
	/// </summary>
	public abstract ISprite Icon { get; }

	/// <summary>
	/// Gets the maximum number of players that are allowed to join the game.
	/// </summary>
	public abstract int MaxPlayers { get; }

	/// <summary>
	/// Gets whether A.I. players are allowed in the game.
	/// </summary>
	public abstract bool AllowAIPlayers { get; }

	/// <summary>
	/// Returns whether this game mode config allows the use of countdown.
	/// </summary>
	public virtual bool CanUseCountdown => true;

	/// <summary>
	/// Gets whether there is a game to be loaded
	/// </summary>
	public virtual bool IsGameLoaded => false;

	/// <summary>
	/// Invoked when a setting has changed that should cause all players to become not-ready.
	/// </summary>
	public event EventHandler<EventArgs>? ReadySettingChanged;

	/// <summary>
	/// Invoked when a setting that is displayed in the info panel has changed.
	/// </summary>
	public event EventHandler<EventArgs>? InfoPanelSettingChanged;

	/// <summary>
	/// Invoked when the MaxPlayers property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<int>>? MaxPlayersChanged;

	/// <summary>
	/// Invoked when the maximum ships for a player has changed.
	/// </summary>
	public event EventHandler<EventArgs>? MaxShipsChanged;

	/// <summary>
	/// Invoked when the total available funds for a player has changed.
	/// </summary>
	public event EventHandler<EventArgs>? PlayerFundsChanged;

	/// <summary>
	/// Invoked when the possible value range of a single ship has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ShipValueRangeChanged;

	/// <summary>
	/// Called when the assignment control of some player's ships has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ShipAssignabilityChanged;

	/// <summary>
	/// Called when the visibility of some player's ships has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ShipPreviewChanged;

	/// <summary>
	/// Called when the existence or visibility of teams has changed.
	/// </summary>
	public event EventHandler<EventArgs>? TeamsChanged;

	/// <summary>
	/// Called when the joinability of teams has changed.
	/// </summary>
	public event EventHandler<EventArgs>? TeamJoinabilityChanged;

	/// <summary>
	/// Called when the legality rules for ships has changed.
	/// </summary>
	public event EventHandler<EventArgs>? ShipLegalityChanged;

	/// <summary>
	/// Initializes a new MPModeConfigGui.
	/// </summary>
	protected MPModeConfigGui(IGameInfo gameInfo)
	{
		if (gameInfo == null)
		{
			throw new ArgumentNullException("gameInfo");
		}
		_gameInfo = gameInfo;
		NineSlice.Flags = NineSliceFlags.None;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		Children.WidgetPadding = new Vector2(10f, 10f);
		LayoutBox wrapBox = new LayoutBox();
		wrapBox.SelfActive = false;
		wrapBox.NineSlice.Flags = NineSliceFlags.None;
		wrapBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		wrapBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		wrapBox.Children.WidgetPadding = new Vector2(10f, 10f);
		AddChild(wrapBox);
		ToggleButton btn = new ToggleButton(ToggleButton.Style.Expander)
		{
			TextProvider = Strings.KeyString("GameSetupScreen/AdvancedRules")
		};
		wrapBox.AddChild(btn);
		_rulesBox = new LayoutBox(WidgetRules.Instance.CategoryBox);
		_rulesBox.NineSlice.Flags = NineSliceFlags.None;
		_rulesBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		_rulesBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		_rulesBox.Children.WidgetPadding = new Vector2(10f, 10f);
		wrapBox.AddChild(_rulesBox);
		btn.ComponentToggles[_rulesBox] = new SelectionStateToggle(btn.SelectionController, onWhenSelected: true);
		this.BeforeInputWhileActive(delegate
		{
			wrapBox.SelfActive = _rulesBox.Children.Any((Widget w) => w.SelfActive);
		});
		if (gameInfo.IsPrototype)
		{
			_onGettingModeSettingTextHandlers = new List<Func<string, int, string>>();
		}
		Parented += delegate
		{
			WidgetRules.AddChildrenLocationTweens(Children);
		};
	}

	/// <summary>
	/// Called when this game mode config gui is no longer being used and should release its resources and unregister its RPCs.
	/// </summary>
	public void Dispose()
	{
		_onDisposing?.Invoke();
		OnDisposing();
	}

	/// <summary>
	/// Called when the initial game state should be sent to the specified player.
	/// </summary>
	public void SendInitialGameState(MessengerID playerID)
	{
		_onSendingInitGameState?.Invoke(playerID);
		OnSendingInitialGameState(playerID);
	}

	/// <summary>
	/// Returns the team to which a newly-joined player should be assigned.
	/// </summary>
	public abstract int GetNewPlayerTeam();

	/// <summary>
	/// Returns the maximum number of ships that the specified player can select.
	/// </summary>
	public abstract int GetMaxShipsForPlayer(IPlayerInfo player);

	/// <summary>
	/// Returns whether the local player can assign the specified other player's ships.
	/// </summary>
	public abstract bool CanAssignPlayerShips(IPlayerInfo player);

	/// <summary>
	/// Returns whether the specified player can assign the specified other player's ships.
	/// </summary>
	public abstract bool CanPlayerAssignShips(IPlayerInfo fromPlayer, IPlayerInfo forPlayer);

	/// <summary>
	/// Returns whether the local player can see the specified other player's ships.
	/// </summary>
	public abstract bool CanSeePlayerShips(IPlayerInfo player);

	/// <summary>
	/// Returns the amount of funds that the specified player has remaining.
	/// </summary>
	public abstract int GetPlayerRemainingFunds(IPlayerInfo player);

	/// <summary>
	/// Returns the text to display for the player's remaining funds.
	/// </summary>
	public virtual string GetPlayerRemainingFundsText(IPlayerInfo player, out ITextProvider tooltip)
	{
		tooltip = Strings.KeyString("GameSetupScreen/FundsRemainingTip");
		int remaining = GetPlayerRemainingFunds(player);
		if (remaining >= 0)
		{
			return Strings.FormatText("GameSetupScreen/FundsRemainingFmt", remaining);
		}
		return Strings.FormatText("GameSetupScreen/InsFundsRemainingFmt", remaining);
	}

	/// <summary>
	/// Returns the range of possible cost values for the specified ship slot of the specified player.
	/// </summary>
	public abstract Range<int> GetShipValueRange(IPlayerInfo player, int shipIndex);

	/// <summary>
	/// Returns whether the cost to purchase techs should be included in ship costs.
	/// </summary>
	public virtual bool IncludeShipTechsCost()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified team should be displayed in the list of players.
	/// </summary>
	public abstract bool CanSeeTeam(int team);

	/// <summary>
	/// Returns whether the specified player's current team is valid.
	/// </summary>
	public abstract bool IsCurrentTeamValid(IPlayerInfo player);

	/// <summary>
	/// Returns whether the specified player can join the specified team.
	/// </summary>
	public abstract bool CanPlayerJoinTeam(IPlayerInfo player, int team, bool requestedByHost);

	/// <summary>
	/// Gets the name of the specified team.
	/// </summary>
	public virtual ITextProvider GetTeamName(int team)
	{
		return Strings.KeyStringFmt("GameSetupScreen/TeamFmt", team + 1);
	}

	/// <summary>
	/// Returns whether the specified ship is legal for the specified ship slot of the specified player.
	/// </summary>
	public abstract bool IsShipLegal(IPlayerInfo player, int shipIndex, Ship ship);

	/// <summary>
	/// Returns whether the specified player is allowed to "ready" themselves to start the game.
	/// </summary>
	public abstract bool CanPlayerReady(IPlayerInfo player);

	/// <summary>
	/// Returns the team that the specified player should be placed on if they aren't ready to start the game.
	/// </summary>
	public virtual int GetNotReadyTeam(IPlayerInfo player)
	{
		return -5;
	}

	/// <summary>
	/// Returns whether the game is in a launch-able state.
	/// </summary>
	public virtual bool ValidateGameLaunch()
	{
		return true;
	}

	/// <summary>
	/// Creates the MPGameInit for this mode and current settings and the specified list of players.
	/// </summary>
	public abstract GameInit CreateMPGameInit(List<MPPlayerInit> players, ulong randSeed);

	/// <summary>
	/// Fills the specified list with settings that should be sent with lobby game update messages
	/// to be displayed in the game info panel.
	/// </summary>
	public virtual void GetModeSettingsForLobbyGameUpdate(List<(string Key, int Value)> modeSettings, out int? officialRuleset)
	{
		if (modeSettings == null)
		{
			throw new ArgumentNullException("modeSettings");
		}
		using TempList<(string, int, int)> unsorted = TempList<(string, int, int)>.Alloc();
		_onGettingModeSettings?.Invoke(unsorted);
		foreach (var (key, value, _) in unsorted.OrderBy(((string Key, int Value, int SortOrder) t) => t.SortOrder))
		{
			modeSettings.Add((key, value));
		}
		officialRuleset = null;
	}

	/// <summary>
	/// Returns the text to display for the specified mode setting in the game info panel, or null to not display the setting.
	/// </summary>
	public virtual string? GetModeSettingText(string key, int value)
	{
		foreach (Func<string, int, string> handler in _onGettingModeSettingTextHandlers)
		{
			string text = handler(key, value);
			if (text != null)
			{
				return text;
			}
		}
		return null;
	}

	/// <summary>
	/// Sets all of the game options to match the specified ruleset.
	/// </summary>
	public virtual void SetToRuleset(Ruleset ruleset)
	{
		if (ruleset == null)
		{
			throw new ArgumentNullException("ruleset");
		}
		_onSettingToRuleset?.Invoke(ruleset);
	}

	/// <summary>
	/// Returns whether the current game options match the specified ruleset.
	/// </summary>
	public virtual bool MatchesRuleset(Ruleset ruleset)
	{
		if (ruleset == null)
		{
			throw new ArgumentNullException("ruleset");
		}
		if (_onMatchesRuleset != null)
		{
			Delegate[] invocationList = _onMatchesRuleset.GetInvocationList();
			foreach (Delegate del in invocationList)
			{
				Predicate<Ruleset> callback = (Predicate<Ruleset>)del;
				if (!callback(ruleset))
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Saves the current game options to the specified ruleset.
	/// </summary>
	public virtual void SaveToRuleset(Ruleset ruleset)
	{
		if (ruleset == null)
		{
			throw new ArgumentNullException("ruleset");
		}
		_onSaveToRuleset?.Invoke(ruleset);
	}

	/// <summary>
	/// Returns the name of the specified official ruleset, or null if that ruleset doesn't exist.
	/// </summary>
	public virtual ITextProvider? GetOfficialRulesetName(int index)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns the short name of the specified official ruleset, or null if that ruleset doesn't exist.
	/// </summary>
	public virtual ITextProvider? GetOfficialRulesetShortName(int index)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Called when the GameSetupScreen is pushed onto the application state stack.
	/// </summary>
	public virtual void OnPushed()
	{
	}

	/// <summary>
	/// Creates a DropList that is synced on client and server.
	/// </summary>
	/// <typeparam name="TValue">The type of value that the DropList modifies.</typeparam>
	/// <param name="name">The name of the value.</param>
	/// <param name="tooltip">The tool tip to display when the player hovers the mouse cursor over the widget.</param>
	/// <param name="values">The list of values that can be selected.</param>
	/// <param name="defaultValue">The initial value that is selected.</param>
	/// <param name="getValueName">Maps each value to its name.</param>
	/// <param name="syncName">A string key that is used to synchronize the value over the network.</param>
	/// <param name="getValueTip">Maps each value to its tooltip.</param>
	/// <param name="onValueChanged">If not null, a callback that will be invoked when the selected value changes.</param>
	/// <param name="sortOrder">A value that controls the order in which the widget will be sorted in the list of settings.</param>
	/// <param name="showInInfoPanel">If true, this setting will be displayed in the game's info panel. This requires the GetSettingString() static method to be implemented for this setting.</param>
	/// <param name="basic">if true, this setting will be shown outside the "Advanced Game Rules" category.</param>
	/// <param name="getInfoPanelText">If showing in the info panel, overrides the default value text displayed in it.</param>
	/// <param name="showCondition">If not null, the condition under which this setting should be shown.</param>
	/// <param name="enabledCondition">If not null, the condition under which this setting is editable.</param>
	/// <param name="includeInRuleset">If true, this option will be included in rulesets.</param>
	/// <returns>A Wrapper object that stores the actual value.</returns>
	protected Wrapper<TValue>? CreateSyncedDropList<TValue>(ITextProvider name, ITextProvider tooltip, IList<TValue> values, TValue defaultValue, Func<TValue, ITextProvider> getValueName, string syncName, EventHandler<ValueChangedEventArgs<TValue>>? onValueChanged = null, Func<TValue, ITextProvider>? getValueTip = null, int sortOrder = 0, bool showInInfoPanel = false, bool basic = false, Func<TValue, string>? getInfoPanelText = null, Func<bool>? showCondition = null, Func<bool>? enabledCondition = null, Func<TValue, bool>? enableItemCondition = null, bool includeInRuleset = true)
	{
		if (_gameInfo.IsPrototype)
		{
			if (showInInfoPanel)
			{
				_onGettingModeSettingTextHandlers.Add((string key, int num) =>
				{
					if (key == syncName && num >= 0 && num < values.Count)
					{
						TValue arg = values[num];
						string text = ((getInfoPanelText != null) ? getInfoPanelText(arg) : StringTools.EscapeForXml(getValueName(arg).Text));
						return Strings.FormatText("LobbyScreen/GameInfo/SettingFmt", StringTools.EscapeForXml(name.Text), text);
					}
					return (string?)null;
				});
			}
			return null;
		}
		TValue initialValue = defaultValue;
		string prefKey = "Multiplayer." + syncName;
		if (_gameInfo.IsHost)
		{
			if (App.Preferences.ContainsKey(prefKey))
			{
				int index = App.Preferences.Get<int>(prefKey);
				if (index >= 0 && index < values.Count)
				{
					initialValue = values[index];
				}
			}
			else
			{
				Ruleset defaultRuleset = GetDefaultRuleset();
				if (defaultRuleset != null && defaultRuleset.Options.TryGetValue(syncName, out var index2) && index2 >= 0 && index2 < values.Count)
				{
					initialValue = values[index2];
				}
			}
		}
		SimpleBox box = new SimpleBox();
		box.Height = 32f;
		box.NineSlice.Flags = NineSliceFlags.None;
		box.ToolTips.TextProvider = tooltip;
		AddInSortedOrder(basic ? this : _rulesBox, box, sortOrder);
		Label lbl = new Label();
		lbl.TextProvider = name;
		lbl.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		box.AddChild(lbl);
		DropList<ListItem> dropList = new DropList<ListItem>();
		dropList.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		dropList.StateDisabledTextRenderer.CopySettingsFrom(dropList.StateNormalTextRenderer);
		dropList.StateDisabledTextRenderer.SelfActive = false;
		dropList.SelfInputActive = _gameInfo.IsHost;
		box.AddChild(dropList);
		DataBinder<ListItem, TValue> binder = dropList.ListBox.Children.BindToData(values, (TValue value) =>
		{
			ListItem listItem = new ListItem
			{
				TextProvider = getValueName(value)
			};
			if (getValueTip != null)
			{
				listItem.ToolTips.TextProvider = getValueTip(value);
			}
			return listItem;
		});
		if (initialValue != null)
		{
			binder.GetWidgetForData(initialValue).IsSelected = true;
		}
		Wrapper<TValue> ret = new Wrapper<TValue>(initialValue);
		RpcActionInvoker<int> setSelected = _gameInfo.RpcManager.RegisterRpc<int>(_SetSelected, syncName, TransmitMode.Reliable, 0, RpcAccessibility.Server);
		_onDisposing = (Action)Delegate.Combine(_onDisposing, (Action)(() =>
		{
			_gameInfo.RpcManager.UnregisterRpc(setSelected);
		}));
		if (_gameInfo.IsHost)
		{
			int index3 = dropList.ListBox.Children.IndexOf(dropList.SelectedWidget);
			setSelected(index3, RpcReceivers.Clients);
			dropList.ListBox.SelectionManager.WidgetSelected += delegate
			{
				ret.Value = binder.GetDataForWidget(dropList.SelectedWidget);
			};
			ret.ValueChanged += delegate
			{
				int num = dropList.ListBox.Children.IndexOf(binder.GetWidgetForData(ret.Value));
				setSelected(num, RpcReceivers.Others);
				App.Preferences.Set(prefKey, num);
				dropList.ListBox.Children[num].IsSelected = true;
				OnRulesetOptionChanged();
				InvokeReadySettingChanged();
				if (showInInfoPanel)
				{
					InvokeInfoPanelSettingChanged();
				}
			};
			_onSendingInitGameState = (Action<MessengerID>)Delegate.Combine(_onSendingInitGameState, (Action<MessengerID>)((MessengerID playerID) =>
			{
				int arg = dropList.ListBox.Children.IndexOf(dropList.SelectedWidget);
				setSelected(arg, RpcReceivers.Single(playerID));
			}));
			if (showInInfoPanel)
			{
				_onGettingModeSettings = (Action<List<(string, int, int)>>)Delegate.Combine(_onGettingModeSettings, (Action<List<(string, int, int)>>)((List<(string Key, int Value, int SortOrder)> modeSettings) =>
				{
					if (showCondition == null || showCondition())
					{
						int item = dropList.ListBox.Children.IndexOf(dropList.SelectedWidget);
						modeSettings.Add((syncName, item, sortOrder));
					}
				}));
			}
		}
		if (onValueChanged != null)
		{
			ret.ValueChanged += onValueChanged;
		}
		if (showCondition != null)
		{
			this.BeforeInputWhileActive(delegate
			{
				box.SelfActive = showCondition();
			});
		}
		if (_gameInfo.IsHost)
		{
			if (enabledCondition != null)
			{
				this.BeforeInputWhileActive(delegate
				{
					box.SelfInputActive = enabledCondition();
				});
			}
			if (enableItemCondition != null)
			{
				this.BeforeInputWhileActive(delegate
				{
					bool flag = false;
					int num = -1;
					for (int i = 0; i < values.Count; i++)
					{
						if (enableItemCondition(values[i]))
						{
							dropList.ListBox.Children[i].SelfActive = true;
							if (num == -1 || i < num)
							{
								num = i;
							}
						}
						else
						{
							dropList.ListBox.Children[i].SelfActive = false;
							if (dropList.ListBox.Children[i].IsSelected)
							{
								flag = true;
							}
						}
					}
					if (flag && num != -1)
					{
						dropList.ListBox.Children[num].IsSelected = true;
					}
				});
			}
		}
		if (includeInRuleset)
		{
			if (_gameInfo.IsHost)
			{
				_onSettingToRuleset = (Action<Ruleset>)Delegate.Combine(_onSettingToRuleset, (Action<Ruleset>)((Ruleset ruleset) =>
				{
					if (ruleset.Options.TryGetValue(syncName, out var value) && value >= 0 && value < values.Count)
					{
						dropList.ListBox.Children[value].IsSelected = true;
					}
					else
					{
						dropList.SelectedWidget = binder.GetWidgetForData(defaultValue);
					}
				}));
			}
			_onMatchesRuleset = (Predicate<Ruleset>)Delegate.Combine(_onMatchesRuleset, (Predicate<Ruleset>)((Ruleset ruleset) =>
			{
				int num = dropList.ListBox.Children.IndexOf(dropList.ListBox.SelectedWidget);
				int value;
				return (ruleset.Options.TryGetValue(syncName, out value) && value >= 0 && value < values.Count) ? (num == value) : (num == dropList.ListBox.Children.IndexOf(binder.GetWidgetForData(defaultValue)));
			}));
			_onSaveToRuleset = (Action<Ruleset>)Delegate.Combine(_onSaveToRuleset, (Action<Ruleset>)((Ruleset ruleset) =>
			{
				int value = dropList.ListBox.Children.IndexOf(dropList.ListBox.SelectedWidget);
				ruleset.Options[syncName] = value;
			}));
			OnRulesetOptionChanged();
		}
		return ret;
		void _SetSelected(int index4)
		{
			dropList.ListBox.Children[index4].IsSelected = true;
			ret.Value = binder.GetDataForWidget(dropList.SelectedWidget);
			OnRulesetOptionChanged();
		}
	}

	/// <summary>
	/// Creates an editable number box that is synced on client and server.
	/// </summary>
	/// <param name="name">The name of the value.</param>
	/// <param name="tooltip">The tool tip to display when the player hovers the mouse cursor over the widget.</param>
	/// <param name="minValue">The minimum value that can be entered by the host.</param>
	/// <param name="maxValue">The maximum value that can be entered by the host.</param>
	/// <param name="defaultValue">The initial value that is selected.</param>
	/// <param name="syncName">A string key that is used to synchronize the value over the network.</param>
	/// <param name="onValueChanged">If not null, a callback that will be invoked when the selected value changes.</param>
	/// <param name="sortOrder">A value that controls the order in which the widget will be sorted in the list of settings.</param>
	/// <param name="showInInfoPanel">If true, this setting will be displayed in the game's info panel. This requires the GetSettingString() static method to be implemented for this setting.</param>
	/// <param name="basic">if true, this setting will be shown outside the "Advanced Game Rules" category.</param>
	/// <param name="getInfoPanelText">If showing in the info panel, overrides the default value text displayed in it.</param>
	/// <param name="showCondition">If not null, the condition under which this setting should be shown.</param>
	/// <param name="enabledCondition">If not null, the condition under which this setting is editable.</param>
	/// <param name="includeInRuleset">If true, this option will be included in rulesets.</param>
	/// <returns>A Wrapper object that stores the actual value.</returns>
	protected Wrapper<int>? CreateSyncedNumberBox(ITextProvider name, ITextProvider tooltip, int minValue, int maxValue, int defaultValue, string syncName, EventHandler<ValueChangedEventArgs<int>>? onValueChanged = null, int sortOrder = 0, bool showInInfoPanel = false, bool basic = false, Func<int, string>? getInfoPanelText = null, Func<bool>? showCondition = null, Func<bool>? enabledCondition = null, bool includeInRuleset = true)
	{
		if (_gameInfo.IsPrototype)
		{
			if (showInInfoPanel)
			{
				_onGettingModeSettingTextHandlers.Add((string key, int num) =>
				{
					if (key == syncName && num >= minValue && num <= maxValue)
					{
						string text = ((getInfoPanelText != null) ? getInfoPanelText(num) : num.ToString());
						return Strings.FormatText("LobbyScreen/GameInfo/SettingFmt", StringTools.EscapeForXml(name.Text), text);
					}
					return (string?)null;
				});
			}
			return null;
		}
		int initialValue = defaultValue;
		string prefKey = "Multiplayer." + syncName;
		if (_gameInfo.IsHost)
		{
			if (App.Preferences.ContainsKey(prefKey))
			{
				initialValue = Mathx.Clamp(App.Preferences.Get<int>(prefKey), minValue, maxValue);
			}
			else
			{
				Ruleset defaultRuleset = GetDefaultRuleset();
				if (defaultRuleset != null && defaultRuleset.Options.TryGetValue(syncName, out var value))
				{
					initialValue = value;
				}
			}
		}
		SimpleBox box = new SimpleBox();
		box.Height = 32f;
		box.NineSlice.Flags = NineSliceFlags.None;
		box.ToolTips.TextProvider = tooltip;
		AddInSortedOrder(basic ? this : _rulesBox, box, sortOrder);
		Label lbl = new Label();
		lbl.TextProvider = name;
		lbl.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		box.AddChild(lbl);
		TextEditField editField = new TextEditField(TextEditField.Style.SingleLine);
		editField.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		editField.Text = initialValue.ToString();
		editField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		editField.InternalTextField.StateDisabledTextRenderer.CopySettingsFrom(editField.InternalTextField.StateEnabledTextRenderer);
		editField.InternalTextField.StateDisabledTextRenderer.SelfActive = false;
		editField.SelfInputActive = _gameInfo.IsHost;
		box.AddChild(editField);
		Wrapper<int> ret = new Wrapper<int>(initialValue);
		RpcActionInvoker<int> setValue = _gameInfo.RpcManager.RegisterRpc<int>(_SetValue, syncName, TransmitMode.Reliable, 0, RpcAccessibility.Server);
		_onDisposing = (Action)Delegate.Combine(_onDisposing, (Action)(() =>
		{
			_gameInfo.RpcManager.UnregisterRpc(setValue);
		}));
		if (_gameInfo.IsHost)
		{
			setValue(ret.Value, RpcReceivers.Clients);
			editField.TextChanged += delegate
			{
				ret.Value = _GetTypedValue();
			};
			editField.FocusController.Defocused += delegate
			{
				editField.Text = ret.Value.ToString();
			};
			ret.ValueChanged += delegate
			{
				setValue(ret.Value, RpcReceivers.Others);
				App.Preferences.Set(prefKey, ret.Value);
				if (!editField.FocusController.IsFocused)
				{
					editField.Text = ret.Value.ToString();
				}
				OnRulesetOptionChanged();
				InvokeReadySettingChanged();
				if (showInInfoPanel)
				{
					InvokeInfoPanelSettingChanged();
				}
			};
			_onSendingInitGameState = (Action<MessengerID>)Delegate.Combine(_onSendingInitGameState, (Action<MessengerID>)((MessengerID playerID) =>
			{
				setValue(ret.Value, RpcReceivers.Single(playerID));
			}));
			if (showInInfoPanel)
			{
				_onGettingModeSettings = (Action<List<(string, int, int)>>)Delegate.Combine(_onGettingModeSettings, (Action<List<(string, int, int)>>)((List<(string Key, int Value, int SortOrder)> modeSettings) =>
				{
					if (showCondition == null || showCondition())
					{
						modeSettings.Add((syncName, ret.Value, sortOrder));
					}
				}));
			}
		}
		if (onValueChanged != null)
		{
			ret.ValueChanged += onValueChanged;
		}
		if (showCondition != null)
		{
			this.BeforeInputWhileActive(delegate
			{
				box.SelfActive = showCondition();
			});
		}
		if (enabledCondition != null && _gameInfo.IsHost)
		{
			this.BeforeInputWhileActive(delegate
			{
				box.SelfInputActive = enabledCondition();
			});
		}
		if (includeInRuleset)
		{
			if (_gameInfo.IsHost)
			{
				_onSettingToRuleset = (Action<Ruleset>)Delegate.Combine(_onSettingToRuleset, (Action<Ruleset>)((Ruleset ruleset) =>
				{
					if (ruleset.Options.TryGetValue(syncName, out var value2))
					{
						editField.Text = value2.ToString();
					}
					else
					{
						editField.Text = defaultValue.ToString();
					}
				}));
			}
			_onMatchesRuleset = (Predicate<Ruleset>)Delegate.Combine(_onMatchesRuleset, (Predicate<Ruleset>)((Ruleset ruleset) => ruleset.Options.TryGetValue(syncName, out var value2) ? (ret.Value == value2) : (ret.Value == defaultValue)));
			_onSaveToRuleset = (Action<Ruleset>)Delegate.Combine(_onSaveToRuleset, (Action<Ruleset>)((Ruleset ruleset) =>
			{
				ruleset.Options[syncName] = ret.Value;
			}));
			OnRulesetOptionChanged();
		}
		return ret;
		int _GetTypedValue()
		{
			if (int.TryParse(editField.Text, out var value2))
			{
				return Mathx.Clamp(value2, minValue, maxValue);
			}
			return ret.Value;
		}
		void _SetValue(int value2)
		{
			editField.Text = value2.ToString();
			ret.Value = value2;
			OnRulesetOptionChanged();
		}
	}

	/// <summary>
	/// Creates an editable unsigned 64-bit number box that is synced on client and server.
	/// </summary>
	/// <param name="name">The name of the value.</param>
	/// <param name="tooltip">The tool tip to display when the player hovers the mouse cursor over the widget.</param>
	/// <param name="minValue">The minimum value that can be entered by the host.</param>
	/// <param name="maxValue">The maximum value that can be entered by the host.</param>
	/// <param name="defaultValue">The initial value that is selected.</param>
	/// <param name="syncName">A string key that is used to synchronize the value over the network.</param>
	/// <param name="onValueChanged">If not null, a callback that will be invoked when the selected value changes.</param>
	/// <param name="sortOrder">A value that controls the order in which the widget will be sorted in the list of settings.</param>
	/// <param name="basic">if true, this setting will be shown outside the "Advanced Game Rules" category.</param>
	/// <param name="showCondition">If not null, the condition under which this setting should be shown.</param>
	/// <param name="enabledCondition">If not null, the condition under which this setting is editable.</param>
	/// <returns>A Wrapper object that stores the actual value.</returns>
	protected Wrapper<ulong>? CreateSyncedUInt64NumberBox(ITextProvider name, ITextProvider tooltip, ulong minValue, ulong maxValue, ulong defaultValue, string syncName, EventHandler<ValueChangedEventArgs<ulong>>? onValueChanged = null, int sortOrder = 0, bool basic = false, Func<bool>? showCondition = null, Func<bool>? enabledCondition = null)
	{
		if (_gameInfo.IsPrototype)
		{
			return null;
		}
		SimpleBox box = new SimpleBox();
		box.Height = 32f;
		box.NineSlice.Flags = NineSliceFlags.None;
		box.ToolTips.TextProvider = tooltip;
		AddInSortedOrder(basic ? this : _rulesBox, box, sortOrder);
		Label lbl = new Label();
		lbl.TextProvider = name;
		lbl.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		box.AddChild(lbl);
		TextEditField editField = new TextEditField(TextEditField.Style.SingleLine);
		editField.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		editField.Text = defaultValue.ToString();
		editField.TextEditController.CharFilter = CharFilters.UnsignedInteger;
		editField.InternalTextField.StateDisabledTextRenderer.CopySettingsFrom(editField.InternalTextField.StateEnabledTextRenderer);
		editField.InternalTextField.StateDisabledTextRenderer.SelfActive = false;
		editField.SelfInputActive = _gameInfo.IsHost;
		box.AddChild(editField);
		Wrapper<ulong> ret = new Wrapper<ulong>(defaultValue);
		RpcActionInvoker<ulong> setValue = _gameInfo.RpcManager.RegisterRpc<ulong>(_SetValue, syncName, TransmitMode.Reliable, 0, RpcAccessibility.Server);
		_onDisposing = (Action)Delegate.Combine(_onDisposing, (Action)(() =>
		{
			_gameInfo.RpcManager.UnregisterRpc(setValue);
		}));
		if (_gameInfo.IsHost)
		{
			setValue(ret.Value, RpcReceivers.Clients);
			editField.TextChanged += delegate
			{
				ret.Value = _GetTypedValue();
			};
			editField.FocusController.Defocused += delegate
			{
				editField.Text = ret.Value.ToString();
			};
			ret.ValueChanged += delegate
			{
				editField.Text = ret.Value.ToString();
				setValue(ret.Value, RpcReceivers.Others);
				OnRulesetOptionChanged();
				InvokeReadySettingChanged();
			};
			_onSendingInitGameState = (Action<MessengerID>)Delegate.Combine(_onSendingInitGameState, (Action<MessengerID>)((MessengerID playerID) =>
			{
				setValue(ret.Value, RpcReceivers.Single(playerID));
			}));
		}
		if (onValueChanged != null)
		{
			ret.ValueChanged += onValueChanged;
		}
		if (showCondition != null)
		{
			this.BeforeInputWhileActive(delegate
			{
				box.SelfActive = showCondition();
			});
		}
		if (enabledCondition != null && _gameInfo.IsHost)
		{
			this.BeforeInputWhileActive(delegate
			{
				box.SelfInputActive = enabledCondition();
			});
		}
		return ret;
		ulong _GetTypedValue()
		{
			if (ulong.TryParse(editField.Text, out var value))
			{
				return Mathx.Clamp(value, minValue, maxValue);
			}
			return ret.Value;
		}
		void _SetValue(ulong value)
		{
			editField.Text = value.ToString();
			ret.Value = value;
			OnRulesetOptionChanged();
		}
	}

	/// <summary>
	/// Creates a ToggleButton that is synced on client and server.
	/// </summary>s
	/// <param name="name">The name of the value.</param>
	/// <param name="tooltip">The tool tip to display when the player hovers the mouse cursor over the widget.</param>
	/// <param name="defaultValue">The initial value that is selected.</param>
	/// <param name="syncName">A string key that is used to synchronize the value over the network.</param>
	/// <param name="onValueChanged">If not null, a callback that will be invoked when the selected value changes.</param>
	/// <param name="sortOrder">A value that controls the order in which the widget will be sorted in the list of settings.</param>
	/// <param name="showInInfoPanel">If true, this setting will be displayed in the game's info panel. This requires the GetSettingString() static method to be implemented for this setting.</param>
	/// <param name="basic">if true, this setting will be shown outside the "Advanced Game Rules" category.</param>
	/// <param name="getInfoPanelText">If showing in the info panel, overrides the default value text displayed in it.</param>
	/// <param name="showCondition">If not null, the condition under which this setting should be shown.</param>
	/// <param name="enabledCondition">If not null, the condition under which this setting is editable.</param>
	/// <param name="includeInRuleset">If true, this option will be included in rulesets.</param>
	/// <returns>A Wrapper object that stores the actual value.</returns>
	protected Wrapper<bool>? CreateSyncedToggleButton(ITextProvider name, ITextProvider tooltip, bool defaultValue, string syncName, EventHandler<ValueChangedEventArgs<bool>>? onValueChanged = null, int sortOrder = 0, bool showInInfoPanel = false, bool basic = false, Func<bool, string>? getInfoPanelText = null, Func<bool>? showCondition = null, Func<bool>? enabledCondition = null, bool includeInRuleset = true)
	{
		if (_gameInfo.IsPrototype)
		{
			if (showInInfoPanel)
			{
				_onGettingModeSettingTextHandlers.Add((string key, int value) =>
				{
					if (key == syncName && (value == 0 || value == 1))
					{
						string text = ((getInfoPanelText == null) ? ((value == 1) ? Strings.GetText("LobbyScreen/GameInfo/SettingYes") : Strings.GetText("LobbyScreen/GameInfo/SettingNo")) : getInfoPanelText(value == 1));
						return Strings.FormatText("LobbyScreen/GameInfo/SettingFmt", StringTools.EscapeForXml(name.Text), text);
					}
					return (string?)null;
				});
			}
			return null;
		}
		bool initialValue = defaultValue;
		string prefKey = "Multiplayer." + syncName;
		if (_gameInfo.IsHost)
		{
			if (App.Preferences.ContainsKey(prefKey))
			{
				initialValue = App.Preferences.Get<bool>(prefKey);
			}
			else
			{
				Ruleset defaultRuleset = GetDefaultRuleset();
				if (defaultRuleset != null && defaultRuleset.Options.TryGetValue(syncName, out var intValue))
				{
					initialValue = intValue != 0;
				}
			}
		}
		ToggleButton toggle = new ToggleButton(ToggleButton.Style.Check);
		toggle.Height = 32f;
		toggle.TextProvider = name;
		toggle.ToolTips.TextProvider = tooltip;
		toggle.ToolTips.InputDisabledTextProvider = tooltip;
		toggle.StateDisabledTextRenderer.CopySettingsFrom(toggle.StateNormalTextRenderer);
		toggle.SelectedDisabledNineSlice.CopySettingsFrom(toggle.SelectedNineSlice);
		toggle.DeselectedDisabledNineSlice.CopySettingsFrom(toggle.DeselectedNineSlice);
		toggle.StateDisabledTextRenderer.SelfActive = false;
		toggle.SelectedDisabledNineSlice.SelfActive = false;
		toggle.DeselectedDisabledNineSlice.SelfActive = false;
		toggle.SelfInputActive = _gameInfo.IsHost;
		toggle.IsSelected = initialValue;
		AddInSortedOrder(basic ? this : _rulesBox, toggle, sortOrder);
		Wrapper<bool> ret = new Wrapper<bool>(initialValue);
		RpcActionInvoker<bool> setSelected = _gameInfo.RpcManager.RegisterRpc<bool>(_SetSelected, syncName, TransmitMode.Reliable, 0, RpcAccessibility.Server);
		_onDisposing = (Action)Delegate.Combine(_onDisposing, (Action)(() =>
		{
			_gameInfo.RpcManager.UnregisterRpc(setSelected);
		}));
		if (_gameInfo.IsHost)
		{
			setSelected(ret.Value, RpcReceivers.Clients);
			toggle.SelectionChanged += delegate
			{
				ret.Value = toggle.IsSelected;
			};
			ret.ValueChanged += delegate
			{
				setSelected(ret.Value, RpcReceivers.Others);
				App.Preferences.Set(prefKey, ret.Value);
				toggle.IsSelected = ret.Value;
				OnRulesetOptionChanged();
				InvokeReadySettingChanged();
				if (showInInfoPanel)
				{
					InvokeInfoPanelSettingChanged();
				}
			};
			_onSendingInitGameState = (Action<MessengerID>)Delegate.Combine(_onSendingInitGameState, (Action<MessengerID>)((MessengerID playerID) =>
			{
				setSelected(ret.Value, RpcReceivers.Single(playerID));
			}));
			if (showInInfoPanel)
			{
				_onGettingModeSettings = (Action<List<(string, int, int)>>)Delegate.Combine(_onGettingModeSettings, (Action<List<(string, int, int)>>)((List<(string Key, int Value, int SortOrder)> modeSettings) =>
				{
					if (showCondition == null || showCondition())
					{
						modeSettings.Add((syncName, ret.Value ? 1 : 0, sortOrder));
					}
				}));
			}
		}
		if (onValueChanged != null)
		{
			ret.ValueChanged += onValueChanged;
		}
		if (showCondition != null)
		{
			this.BeforeInputWhileActive(delegate
			{
				toggle.SelfActive = showCondition();
			});
		}
		if (enabledCondition != null && _gameInfo.IsHost)
		{
			this.BeforeInputWhileActive(delegate
			{
				toggle.SelfInputActive = enabledCondition();
			});
		}
		if (includeInRuleset)
		{
			if (_gameInfo.IsHost)
			{
				_onSettingToRuleset = (Action<Ruleset>)Delegate.Combine(_onSettingToRuleset, (Action<Ruleset>)((Ruleset ruleset) =>
				{
					if (ruleset.Options.TryGetValue(syncName, out var value))
					{
						toggle.IsSelected = value != 0;
					}
					else
					{
						toggle.IsSelected = defaultValue;
					}
				}));
			}
			_onMatchesRuleset = (Predicate<Ruleset>)Delegate.Combine(_onMatchesRuleset, (Predicate<Ruleset>)((Ruleset ruleset) => ruleset.Options.TryGetValue(syncName, out var value) ? (ret.Value == (value != 0)) : (ret.Value == defaultValue)));
			_onSaveToRuleset = (Action<Ruleset>)Delegate.Combine(_onSaveToRuleset, (Action<Ruleset>)((Ruleset ruleset) =>
			{
				ruleset.Options[syncName] = (ret.Value ? 1 : 0);
			}));
			OnRulesetOptionChanged();
		}
		return ret;
		void _SetSelected(bool selected)
		{
			toggle.IsSelected = selected;
			ret.Value = selected;
			OnRulesetOptionChanged();
		}
	}

	/// <summary>
	/// Called when a ruleset option has been changed.
	/// </summary>
	protected virtual void OnRulesetOptionChanged()
	{
	}

	/// <summary>
	/// Returns the default ruleset, or null if there is no default ruleset.
	/// </summary>
	protected virtual Ruleset? GetDefaultRuleset()
	{
		return null;
	}

	/// <summary>
	/// Adds the specified widget in its proper sorted location.
	/// </summary>
	protected void AddInSortedOrder(LayoutBox box, Widget widget, int sortOrder)
	{
		int insertIndex = box.Children.Count;
		for (int i = 0; i < box.Children.Count; i++)
		{
			Widget w = box.Children[i];
			if (!_sortValues.TryGetValue(w, out var sv) || sortOrder < sv)
			{
				insertIndex = i;
				break;
			}
		}
		box.Children.Insert(insertIndex, widget);
		_sortValues.Add(widget, sortOrder);
	}

	/// <summary>
	/// Called when this game mode config gui is no longer being used and should release its resources and unregister its RPCs.
	/// </summary>
	protected virtual void OnDisposing()
	{
	}

	/// <summary>
	/// Called when the initial game state should be sent to the specified player.
	/// This will be done automatically for settings widgets created using MPGameModeConfig helper methods.
	/// </summary>
	protected virtual void OnSendingInitialGameState(MessengerID playerID)
	{
	}

	/// <summary>
	/// Should be called when a setting has changed that requires all players to become not-ready.
	/// This will be done automatically for settings widgets created using MPGameModeConfig helper methods.
	/// </summary>
	protected void InvokeReadySettingChanged()
	{
		ReadySettingChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Should be called when a setting has changed that should cause the info box to be refreshed.
	/// This will be done automatically for settings widgets created using MPGameModeConfig helper methods.
	/// </summary>
	protected void InvokeInfoPanelSettingChanged()
	{
		InfoPanelSettingChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the MaxPlayersChanged event.
	/// </summary>
	protected virtual void InvokeMaxPlayersChanged(ValueChangedEventArgs<int> e)
	{
		MaxPlayersChanged?.Invoke(this, e);
	}

	/// <summary>
	/// Invokes the MaxShipsChanged event.
	/// </summary>
	protected virtual void InvokeMaxShipsChanged()
	{
		MaxShipsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the PlayerFundsChanged event.
	/// </summary>
	protected virtual void InvokePlayerFundsChanged()
	{
		PlayerFundsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the ShipValueRangeChanged event.
	/// </summary>
	protected virtual void InvokeShipValueRangeChanged()
	{
		ShipValueRangeChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the ShipAssignabilityChanged event.
	/// </summary>
	protected virtual void InvokeShipAssignabilityChanged()
	{
		ShipAssignabilityChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the ShipPreviewChanged event.
	/// </summary>
	protected virtual void InvokeShipPreviewChanged()
	{
		ShipPreviewChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the TeamsChanged event.
	/// </summary>
	protected virtual void InvokeTeamsChanged()
	{
		TeamsChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the TeamJoinabilityChanged event.
	/// </summary>
	protected virtual void InvokeTeamJoinabilityChanged()
	{
		TeamJoinabilityChanged?.Invoke(this, EventArgs.Empty);
	}

	/// <summary>
	/// Invokes the ShipLegalityChanged event.
	/// </summary>
	protected virtual void InvokeShipLegalityChanged()
	{
		ShipLegalityChanged?.Invoke(this, EventArgs.Empty);
	}
}
