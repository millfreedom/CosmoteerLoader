using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Rects;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// A tab of CareerLogWindow that displays the player's active missions.
/// </summary>
internal class MissionLogTab
{
	/// <summary>
	/// Removes a mission from the player's mission log.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "AbandonMission")]
	public class MPAbandonMissionInput : MPInput
	{
		/// <summary>
		/// Gets the ID of the mission being abandoned.
		/// </summary>
		[Serialize]
		public ObjectID MissionID { get; private set; }

		/// <summary>
		/// Creates a new MPAbandonMissionInput that abandons the specified mission.
		/// </summary>
		public MPAbandonMissionInput(Mission m)
		{
			if (m == null)
			{
				throw new ArgumentNullException("m");
			}
			MissionID = m.MissionID;
		}

		/// <summary>
		/// Executes this input on the specified game.
		/// </summary>
		/// <param name="playerIndex">The index of the player that made this input.</param>
		/// <param name="playerID">The ID of the player that made this input.</param>
		/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
		public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
		{
			MissionManager mm = ((CareerGameModeManager)game.Mode).Missions;
			Mission m = mm[MissionID];
			if (m != null)
			{
				mm.RemoveMission(m);
			}
		}
	}

	private static readonly object TRACKED_KEY = new object();

	private static readonly object UNTRACKED_KEY = new object();

	private readonly MissionsPanel _missionsPanel;

	private readonly SimpleBox _missionButtonsBox;

	private readonly ImageButton _trackBtn;

	private readonly ImageButton _untrackBtn;

	/// <summary>
	/// Gets the MissionsGuiRules.
	/// </summary>
	public MissionsGuiRules Rules => GameMode.Rules.Gui.Missions;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the CareerGameModeManager.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the MissionManager.
	/// </summary>
	public MissionManager Missions => GameMode.Missions;

	/// <summary>
	/// Creates the MissionLogTab.
	/// </summary>
	public MissionLogTab(ScrollBox pageBox, GameRoot game)
	{
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		Game = game;
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_missionsPanel = new MissionsPanel(game, Missions, Strings.KeyString("MissionLog/NoMissions"), indentNoneCategory: true, localOnlyToggle: true);
		_missionsPanel.AnchorRect = AnchorPresets.Fill;
		_missionsPanel.AddCustomCategorizer(Strings.KeyString("MissionLog/CategorizeByTracked"), CategorizeByTracked);
		_missionsPanel.AddCustomSort(Strings.KeyString("MissionLog/SortByTracked"), SortByTracked);
		MissionsPanel missionsPanel = _missionsPanel;
		missionsPanel.MissionItemCreated = (EventHandler<MissionsPanel.MissionItem>)Delegate.Combine(missionsPanel.MissionItemCreated, new EventHandler<MissionsPanel.MissionItem>(OnMissionItemCreated));
		MissionsPanel missionsPanel2 = _missionsPanel;
		missionsPanel2.MissionSelected = (EventHandler<Mission>)Delegate.Combine(missionsPanel2.MissionSelected, new EventHandler<Mission>(OnMissionSelected));
		MissionsPanel missionsPanel3 = _missionsPanel;
		missionsPanel3.MissionDeselected = (EventHandler<Mission>)Delegate.Combine(missionsPanel3.MissionDeselected, new EventHandler<Mission>(OnMissionDeselected));
		pageBox.AddChild(_missionsPanel);
		foreach (MissionsPanel.MissionItem item in _missionsPanel)
		{
			OnMissionItemCreated(_missionsPanel, item);
		}
		_missionButtonsBox = new SimpleBox();
		_missionButtonsBox.SelfActive = false;
		_missionButtonsBox.DockMode = DockMode.Bottom;
		_missionButtonsBox.Height = 60f;
		_missionButtonsBox.NineSlice.Flags = NineSliceFlags.None;
		_missionButtonsBox.Children.BorderPadding = new Borders(10f);
		_missionsPanel.DockedChildren.Add(_missionButtonsBox);
		_trackBtn = new ImageButton(Rules.UntrackedIcon);
		_trackBtn.SelfActive = false;
		_trackBtn.TextProvider = Strings.KeyString("MissionLog/Track");
		_trackBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/TrackTip");
		_trackBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_trackBtn.Right = -5f;
		_trackBtn.ImageRectController.InnerRectMode = InnerRectMode.Left;
		_trackBtn.ImageRectController.InnerRectSize = new Vector2(40f, 40f);
		_trackBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		_trackBtn.StateNormalTextRenderer.RectProvider = _trackBtn.StateNormalNineSlice;
		_trackBtn.StateHighlightedTextRenderer.RectProvider = _trackBtn.StateHighlightedNineSlice;
		_trackBtn.StatePressedTextRenderer.RectProvider = _trackBtn.StatePressedNineSlice;
		_trackBtn.StateDisabledTextRenderer.RectProvider = _trackBtn.StateDisabledNineSlice;
		_trackBtn.Clicked += OnTrackClicked;
		_missionButtonsBox.AddChild(_trackBtn);
		_untrackBtn = new ImageButton(Rules.TrackedIcon);
		_untrackBtn.CopySettingsFrom(WidgetRules.Instance.GoodButton);
		_untrackBtn.SelfActive = false;
		_untrackBtn.TextProvider = Strings.KeyString("MissionLog/Untrack");
		_untrackBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/UntrackTip");
		_untrackBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_untrackBtn.Right = -5f;
		_untrackBtn.ImageRectController.InnerRectMode = InnerRectMode.Left;
		_untrackBtn.ImageRectController.InnerRectSize = new Vector2(40f, 40f);
		_untrackBtn.ImageSprite.ScaleMode = SpriteScaleMode.FitMaintainAspect;
		_untrackBtn.StateNormalTextRenderer.RectProvider = _untrackBtn.StateNormalNineSlice;
		_untrackBtn.StateHighlightedTextRenderer.RectProvider = _untrackBtn.StateHighlightedNineSlice;
		_untrackBtn.StatePressedTextRenderer.RectProvider = _untrackBtn.StatePressedNineSlice;
		_untrackBtn.StateDisabledTextRenderer.RectProvider = _untrackBtn.StateDisabledNineSlice;
		_untrackBtn.Clicked += OnUntrackClicked;
		_missionButtonsBox.AddChild(_untrackBtn);
		Button abandonBtn = new Button(WidgetRules.Instance.BadButton);
		abandonBtn.TextProvider = Strings.KeyString("MissionLog/Abandon");
		abandonBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/AbandonTip");
		abandonBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		abandonBtn.Left = 5f;
		abandonBtn.Clicked += OnAbandonClicked;
		_missionButtonsBox.AddChild(abandonBtn);
	}

	/// <summary>
	/// Called when a new MissionItem widget has been created.
	/// </summary>
	private void OnMissionItemCreated(object? sender, MissionsPanel.MissionItem item)
	{
		Mission m = item.Mission;
		ImageButton trackBtn = new ImageButton(GameApp.Rules.CareerMode.Gui.Missions.UntrackedIcon);
		trackBtn.SelfActive = !m.IsTracked;
		trackBtn.AnchorRect = AnchorPresets.LeftStretch;
		trackBtn.Right = item.Height;
		trackBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/TrackTip");
		trackBtn.StateNormalNineSlice.Flags = NineSliceFlags.None;
		trackBtn.StateHighlightedNineSlice.CopySettingsFrom(ListItem.Default.StateHighlightedNineSlice);
		trackBtn.StatePressedNineSlice.CopySettingsFrom(ListItem.Default.StatePressedNineSlice);
		trackBtn.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		item.AddChild(trackBtn);
		trackBtn.Clicked += delegate
		{
			TryTrackMission(m);
		};
		ImageButton untrackBtn = new ImageButton(GameApp.Rules.CareerMode.Gui.Missions.TrackedIcon);
		untrackBtn.SelfActive = m.IsTracked;
		untrackBtn.AnchorRect = AnchorPresets.LeftStretch;
		untrackBtn.Right = item.Height;
		untrackBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/UntrackTip");
		untrackBtn.StateNormalNineSlice.Flags = NineSliceFlags.None;
		untrackBtn.StateHighlightedNineSlice.CopySettingsFrom(ListItem.Default.StateHighlightedNineSlice);
		untrackBtn.StatePressedNineSlice.CopySettingsFrom(ListItem.Default.StatePressedNineSlice);
		untrackBtn.StateDisabledNineSlice.Flags = NineSliceFlags.None;
		item.AddChild(untrackBtn);
		untrackBtn.Clicked += delegate
		{
			Missions.UntrackMission(m);
		};
		WeakEventHandler.Subscribe<Mission, EventArgs>(m, "Tracked", _OnTrackedChanged);
		WeakEventHandler.Subscribe<Mission, EventArgs>(m, "Untracked", _OnTrackedChanged);
		item.ConfigureAltClick(Inputs.General.UIAltClick, _OnRightClicked, WidgetRules.Instance.RightClickCursor);
		void _OnRightClicked(object? s, EventArgs e)
		{
			ContextMenu menu = new ContextMenu();
			if (m.IsTracked)
			{
				MenuItem untrackMenuBtn = menu.AddItem(Strings.KeyString("MissionLog/Untrack"), null, delegate
				{
					Missions.UntrackMission(m);
				});
				untrackMenuBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/UntrackTip");
			}
			else
			{
				MenuItem trackMenuBtn = menu.AddItem(Strings.KeyString("MissionLog/Track"), null, delegate
				{
					TryTrackMission(m);
				});
				trackMenuBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/TrackTip");
			}
			MenuItem abandonBtn = menu.AddItem(Strings.KeyString("MissionLog/Abandon"), null, delegate
			{
				ConfirmAbandonMission(m);
			});
			abandonBtn.ToolTips.TextProvider = Strings.KeyString("MissionLog/AbandonTip");
			item.IsSelected = true;
			menu.ShowNearCursor(Game.Gui);
		}
		void _OnTrackedChanged(object? s, EventArgs e)
		{
			trackBtn.SelfActive = !m.IsTracked;
			untrackBtn.SelfActive = m.IsTracked;
			_missionsPanel.RefreshOrganization();
		}
	}

	/// <summary>
	/// Called when a mission has been selected by the player.
	/// </summary>
	private void OnMissionSelected(object? sender, Mission m)
	{
		_missionButtonsBox.SelfActive = true;
		_trackBtn.SelfActive = !Missions.IsTracked(m);
		_untrackBtn.SelfActive = !_trackBtn.SelfActive;
		m.Tracked += OnSelectedMissionTrackedChanged;
		m.Untracked += OnSelectedMissionTrackedChanged;
	}

	/// <summary>
	/// Called when a mission has been deselected by the player.
	/// </summary>
	private void OnMissionDeselected(object? sender, Mission m)
	{
		_missionButtonsBox.SelfActive = false;
		m.Tracked -= OnSelectedMissionTrackedChanged;
		m.Untracked -= OnSelectedMissionTrackedChanged;
	}

	/// <summary>
	/// Called when the player clicks to track a mission.
	/// </summary>
	private void OnTrackClicked(object? sender, EventArgs e)
	{
		TryTrackMission(_missionsPanel.SelectedMission);
	}

	/// <summary>
	/// Called when the player clicks to untrack a mission.
	/// </summary>
	private void OnUntrackClicked(object? sender, EventArgs e)
	{
		Missions.UntrackMission(_missionsPanel.SelectedMission);
	}

	/// <summary>
	/// Called when the player clicks to abandon a mission.
	/// </summary>
	private void OnAbandonClicked(object? sender, EventArgs e)
	{
		ConfirmAbandonMission(_missionsPanel.SelectedMission);
	}

	/// <summary>
	/// Called when the selected mission's tracked status has changed.
	/// </summary>
	private void OnSelectedMissionTrackedChanged(object? sender, EventArgs e)
	{
		Mission m = (Mission)sender;
		_trackBtn.SelfActive = !Missions.IsTracked(m);
		_untrackBtn.SelfActive = !_trackBtn.SelfActive;
	}

	/// <summary>
	/// Attempts to track the mission or displays an error message if the maximum number of missions is already tracked.
	/// </summary>
	private void TryTrackMission(Mission m)
	{
		if (Missions.TrackedMissions.Count < Rules.MaxTrackedMissions)
		{
			Missions.TrackMission(m);
			return;
		}
		OneButtonDialog.Show(Strings.FormatText("MissionLog/MaxTrackedReachedFmt", Rules.MaxTrackedMissions));
	}

	/// <summary>
	/// Asks the player if they really want to abandon the specified mission and, if so, abandons it.
	/// </summary>
	private async void ConfirmAbandonMission(Mission m)
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("MissionLog/ConfirmAbandon")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			Game.NetManager.EnqueueInput(new MPAbandonMissionInput(m));
		}
	}

	/// <summary>
	/// Categorizes missions by whether they are tracked or not.
	/// </summary>
	private static void CategorizeByTracked(Mission m, out object key, out ITextProvider name, out float sort)
	{
		if (m.IsTracked)
		{
			key = TRACKED_KEY;
			name = Strings.KeyString("MissionLog/Tracked");
			sort = 0f;
		}
		else
		{
			key = UNTRACKED_KEY;
			name = Strings.KeyString("MissionLog/Untracked");
			sort = 1f;
		}
	}

	/// <summary>
	/// Sorts missions with tracked missions first (then by newest).
	/// </summary>
	private int SortByTracked(Mission m1, Mission m2)
	{
		int ret = m2.IsTracked.CompareTo(m1.IsTracked);
		if (ret != 0)
		{
			return ret;
		}
		int m1Index = Missions.IndexOf(m1);
		return Missions.IndexOf(m2).CompareTo(m1Index);
	}
}
