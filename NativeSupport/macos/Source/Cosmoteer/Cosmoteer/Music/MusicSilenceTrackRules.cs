using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Music;

/// <summary>
/// Stores rules for a music track that is simply a specific length of silence.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Silence")]
[TrackMultipleReferences]
internal class MusicSilenceTrackRules : MusicTrackRules
{
	[Serialize]
	public Time Length;

	/// <summary>
	/// Reads a MusicSilenceTrackRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MusicSilenceTrackRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Creates a MusicTrack instance that uses these rules.
	/// </summary>
	public override MusicTrack CreateMusicTrack(MusicParameters parameters, int channelCount, int frequency)
	{
		return new MusicSilenceTrack(this, channelCount, frequency);
	}

	/// <summary>
	/// Returns the default name to display in the music debugger if this track does not specified a name.
	/// </summary>
	public override string GetDefaultDebugName()
	{
		return "Silence";
	}
}
