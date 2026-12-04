using System;
using Halfling.Gui.Quick;

namespace Cosmoteer.Music;

/// <summary>
/// A music track that plays a series of sub-tracks in sequence.
/// </summary>
internal class MusicSequenceTrack : MusicTrack
{
	private MusicTrack? _curTrack;

	private int _curTrackIndex;

	/// <summary>
	/// Gets the rules for this music sequence track.
	/// </summary>
	public new MusicSequenceTrackRules Rules { get; }

	/// <summary>
	/// Gets the total number of samples in this track, or null if that is unknown or infinite.
	/// </summary>
	public override long? SampleLength => null;

	/// <summary>
	/// Gets whether this track is of known finite length.
	/// </summary>
	public override bool IsFiniteLength => false;

	/// <summary>
	/// Creates a new MusicSequenceTrack.
	/// </summary>
	public MusicSequenceTrack(MusicSequenceTrackRules rules, MusicParameters parameters, int channelCount, int frequency)
		: base(rules, channelCount, frequency)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		if (rules.Tracks.Length == 0)
		{
			throw new InvalidOperationException("A Sequence track must have at least one sub-track.");
		}
		Rules = rules;
		_curTrack = rules.Tracks[0].CreateMusicTrack(parameters, channelCount, frequency);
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
		int totalSamplesRead = 0;
		while (!buf.IsEmpty && _curTrackIndex < Rules.Tracks.Length)
		{
			int samplesRead = _curTrack.ReadSamples(buf, parameters, out var _);
			totalSamplesRead += samplesRead;
			buf = buf.Slice(samplesRead);
			if (!buf.IsEmpty)
			{
				NextTrack(parameters);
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
		while (samples > 0 && _curTrackIndex < Rules.Tracks.Length)
		{
			int samplesAdvanced = _curTrack.Advance(samples, parameters);
			totalSamplesAdvanced += samplesAdvanced;
			samples -= samplesAdvanced;
			if (samples > 0)
			{
				NextTrack(parameters);
			}
		}
		return totalSamplesAdvanced;
	}

	/// <summary>
	/// Advances to the next track in the sequence, if possible.
	/// </summary>
	private void NextTrack(MusicParameters parameters)
	{
		_curTrack.Dispose();
		_curTrackIndex++;
		if (_curTrackIndex < Rules.Tracks.Length)
		{
			_curTrack = Rules.Tracks[_curTrackIndex].CreateMusicTrack(parameters, ChannelCount, Frequency);
		}
		else
		{
			_curTrack = null;
		}
	}

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	protected override void ResetImpl(MusicParameters parameters)
	{
		if (_curTrackIndex == 0 && _curTrack != null)
		{
			_curTrack.Reset(parameters);
			return;
		}
		_curTrack?.Dispose();
		_curTrackIndex = 0;
		_curTrack = Rules.Tracks[0].CreateMusicTrack(parameters, ChannelCount, Frequency);
	}
}
