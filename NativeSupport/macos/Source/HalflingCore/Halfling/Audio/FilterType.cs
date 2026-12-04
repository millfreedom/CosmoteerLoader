namespace Halfling.Audio;

/// <summary>
/// Specifies whether and how frequencies of audio will be filtered.
/// </summary>
public enum FilterType
{
	/// <summary>
	/// Audio below the given frequency will be played unfiltered while audio above the frequency will be reduced.
	/// This filter does not use the QFactor parameter.
	/// </summary>
	LowPass,
	/// <summary>
	/// Audio near the given frequency will be amplified while audio above the frequency will be reduced.
	/// </summary>
	LowPassAmplify,
	/// <summary>
	/// Audio above the given frequency will be played unfiltered while audio below the frequency will be reduced.
	/// This filter does not use the QFactor parameter.
	/// </summary>
	HighPass,
	/// <summary>
	/// Audio near the given frequency will be amplified while audio below the frequency will be reduced.
	/// </summary>
	HighPassAmplify,
	/// <summary>
	/// Audio near the given frequency will be amplified while audio farther from the frequency will be reduced.
	/// </summary>
	BandPassAmplify,
	/// <summary>
	/// Audio near the given frequency will be reduced while audio farther from the frequency will be amplified.
	/// </summary>
	Notch
}
