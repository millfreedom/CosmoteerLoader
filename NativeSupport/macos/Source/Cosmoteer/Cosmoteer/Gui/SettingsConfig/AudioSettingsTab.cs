using System;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Halfling;
using Halfling.Audio;
using Halfling.Gui;

namespace Cosmoteer.Gui.SettingsConfig;

/// <summary>
/// Contains audio settings.
/// </summary>
internal class AudioSettingsTab : SettingsTab
{
	private float _originalMasterVolume = Settings.MasterVolume;

	private float _originalEffectsVolume = Settings.EffectsVolume;

	private float _originalMusicVolume = Settings.MusicVolume;

	private float _originalInterfaceVolume = Settings.InterfaceVolume;

	private bool _muteWhenUnfocused = Settings.MuteWhenUnfocused;

	private bool _playFriendlyPings = Settings.PlayFriendlyPings;

	private bool _playEnemyPings = Settings.PlayEnemyPings;

	private SoundInstance? _volTone;

	/// <summary>
	/// Returns whether there are any changes in this tab that need to be applied.
	/// </summary>
	public override bool HasChanges()
	{
		if (_originalMasterVolume.Equals(Settings.MasterVolume) && _originalEffectsVolume.Equals(Settings.EffectsVolume) && _originalMusicVolume.Equals(Settings.MusicVolume) && _originalInterfaceVolume.Equals(Settings.InterfaceVolume) && _muteWhenUnfocused == Settings.MuteWhenUnfocused && _playFriendlyPings == Settings.PlayFriendlyPings)
		{
			return _playEnemyPings != Settings.PlayEnemyPings;
		}
		return true;
	}

	/// <summary>
	/// Applies these settings to the game.
	/// </summary>
	public override void ApplySettings()
	{
		Settings.MuteWhenUnfocused = _muteWhenUnfocused;
		Settings.PlayFriendlyPings = _playFriendlyPings;
		Settings.PlayEnemyPings = _playEnemyPings;
		_originalMasterVolume = Settings.MasterVolume;
		_originalEffectsVolume = Settings.EffectsVolume;
		_originalMusicVolume = Settings.MusicVolume;
		_originalInterfaceVolume = Settings.InterfaceVolume;
	}

	/// <summary>
	/// Reverts an already-applied settings.
	/// </summary>
	public override void RevertSettings()
	{
		Settings.MasterVolume = _originalMasterVolume;
		Settings.EffectsVolume = _originalEffectsVolume;
		Settings.MusicVolume = _originalMusicVolume;
		Settings.InterfaceVolume = _originalInterfaceVolume;
	}

	/// <summary>
	/// Creates the GUI for this settings tab.
	/// </summary>
	public override void CreateSettingsGui(ScrollBox page)
	{
		ScrollBar masterVolume = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		masterVolume.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/MasterVolTip");
		masterVolume.MinValue = 0f;
		masterVolume.MaxValue = 1f;
		masterVolume.PageSize = 0.1f;
		masterVolume.IncrementAmount = 0.1f;
		masterVolume.Value = Settings.MasterVolume;
		page.AddChild(UITools.WrapInLabeledBox(masterVolume, Strings.KeyString("Settings/Audio/MasterVol"), 35f));
		masterVolume.ValueChanged += delegate
		{
			Settings.MasterVolume = masterVolume.Value;
			PlayVolumeTone(GameApp.Rules.Menus.MasterVolumeAdjustSound, AudioGroups.Master, page);
		};
		ScrollBar effectsVolume = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		effectsVolume.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/EffectsVolTip");
		effectsVolume.MinValue = 0f;
		effectsVolume.MaxValue = 1f;
		effectsVolume.PageSize = 0.1f;
		effectsVolume.IncrementAmount = 0.1f;
		effectsVolume.Value = Settings.EffectsVolume;
		page.AddChild(UITools.WrapInLabeledBox(effectsVolume, Strings.KeyString("Settings/Audio/EffectsVol"), 35f));
		effectsVolume.ValueChanged += delegate
		{
			Settings.EffectsVolume = effectsVolume.Value;
			PlayVolumeTone(GameApp.Rules.Menus.EffectsVolumeAdjustSound, AudioGroups.Effects, page);
		};
		ScrollBar musicVolume = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		musicVolume.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/MusicVolTip");
		musicVolume.MinValue = 0f;
		musicVolume.MaxValue = 1f;
		musicVolume.PageSize = 0.1f;
		musicVolume.IncrementAmount = 0.1f;
		musicVolume.Value = Settings.MusicVolume;
		page.AddChild(UITools.WrapInLabeledBox(musicVolume, Strings.KeyString("Settings/Audio/MusicVol"), 35f));
		musicVolume.ValueChanged += delegate
		{
			Settings.MusicVolume = musicVolume.Value;
		};
		ScrollBar interfaceVolume = new ScrollBar(WidgetRules.Instance.HorizontalSlider);
		interfaceVolume.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/InterfaceVolTip");
		interfaceVolume.MinValue = 0f;
		interfaceVolume.MaxValue = 1f;
		interfaceVolume.PageSize = 0.1f;
		interfaceVolume.IncrementAmount = 0.1f;
		interfaceVolume.Value = Settings.InterfaceVolume;
		page.AddChild(UITools.WrapInLabeledBox(interfaceVolume, Strings.KeyString("Settings/Audio/InterfaceVol"), 35f));
		interfaceVolume.ValueChanged += delegate
		{
			Settings.InterfaceVolume = interfaceVolume.Value;
			PlayVolumeTone(GameApp.Rules.Menus.InterfaceVolumeAdjustSound, AudioGroups.Interface, page);
		};
		ToggleButton playFriendlyPings = new ToggleButton(ToggleButton.Style.Check);
		playFriendlyPings.TextProvider = Strings.KeyString("Settings/Audio/PlayFriendlyPings");
		playFriendlyPings.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/PlayFriendlyPingsTip");
		playFriendlyPings.Height = 32f;
		playFriendlyPings.IsSelected = _playFriendlyPings;
		page.AddChild(playFriendlyPings);
		playFriendlyPings.SelectionChanged += delegate
		{
			_playFriendlyPings = playFriendlyPings.IsSelected;
		};
		ToggleButton playEnemyPings = new ToggleButton(ToggleButton.Style.Check);
		playEnemyPings.TextProvider = Strings.KeyString("Settings/Audio/PlayEnemyPings");
		playEnemyPings.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/PlayEnemyPingsTip");
		playEnemyPings.Height = 32f;
		playEnemyPings.IsSelected = _playEnemyPings;
		page.AddChild(playEnemyPings);
		playEnemyPings.SelectionChanged += delegate
		{
			_playEnemyPings = playEnemyPings.IsSelected;
		};
		ToggleButton muteWhenUnfocused = new ToggleButton(ToggleButton.Style.Check);
		muteWhenUnfocused.TextProvider = Strings.KeyString("Settings/Audio/MuteWhenUnfocused");
		muteWhenUnfocused.ToolTips.TextProvider = Strings.KeyString("Settings/Audio/MuteWhenUnfocusedTip");
		muteWhenUnfocused.Height = 32f;
		muteWhenUnfocused.IsSelected = _muteWhenUnfocused;
		page.AddChild(muteWhenUnfocused);
		muteWhenUnfocused.SelectionChanged += delegate
		{
			_muteWhenUnfocused = muteWhenUnfocused.IsSelected;
		};
	}

	/// <summary>
	/// Continuously plays the volume tone at the specified volume until the mouse button is released.
	/// </summary>
	private void PlayVolumeTone(Sound sound, AudioGroup audioGroup, ScrollBox page)
	{
		if (_volTone == null || _volTone.IsStopped || _volTone.Sound != sound)
		{
			if (_volTone != null)
			{
				if (!_volTone.IsStopped)
				{
					_volTone.Stop();
				}
				_volTone.Release();
			}
			_volTone = App.Audio.Play(sound, audioGroup, 1f, 1f, default, loop: true);
			_volTone.Retain();
			App.Director.InputEnded += _OnListenForStopVolumeTone;
		}
		else if (!_volTone.Loop)
		{
			_volTone.Loop = true;
			App.Director.InputEnded += _OnListenForStopVolumeTone;
		}
		void _OnListenForStopVolumeTone(object? sender, EventArgs e)
		{
			if (!Inputs.General.UIClick || !page.IsActive || App.Director.PeekState() != page.Root)
			{
				_volTone.Loop = false;
				App.Director.InputEnded -= _OnListenForStopVolumeTone;
			}
		}
	}
}
