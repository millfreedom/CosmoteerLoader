namespace Halfling.Audio;

/// <summary>
/// Exposes a property that can be used to adjust
/// </summary>
public interface IAudioFilterable
{
	/// <summary>
	/// Gets or sets the parameters for the audio filter that should be applied to this object,
	/// or null to disable filtering.
	/// </summary>
	FilterParams? Filter { get; set; }
}
