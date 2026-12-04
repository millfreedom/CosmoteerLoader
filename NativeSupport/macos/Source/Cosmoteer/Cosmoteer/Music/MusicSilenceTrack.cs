using System;
using Halfling;

namespace Cosmoteer.Music;

/// <summary>
/// A music track that simply plays a certain length of silence.
/// </summary>
internal class MusicSilenceTrack : MusicTrack
{
	/// <summary>
	/// Gets the rules for this MusicSilenceTrack.
	/// </summary>
	public new MusicSilenceTrackRules Rules { get; }

	/// <summary>
	/// Gets the total number of samples in this track, or null if that is unknown or infinite.
	/// </summary>
	public override long? SampleLength => (long)((float)Rules.Length * (float)Frequency) * ChannelCount;

	/// <summary>
	/// Gets whether this track is of known finite length.
	/// </summary>
	public override bool IsFiniteLength => true;

	/// <summary>
	/// Creates a new MusicSilenceTrack.
	/// </summary>
	public MusicSilenceTrack(MusicSilenceTrackRules rules, int channelCount, int frequency)
		: base(rules, channelCount, frequency)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Released any unmanaged resources allocated by this track.
	/// </summary>
	public override void Dispose()
	{
	}

	/// <summary>
	/// Reads as many samples as possible into the specified buffer.
	/// </summary>
	/// <returns>The number of samples actually merged into the buffer, which may be less than the number of samples requested.</returns>
	protected override int ReadSamplesImpl(Span<float> buf, MusicParameters parameters)
	{
		int count = Mathx.Min(buf.Length, (int)(SampleLength - SamplesRead).Value);
		buf = buf.Slice(0, count);
		buf.Clear();
		return count;
	}

	/// <summary>
	/// Advances this track by the specified number of samples without actually reading any.
	/// </summary>
	/// <returns>The number of samples actually advanced, which may be less than the number of samples requested.</returns>
	protected override int AdvanceImpl(int samples, MusicParameters parameters)
	{
		return Mathx.Min(samples, (int)(SampleLength - SamplesRead).Value);
	}

	/// <summary>
	/// Resets this track back to the beginning.
	/// </summary>
	protected override void ResetImpl(MusicParameters parameters)
	{
	}
}
