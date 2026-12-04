using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Gui.Components.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Audio;

/// <summary>
/// Plays audio sound effects when the input state of the widget changes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetInputStateAudio : WidgetComponent
{
	private IInputStateProvider p_inputStateProvider;

	/// <summary>
	/// Gets or sets the IInputStateProvider object that is used to determine when the different sound effects are played.
	/// </summary>
	public IInputStateProvider InputStateProvider
	{
		get
		{
			return p_inputStateProvider;
		}
		[MemberNotNull("p_inputStateProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_inputStateProvider)
			{
				if (p_inputStateProvider != null && IsActive)
				{
					WeakEventHandler.Unsubscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
				}
				p_inputStateProvider = value;
				if (IsActive)
				{
					WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the sound to play when the input state reverts to its "Normal" state, or null to play no sound.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? NormalSound { get; set; }

	/// <summary>
	/// Gets or sets the sound to play when the input state switches from "Normal" to "Highlighted", or null to play no sound.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? HighlightedSound { get; set; }

	/// <summary>
	/// Gets or sets the sound to play when the input state switches to "Pressed" or "HotkeyPressed", or null to play no sound.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? PressedSound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the sounds will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

	/// <summary>
	/// Creates a new WidgetInputStateAudio.
	/// </summary>
	/// <param name="inputStateProvider">The IInputStateProvider object that is used to determine when the different sound effects are played.</param>
	public WidgetInputStateAudio(IInputStateProvider inputStateProvider)
	{
		if (inputStateProvider == null)
		{
			throw new ArgumentNullException("inputStateProvider");
		}
		InputStateProvider = inputStateProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetInputStateAudio.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetInputStateAudio other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		NormalSound = other.NormalSound;
		HighlightedSound = other.HighlightedSound;
		PressedSound = other.PressedSound;
		AudioGroup = other.AudioGroup;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		WeakEventHandler.Unsubscribe<IInputStateProvider, ValueChangedEventArgs<InputState>>(InputStateProvider, "InputStateChanged", OnInputStateChanged);
	}

	/// <summary>
	/// Called when the input state of the widget has changed.
	/// </summary>
	private void OnInputStateChanged(object? sender, ValueChangedEventArgs<InputState> e)
	{
		InputState newState = e.NewValue;
		InputState prevState = e.OldValue;
		if (newState == InputState.Normal && (prevState == InputState.Highlighted || prevState == InputState.Pressed))
		{
			if (NormalSound != null)
			{
				App.Audio.Play(NormalSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
			}
		}
		else if (newState == InputState.Highlighted && prevState == InputState.Normal)
		{
			if (HighlightedSound != null)
			{
				App.Audio.Play(HighlightedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
			}
		}
		else if ((newState == InputState.Pressed || newState == InputState.HotkeyPressed) && PressedSound != null)
		{
			App.Audio.Play(PressedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}
}
