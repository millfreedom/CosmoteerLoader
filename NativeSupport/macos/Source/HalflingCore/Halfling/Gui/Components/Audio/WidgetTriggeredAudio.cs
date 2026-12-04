using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Audio;

/// <summary>
/// Plays an audio sound effect when a trigger occurs.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetTriggeredAudio : WidgetComponent
{
	private ITrigger p_trigger;

	/// <summary>
	/// Gets or sets the sound to play when the trigger is triggered.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? Sound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the sound will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

	/// <summary>
	/// Gets or sets the ITrigger object that, when triggered, will cause the sound to be played.
	/// </summary>
	public ITrigger Trigger
	{
		get
		{
			return p_trigger;
		}
		[MemberNotNull("p_trigger")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_trigger)
			{
				if (p_trigger != null && IsActive)
				{
					WeakEventHandler.Unsubscribe<ITrigger, EventArgs>(p_trigger, "Triggered", OnTriggered);
				}
				p_trigger = value;
				if (IsActive)
				{
					WeakEventHandler.Subscribe<ITrigger, EventArgs>(p_trigger, "Triggered", OnTriggered);
				}
			}
		}
	}

	/// <summary>
	/// Creates a new WidgetTriggeredAudio.
	/// </summary>
	/// <param name="trigger">The ITrigger object that, when triggered, will cause the sound to be played.</param>
	public WidgetTriggeredAudio(ITrigger trigger)
	{
		if (trigger == null)
		{
			throw new ArgumentNullException("trigger");
		}
		Trigger = trigger;
	}

	/// <summary>
	/// Copies settings from the specified WidgetTriggeredAudio.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetTriggeredAudio other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		Sound = other.Sound;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<ITrigger, EventArgs>(Trigger, "Triggered", OnTriggered);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		WeakEventHandler.Unsubscribe<ITrigger, EventArgs>(Trigger, "Triggered", OnTriggered);
	}

	/// <summary>
	/// Called when the trigger is triggered.
	/// </summary>
	private void OnTriggered(object? sender, EventArgs e)
	{
		if (Sound != null)
		{
			App.Audio.Play(Sound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}
}
