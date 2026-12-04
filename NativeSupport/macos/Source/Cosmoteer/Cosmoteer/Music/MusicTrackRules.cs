using Cosmoteer.Scripting;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Music;

/// <summary>
/// The base class for rules for a single music track.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, ValueFieldName = "")]
[TrackMultipleReferences]
public abstract class MusicTrackRules
{
	[Serialize(Optional = true)]
	public string? DebugName;

	[Serialize(Optional = true)]
	public int Loop;

	[Serialize(Optional = true)]
	public (float Time, float Volume)[]? TimeVolumes;

	[Serialize(Optional = true)]
	public (float Zoom, float Volume)[]? ZoomVolumes;

	[Serialize(Optional = true, AlternateAliases = new string[] { "ZoomVolumeVelocity" })]
	public float ZoomVolumeVelocityUp = 1f;

	[Serialize(Optional = true, AlternateAliases = new string[] { "ZoomVolumeVelocity" })]
	public float ZoomVolumeVelocityDown = 1f;

	[Serialize(Optional = true)]
	public ScriptFunc<MusicParameters, bool>? DynamicCondition;

	[Serialize(Optional = true)]
	public ScriptFunc<MusicParameters, float>? DynamicVolume;

	[Serialize(Optional = true, AlternateAliases = new string[] { "DynamicVolumeVelocity" })]
	public float DynamicVolumeVelocityUp = 1f;

	[Serialize(Optional = true, AlternateAliases = new string[] { "DynamicVolumeVelocity" })]
	public float DynamicVolumeVelocityDown = 1f;

	[Serialize(Optional = true)]
	public Time? FadeOutAfter;

	[Serialize(Optional = true)]
	public Time? FadeOutDuration;

	[Serialize(Optional = true)]
	public Time SilenceAfterFadeOut;

	[Serialize(Optional = true)]
	public ScriptFunc<MusicParameters, bool>? FadeOutCondition;

	[Serialize(Optional = true)]
	public bool FadeOutOnSimPop;

	/// <summary>
	/// Reads a MusicTrackRules from the specified reader.
	/// </summary>
	protected MusicTrackRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
	}

	/// <summary>
	/// Creates a MusicTrack instance that uses these rules.
	/// </summary>
	public abstract MusicTrack CreateMusicTrack(MusicParameters parameters, int channelCount, int frequency);

	/// <summary>
	/// Returns the default name to display in the music debugger if this track does not specified a name.
	/// </summary>
	public abstract string GetDefaultDebugName();
}
