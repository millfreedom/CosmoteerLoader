using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Game.Multiplayer.MPInputs;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.Gui;
using Halfling.Gui.Components.Graphics;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.Pointmatch.Arena;

/// <summary>
/// Implements multiplayer arena functionality on top of the base game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ArenaMode")]
internal class ArenaGameModeManager : PointmatchGameModeManager
{
	/// <summary>
	/// Can be sent by a player to initiate a manual respawn.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "ManualRespawn")]
	private class MPManualRespawnInput : MPInput
	{
		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			ArenaSimModeManager simMode = (ArenaSimModeManager)game.Sim.Mode;
			if (simMode.CanPlayerManualRespawn(playerIndex))
			{
				simMode.ManualRespawn(playerIndex);
			}
		}
	}

	private Label? _aheadBehindLbl;

	private Label? _enemyDefeatedLbl;

	private Label? _enemyDefeatedPointsLbl;

	private Button? _respawnBtn;

	/// <summary>
	/// Gets the rules for this game mode.
	/// </summary>
	public new ArenaModeRules Rules => GameApp.Rules.ArenaMode;

	/// <summary>
	/// Gets the ArenaSimModeManager for the current game simulation.
	/// </summary>
	public new ArenaSimModeManager SimMode => (ArenaSimModeManager)Sim.Mode;

	/// <summary>
	/// Gets the initialization info for this game mode.
	/// </summary>
	public new ArenaInit Init => (ArenaInit)base.Init;

	/// <summary>
	/// Creates a new ArenaGameModeManager for the specified GameRoot.
	/// </summary>
	public ArenaGameModeManager(GameRoot game, ArenaInit init)
		: base(game, init)
	{
	}

	/// <summary>
	/// Creates a new ArenaGameModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected ArenaGameModeManager(GenericSerialReader reader)
		: base(reader)
	{
	}

	/// <summary>
	/// Creates a SimModeManager for the simulation that will also be created for the specified MapNode.
	/// </summary>
	public override SimModeManager CreateSimMode(SimRoot sim, MapNode mapNode)
	{
		return new ArenaSimModeManager(sim);
	}

	/// <summary>
	/// Called by the GameRoot to update any mode-specific logic after the game updates.
	/// </summary>
	public override void Update()
	{
		base.Update();
		if (_aheadBehindLbl != null)
		{
			int ourPoints = SimMode.LocalPlayerScore;
			int highestOtherPlayer = 0;
			int highestOtherPoints = int.MinValue;
			int otherPlayersWithHighestScore = 0;
			foreach (int playerIndex in Players)
			{
				int points = SimMode.GetPlayerScore(playerIndex);
				if (playerIndex != Game.LocalPlayerIndex)
				{
					if (points > highestOtherPoints)
					{
						highestOtherPlayer = playerIndex;
						highestOtherPoints = points;
						otherPlayersWithHighestScore = 1;
					}
					else if (points == highestOtherPoints)
					{
						otherPlayersWithHighestScore++;
					}
				}
			}
			string playerName = ((otherPlayersWithHighestScore > 1) ? Strings.GetText(GetKeyStringGroup() + "/MultiplePlayers") : GetPlayerName(highestOtherPlayer));
			if (highestOtherPoints >= ourPoints)
			{
				_aheadBehindLbl.Text = Strings.FormatText(GetKeyStringGroup() + "/BehindFirstPlaceFmt", highestOtherPoints - ourPoints, playerName);
			}
			else
			{
				_aheadBehindLbl.Text = Strings.FormatText(GetKeyStringGroup() + "/AtFirstPlaceFmt", ourPoints - highestOtherPoints, playerName);
			}
		}
		if (_respawnBtn == null)
		{
			return;
		}
		_respawnBtn.SelfActive = !SimMode.LocalPlayerRespawnDelayRemaining.HasValue && !IsPlayerDefeated(Game.LocalPlayerIndex);
		if (_respawnBtn.SelfActive)
		{
			_respawnBtn.SelfInputActive = SimMode.CanLocalPlayerManualRespawn;
			if (_respawnBtn.SelfInputActive)
			{
				_respawnBtn.Text = Strings.GetText(GetKeyStringGroup() + "/ManualRespawn");
				return;
			}
			_respawnBtn.Text = Strings.FormatText(GetKeyStringGroup() + "/ManualRespawnCountdownFmt", (int)Mathx.Ceiling(SimMode.LocalPlayerManualRespawnCooldownRemaining / Sim.ClockScale.Confirmed));
		}
	}

	/// <summary>
	/// Animates on and then off the enemy defeated UI.
	/// </summary>
	public async void AnimateEnemyDefeated(int pointsEarned)
	{
		if (!_enemyDefeatedLbl.SelfActive && !_enemyDefeatedPointsLbl.SelfActive)
		{
			App.Audio.Play(Rules.EnemyDefeatedSound, AudioGroups.Interface);
			EnableScoreLabelUpdating(updatingEnabled: false);
			_enemyDefeatedLbl.SelfActive = true;
			InlineArray2<Task> buffer = default;
			buffer[0] = _enemyDefeatedLbl.Animator.TweenColorFrom(Color.TransparentWhite, 0.5f);
			buffer[1] = _enemyDefeatedLbl.Animator.TweenScaleFrom(new Vector2(2f, 2f), 0.5f);
			await Task.WhenAll(buffer);
			EnableScoreLabelUpdating(updatingEnabled: true);
			_enemyDefeatedPointsLbl.SelfActive = true;
			Task task1 = _enemyDefeatedPointsLbl.Animator.TweenColorFrom(Color.TransparentWhite, 0.5f);
			Task task2 = _enemyDefeatedPointsLbl.Animator.TweenOffsetFrom(new Vector2(0f, -25f), 0.5f);
			Time startTime = App.Clock.Time;
			Time endTime = startTime + 0.5f;
			while (App.Clock.Time < endTime)
			{
				float t = Mathx.InverseLerp(startTime, endTime, App.Clock.Time);
				int points = (int)((float)pointsEarned * t);
				_enemyDefeatedPointsLbl.Text = $"+{points}";
				await Sim.UntilDraw();
			}
			_enemyDefeatedPointsLbl.Text = $"+{pointsEarned}";
			InlineArray2<Task> buffer2 = default;
			buffer2[0] = task1;
			buffer2[1] = task2;
			await Task.WhenAll(buffer2);
			await Task.WhenAll(_enemyDefeatedLbl.Animator.TweenColorTo(Color.TransparentWhite, 1f));
			_enemyDefeatedLbl.SelfActive = false;
			await Task.WhenAll(_enemyDefeatedPointsLbl.Animator.TweenColorTo(Color.TransparentWhite, 1f));
			_enemyDefeatedPointsLbl.SelfActive = false;
		}
	}

	/// <summary>
	/// Returns whether the specified MPInput should be allowed.
	/// </summary>
	public override bool AllowMPInput(MPInput mpInput, int sourcePlayerIndex, MessengerID sourcePlayerID)
	{
		if (mpInput == null)
		{
			throw new ArgumentNullException("mpInput");
		}
		if (mpInput is MPSelfDestructShipsInput)
		{
			return false;
		}
		if (!base.AllowMPInput(mpInput, sourcePlayerIndex, sourcePlayerID))
		{
			return mpInput is MPManualRespawnInput;
		}
		return true;
	}

	/// <summary>
	/// Returns the rules for this game mode.
	/// </summary>
	protected override PointmatchModeRules GetPointmatchModeRules()
	{
		return Rules;
	}

	/// <summary>
	/// Returns the group in which keyed strings can be found.
	/// </summary>
	protected override string GetKeyStringGroup()
	{
		return "ArenaMode";
	}

	/// <summary>
	/// Creates any mode-specific GUI widgets for this mode.
	/// </summary>
	protected override void CreateModeSpecificGui()
	{
		base.CreateModeSpecificGui();
		if (Game.LocalPlayerState.Team != -5)
		{
			if (Players.Count > 1)
			{
				_aheadBehindLbl = new Label();
				_aheadBehindLbl.AnchorRect = AnchorPresets.TopCenter;
				_aheadBehindLbl.Y = 90f;
				_aheadBehindLbl.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
				_aheadBehindLbl.AutoSize.AutoHeightMode = AutoSizeMode.Enable;
				_aheadBehindLbl.AutoSize.Anchor = new Vector2(0.5f, 0f);
				_aheadBehindLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
				_aheadBehindLbl.TextRenderer.HAlignment = HAlignment.Center;
				_aheadBehindLbl.TextRenderer.VAlignment = VAlignment.Top;
				_aheadBehindLbl.TextRenderer.OversizeMode = OversizeMode.None;
				_aheadBehindLbl.TextRenderer.FontSize = 12;
				WidgetTextRenderer textRenderer = _aheadBehindLbl.TextRenderer;
				textRenderer.Color *= new Color(1f, 1f, 1f, 0.5f);
				Game.Gui.RootWidget.AddChild(_aheadBehindLbl);
				Game.Gui.IndicatorBlockers.Add(_aheadBehindLbl);
			}
			_enemyDefeatedLbl = new Label();
			_enemyDefeatedLbl.AnchorRect = AnchorPresets.TopCenter;
			_enemyDefeatedLbl.Y = 130f;
			_enemyDefeatedLbl.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/EnemyDefeated");
			_enemyDefeatedLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_enemyDefeatedLbl.TextRenderer.FontSize = 32;
			_enemyDefeatedLbl.TextRenderer.Color = WidgetRules.Instance.BadTextColor;
			_enemyDefeatedLbl.TextRenderer.FontStyle = FontStyle.Bold;
			_enemyDefeatedLbl.TextRenderer.HAlignment = HAlignment.Center;
			_enemyDefeatedLbl.TextRenderer.VAlignment = VAlignment.Center;
			_enemyDefeatedLbl.TextRenderer.OversizeMode = OversizeMode.None;
			_enemyDefeatedLbl.TextRenderer.Clip = false;
			_enemyDefeatedLbl.SelfActive = false;
			Game.Gui.RootWidget.AddChild(_enemyDefeatedLbl);
			_enemyDefeatedPointsLbl = new Label();
			_enemyDefeatedPointsLbl.AnchorRect = AnchorPresets.TopCenter;
			_enemyDefeatedPointsLbl.Y = 160f;
			_enemyDefeatedPointsLbl.Text = "+100";
			_enemyDefeatedPointsLbl.TextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_enemyDefeatedPointsLbl.TextRenderer.FontSize = 24;
			_enemyDefeatedPointsLbl.TextRenderer.FontStyle = FontStyle.Bold;
			_enemyDefeatedPointsLbl.TextRenderer.HAlignment = HAlignment.Center;
			_enemyDefeatedPointsLbl.TextRenderer.VAlignment = VAlignment.Center;
			_enemyDefeatedPointsLbl.TextRenderer.OversizeMode = OversizeMode.None;
			_enemyDefeatedPointsLbl.TextRenderer.Clip = false;
			_enemyDefeatedPointsLbl.SelfActive = false;
			Game.Gui.RootWidget.AddChild(_enemyDefeatedPointsLbl);
			_respawnBtn = new Button();
			_respawnBtn.AnchorRect = AnchorPresets.TopRight;
			_respawnBtn.Location = new Vector2(-10f, 10f);
			_respawnBtn.Height = 40f;
			_respawnBtn.AutoSize.AutoWidthMode = AutoSizeMode.Enable;
			_respawnBtn.AutoSize.Anchor = new Vector2(1f, 0f);
			_respawnBtn.ToolTips.TextProvider = Strings.KeyString(GetKeyStringGroup() + "/ManualRespawnTip");
			_respawnBtn.StateNormalTextRenderer.FontSize = 14;
			_respawnBtn.StateNormalTextRenderer.Padding = new Borders(10f, 2f, 10f, 2f);
			_respawnBtn.StateNormalTextRenderer.XmlFormatting = true;
			_respawnBtn.StateNormalTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_respawnBtn.StateHighlightedTextRenderer.FontSize = 14;
			_respawnBtn.StateHighlightedTextRenderer.Padding = new Borders(10f, 2f, 10f, 2f);
			_respawnBtn.StateHighlightedTextRenderer.XmlFormatting = true;
			_respawnBtn.StateHighlightedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_respawnBtn.StatePressedTextRenderer.FontSize = 14;
			_respawnBtn.StatePressedTextRenderer.Padding = new Borders(10f, 2f, 10f, 2f);
			_respawnBtn.StatePressedTextRenderer.XmlFormatting = true;
			_respawnBtn.StatePressedTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_respawnBtn.StateDisabledTextRenderer.FontSize = 14;
			_respawnBtn.StateDisabledTextRenderer.Padding = new Borders(10f, 2f, 10f, 2f);
			_respawnBtn.StateDisabledTextRenderer.XmlFormatting = true;
			_respawnBtn.StateDisabledTextRenderer.Font = WidgetRules.Instance.ShadowFont;
			_respawnBtn.SelfActive = false;
			_respawnBtn.Clicked += OnRespawnClicked;
			Game.Gui.RootWidget.AddChild(_respawnBtn);
			Game.Gui.IndicatorBlockers.Add(_respawnBtn);
		}
		Game.Gui.ShipGui.ShipsCard.DestructButton.Unparent();
	}

	/// <summary>
	/// Fills the specified list with the information for each scoreboard column.
	/// </summary>
	protected override void GetScoreboardColumns(List<Scoreboard.ColumnInfo> columns)
	{
		base.GetScoreboardColumns(columns);
		columns.Add(new Scoreboard.ColumnInfo(Strings.KeyString(GetKeyStringGroup() + "/Scoreboard/DamageReceived"), (MessengerID playerID) => SimMode.GetPlayerDamageReceived(GetPlayerIndex(playerID)), (int team) => SimMode.GetTeamDamageReceived(team))
		{
			FormatValue = (float value) => ((int)value).ToString("n0")
		});
	}

	/// <summary>
	/// Called when the player clicks to manually respawn.
	/// </summary>
	private async void OnRespawnClicked(object? sender, EventArgs e)
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText(GetKeyStringGroup() + "/ManualRespawnConfirm")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2 && SimMode.CanLocalPlayerManualRespawn)
		{
			Game.NetManager.EnqueueInput(new MPManualRespawnInput());
		}
	}
}
