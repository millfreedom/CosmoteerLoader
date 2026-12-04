using System;
using Halfling.Audio;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Audio;

/// <summary>
/// Plays audio effects when the active state of the widget changes.
/// </summary>
public class WidgetActiveStateAudio : WidgetComponent
{
	/// <summary>
	/// Gets or sets the sound to play when the widget is activated.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? ActivatedSound { get; set; }

	/// <summary>
	/// Gets or sets the sound to play when the widget is deactivated.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? DeactivatedSound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the sounds will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

	/// <summary>
	/// Copies settings from the specified WidgetActiveStateAudio.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetActiveStateAudio other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		ActivatedSound = other.ActivatedSound;
		DeactivatedSound = other.DeactivatedSound;
		AudioGroup = other.AudioGroup;
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		widget.Activated += OnWidgetActivated;
		widget.Deactivated += OnWidgetDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been detached from a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDetached(Widget widget)
	{
		widget.Activated -= OnWidgetActivated;
		widget.Deactivated -= OnWidgetDeactivated;
	}

	/// <summary>
	/// Called when the attached widget is activated.
	/// </summary>
	private void OnWidgetActivated(object? sender, EventArgs e)
	{
		if (SelfActive && ActivatedSound != null)
		{
			App.Audio.Play(ActivatedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}

	/// <summary>
	/// Called when the attached widget is deactivated.
	/// </summary>
	private void OnWidgetDeactivated(object? sender, EventArgs e)
	{
		if (SelfActive && DeactivatedSound != null)
		{
			App.Audio.Play(DeactivatedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}
}
