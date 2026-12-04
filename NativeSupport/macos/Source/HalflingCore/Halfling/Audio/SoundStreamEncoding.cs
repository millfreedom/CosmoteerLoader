namespace Halfling.Audio;

/// <summary>
/// Specifies how a SoundStream is encoded.
/// </summary>
public enum SoundStreamEncoding
{
	/// <summary>
	/// The SoundStream is encoded using integer PCM samples.
	/// </summary>
	Pcm,
	/// <summary>
	/// The SoundStream is encoded using IEEE floating-point samples.
	/// </summary>
	Float
}
