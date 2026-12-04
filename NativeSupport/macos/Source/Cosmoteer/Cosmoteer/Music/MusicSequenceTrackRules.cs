using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Music;

/// <summary>
/// Stores rules for a music track that plays a series of sub-tracks in sequence.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Sequence")]
[TrackMultipleReferences]
internal class MusicSequenceTrackRules : MusicTrackRules
{
	[Serialize]
	[ParallelDeserialize]
	public MusicTrackRules[] Tracks;

	/// <summary>
	/// Reads a MusicSequenceTrackRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MusicSequenceTrackRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Creates a MusicTrack instance that uses these rules.
	/// </summary>
	public override MusicTrack CreateMusicTrack(MusicParameters parameters, int channelCount, int frequency)
	{
		return new MusicSequenceTrack(this, parameters, channelCount, frequency);
	}

	/// <summary>
	/// Returns the default name to display in the music debugger if this track does not specified a name.
	/// </summary>
	public override string GetDefaultDebugName()
	{
		return "Sequence";
	}
}
