using System.IO;
using Halfling.Network;
using Halfling.Timing;

namespace Halfling.Scene2D.Networking;

/// <summary>
/// A component that persists a state of a SceneNode across the network.
/// </summary>
public abstract class SceneStateNetworker<TState> : NetworkedSceneComponent
{
	/// <summary>
	/// Wraps a TState with timestamps.
	/// </summary>
	private struct TimedState
	{
		public Time TheirTime;

		public Time OurTime;

		public TState State;
	}

	private readonly TimedState[] _bufferedStates = new TimedState[20];

	private int _bufferedStateCount;

	private Time _totalTheirTime;

	private Time _totalOurTime;

	private TState? _remoteState;

	private bool _wasExtrapolating;

	/// <summary>
	/// Gets or sets the interpolation delay between receiving a state update
	/// and reaching that state. A larger value will produce smoother results
	/// but will be less responsive. The default value is 0.1 seconds.
	/// </summary>
	public Time InterpolationDelay { get; set; } = 0.1f;

	/// <summary>
	/// Gets or sets the maximum amount of time during which the local state
	/// will be extrapolated to predict the remote state. The default value
	/// is 1.0 seconds.
	/// </summary>
	public Time ExtrapolationLimit { get; set; } = 1f;

	/// <summary>
	/// Gets or sets the factor of the difference between the local state
	/// and the remote state, the result of which is the amount by which the
	/// local state will be moved towards the remote state every second.
	/// The default value is 0.99.
	/// </summary>
	public float CorrectionFactor { get; set; } = 0.99f;

	/// <summary>
	/// Initializes a new SceneStateNetworker.
	/// </summary>
	/// <param name="ownerID">The identifier of the Messenger that owns this networked component.</param>
	/// <param name="objectIndex">
	/// The object index of this networked component unique within its owner.
	/// A value of null will cause the index to be automatically generated.
	/// The actual automatically-generated index can be retrieved using the ObjectID property.
	/// </param>
	protected SceneStateNetworker(MessengerID ownerID, int? objectIndex)
		: base(ownerID, objectIndex)
	{
	}

	/// <summary>
	/// Called when this NetworkedSceneComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnNetworkedComponentActivated()
	{
		_bufferedStateCount = 0;
		_totalOurTime = 0f;
		_totalTheirTime = 0f;
		_remoteState = GetCurrentState();
	}

	/// <summary>
	/// When this component is owned by the local messenger, this method will be called to write the state of
	/// this component to the specified stateData object. The ReadState method on the corresponding object
	/// of each non-owner will be called with the written data. All state data will be transmitted unreliably.
	/// </summary>
	protected override void WriteState(BinaryWriter writer)
	{
		writer.Write(RootNode.Messenger.ClockTime);
		WriteStateTo(GetCurrentState(), writer);
	}

	/// <summary>
	/// When this component is not owned by the local messenger, this method will be called to read the state
	/// of this component from the specified stateData object. The WriteState method on the corresponding
	/// object of the owner will be called first to write the state data. All state data will be transmitted unreliably.
	/// </summary>
	protected override void ReadState(BinaryReader reader)
	{
		TimedState ts = new TimedState
		{
			TheirTime = reader.ReadSingle(),
			OurTime = RootNode.Messenger.ClockTime,
			State = ReadStateFrom(reader)
		};
		PushState(ref ts);
	}

	/// <summary>
	/// Pushes a new state onto the queue and updates average times.
	/// </summary>
	private void PushState(ref TimedState state)
	{
		if (_bufferedStateCount >= _bufferedStates.Length)
		{
			int lastStateIndex = _bufferedStateCount - 1;
			_totalOurTime -= _bufferedStates[lastStateIndex].OurTime;
			_totalTheirTime -= _bufferedStates[lastStateIndex].TheirTime;
		}
		for (int i = Mathx.Min(_bufferedStateCount, _bufferedStates.Length - 1); i >= 1; i--)
		{
			_bufferedStates[i] = _bufferedStates[i - 1];
		}
		_bufferedStates[0] = state;
		_bufferedStateCount = Mathx.Min(_bufferedStateCount + 1, _bufferedStates.Length);
		_totalOurTime += state.OurTime;
		_totalTheirTime += state.TheirTime;
	}

	/// <summary>
	/// Updates the current state of this component based on the history of received states.
	/// </summary>
	protected virtual void UpdateState(float deltaTime)
	{
		if (IsOwned || _bufferedStateCount == 0)
		{
			_bufferedStateCount = 0;
			_totalOurTime = 0f;
			_totalTheirTime = 0f;
			_remoteState = GetCurrentState();
			return;
		}
		TState curState = GetCurrentState();
		Time interpolationTime = GetCurrentTheirTime() - InterpolationDelay;
		TState oldRemoteState = _remoteState;
		bool reconcileLocalState = true;
		if (_bufferedStates[0].TheirTime > interpolationTime)
		{
			UpdateByInterpolation(interpolationTime, ref curState);
			if (_wasExtrapolating)
			{
				_wasExtrapolating = false;
				reconcileLocalState = false;
			}
		}
		else
		{
			UpdateByExtrapolation(Mathx.Min(interpolationTime - _bufferedStates[0].TheirTime, ExtrapolationLimit));
			_wasExtrapolating = true;
		}
		if (reconcileLocalState)
		{
			TState delta = DiffStates(_remoteState, oldRemoteState);
			curState = ReconcileStateTowards(curState, _remoteState, delta);
		}
		float t = Mathx.SmoothDamp(deltaTime, CorrectionFactor);
		curState = LerpStates(curState, _remoteState, t);
		SetCurrentState(curState);
	}

	/// <summary>
	/// Updates the node's state by interpolating between received states.
	/// </summary>
	private void UpdateByInterpolation(Time interpolationTime, ref TState curState)
	{
		for (int i = 0; i < _bufferedStateCount; i++)
		{
			if (_bufferedStates[i].TheirTime <= interpolationTime || i == _bufferedStateCount - 1)
			{
				TimedState best = _bufferedStates[i];
				TimedState newer = _bufferedStates[Mathx.Max(i - 1, 0)];
				float t = Mathx.InverseLerp(best.TheirTime, newer.TheirTime, interpolationTime);
				_remoteState = LerpStates(best.State, newer.State, t);
				break;
			}
		}
	}

	/// <summary>
	/// Updates the node's state by extrapolating from the latest-received state.
	/// </summary>
	private void UpdateByExtrapolation(Time extrapolationTime)
	{
		if (_bufferedStateCount > 0)
		{
			TimedState latestState = _bufferedStates[0];
			TimedState prevState = ((_bufferedStateCount > 1) ? _bufferedStates[1] : latestState);
			Time timeDifference = latestState.TheirTime - prevState.TheirTime;
			_remoteState = ExtrapolateState(latestState.State, prevState.State, extrapolationTime, timeDifference);
		}
	}

	/// <summary>
	/// Returns the local estimate of the remote time.
	/// </summary>
	private Time GetCurrentTheirTime()
	{
		Time avgTheirTime = _totalTheirTime / _bufferedStateCount;
		Time avgOurTime = _totalOurTime / _bufferedStateCount;
		Time ourTimeDiff = RootNode.Messenger.ClockTime - avgOurTime;
		return avgTheirTime + ourTimeDiff;
	}

	/// <summary>
	/// Gets an object representing the current state.
	/// </summary>
	protected abstract TState GetCurrentState();

	/// <summary>
	/// Sets the current state to match the specified object.
	/// </summary>
	protected abstract void SetCurrentState(TState state);

	/// <summary>
	/// Writes the current state to the specified BinaryWriter.
	/// </summary>
	protected abstract void WriteStateTo(TState state, BinaryWriter writer);

	/// <summary>
	/// Reads a state object from the specified BinaryReader.
	/// </summary>
	protected abstract TState ReadStateFrom(BinaryReader reader);

	/// <summary>
	/// Returns a state linearly-interpolated between 'fromState' and 'toState' by 't'.
	/// </summary>
	protected abstract TState LerpStates(TState fromState, TState toState, float t);

	/// <summary>
	/// Returns the difference of 'leftState' minus 'rightState'.
	/// </summary>
	protected abstract TState DiffStates(TState leftState, TState rightState);

	/// <summary>
	/// Returns 'fromState' moved by 'delta', but not past 'toState' and not away from 'toState'.
	/// </summary>
	protected abstract TState ReconcileStateTowards(TState fromState, TState toState, TState delta);

	/// <summary>
	/// Returns the specified latest state extrapolated by the specified time into the future.
	/// The default implementation performs no extrapolation and simply returns the passed latest state.
	/// </summary>
	protected virtual TState ExtrapolateState(TState latestState, TState prevState, Time extrapolationTime, Time stateTimeDifference)
	{
		return latestState;
	}
}
