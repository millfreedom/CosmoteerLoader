using System;
using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Animation;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Gui.Triggers.TweenTriggers;
using Halfling.Network;

namespace Cosmoteer.Modes.Pvp;

/// <summary>
/// Shows the scores of every player in a pointmatch game.
/// </summary>
internal class Scoreboard : ScrollBox
{
	/// <summary>
	/// Provides player and team data for a scoreboard.
	/// </summary>
	public interface IScoreboardDataProvider
	{
		/// <summary>
		/// Gets the NetManager for the current game session.
		/// </summary>
		NetManager NetManager { get; }

		/// <summary>
		/// Returns whether the specified player has been defeated.
		/// </summary>
		bool IsPlayerDefeated(MessengerID playerID);

		/// <summary>
		/// Returns whether the specified team has been defeated.
		/// </summary>
		bool IsTeamDefeated(int team);
	}

	/// <summary>
	/// Stores configuration info for a Scoreboard.
	/// </summary>
	public class ScoreboardConfig
	{
		public bool ShowTeams;

		public readonly string KeyStringGroup;

		public readonly List<PlayerInfo> Players = new List<PlayerInfo>();

		public readonly List<ColumnInfo> Columns = new List<ColumnInfo>();

		public bool ShowColumnHeaders = true;

		public bool ShowLatency;

		public Font Font = Halfling.Graphics.Text.Font.Default;

		public int HeaderFontSize = 16;

		public int TeamFontSize = 16;

		public int PlayerFontSize = 16;

		public float HeaderHeight = 28f;

		public float TeamHeight = 28f;

		public float PlayerHeight = 28f;

		public float NameWidth = 200f;

		public float ValueWidth = 100f;

		public HAlignment NameAlignment;

		public HAlignment ValueAlignment = HAlignment.Center;

		public bool Interactive;

		public bool LocalPlayerIsHost;

		public bool EnableScrollbar;

		public int VictoryPointLimit;

		public ScoreboardConfig(string keyStringGroup)
		{
			KeyStringGroup = keyStringGroup;
		}
	}

	/// <summary>
	/// Stores information about a player on the scoreboard.
	/// </summary>
	public class PlayerInfo
	{
		public readonly string Name;

		public MessengerID PlayerID;

		public string? UniquePlayerKey;

		public Color? Color;

		public int Team;

		public bool IsLocalPlayer;

		public bool IsHost;

		public bool IsHuman;

		public bool IsAIPlayer;

		public bool IsObserver;

		public PlayerInfo(string name)
		{
			Name = name;
		}
	}

	/// <summary>
	/// Stores information about a column on the scoreboard.
	/// </summary>
	public class ColumnInfo
	{
		public readonly ITextProvider Name;

		public readonly Func<MessengerID, float> GetValueForPlayer;

		public readonly Func<int, float> GetValueForTeam;

		public Func<float, string>? FormatValue;

		public Func<MessengerID, Texture>? GetShipTexture;

		public ShowColumnForRowType? ShowColumn;

		public bool IsVPColumn;

		public Image? VPIcon;

		public Image? VPWonIcon;

		public bool SortAscending;

		public bool XmlFormatting;

		public ColumnInfo(ITextProvider name, Func<MessengerID, float> getValueForPlayer, Func<int, float> getValueForTeam)
		{
			Name = name;
			GetValueForPlayer = getValueForPlayer;
			GetValueForTeam = getValueForTeam;
		}
	}

	/// <summary>
	/// Delegate that enables the scoreboard to have different behavior depending upon whether the column is in a TeamBox or a PlayerRow.
	/// </summary>
	public delegate bool ShowColumnForRowType(bool isTeamBox);

	/// <summary>
	/// Shows the column values for a single team and contains a row for each player in that team.
	/// </summary>
	private class TeamBox : LayoutBox, IComparable, IComparable<TeamBox>
	{
		private readonly Scoreboard _scoreboard;

		private readonly int _team;

		private readonly Label _teamNameLbl;

		private readonly Label[] _columnLabels;

		private readonly float[] _columnValues;

		private readonly Image[]? _victoryPointIcons;

		private readonly bool[]? _victoryPoints;

		/// <summary>
		/// Creates a new TeamBox.
		/// </summary>
		public TeamBox(Scoreboard scoreboard, int team, ScoreboardConfig config)
		{
			_scoreboard = scoreboard;
			_team = team;
			NineSlice.Flags = NineSliceFlags.None;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
			LayoutBox teamRowBox = new LayoutBox();
			teamRowBox.NineSlice.Flags = NineSliceFlags.None;
			teamRowBox.Height = config.TeamHeight;
			teamRowBox.DockMode = DockMode.Top;
			teamRowBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
			teamRowBox.Children.WidgetPadding = new Vector2(5f, 0f);
			DockedChildren.Add(teamRowBox);
			_teamNameLbl = new Label();
			_teamNameLbl.Width = config.NameWidth;
			Label teamNameLbl = _teamNameLbl;
			ITextProvider textProvider2;
			if (team != -1)
			{
				ITextProvider textProvider = Strings.KeyStringFmt(config.KeyStringGroup + "/TeamFmt", team + 1);
				textProvider2 = textProvider;
			}
			else
			{
				ITextProvider textProvider = Strings.KeyString(config.KeyStringGroup + "/Observers");
				textProvider2 = textProvider;
			}
			teamNameLbl.TextProvider = textProvider2;
			_teamNameLbl.TextRenderer.Font = config.Font;
			_teamNameLbl.TextRenderer.FontSize = config.TeamFontSize;
			_teamNameLbl.TextRenderer.FontStyle = FontStyle.Bold;
			_teamNameLbl.TextRenderer.HAlignment = config.NameAlignment;
			_teamNameLbl.TextRenderer.OversizeMode = OversizeMode.None;
			teamRowBox.AddChild(_teamNameLbl);
			_columnLabels = new Label[scoreboard._columns.Count];
			_columnValues = new float[scoreboard._columns.Count];
			_victoryPointIcons = new Image[config.VictoryPointLimit];
			_victoryPoints = new bool[config.VictoryPointLimit];
			for (int i = 0; i < _columnLabels.Length; i++)
			{
				if (scoreboard._columns[i].IsVPColumn)
				{
					LayoutBox vpIconBox = new LayoutBox();
					vpIconBox.Height = config.PlayerHeight;
					vpIconBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
					vpIconBox.NineSlice.Flags = NineSliceFlags.None;
					vpIconBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
					teamRowBox.AddChild(vpIconBox);
					for (int j = 0; j < config.VictoryPointLimit; j++)
					{
						Image vpIcon = new Image(scoreboard._columns[i].VPIcon);
						vpIcon.NineSlice.Flags = NineSliceFlags.None;
						vpIcon.Width = config.PlayerHeight;
						vpIcon.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
						_victoryPointIcons[j] = vpIcon;
						vpIconBox.AddChild(vpIcon);
					}
				}
				else
				{
					Label columnLbl = new Label();
					columnLbl.Width = config.ValueWidth;
					columnLbl.TextRenderer.Font = config.Font;
					columnLbl.TextRenderer.FontSize = config.TeamFontSize;
					columnLbl.TextRenderer.FontStyle = FontStyle.Bold;
					columnLbl.TextRenderer.HAlignment = config.ValueAlignment;
					columnLbl.TextRenderer.OversizeMode = OversizeMode.None;
					columnLbl.TextRenderer.XmlFormatting = scoreboard._columns[i].XmlFormatting;
					ShowColumnForRowType showColumn = scoreboard._columns[i].ShowColumn;
					if (showColumn != null)
					{
						columnLbl.SelfActive = showColumn(config.ShowTeams);
					}
					teamRowBox.AddChild(columnLbl);
					_columnLabels[i] = columnLbl;
				}
			}
		}

		/// <summary>
		/// Updates the scores displayed for this team.
		/// </summary>
		public void Update()
		{
			if (_team == -1)
			{
				return;
			}
			bool defeated = _scoreboard._data.IsTeamDefeated(_team);
			for (int i = 0; i < _columnLabels.Length; i++)
			{
				ColumnInfo column = _scoreboard._columns[i];
				Label lbl = _columnLabels[i];
				if (column.ShowColumn == null || column.ShowColumn(isTeamBox: true))
				{
					float value = column.GetValueForTeam(_team);
					_columnValues[i] = value;
					int currentVictoryPoints = (int)value;
					if (column.IsVPColumn)
					{
						for (int j = 0; j < _victoryPoints.Length; j++)
						{
							if (j < currentVictoryPoints)
							{
								if (!_victoryPoints[j])
								{
									_victoryPoints[j] = true;
									Image vpIcon = _victoryPointIcons[j];
									vpIcon.Sprite.CopySpriteFrom(column.VPWonIcon.Sprite);
								}
							}
							else if (_victoryPoints[j])
							{
								_victoryPoints[j] = false;
								Image vpIcon2 = _victoryPointIcons[j];
								vpIcon2.Sprite.CopySpriteFrom(column.VPIcon.Sprite);
							}
						}
					}
					else
					{
						lbl.SelfActive = true;
						lbl.Text = column.FormatValue?.Invoke(value) ?? value.ToString();
						if (defeated)
						{
							lbl.TextRenderer.FontStyle |= FontStyle.Strikeout;
						}
					}
				}
				else
				{
					lbl.SelfActive = false;
					_columnValues[i] = 0f;
				}
			}
			if (defeated)
			{
				_teamNameLbl.TextRenderer.FontStyle |= FontStyle.Strikeout;
			}
		}

		/// <summary>
		/// Compares this TeamBox to another TeamBox.
		/// </summary>
		int IComparable.CompareTo(object? other)
		{
			if (other is PlayerRow)
			{
				return 1;
			}
			return CompareTo((TeamBox)other);
		}

		/// <summary>
		/// Compares this TeamBox to another TeamBox.
		/// </summary>
		public int CompareTo(TeamBox? other)
		{
			for (int i = 0; i < _columnValues.Length; i++)
			{
				int ret = _columnValues[i].CompareTo(other._columnValues[i]);
				if (ret != 0)
				{
					if (_scoreboard._columns[i].SortAscending)
					{
						return ret;
					}
					return -ret;
				}
			}
			return 0;
		}
	}

	/// <summary>
	/// Shows the column values for a single player.
	/// </summary>
	private class PlayerRow : LayoutBox, IComparable, IComparable<PlayerRow>
	{
		private readonly Scoreboard _scoreboard;

		private readonly PlayerInfo _playerInfo;

		private readonly Image? _hostImg;

		private readonly Image? _latencyImg;

		private readonly Image? _disconnectedImg;

		private readonly Image? _waitingImg;

		private readonly Image? _inCommsMenuImg;

		private readonly Label _nameLbl;

		private readonly Label[]? _columnLabels;

		private readonly float[]? _columnValues;

		private readonly Widget[]? _columnWidgets;

		private readonly Image[]? _shipImages;

		private readonly Image[]? _victoryPointIcons;

		private readonly bool[]? _victoryPoints;

		private readonly bool _showTeams;

		/// <summary>
		/// Creates a new PlayerRow.
		/// </summary>
		public PlayerRow(Scoreboard scoreboard, IScoreboardDataProvider data, PlayerInfo playerInfo, ScoreboardConfig config)
		{
			PlayerRow playerRow = this;
			_scoreboard = scoreboard;
			_playerInfo = playerInfo;
			_showTeams = config.ShowTeams;
			NineSlice.Flags = NineSliceFlags.None;
			AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			AutoSize.MinHeight = config.PlayerHeight;
			Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
			Children.WidgetPadding = new Vector2(5f, 0f);
			float nameWidth = config.NameWidth;
			if (config.ShowTeams && !_playerInfo.IsObserver)
			{
				Children.BorderPadding = new Borders(25f, 0f, 0f, 0f);
				nameWidth -= Children.BorderPadding.Left;
			}
			MenuToggleItem banToggle;
			if (config.Interactive)
			{
				DynamicWidget clickable = new DynamicWidget();
				clickable.AnchorRect = AnchorPresets.Fill;
				clickable.IgnoreInLayout = true;
				clickable.StateHighlightedNineSlice.CopySettingsFrom(clickable.StateNormalNineSlice);
				clickable.StatePressedNineSlice.CopySettingsFrom(clickable.StateNormalNineSlice);
				clickable.StateNormalNineSlice.Flags = NineSliceFlags.None;
				clickable.StateHighlightedNineSlice.Flags = NineSliceFlags.Center;
				clickable.StatePressedNineSlice.Flags = NineSliceFlags.Center;
				clickable.StateHighlightedNineSlice.SelfActive = false;
				clickable.StatePressedNineSlice.SelfActive = false;
				clickable.InputStateAudio.PressedSound = null;
				AddChild(clickable);
				if (!playerInfo.IsLocalPlayer && _playerInfo.IsHuman)
				{
					ContextMenu menu = new ContextMenu();
					if (_playerInfo.UniquePlayerKey != null)
					{
						MenuToggleItem mute = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("LobbyScreen/Mute"));
						mute.ToolTips.TextProvider = Strings.KeyString("LobbyScreen/MuteTip");
						mute.IsSelected = Settings.MutedPlayers.Contains(_playerInfo.UniquePlayerKey);
						mute.Selected += OnMuted;
						mute.Deselected += OnUnmuted;
						mute.CloseWhenClicked = false;
					}
					if (config.LocalPlayerIsHost)
					{
						menu.AddItem(Strings.KeyString("GameSetupScreen/KickPlayer"), null, OnKickPlayerClicked);
						if (_playerInfo.UniquePlayerKey != null)
						{
							menu.AddItem(Strings.KeyString("GameSetupScreen/BanPlayerHost"), null, OnBanPlayerHostClicked);
						}
					}
					else if (_playerInfo.UniquePlayerKey != null)
					{
						banToggle = null;
						banToggle = menu.AddToggleItem(ToggleButton.Style.Check, Strings.KeyString("GameSetupScreen/BanPlayerClient"), Settings.BannedPlayers.Contains(_playerInfo.UniquePlayerKey), null, _ToggleBanPlayer);
					}
					clickable.ConfigureAltClick(Inputs.General.UIAltClick, (object? sender, EventArgs args) =>
					{
						menu.ShowNearCursor(playerRow.Root);
					}, WidgetRules.Instance.RightClickCursor);
				}
			}
			if (config.ShowLatency)
			{
				if (_playerInfo.IsHost)
				{
					_hostImg = new Image(GameApp.Rules.Menus.HostIcon);
					_hostImg.Width = config.PlayerHeight;
					_hostImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/Host");
					_hostImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					AddChild(_hostImg);
				}
				else if (_playerInfo.IsAIPlayer)
				{
					Image aiImg = new Image(GameApp.Rules.Menus.AiIcon);
					aiImg.Width = config.PlayerHeight;
					aiImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/AI");
					aiImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					AddChild(aiImg);
				}
				else if (_playerInfo.IsHuman)
				{
					_latencyImg = new Image();
					_latencyImg.Width = config.PlayerHeight;
					_latencyImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					AddChild(_latencyImg);
					_disconnectedImg = new Image(GameApp.Rules.Menus.DisconnectedIcon);
					_disconnectedImg.SelfActive = false;
					_disconnectedImg.Width = config.PlayerHeight;
					_disconnectedImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/Disconnected");
					_disconnectedImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					AddChild(_disconnectedImg);
				}
				if (_playerInfo.IsHuman)
				{
					_waitingImg = new Image(GameApp.Rules.Menus.WaitingIcon);
					_waitingImg.SelfActive = false;
					_waitingImg.Width = config.PlayerHeight;
					_waitingImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/Waiting");
					_waitingImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					AddChild(_waitingImg);
				}
				nameWidth -= config.PlayerHeight + 5f;
			}
			if (_playerInfo.IsHuman)
			{
				_inCommsMenuImg = new Image(GameApp.Rules.Menus.InCommsIcon);
				_inCommsMenuImg.SelfActive = false;
				_inCommsMenuImg.Width = config.PlayerHeight;
				_inCommsMenuImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/InComms");
				_inCommsMenuImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
				AddChild(_inCommsMenuImg);
			}
			if (_playerInfo.IsObserver)
			{
				Image observerImg = new Image(GameApp.Rules.Menus.ObserverIcon);
				observerImg.Width = config.PlayerHeight;
				observerImg.ToolTips.TextProvider = Strings.KeyString("Multiplayer/Observer");
				observerImg.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
				AddChild(observerImg);
				nameWidth -= observerImg.Width + 5f;
			}
			_nameLbl = new Label();
			_nameLbl.Width = nameWidth;
			_nameLbl.AutoSize.AutoHeightMode = AutoSizeMode.CalculateOnly;
			_nameLbl.Text = _playerInfo.Name;
			_nameLbl.TextRenderer.Font = config.Font;
			_nameLbl.TextRenderer.FontSize = config.PlayerFontSize;
			_nameLbl.TextRenderer.HAlignment = config.NameAlignment;
			_nameLbl.TextRenderer.OversizeMode = OversizeMode.Wrap;
			if (_playerInfo.Color.HasValue)
			{
				_nameLbl.TextRenderer.Color = _playerInfo.Color.Value;
			}
			AddChild(_nameLbl);
			if (_playerInfo.IsObserver)
			{
				return;
			}
			_columnLabels = new Label[scoreboard._columns.Count];
			_columnValues = new float[scoreboard._columns.Count];
			_columnWidgets = new Widget[scoreboard._columns.Count];
			_shipImages = new Image[scoreboard._columns.Count];
			_victoryPointIcons = new Image[config.VictoryPointLimit];
			_victoryPoints = new bool[config.VictoryPointLimit];
			for (int i = 0; i < _columnLabels.Length; i++)
			{
				if (scoreboard._columns[i].GetShipTexture == null)
				{
					if (scoreboard._columns[i].IsVPColumn && !config.ShowTeams)
					{
						LayoutBox vpIconBox = new LayoutBox();
						vpIconBox.Height = config.PlayerHeight;
						vpIconBox.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
						vpIconBox.NineSlice.Flags = NineSliceFlags.None;
						vpIconBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
						AddChild(vpIconBox);
						for (int j = 0; j < config.VictoryPointLimit; j++)
						{
							Image vpIcon = new Image(scoreboard._columns[i].VPIcon);
							vpIcon.NineSlice.Flags = NineSliceFlags.None;
							vpIcon.Width = config.PlayerHeight;
							vpIcon.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
							_victoryPointIcons[j] = vpIcon;
							vpIcon.SelfActive = true;
							vpIconBox.AddChild(vpIcon);
						}
					}
					else if (!scoreboard._columns[i].IsVPColumn || !config.ShowTeams)
					{
						Label columnLbl = new Label();
						columnLbl.Width = config.ValueWidth;
						columnLbl.TextRenderer.Font = config.Font;
						columnLbl.TextRenderer.FontSize = config.PlayerFontSize;
						columnLbl.TextRenderer.HAlignment = config.ValueAlignment;
						columnLbl.TextRenderer.OversizeMode = OversizeMode.None;
						columnLbl.TextRenderer.XmlFormatting = scoreboard._columns[i].XmlFormatting;
						if (_playerInfo.Color.HasValue)
						{
							columnLbl.TextRenderer.Color = _playerInfo.Color.Value;
						}
						if (config.ShowTeams)
						{
							columnLbl.TextRenderer.FontSize = 14;
						}
						ShowColumnForRowType showColumn = scoreboard._columns[i].ShowColumn;
						if (showColumn != null)
						{
							columnLbl.SelfActive = showColumn(config.ShowTeams);
						}
						AddChild(columnLbl);
						_columnLabels[i] = columnLbl;
						_columnWidgets[i] = columnLbl;
					}
				}
				else
				{
					LayoutBox<Widget, Widget> shipBox = new LayoutBox<Widget, Widget>();
					shipBox.NineSlice.Flags = NineSliceFlags.None;
					shipBox.Children.LayoutAlgorithm = LayoutAlgorithms.CenterMiddleByColumn;
					shipBox.Width = config.ValueWidth;
					shipBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
					AutoSize.MinHeight = config.ValueWidth;
					Image shipImage = new Image(GameApp.Rules.Menus.ShipLibraryIcon);
					shipImage.Width = config.ValueWidth;
					shipImage.Height = config.ValueWidth;
					shipImage.Sprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
					shipImage.SelfActive = true;
					Label columnLbl2 = new Label();
					columnLbl2.Width = config.ValueWidth;
					columnLbl2.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
					columnLbl2.TextRenderer.Font = config.Font;
					columnLbl2.TextRenderer.FontSize = config.PlayerFontSize;
					columnLbl2.TextRenderer.HAlignment = config.ValueAlignment;
					columnLbl2.TextRenderer.OversizeMode = OversizeMode.None;
					columnLbl2.TextRenderer.XmlFormatting = scoreboard._columns[i].XmlFormatting;
					if (_playerInfo.Color.HasValue)
					{
						columnLbl2.TextRenderer.Color = _playerInfo.Color.Value;
					}
					if (config.ShowTeams)
					{
						columnLbl2.TextRenderer.FontSize = 14;
					}
					shipBox.AddChild(shipImage);
					shipBox.AddChild(columnLbl2);
					ShowColumnForRowType showColumn2 = scoreboard._columns[i].ShowColumn;
					if (showColumn2 != null)
					{
						shipBox.SelfActive = showColumn2(config.ShowTeams);
					}
					AddChild(shipBox);
					_columnLabels[i] = columnLbl2;
					_columnWidgets[i] = shipBox;
					_shipImages[i] = shipImage;
				}
			}
			void _ToggleBanPlayer(object? sender, EventArgs e)
			{
				if (banToggle.IsSelected)
				{
					Settings.BannedPlayers.Add(playerRow._playerInfo.UniquePlayerKey);
				}
				else
				{
					Settings.BannedPlayers.Remove(playerRow._playerInfo.UniquePlayerKey);
				}
			}
		}

		/// <summary>
		/// Updates the scores displayed for this player.
		/// </summary>
		public void Update()
		{
			if (_playerInfo.IsHuman && _scoreboard._data.NetManager is BaseMPManager mpManager)
			{
				MPPlayer player = mpManager.GetPlayer(_playerInfo.PlayerID);
				if (_waitingImg != null)
				{
					_waitingImg.SelfActive = !player.HasLeftGame && player.IsDelayingGame;
				}
				if (_disconnectedImg != null)
				{
					_disconnectedImg.SelfActive = player.HasLeftGame;
				}
				if (_hostImg != null)
				{
					_hostImg.SelfActive = !player.IsDelayingGame;
				}
				if (_inCommsMenuImg != null)
				{
					_inCommsMenuImg.SelfActive = player.IsInComms;
				}
				if (_latencyImg != null)
				{
					_latencyImg.SelfActive = !player.HasLeftGame && !player.IsDelayingGame;
					_latencyImg.Sprite.CopySpriteFrom(GameApp.Rules.Menus.GetLatencyLevel(player.Latency).Sprite);
					_latencyImg.ToolTips.Text = Strings.FormatText("LobbyScreen/LatencyFmt", (int)player.Latency.Milliseconds);
				}
			}
			bool defeated = !_playerInfo.IsObserver && _scoreboard._data.IsPlayerDefeated(_playerInfo.PlayerID);
			if (!_playerInfo.IsObserver)
			{
				for (int i = 0; i < _columnLabels.Length; i++)
				{
					ColumnInfo column = _scoreboard._columns[i];
					if (column.IsVPColumn && _showTeams)
					{
						continue;
					}
					if (column.ShowColumn == null || column.ShowColumn(isTeamBox: false))
					{
						Label lbl = _columnLabels[i];
						float value = column.GetValueForPlayer(_playerInfo.PlayerID);
						_columnValues[i] = value;
						if (column.GetShipTexture != null)
						{
							Image shipImage = _shipImages[i];
							Texture tex = column.GetShipTexture(_playerInfo.PlayerID);
							shipImage.Sprite.CopySpriteFrom(tex);
							lbl.SelfActive = false;
							_columnWidgets[i].SelfActive = true;
							if (value <= 0f)
							{
								shipImage.Sprite.Shader = WidgetRules.Instance.GrayscaleIconShader;
							}
							else
							{
								shipImage.Sprite.Shader = null;
							}
						}
						else if (column.IsVPColumn)
						{
							int currentVictoryPoints = (int)value;
							for (int j = 0; j < _victoryPoints.Length; j++)
							{
								if (j < currentVictoryPoints)
								{
									if (!_victoryPoints[j])
									{
										_victoryPoints[j] = true;
										Image vpIcon = _victoryPointIcons[j];
										vpIcon.Sprite.CopySpriteFrom(column.VPWonIcon.Sprite);
									}
								}
								else if (_victoryPoints[j])
								{
									_victoryPoints[j] = false;
									Image vpIcon2 = _victoryPointIcons[j];
									vpIcon2.Sprite.CopySpriteFrom(column.VPIcon.Sprite);
								}
							}
						}
						else
						{
							lbl.Text = column.FormatValue?.Invoke(value) ?? value.ToString();
							lbl.SelfActive = true;
							_columnWidgets[i].SelfActive = true;
							if (defeated)
							{
								lbl.TextRenderer.FontStyle |= FontStyle.Strikeout;
							}
						}
					}
					else
					{
						_columnWidgets[i].SelfActive = false;
					}
				}
			}
			if (defeated)
			{
				_nameLbl.TextRenderer.FontStyle |= FontStyle.Strikeout;
			}
		}

		/// <summary>
		/// Compares this PlayerRow to another PlayerRow.
		/// </summary>
		int IComparable.CompareTo(object? other)
		{
			if (other is TeamBox)
			{
				return -1;
			}
			return CompareTo((PlayerRow)other);
		}

		/// <summary>
		/// Compares this PlayerRow to another PlayerRow.
		/// </summary>
		public int CompareTo(PlayerRow? other)
		{
			if (_playerInfo.IsObserver)
			{
				if (other._playerInfo.IsObserver)
				{
					return 0;
				}
				return 1;
			}
			if (other._playerInfo.IsObserver)
			{
				return -1;
			}
			for (int i = 0; i < _columnValues.Length; i++)
			{
				int ret = _columnValues[i].CompareTo(other._columnValues[i]);
				if (ret != 0)
				{
					if (_scoreboard._columns[i].SortAscending)
					{
						return ret;
					}
					return -ret;
				}
			}
			return 0;
		}

		/// <summary>
		/// Called when this player has been muted.
		/// </summary>
		private void OnMuted(object? sender, EventArgs e)
		{
			Settings.MutedPlayers.Add(_playerInfo.UniquePlayerKey);
		}

		/// <summary>
		/// Called when this player has been unmuted.
		/// </summary>
		private void OnUnmuted(object? sender, EventArgs e)
		{
			Settings.MutedPlayers.Remove(_playerInfo.UniquePlayerKey);
		}

		/// <summary>
		/// Called when the host clicks to kick this player out of the game.
		/// </summary>
		private void OnKickPlayerClicked(object? sender, EventArgs? e)
		{
			MPHostManager hostManager = (MPHostManager)_scoreboard._data.NetManager;
			hostManager.KickPlayer(_playerInfo.PlayerID);
		}

		/// <summary>
		/// Called when the host clicks to kick and ban a player from the game.
		/// </summary>
		private async void OnBanPlayerHostClicked(object? sender, EventArgs e)
		{
			if (await TwoButtonDialog.Show(Strings.GetText("GameSetupScreen/BanConfirmHost")) == TwoButtonDialog.DialogResponse.Option1)
			{
				OnKickPlayerClicked(null, null);
				Settings.BannedPlayers.Add(_playerInfo.UniquePlayerKey);
			}
		}
	}

	private const float COLUMN_PADDING = 5f;

	private readonly IScoreboardDataProvider _data;

	private readonly List<ColumnInfo> _columns;

	private readonly List<PlayerRow> _players = new List<PlayerRow>();

	private readonly Dictionary<int, TeamBox> _teams = new Dictionary<int, TeamBox>();

	private readonly Label[]? _columnHeaders;

	private readonly float _nameWidth;

	private readonly float _valueWidth;

	private readonly int _vpLimit;

	private readonly float _playerHeight;

	/// <summary>
	/// Creates a new Scoreboard.
	/// </summary>
	public Scoreboard(IScoreboardDataProvider data, ScoreboardConfig config)
	{
		if (data == null)
		{
			throw new ArgumentNullException("data");
		}
		if (config == null)
		{
			throw new ArgumentNullException("config");
		}
		_data = data;
		_columns = new List<ColumnInfo>(config.Columns);
		_nameWidth = config.NameWidth;
		_valueWidth = config.ValueWidth;
		_vpLimit = config.VictoryPointLimit;
		_playerHeight = config.PlayerHeight;
		AutoSize.AutoHeightMode = AutoSizeMode.Enable;
		Children.LayoutAlgorithm = LayoutAlgorithms.StretchTopToBottom;
		if (config.ShowColumnHeaders)
		{
			LayoutBox headerBox = new LayoutBox();
			headerBox.NineSlice.Flags = NineSliceFlags.None;
			headerBox.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			headerBox.AutoSize.MinHeight = config.HeaderHeight;
			headerBox.DockMode = DockMode.Top;
			headerBox.Children.LayoutAlgorithm = LayoutAlgorithms.StretchLeftToRight;
			headerBox.Children.WidgetPadding = new Vector2(5f, 0f);
			DockedChildren.Add(headerBox);
			Label playerNameHeader = new Label();
			playerNameHeader.Width = config.NameWidth;
			playerNameHeader.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
			playerNameHeader.TextProvider = Strings.KeyString(config.KeyStringGroup + "/Scoreboard/PlayerName");
			playerNameHeader.TextRenderer.Font = config.Font;
			playerNameHeader.TextRenderer.FontSize = config.HeaderFontSize;
			playerNameHeader.TextRenderer.FontStyle = FontStyle.Bold | FontStyle.Underline;
			playerNameHeader.TextRenderer.HAlignment = config.NameAlignment;
			playerNameHeader.TextRenderer.VAlignment = VAlignment.Bottom;
			playerNameHeader.TextRenderer.Padding = new Borders(0f, 6f, 0f, 6f);
			headerBox.AddChild(playerNameHeader);
			_columnHeaders = new Label[_columns.Count];
			for (int i = 0; i < _columns.Count; i++)
			{
				ColumnInfo column = _columns[i];
				Label columnHeader = new Label();
				columnHeader.Width = config.ValueWidth;
				columnHeader.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				columnHeader.TextProvider = column.Name;
				columnHeader.TextRenderer.Font = config.Font;
				columnHeader.TextRenderer.FontSize = config.HeaderFontSize;
				columnHeader.TextRenderer.FontStyle = FontStyle.Bold | FontStyle.Underline;
				columnHeader.TextRenderer.HAlignment = config.ValueAlignment;
				columnHeader.TextRenderer.VAlignment = VAlignment.Bottom;
				columnHeader.TextRenderer.Padding = new Borders(0f, 6f, 0f, 6f);
				if (column.ShowColumn != null)
				{
					columnHeader.SelfActive = column.ShowColumn(isTeamBox: false);
				}
				headerBox.AddChild(columnHeader);
				_columnHeaders[i] = columnHeader;
			}
		}
		for (int j = 0; j < config.Players.Count; j++)
		{
			PlayerInfo playerInfo = config.Players[j];
			PlayerRow playerRow = new PlayerRow(this, data, playerInfo, config);
			_players.Add(playerRow);
			if (config.ShowTeams)
			{
				int team = (playerInfo.IsObserver ? (-1) : playerInfo.Team);
				if (!_teams.TryGetValue(team, out TeamBox teamBox))
				{
					_teams.Add(team, teamBox = new TeamBox(this, team, config));
					AddChild(teamBox);
				}
				teamBox.AddChild(playerRow);
			}
			else if (playerInfo.IsObserver)
			{
				int team2 = -1;
				if (!_teams.TryGetValue(team2, out TeamBox teamBox2))
				{
					_teams.Add(team2, teamBox2 = new TeamBox(this, team2, config));
					AddChild(teamBox2);
				}
				teamBox2.AddChild(playerRow);
			}
			else
			{
				AddChild(playerRow);
			}
		}
		if (config.EnableScrollbar)
		{
			ScrollBarController.ShowVertical = ScrollBarShowMode.WhenNeeded;
			ScrollBarController.ShowHorizontal = ScrollBarShowMode.WhenNeeded;
		}
		else
		{
			ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
			ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		}
		Triggers.Add(new WidgetSelfActiveTweenTrigger((Widget widget, InfluencerWeightFunc weightFunc) =>
		{
			widget.Animator.AddActiveInfluencer(new ColorInfluencer(Color.TransparentWhite, () => 1f - weightFunc(), forceWidgetRendering: true));
		})
		{
			InTime = 0.1f,
			OutTime = 0.1f,
			DontAnimateAtFull = true
		});
	}

	/// <summary>
	/// Should be called to update the stats displayed on this Scoreboard.
	/// </summary>
	public void Update()
	{
		Width = _nameWidth + Children.BorderPadding.Left + Children.BorderPadding.Right + DockedChildren.BorderPadding.Left + DockedChildren.BorderPadding.Right + (_valueWidth + 5f) * (float)_columns.CountWhere((ColumnInfo column) => column.ShowColumn == null || column.ShowColumn(isTeamBox: false)) + ((_vpLimit > 0) ? Mathx.Max((float)_vpLimit * _playerHeight - _valueWidth, 0f) : 0f);
		foreach (PlayerRow playerRow in _players)
		{
			playerRow.Update();
		}
		foreach (TeamBox teamBox in _teams.Values)
		{
			teamBox.Update();
			teamBox.Children.Sort();
		}
		if (_columnHeaders != null)
		{
			for (int i = 0; i < _columnHeaders.Length; i++)
			{
				_columnHeaders[i].SelfActive = _columns[i].ShowColumn?.Invoke(isTeamBox: false) ?? true;
			}
		}
		Children.Sort();
	}
}
