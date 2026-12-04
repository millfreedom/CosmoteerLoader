namespace Halfling.Audio;

/// <summary>
/// A callback delegate that can be used to provide a custom sound-loading mechanism, such as to provide caching.
/// </summary>
public delegate SoundStream? CustomSoundLoader(string filepath);
