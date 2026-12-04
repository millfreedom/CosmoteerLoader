using System;
using Halfling;
using Halfling.Gui.Quick;
using Halfling.Pooling;

namespace Cosmoteer.Music;

/// <summary>
/// A music track that plays a finite state machine of sub-tracks.
/// </summary>
public class MusicFsmTrack : MusicTrack
{
	private MusicFsmTrackRules.FsmState? _curState;

	private MusicTrack? _curTrack;

	private int _curTrackPlayCount;

	private bool _debugSkipTrack;

	private bool _debugSkipToTransition;

	private MusicFsmTrackRules.FsmState? _debugSkipToTrack;

	/// <summary>
	/// Gets the rules for this music FSM track.
	/// </summary>
	public new MusicFsmTrackRules Rules { get; }

	/// <summary>
	/// Gets the total number of samples in this track, or null if that is unknown or infinite.
	/// </summary>
	public override long? SampleLength => null;

	/// <summary>
	/// Gets whether this track is of known finite length.
	/// </summary>
	public override bool IsFiniteLength => false;

	/// <summary>
	/// Creates a new MusicFsmTrack.
	/// </summary>
	public MusicFsmTrack(MusicFsmTrackRules rules, MusicParameters parameters, int channelCount, int frequency)
		: base(rules, channelCount, frequency)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (rules.IntroTracks.Length == 0)
		{
			throw new InvalidOperationException("Must have at least one intro track.");
		}
		Rules = rules;
		NextTrack(Settings.IsFirstBoot ? (rules.FirstBootIntroTracks ?? rules.IntroTracks) : rules.IntroTracks, parameters);
		if (_curState == null || _curTrack == null)
		{
			throw new InvalidOperationException("Couldn't find an IntroTrack to play.");
		}
	}

	/// <summary>
	/// Released any unmanaged resources allocated by this track.
	/// </summary>
	public override void Dispose()
	{
		_curTrack?.Dispose();
	}

	/// <summary>
	/// Displays information about this track and all sub-tracks in the music debugger.
	/// </summary>
	public override void DoDebuggerGui(QuickGui gui, int indent)
	{
		base.DoDebuggerGui(gui, indent);
		_curTrack?.DoDebuggerGui(gui, indent + 1);
	}

	/// <summary>
	/// Reads as many samples as possible into the specified buffer.
	/// </summary>
	/// <returns>The number of samples actually merged into the buffer, which may be less than the number of samples requested.</returns>
	protected override int ReadSamplesImpl(Span<float> buf, MusicParameters parameters)
	{
		if (_debugSkipTrack)
		{
			NextTrack(_curState.NextTracks, parameters);
			_debugSkipTrack = false;
		}
		if (_debugSkipToTransition)
		{
			long samplesBeforeEnd = _curTrack.Frequency * _curTrack.ChannelCount * 5;
			int samplesToSkip = (int)Mathx.Max(0L, _curTrack.SampleLength.Value - samplesBeforeEnd - _curTrack.SamplesRead);
			Advance(samplesToSkip, parameters);
			_debugSkipToTransition = false;
		}
		int totalSamplesRead = 0;
		while (!buf.IsEmpty && _curTrack != null)
		{
			int samplesRead = _curTrack.ReadSamples(buf, parameters, out var _);
			totalSamplesRead += samplesRead;
			buf = buf.Slice(samplesRead);
			if (!buf.IsEmpty)
			{
				NextTrack(_curState.NextTracks, parameters);
			}
		}
		return totalSamplesRead;
	}

	/// <summary>
	/// Advances this track by the specified number of samples without actually reading any.
	/// </summary>
	/// <returns>The number of samples actually advanced, which may be less than the number of samples requested.</returns>
	protected override int AdvanceImpl(int samples, MusicParameters parameters)
	{
		int totalSamplesAdvanced = 0;
		while (samples > 0 && _curTrack != null)
		{
			int samplesAdvanced = _curTrack.Advance(samples, parameters);
			totalSamplesAdvanced += samplesAdvanced;
			samples -= samplesAdvanced;
			if (samples > 0)
			{
				NextTrack(_curState.NextTracks, parameters);
			}
		}
		return totalSamplesAdvanced;
	}

	/// <summary>
	/// Advances to the next track in the state machine, if possible.
	/// </summary>
	private void NextTrack(MusicFsmTrackRules.FsmState[]? nextTracks, MusicParameters parameters)
	{
		_curTrack?.Dispose();
		if (_debugSkipToTrack != null)
		{
			_curState = _debugSkipToTrack;
			_curTrack = _curState.Track.CreateMusicTrack(parameters, ChannelCount, Frequency);
			_debugSkipToTrack = null;
			return;
		}
		if (nextTracks == null)
		{
			nextTracks = Rules.DefaultNextTracks;
		}
		if (nextTracks != null && nextTracks.Length > 0)
		{
			using TempList<MusicFsmTrackRules.FsmState> tracks = TempList<MusicFsmTrackRules.FsmState>.Alloc();
			MusicFsmTrackRules.FsmState[] array = nextTracks;
			foreach (MusicFsmTrackRules.FsmState state in array)
			{
				if ((state != _curState || _curTrackPlayCount < state.MaxConsecutivePlays) && (state.CueCondition == null || state.CueCondition.Invoke(parameters)))
				{
					tracks.Add(state);
				}
			}
			if (tracks.Count > 0)
			{
				MusicFsmTrackRules.FsmState prevState = _curState;
				_curState = App.Rand.SelectElement(tracks);
				_curTrack = _curState.Track.CreateMusicTrack(parameters, ChannelCount, Frequency);
				if (_curState == prevState)
				{
					_curTrackPlayCount++;
				}
				else
				{
					_curTrackPlayCount = 1;
				}
				return;
			}
		}
		_curTrack = null;
		_curState = null;
	}

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	protected override void ResetImpl(MusicParameters parameters)
	{
		_curTrack?.Dispose();
		_curState = _debugSkipToTrack ?? App.Rand.SelectElement(Rules.IntroTracks);
		_curTrack = _curState.Track.CreateMusicTrack(parameters, ChannelCount, Frequency);
		_debugSkipToTrack = null;
	}

	/// <summary>
	/// Called to populate the debugger context menu for this track.
	/// </summary>
	protected override void OnDebuggerContextMenu(QuickGui gui)
	{
		if (Rules.IntroTracks.Length > 1)
		{
			bool resetOpen;
			using (gui.MenuSubCategory("Reset", out resetOpen))
			{
				if (resetOpen)
				{
					if (gui.MenuItem("Random"))
					{
						_debugReset = true;
						_debugSkipToTrack = null;
					}
					gui.MenuSeparator();
					MusicFsmTrackRules.FsmState[] introTracks = Rules.IntroTracks;
					foreach (MusicFsmTrackRules.FsmState state in introTracks)
					{
						string name = state.Track.DebugName ?? state.Track.GetDefaultDebugName();
						if (gui.MenuItem(name))
						{
							_debugReset = true;
							_debugSkipToTrack = state;
						}
					}
				}
			}
		}
		else if (gui.MenuItem("Reset"))
		{
			_debugReset = true;
			_debugSkipToTrack = null;
		}
		MusicFsmTrackRules.FsmState curState = _curState;
		MusicFsmTrackRules.FsmState[] nextTracks = ((curState != null) ? (curState.NextTracks ?? Rules.DefaultNextTracks) : null);
		if (nextTracks != null && nextTracks.Length != 0)
		{
			if (nextTracks.Length > 1)
			{
				bool skipOpen;
				using (gui.MenuSubCategory("Skip To Next Track", out skipOpen))
				{
					if (skipOpen)
					{
						if (gui.MenuItem("Random"))
						{
							_debugSkipTrack = true;
							_debugSkipToTrack = null;
						}
						gui.MenuSeparator();
						MusicFsmTrackRules.FsmState[] array = nextTracks;
						foreach (MusicFsmTrackRules.FsmState state2 in array)
						{
							string name2 = state2.Track.DebugName ?? state2.Track.GetDefaultDebugName();
							if (gui.MenuItem(name2))
							{
								_debugSkipTrack = true;
								_debugSkipToTrack = state2;
							}
						}
					}
				}
			}
			else if (gui.MenuItem("Skip To Next Track"))
			{
				_debugSkipTrack = true;
				_debugSkipToTrack = null;
			}
			MusicTrack? curTrack = _curTrack;
			if (curTrack != null && curTrack.IsFiniteLength)
			{
				if (nextTracks.Length > 1)
				{
					bool skipOpen2;
					using (gui.MenuSubCategory("Skip To Transition (T-5)", out skipOpen2))
					{
						if (skipOpen2)
						{
							if (gui.MenuItem("Random"))
							{
								_debugSkipToTransition = true;
								_debugSkipToTrack = null;
							}
							gui.MenuSeparator();
							MusicFsmTrackRules.FsmState[] array2 = nextTracks;
							foreach (MusicFsmTrackRules.FsmState state3 in array2)
							{
								string name3 = state3.Track.DebugName ?? state3.Track.GetDefaultDebugName();
								if (gui.MenuItem(name3))
								{
									_debugSkipToTransition = true;
									_debugSkipToTrack = state3;
								}
							}
						}
					}
				}
				else if (gui.MenuItem("Skip To Transition (T-5)"))
				{
					_debugSkipToTransition = true;
					_debugSkipToTrack = null;
				}
			}
		}
		if (Rules.FadeOutDuration.HasValue && gui.MenuItem("Trigger Fade Out"))
		{
			_fadingOutSinceBlock = BlocksRead;
		}
	}
}
