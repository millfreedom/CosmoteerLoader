using System;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Gui;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Dialogs;
using Halfling.Network;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.Comms;

/// <summary>
/// A tab of the CommWindow that allows the player to accept missions from the ship.
/// </summary>
internal class CommMissionsTab
{
	/// <summary>
	/// Adds a mission from an AI ship to the player's log of active missions.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "AcceptMission")]
	public class MPAcceptMissionInput : MPInput
	{
		/// <summary>
		/// Gets the type of source that provided the mission.
		/// </summary>
		[Serialize]
		public MissionSourceType SourceType { get; private set; }

		/// <summary>
		/// Gets the ship that is providing the mission to accept.
		/// </summary>
		[Serialize]
		public Ship? ProviderShip { get; private set; }

		/// <summary>
		/// Gets the ID of the mission to accept.
		/// </summary>
		[Serialize]
		public ObjectID MissionID { get; private set; }

		/// <summary>
		/// Creates a new MPMissionPaymentInput that accepts the specified mission.
		/// </summary>
		public MPAcceptMissionInput(MissionSourceType sourceType, Ship? providerShip, Mission m)
		{
			if (sourceType == MissionSourceType.Ship && providerShip == null)
			{
				throw new ArgumentNullException("providerShip");
			}
			if (m == null)
			{
				throw new ArgumentNullException("m");
			}
			SourceType = sourceType;
			ProviderShip = providerShip;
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
			MissionList list;
			switch (SourceType)
			{
			case MissionSourceType.Ship:
			{
				ShipAI ai = ProviderShip?.AI;
				if (ai == null || !ai.WillProvideMissions(null))
				{
					return;
				}
				list = ai.GetProvidedMissions(null);
				break;
			}
			case MissionSourceType.SimGlobal:
				list = ((CareerSimModeManager)game.Sim.Mode).SimGlobalAvailableMissions;
				break;
			case MissionSourceType.GameGlobal:
				list = ((CareerGameModeManager)game.Mode).GameGlobalAvailableMissions;
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			if (list != null)
			{
				Mission m = list[MissionID];
				if (m != null && m.CanAccept(game.Sim))
				{
					list.RemoveMission(m);
					MissionManager playerMissions = ((CareerGameModeManager)game.Mode).Missions;
					playerMissions.AddMission(m, track: false, newMissionAnim: true);
				}
			}
		}
	}

	/// <summary>
	/// Declines a mission that has not been accepted yet, removing it from the providing ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "DeclineMission")]
	public class MPDeclineMissionInput : MPInput
	{
		/// <summary>
		/// Gets the type of source that provided the mission.
		/// </summary>
		[Serialize]
		public MissionSourceType SourceType { get; private set; }

		/// <summary>
		/// Gets the ship that is providing the mission to accept.
		/// </summary>
		[Serialize]
		public Ship? ProviderShip { get; private set; }

		/// <summary>
		/// Gets the ID of the mission to accept.
		/// </summary>
		[Serialize]
		public ObjectID MissionID { get; private set; }

		/// <summary>
		/// Creates a new MPDeclineMissionInput that accepts the specified mission.
		/// </summary>
		public MPDeclineMissionInput(MissionSourceType sourceType, Ship? providerShip, Mission m)
		{
			if (sourceType == MissionSourceType.Ship && providerShip == null)
			{
				throw new ArgumentNullException("providerShip");
			}
			if (m == null)
			{
				throw new ArgumentNullException("m");
			}
			SourceType = sourceType;
			ProviderShip = providerShip;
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
			MissionList list;
			switch (SourceType)
			{
			case MissionSourceType.Ship:
			{
				ShipAI ai = ProviderShip?.AI;
				if (ai == null || !ai.WillProvideMissions(null))
				{
					return;
				}
				list = ai.GetProvidedMissions(null);
				break;
			}
			case MissionSourceType.SimGlobal:
				list = ((CareerSimModeManager)game.Sim.Mode).SimGlobalAvailableMissions;
				break;
			case MissionSourceType.GameGlobal:
				list = ((CareerGameModeManager)game.Mode).GameGlobalAvailableMissions;
				break;
			default:
				throw new ArgumentOutOfRangeException();
			}
			if (list != null)
			{
				Mission m = list[MissionID];
				if (m != null)
				{
					list.RemoveMission(m);
				}
			}
		}
	}

	/// <summary>
	/// Receives payment for a pending mission from an AI ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType(TypeName = "ReceiveMissionPayment")]
	public class MPMissionPaymentInput : MPInput
	{
		/// <summary>
		/// Gets the ship that is providing payment.
		/// </summary>
		[Serialize]
		public Ship? ProviderShip { get; private set; }

		/// <summary>
		/// Gets the ID of the mission to accept.
		/// </summary>
		[Serialize]
		public ObjectID MissionID { get; private set; }

		/// <summary>
		/// Creates a new MPMissionPaymentInput that receives payment for the specified mission.
		/// </summary>
		public MPMissionPaymentInput(Ship providerShip, Mission m)
		{
			if (providerShip == null)
			{
				throw new ArgumentNullException("providerShip");
			}
			if (m == null)
			{
				throw new ArgumentNullException("m");
			}
			ProviderShip = providerShip;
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
			ShipAI ai = ProviderShip?.AI;
			if (ai != null && ai.WillProvideMissions(null))
			{
				MissionList pendingRewards = ai.GetPendingMissionRewards(null);
				Mission m = pendingRewards[MissionID] ?? ((CareerSimModeManager)game.Sim.Mode).SimGlobalPendingRewards[MissionID] ?? ((CareerGameModeManager)game.Mode).GameGlobalPendingRewards[MissionID];
				if (m != null)
				{
					ReceiveRewardsObjective.MarkObjectivesCompleted(m);
				}
			}
		}
	}

	/// <summary>
	/// Identifies the source of a mission to accept or decline.
	/// </summary>
	public enum MissionSourceType
	{
		Ship,
		SimGlobal,
		GameGlobal
	}

	private static readonly object PENDING_MISSIONS_KEY = new object();

	private readonly MissionsPanel _missionsPanel;

	private readonly SimpleBox _missionButtonsBox;

	private readonly Button _acceptBtn;

	private readonly Button _declineBtn;

	private readonly Button _receivePaymentBtn;

	/// <summary>
	/// Gets the GameRoot.
	/// </summary>
	public GameRoot Game { get; }

	/// <summary>
	/// Gets the ship being called.
	/// </summary>
	public Ship Callee { get; }

	/// <summary>
	/// Gets the callee's list of missions.
	/// </summary>
	public MissionList CalleeMissions { get; }

	/// <summary>
	/// Gets the callee's list of missions that are pending rewards to be given.
	/// </summary>
	public MissionList CalleePendingMissionRewards { get; }

	/// <summary>
	/// Creates a new CommMissionsTab.
	/// </summary>
	public CommMissionsTab(ScrollBox pageBox, GameRoot game, Ship caller, Ship callee)
	{
		if (pageBox == null)
		{
			throw new ArgumentNullException("pageBox");
		}
		if (game == null)
		{
			throw new ArgumentNullException("game");
		}
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		if (callee.AI == null)
		{
			throw new ArgumentException("The callee ship does not have an AI attached to it.", "callee");
		}
		Game = game;
		Callee = callee;
		CalleeMissions = callee.AI.GetProvidedMissions(caller) ?? throw new Exception("Callee does not provide any mission.");
		CalleePendingMissionRewards = callee.AI.GetPendingMissionRewards(caller);
		pageBox.ScrollBarController.ShowVertical = ScrollBarShowMode.Never;
		pageBox.ScrollBarController.ShowHorizontal = ScrollBarShowMode.Never;
		_missionsPanel = new MissionsPanel(game, CalleeMissions, Strings.KeyString("CommWindow/NoMissions"), indentNoneCategory: false, localOnlyToggle: false);
		_missionsPanel.AddCustomMissions(CalleePendingMissionRewards, PENDING_MISSIONS_KEY, Strings.KeyString("CommWindow/PendingMissionRewards"), float.MinValue, WidgetRules.Instance.GoodTextColor);
		_missionsPanel.AddCustomMissions(((CareerSimModeManager)Game.Sim.Mode).SimGlobalPendingRewards, PENDING_MISSIONS_KEY, Strings.KeyString("CommWindow/PendingMissionRewards"), float.MinValue, WidgetRules.Instance.GoodTextColor);
		_missionsPanel.AddCustomMissions(((CareerGameModeManager)Game.Mode).GameGlobalPendingRewards, PENDING_MISSIONS_KEY, Strings.KeyString("CommWindow/PendingMissionRewards"), float.MinValue, WidgetRules.Instance.GoodTextColor);
		_missionsPanel.AddCustomMissions(((CareerSimModeManager)game.Sim.Mode).SimGlobalAvailableMissions);
		_missionsPanel.AddCustomMissions(((CareerGameModeManager)game.Mode).GameGlobalAvailableMissions);
		_missionsPanel.AnchorRect = AnchorPresets.Fill;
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
		_acceptBtn = new Button();
		_acceptBtn.TextProvider = Strings.KeyString("CommWindow/AcceptMission");
		_acceptBtn.ToolTips.TextProvider = Strings.KeyString("CommWindow/AcceptMissionTip");
		_acceptBtn.PercentileRect = new Rect(0f, 0f, 50f, 100f);
		_acceptBtn.Right = -5f;
		_acceptBtn.Clicked += OnAcceptClicked;
		_missionButtonsBox.AddChild(_acceptBtn);
		_declineBtn = new Button(WidgetRules.Instance.BadButton);
		_declineBtn.TextProvider = Strings.KeyString("CommWindow/DeclineMission");
		_declineBtn.ToolTips.TextProvider = Strings.KeyString("CommWindow/DeclineMissionTip");
		_declineBtn.PercentileRect = new Rect(50f, 0f, 50f, 100f);
		_declineBtn.Left = 5f;
		_declineBtn.Clicked += OnDeclineClicked;
		_missionButtonsBox.AddChild(_declineBtn);
		_receivePaymentBtn = new Button(WidgetRules.Instance.GoodButton);
		_receivePaymentBtn.TextProvider = Strings.KeyString("CommWindow/ReceivePayment");
		_receivePaymentBtn.ToolTips.TextProvider = Strings.KeyString("CommWindow/ReceivePaymentTip");
		_receivePaymentBtn.PercentileRect = new Rect(0f, 0f, 100f, 100f);
		_receivePaymentBtn.Clicked += OnReceivePaymentClicked;
		_missionButtonsBox.AddChild(_receivePaymentBtn);
	}

	/// <summary>
	/// Called when a new MissionItem widget has been created.
	/// </summary>
	private void OnMissionItemCreated(object? sender, MissionsPanel.MissionItem item)
	{
		Mission m = item.Mission;
		item.ConfigureAltClick(Inputs.General.UIAltClick, _OnRightClicked, WidgetRules.Instance.RightClickCursor);
		item.DoubleClicked += _OnDoubleClicked;
		bool _IsMissionCompleted(Mission m2)
		{
			if (!CalleePendingMissionRewards.ContainsMission(m2) && !((CareerSimModeManager)Game.Sim.Mode).SimGlobalPendingRewards.ContainsMission(m2))
			{
				return ((CareerGameModeManager)Game.Mode).GameGlobalPendingRewards.ContainsMission(m2);
			}
			return true;
		}
		void _OnDoubleClicked(object? s, EventArgs e)
		{
			if (_IsMissionCompleted(m))
			{
				ReceiveMissionPayment(m, selectNext: true);
			}
			else
			{
				AcceptMission(m, selectNext: true);
			}
		}
		void _OnRightClicked(object? s, EventArgs e)
		{
			ContextMenu menu = new ContextMenu();
			if (_IsMissionCompleted(m))
			{
				MenuItem receivePaymentBtn = menu.AddItem(Strings.KeyString("CommWindow/ReceivePayment"), null, delegate
				{
					ReceiveMissionPayment(m, selectNext: true);
				});
				receivePaymentBtn.ToolTips.TextProvider = Strings.KeyString("CommWindow/ReceivePaymentTip");
			}
			else
			{
				MenuItem acceptBtn = menu.AddItem(Strings.KeyString("CommWindow/AcceptMission"), null, delegate
				{
					AcceptMission(m, selectNext: true);
				});
				acceptBtn.ToolTips.TextProvider = Strings.KeyString("CommWindow/AcceptMissionTip");
				MenuItem declineBtn = menu.AddItem(Strings.KeyString("CommWindow/DeclineMission"), null, delegate
				{
					ConfirmDeclineMission(m, selectNext: true);
				});
				declineBtn.ToolTips.TextProvider = Strings.KeyString("CommWindow/DeclineMissionTip");
			}
			item.IsSelected = true;
			menu.ShowNearCursor(item.Root);
		}
	}

	/// <summary>
	/// Called when a mission is selected.
	/// </summary>
	private void OnMissionSelected(object? sender, Mission m)
	{
		_missionButtonsBox.SelfActive = true;
		if (CalleePendingMissionRewards.ContainsMission(m) || ((CareerSimModeManager)Game.Sim.Mode).SimGlobalPendingRewards.ContainsMission(m) || ((CareerGameModeManager)Game.Mode).GameGlobalPendingRewards.ContainsMission(m))
		{
			_acceptBtn.SelfActive = false;
			_declineBtn.SelfActive = false;
			_receivePaymentBtn.SelfActive = true;
		}
		else
		{
			_acceptBtn.SelfActive = true;
			_declineBtn.SelfActive = true;
			_receivePaymentBtn.SelfActive = false;
		}
	}

	/// <summary>
	/// Called when a mission is deselected.
	/// </summary>
	private void OnMissionDeselected(object? sender, Mission m)
	{
		_missionButtonsBox.SelfActive = false;
	}

	/// <summary>
	/// Called when the player accepts the selected mission.
	/// </summary>
	private void OnAcceptClicked(object? sender, EventArgs e)
	{
		Mission m = _missionsPanel.SelectedMission;
		AcceptMission(m, selectNext: true);
	}

	/// <summary>
	/// Accepts the specified mission for the player.
	/// </summary>
	private void AcceptMission(Mission m, bool selectNext)
	{
		if (selectNext)
		{
			_missionsPanel.SelectNextMission(m);
		}
		if (((CareerSimModeManager)Game.Sim.Mode).SimGlobalAvailableMissions.ContainsMission(m))
		{
			Game.NetManager.EnqueueInput(new MPAcceptMissionInput(MissionSourceType.SimGlobal, null, m));
		}
		else if (((CareerGameModeManager)Game.Mode).GameGlobalAvailableMissions.ContainsMission(m))
		{
			Game.NetManager.EnqueueInput(new MPAcceptMissionInput(MissionSourceType.GameGlobal, null, m));
		}
		else
		{
			Game.NetManager.EnqueueInput(new MPAcceptMissionInput(MissionSourceType.Ship, Callee, m));
		}
	}

	/// <summary>
	/// Called when the player clicks to decline the selected mission.
	/// </summary>
	private void OnDeclineClicked(object? sender, EventArgs e)
	{
		MissionsPanel.MissionItem item = _missionsPanel.SelectedMissionItem;
		Mission m = item.Mission;
		ConfirmDeclineMission(m, selectNext: true);
	}

	/// <summary>
	/// Asks the player if they really want to decline the specified mission and, if so, removes it.
	/// </summary>
	private async void ConfirmDeclineMission(Mission m, bool selectNext)
	{
		bool flag = Inputs.General.SuppressConfirmation;
		bool flag2 = flag;
		if (!flag2)
		{
			flag2 = await TwoButtonDialog.Show(Strings.GetText("CommWindow/ConfirmDecline")) == TwoButtonDialog.DialogResponse.Option1;
		}
		if (flag2)
		{
			if (selectNext)
			{
				_missionsPanel.SelectNextMission(m);
			}
			if (((CareerSimModeManager)Game.Sim.Mode).SimGlobalAvailableMissions.ContainsMission(m))
			{
				Game.NetManager.EnqueueInput(new MPDeclineMissionInput(MissionSourceType.SimGlobal, null, m));
			}
			else if (((CareerGameModeManager)Game.Mode).GameGlobalAvailableMissions.ContainsMission(m))
			{
				Game.NetManager.EnqueueInput(new MPDeclineMissionInput(MissionSourceType.GameGlobal, null, m));
			}
			else
			{
				Game.NetManager.EnqueueInput(new MPDeclineMissionInput(MissionSourceType.Ship, Callee, m));
			}
		}
	}

	/// <summary>
	/// Called when the player clicks to receive rewards for the selected mission.
	/// </summary>
	private void OnReceivePaymentClicked(object? sender, EventArgs e)
	{
		Mission m = _missionsPanel.SelectedMission;
		ReceiveMissionPayment(m, selectNext: true);
	}

	/// <summary>
	/// Receives payment for the specified mission.
	/// </summary>
	private void ReceiveMissionPayment(Mission m, bool selectNext)
	{
		if (selectNext)
		{
			_missionsPanel.SelectNextMission(m);
		}
		Game.NetManager.EnqueueInput(new MPMissionPaymentInput(Callee, m));
	}
}
