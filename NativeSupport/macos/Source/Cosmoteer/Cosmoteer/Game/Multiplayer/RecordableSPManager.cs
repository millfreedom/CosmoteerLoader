using System.Collections.Generic;
using System.Threading.Tasks;
using Cosmoteer.Modes;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Pooling;
using Halfling.Serialization.Binary;
using Halfling.Timing;

namespace Cosmoteer.Game.Multiplayer;

/// <summary>
/// Implements NetManager for single-player games and records replay files for them.
/// </summary>
internal sealed class RecordableSPManager : BaseSPManager
{
	private readonly BinarySerializer _serializer;

	private readonly Dictionary<MPSignals, TaskCompletionSource> _signalCompletionSources = new Dictionary<MPSignals, TaskCompletionSource>();

	private Time _realDeltaTime;

	private int _curInputTick;

	private int _lastIntegrityHash;

	/// <summary>
	/// Gets the network rules.
	/// </summary>
	public NetworkRules Rules => GameApp.Rules.Simulation.Network;

	/// <summary>
	/// Gets the elapsed time since the last input tick.
	/// </summary>
	public override Time TimeSinceInputTick
	{
		get
		{
			Time lastTickTime = (double)_curInputTick / (double)Rules.InputTicksPerSecond;
			return NetworkTime - lastTickTime;
		}
	}

	public override Time TimeSinceLastProcessedInput => TimeSinceInputTick;

	/// <summary>
	/// Gets the time between each input tick.
	/// </summary>
	public override Time InputTickInterval => 1f / Rules.InputTicksPerSecond;

	/// <summary>
	/// Gets the current network input tick number.
	/// </summary>
	public int NetworkInputTick => _curInputTick;

	/// <summary>
	/// Gets whether the current game session requires all gameplay-affecting player inputs to be networked.
	/// </summary>
	public override bool RequiresNetworkedInputs => true;

	/// <summary>
	/// Gets the result of the previous integrity hash check.
	/// </summary>
	public override int LastIntegrityHash => _lastIntegrityHash;

	/// <summary>
	/// Creates a new RecordableSPManager.
	/// </summary>
	public RecordableSPManager(GameRoot game)
		: base(game)
	{
		_serializer = CreateSerializer();
	}

	/// <summary>
	/// Will be called when the GameRoot has finished being created.
	/// </summary>
	public override void OnGameCreated(GameInit? init)
	{
		base.OnGameCreated(init);
		SetupRecording(init);
	}

	/// <summary>
	/// Called every frame while the game is being updated.
	/// </summary>
	public override void Update()
	{
		_realDeltaTime = GetTargetAdjustedDeltaTime();
	}

	/// <summary>
	/// Called to advance the network time in sync with the other players.
	/// </summary>
	/// <param name="isInputTick">Outputs true if a network tick has been processed.</param>
	/// <returns>Whether time was advanced and there may be more time that needs to be advanced after the game is updated.</returns>
	public override bool AdvanceNetworkTime(out bool isInputTick)
	{
		double nextTickTime = (double)(_curInputTick + 1) / (double)Rules.InputTicksPerSecond;
		if (_networkTime >= Mathx.BitDecrement(nextTickTime))
		{
			_curInputTick++;
			nextTickTime = (double)(_curInputTick + 1) / (double)Rules.InputTicksPerSecond;
			_tickTasks.Value++;
			_networkTimeTasks.Value = _networkTime;
			BaseMPManager.InputTick recordingInputTick = null;
			while (_queuedInputs.Count > 0)
			{
				using MPInput input = _queuedInputs.Dequeue();
				if (!Game.Mode.AllowMPInput(input, Game.LocalPlayerIndex, LocalPlayerID))
				{
					continue;
				}
				input.Execute(Game, Game.LocalPlayerIndex, LocalPlayerID);
				if (_recording == null)
				{
					continue;
				}
				if (recordingInputTick == null)
				{
					recordingInputTick = BaseMPManager.InputTick.Alloc(0uL, default, _curInputTick, _curInputTick);
				}
				using TempMemoryStream tms = TempMemoryStream.Alloc();
				_serializer.Write(tms.Writer, input, typeof(MPInput));
				byte[] bytes = tms.ToArray();
				recordingInputTick.Inputs.Add(bytes);
				if (_recording != null)
				{
					_recording.Write((byte)4);
					_recording.Write(_curInputTick);
					_recording.Write(bytes.Length);
					_recording.Write(bytes);
				}
			}
			if (recordingInputTick != null)
			{
				_recording.Write((byte)0);
				_serializer.Write(_recording, recordingInputTick);
				_recording.Flush();
				recordingInputTick.Release();
				recordingInputTick = null;
			}
			Sim.ExecuteQueued();
			if (_signalCompletionSources.Count > 0)
			{
				foreach (var (signal, source) in _signalCompletionSources)
				{
					source.SetResult();
					if (_recording != null)
					{
						_recording.Write((byte)2);
						_serializer.Write(_recording, _curInputTick);
						_serializer.Write(_recording, signal);
						_recording.Flush();
					}
				}
				_signalCompletionSources.Clear();
			}
			_afterTickTasks.Value++;
			if (_recording != null)
			{
				IntegrityHash ih = IntegrityHash.Alloc(Sim.Tick, NetworkInputTick, IntegrityHashPhase.TickStart, 0, recordHashes: false, null);
				Game.GetIntegrityHash(ih);
				_lastIntegrityHash = ih.Hash;
				_recording.Write((byte)3);
				_recording.Write(_curInputTick);
				_recording.Write(ih.Hash);
				_recording.Flush();
			}
			isInputTick = true;
		}
		else
		{
			isInputTick = false;
		}
		double maxNetworkTime = Mathx.BitDecrement(nextTickTime);
		double newNetworkTime = Mathx.Min(_networkTime + _realDeltaTime, maxNetworkTime);
		if (newNetworkTime > _networkTime)
		{
			_realDeltaTime -= newNetworkTime - _networkTime;
			_networkTime = newNetworkTime;
			return true;
		}
		return isInputTick;
	}

	/// <summary>
	/// Returns a task that is completed only once all players have sent the same signal.
	/// The returned task will be completed deterministically.
	/// </summary>
	public override ValueTask UntilSignalled(MPSignals signal)
	{
		if (!_signalCompletionSources.TryGetValue(signal, out TaskCompletionSource source))
		{
			_signalCompletionSources.Add(signal, source = new TaskCompletionSource());
		}
		EnqueueInput(new BaseMPManager.MPSignalInput(signal));
		return new ValueTask(source.Task);
	}
}
