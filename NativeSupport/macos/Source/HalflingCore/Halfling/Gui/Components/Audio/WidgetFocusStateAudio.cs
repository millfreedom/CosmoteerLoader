using System;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Gui.Components.Focus;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Audio;

/// <summary>
/// Plays audio effects when the focus state of the widget changes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetFocusStateAudio : WidgetComponent
{
	/// <summary>
	/// Gets or sets the IFocusStateProvider object that is used to determine when the sound effects are played.
	/// </summary>
	public IFocusStateProvider FocusStateProvider
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != field)
			{
				if (field != null && IsActive)
				{
					WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Focused", OnFocused);
					WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Defocused", OnDefocused);
				}
				field = value;
				if (IsActive)
				{
					WeakEventHandler.Unsubscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Focused", OnFocused);
					WeakEventHandler.Unsubscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Defocused", OnDefocused);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the sound to play when the widget becomes focused.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? FocusedSound { get; set; }

	/// <summary>
	/// Gets or sets the sound to play when the widget becomes defocused.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? DefocusedSound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the sounds will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

	/// <summary>
	/// Creates a new WidgetFocusStateAudio.
	/// </summary>
	/// <param name="focusStateProvider">The IFocusStateProvider object that is used to determine when the sound effects are played.</param>
	public WidgetFocusStateAudio(IFocusStateProvider focusStateProvider)
	{
		if (focusStateProvider == null)
		{
			throw new ArgumentNullException("focusStateProvider");
		}
		FocusStateProvider = focusStateProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetFocusStateAudio.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetFocusStateAudio other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		FocusedSound = other.FocusedSound;
		DefocusedSound = other.DefocusedSound;
		AudioGroup = other.AudioGroup;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Focused", OnFocused);
		WeakEventHandler.Subscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Defocused", OnDefocused);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		WeakEventHandler.Unsubscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Focused", OnFocused);
		WeakEventHandler.Unsubscribe<IFocusStateProvider, EventArgs>(FocusStateProvider, "Defocused", OnDefocused);
	}

	/// <summary>
	/// Called when the widget is focused.
	/// </summary>
	private void OnFocused(object? sender, EventArgs e)
	{
		if (FocusedSound != null)
		{
			App.Audio.Play(FocusedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}

	/// <summary>
	/// Called when the widget is defocused.
	/// </summary>
	private void OnDefocused(object? sender, EventArgs e)
	{
		if (DefocusedSound != null)
		{
			App.Audio.Play(DefocusedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}
}
