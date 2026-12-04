using Halfling.Serialization;
using Halfling.Timing;

namespace Halfling.Audio;

/// <summary>
/// Contains configuration for how a streaming sound should be played.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class StreamingSoundConfig
{
	/// <summary>
	/// The total duration of the streaming buffer.
	/// Longer durations will increase the latency of any dynamic streaming effects.
	/// </summary>
	[Serialize]
	public Time BufferTime;

	/// <summary>
	/// The number of individual audio segments to buffer.
	/// More segments may reduce the chance of the buffer running dry.
	/// </summary>
	[Serialize]
	public int BufferSegments;

	/// <summary>
	/// Gets the duration of each audio segment in the buffer.
	/// </summary>
	public Time SegmentTime => BufferTime / BufferSegments;

	/// <summary>
	/// Creates a new StreamingSoundConfig.
	/// </summary>
	public StreamingSoundConfig(Time bufferTime, int bufferSegments)
	{
		BufferTime = bufferTime;
		BufferSegments = bufferSegments;
	}
}
