using System;
using System.Threading.Tasks;
using Halfling.Network;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// An implementation of NetManager that can be used temporarily during game setup before the real NetManager is created.
/// </summary>
internal class MPTempSetupManager : NetManager
{
	public override Time NetworkTime => Time.Zero;

	public override Time TimeSinceInputTick
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override Time TimeSinceLastProcessedInput
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override Time InputTickInterval
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override MessengerID LocalPlayerID => GameApp.Messenger.UniqueID;

	public override bool AlwaysUpdate => true;

	public override bool AllowNewGame
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override bool AllowLoadGame
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override bool AllowAbortGame
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override bool AllowQuitToDesktop
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override string QuitGameText
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override bool AllowAutoPause => false;

	public override bool AllowAutoSave { get; protected set; } = true;

	public override bool RequiresNetworkedInputs => true;

	public override bool ShowPlayerBoard => true;

	public override bool IsHost { get; }

	public override bool IsMultiplayer => true;

	public override int LastIntegrityHash
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	public override bool IsViewingReplay => false;

	/// <summary>
	/// Creates a new MPTempSetupManager.
	/// </summary>
	public MPTempSetupManager(GameRoot game, bool isHost)
		: base(game, enableDesyncDebugging: false)
	{
		IsHost = isHost;
	}

	public override void Update()
	{
		throw new NotSupportedException();
	}

	public override bool AdvanceNetworkTime(out bool isInputTick)
	{
		throw new NotSupportedException();
	}

	public override void EnqueueInput(MPInput input)
	{
		throw new NotSupportedException();
	}

	public override ValueTask UntilSignalled(MPSignals signal)
	{
		throw new NotSupportedException();
	}

	public override Task UntilTick(int count = 1)
	{
		throw new NotSupportedException();
	}

	public override Task UntilAfterTick(int count = 1)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Returns a task that is completed deterministically once the specified amount of network time has passed.
	/// </summary>
	public override Task UntilNetworkTimeElapsed(Time time)
	{
		throw new NotSupportedException();
	}

	public override bool IsPlayerHost(MessengerID playerID)
	{
		throw new NotSupportedException();
	}

	public override void LoadGame(string filepath)
	{
		throw new NotSupportedException();
	}

	/// <summary>
	/// Validates the current game hash to make sure it is in sync with all other players.
	/// </summary>
	protected override void CheckGameSyncImpl(IntegrityHashPhase phase, int bucket, bool isDebug)
	{
		throw new NotSupportedException();
	}
}
