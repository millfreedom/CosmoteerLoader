namespace Halfling.Audio;

/// <summary>
/// Specifies whether a sound should be created as a streaming sound.
/// </summary>
public enum StreamingMode
{
	/// <summary>
	/// The AudioManager will determine whether it is best to create a Sound as a streaming sound or to load it into memory in its entirety.
	/// </summary>
	Auto,
	/// <summary>
	/// The sound will be loaded into memory in its entirety.
	/// </summary>
	None,
	/// <summary>
	/// The sound will stream from disk or from the specified stream as it is being played, using a small amount of CPU and disk resources as it is being played but very little memory.
	/// </summary>
	Streaming
}
