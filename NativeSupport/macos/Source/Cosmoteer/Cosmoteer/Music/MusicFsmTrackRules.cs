using Cosmoteer.Scripting;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Music;

/// <summary>
/// Stores rules for a music track that plays a finite state machine of sub-tracks.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FSM")]
[TrackMultipleReferences]
public class MusicFsmTrackRules : MusicTrackRules
{
	/// <summary>
	/// A single track in the state machine.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[TrackMultipleReferences]
	public class FsmState
	{
		[Serialize(Alias = "")]
		public MusicTrackRules Track;

		[Serialize(Optional = true)]
		public ScriptFunc<MusicParameters, bool>? CueCondition;

		[Serialize(Optional = true)]
		public int MaxConsecutivePlays = int.MaxValue;

		[Serialize(Optional = true)]
		public FsmState[]? NextTracks;
	}

	[Serialize]
	[ParallelDeserialize]
	public FsmState[] IntroTracks;

	[Serialize(Optional = true)]
	[ParallelDeserialize]
	public FsmState[]? FirstBootIntroTracks;

	[Serialize(Optional = true)]
	[ParallelDeserialize]
	public FsmState[]? DefaultNextTracks;

	/// <summary>
	/// Creates a MusicTrack instance that uses these rules.
	/// </summary>
	public override MusicTrack CreateMusicTrack(MusicParameters parameters, int channelCount, int frequency)
	{
		return new MusicFsmTrack(this, parameters, channelCount, frequency);
	}

	/// <summary>
	/// Returns the default name to display in the music debugger if this track does not specified a name.
	/// </summary>
	public override string GetDefaultDebugName()
	{
		return "FSM";
	}

	/// <summary>
	/// Reads a MusicFsmTrackRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public MusicFsmTrackRules(GenericSerialReader reader, ProgressTracker? pt)
		: base(reader, pt)
	{
	}
}
