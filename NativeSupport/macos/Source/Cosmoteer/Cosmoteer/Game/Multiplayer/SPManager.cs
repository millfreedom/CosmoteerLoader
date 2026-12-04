using System;
using System.Threading.Tasks;
using Halfling;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Implements NetManager for single-player games.
/// </summary>
internal sealed class SPManager : BaseSPManager
{
	private Time _networkDeltaTime;

	private bool _doneTick;

	private Time _lastProcessedInputTime;

	/// <summary>
	/// Gets the elapsed time since the last input tick.
	/// </summary>
	public override Time TimeSinceInputTick => Time.Zero;

	public override Time TimeSinceLastProcessedInput => App.Clock.Time - _lastProcessedInputTime;

	/// <summary>
	/// Gets the time between each input tick.
	/// </summary>
	public override Time InputTickInterval => _networkDeltaTime;

	/// <summary>
	/// Gets whether the current game session requires all gameplay-affecting player inputs to be networked.
	/// </summary>
	public override bool RequiresNetworkedInputs => false;

	/// <summary>
	/// Gets the result of the previous integrity hash check.
	/// </summary>
	public override int LastIntegrityHash
	{
		get
		{
			throw new NotSupportedException();
		}
	}

	/// <summary>
	/// Creates a new SPManager for the specified game.
	/// </summary>
	private SPManager(GameRoot game)
		: base(game)
	{
	}

	/// <summary>
	/// Creates either an SPManager or RecordableSPManager depending on the developer mode and settings.
	/// </summary>
	public static NetManager Create(GameRoot game)
	{
		if (GameApp.IsDeveloperMode && Settings.DevModeSPRecording)
		{
			return new RecordableSPManager(game);
		}
		return new SPManager(game);
	}

	/// <summary>
	/// Called every frame while the game is being updated.
	/// </summary>
	public override void Update()
	{
		_networkDeltaTime = GetTargetAdjustedDeltaTime();
		_networkTime += _networkDeltaTime;
		_tickTasks.Value++;
		_networkTimeTasks.Value = _networkTime;
		if (_queuedInputs.Count > 0)
		{
			_lastProcessedInputTime = App.Clock.Time;
		}
		while (_queuedInputs.Count > 0)
		{
			using MPInput input = _queuedInputs.Dequeue();
			input.Execute(Game, Game.LocalPlayerIndex, Game.NetManager.LocalPlayerID);
		}
		Sim.ExecuteQueued();
		_afterTickTasks.Value++;
		_doneTick = false;
	}

	/// <summary>
	/// Called to advance the network time in sync with the other players.
	/// </summary>
	/// <param name="isInputTick">Outputs true if a network tick has been processed.</param>
	/// <returns>Whether time was advanced and there may be more time that needs to be advanced after the game is updated.</returns>
	public override bool AdvanceNetworkTime(out bool isInputTick)
	{
		if (!_doneTick)
		{
			_doneTick = true;
			isInputTick = true;
			return true;
		}
		isInputTick = false;
		return false;
	}

	/// <summary>
	/// Returns a task that is completed only once all players have sent the same signal.
	/// The returned task will be completed deterministically.
	/// </summary>
	public override ValueTask UntilSignalled(MPSignals signal)
	{
		return default;
	}
}
