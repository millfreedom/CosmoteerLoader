using System;
using Halfling;
using Halfling.Audio;
using Halfling.Gui;

namespace Cosmoteer;

/// <summary>
/// Contains the various high-level audio groups in which sounds can be played.
/// </summary>
internal static class AudioGroups
{
	private static AudioGroup? _master;

	private static AudioGroup? _effects;

	private static AudioGroup? _interface;

	private static AudioGroup? _music;

	public static AudioGroup Master => _master ?? throw new InvalidOperationException("Audio groups not yet initialized.");

	public static AudioGroup Effects => _effects ?? throw new InvalidOperationException("Audio groups not yet initialized.");

	public static AudioGroup Interface => _interface ?? throw new InvalidOperationException("Audio groups not yet initialized.");

	public static AudioGroup Music => _music ?? throw new InvalidOperationException("Audio groups not yet initialized.");

	public static bool IsInitialized { get; private set; }

	/// <summary>
	/// Initializes all of the global audio groups.
	/// </summary>
	public static void Init()
	{
		if (IsInitialized)
		{
			throw new InvalidOperationException("Audio groups already initialized.");
		}
		_master = App.Audio.DefaultAudioGroup;
		_effects = App.Audio.CreateAudioGroup("Effects", Master);
		GuiRoot.GlobalDefaultAudioGroup = (_interface = App.Audio.CreateAudioGroup("Interface", Master));
		_music = App.Audio.CreateAudioGroup("Music", Master);
		IsInitialized = true;
	}
}
