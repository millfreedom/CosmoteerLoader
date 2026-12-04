using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cosmoteer.Game.Gui;
using Cosmoteer.Gui.Multiplayer;
using Cosmoteer.Localization;
using Cosmoteer.Modes;
using Cosmoteer.Multiplayer;
using Halfling.Async;
using Halfling.Geometry;
using Halfling.Gui.Components.DataBinding;
using Halfling.Network;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

internal abstract class BaseSPManager : NetManager, IChatBoxProvider
{
	protected readonly Queue<MPInput> _queuedInputs = new Queue<MPInput>();

	protected readonly UntilValueTaskQueue<int> _tickTasks = new UntilValueTaskQueue<int>();

	protected readonly UntilValueTaskQueue<int> _afterTickTasks = new UntilValueTaskQueue<int>();

	protected readonly UntilValueTaskQueue<Time> _networkTimeTasks = new UntilValueTaskQueue<Time>();

	protected Time _networkTime;

	public override MessengerID LocalPlayerID => MessengerID.Zero;

	public override bool AlwaysUpdate => false;

	public override bool AllowNewGame => true;

	public override bool AllowLoadGame => true;

	public override bool AllowQuitToDesktop => true;

	public override bool AllowAbortGame => false;

	public override string QuitGameText
	{
		get
		{
			if (Game.Mode.IsIronmanModeEnabled && !Game.IsGameSavingBlocked)
			{
				return Strings.GetText("GameMenu/ConfirmQuit");
			}
			return Strings.GetText("GameMenu/ConfirmQuit") + Strings.FormatText("GameMenu/ConfirmEndFmt", Game.GetLastSaveText());
		}
	}

	public override bool AllowAutoPause => true;

	public override bool AllowAutoSave { get; protected set; } = true;

	public override bool ShowPlayerBoard => false;

	public override bool IsHost => true;

	public override bool IsMultiplayer => false;

	public override bool IsViewingReplay => false;

	public ChatBox ChatBox { get; }

	public override Time NetworkTime => _networkTime;

	protected BaseSPManager(GameRoot game)
		: base(game, enableDesyncDebugging: false)
	{
		ChatBox = new ReadOnlyChatBox(new NullChatProvider(), new ListDataSource<ChatRecord>());
		ChatBox.Location = new Vector2(10f, 44f);
	}

	public override void OnGameCreated(GameInit? init)
	{
		Game.Gui.TopLeftHudBox.AddChild(ChatBox);
	}

	public override void EnqueueInput(MPInput input)
	{
		if (input == null)
		{
			throw new ArgumentNullException("input");
		}
		if (!input.IsEmpty && Game.Mode.AllowMPInput(input, Game.LocalPlayerIndex, LocalPlayerID))
		{
			input.ExecuteLocalImmediate(Game);
			_queuedInputs.Enqueue(input);
		}
	}

	public override Task UntilTick(int count = 1)
	{
		return _tickTasks.UntilDelta(count);
	}

	public override Task UntilAfterTick(int count = 1)
	{
		return _afterTickTasks.UntilDelta(count);
	}

	public override Task UntilNetworkTimeElapsed(Time time)
	{
		return _networkTimeTasks.UntilDelta(time);
	}

	public override bool IsPlayerHost(MessengerID playerID)
	{
		return true;
	}

	protected override void CheckGameSyncImpl(IntegrityHashPhase phase, int bucket, bool isDebug)
	{
	}

	public override bool OnEscapePressed()
	{
		if (ChatBox.SelfInputActive)
		{
			ChatBox.SelfInputActive = false;
			return true;
		}
		return false;
	}
}
