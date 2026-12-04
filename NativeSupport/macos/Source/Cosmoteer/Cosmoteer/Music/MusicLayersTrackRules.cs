using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Music;

/// <summary>
/// Stores rules for a music track that combines multiple sub-layers.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Layers")]
[TrackMultipleReferences]
internal class MusicLayersTrackRules : MusicTrackRules
{
	[Serialize]
	[ParallelDeserialize]
	public MusicTrackRules[] Layers;

	/// <summary>
	/// Reads a MusicLayersTrackRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MusicLayersTrackRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}

	/// <summary>
	/// Creates a MusicTrack instance that uses these rules.
	/// </summary>
	public override MusicTrack CreateMusicTrack(MusicParameters parameters, int channelCount, int frequency)
	{
		return new MusicLayersTrack(this, parameters, channelCount, frequency);
	}

	/// <summary>
	/// Returns the default name to display in the music debugger if this track does not specified a name.
	/// </summary>
	public override string GetDefaultDebugName()
	{
		return "Layers";
	}
}
