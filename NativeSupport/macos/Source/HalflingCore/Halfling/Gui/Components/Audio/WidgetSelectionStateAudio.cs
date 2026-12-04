using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Gui.Components.Selection;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Audio;

/// <summary>
/// Plays audio effects when the selection state of the widget changes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetSelectionStateAudio : WidgetComponent
{
	private ISelectionStateProvider p_selectionStateProvider;

	/// <summary>
	/// Gets or sets the ISelectionStateProvider object that is used to determine when the sound effects are played.
	/// </summary>
	public ISelectionStateProvider SelectionStateProvider
	{
		get
		{
			return p_selectionStateProvider;
		}
		[MemberNotNull("p_selectionStateProvider")]
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (value != p_selectionStateProvider)
			{
				if (p_selectionStateProvider != null && IsActive)
				{
					WeakEventHandler.Subscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Selected", OnSelected);
					WeakEventHandler.Subscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Deselected", OnDeselected);
				}
				p_selectionStateProvider = value;
				if (IsActive)
				{
					WeakEventHandler.Unsubscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Selected", OnSelected);
					WeakEventHandler.Unsubscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Deselected", OnDeselected);
				}
			}
		}
	}

	/// <summary>
	/// Gets or sets the sound to play when the widget becomes selected.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? SelectedSound { get; set; }

	/// <summary>
	/// Gets or sets the sound to play when the widget becomes deselected.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? DeselectedSound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the sounds will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

	/// <summary>
	/// Creates a new WidgetSelectionStateAudio.
	/// </summary>
	/// <param name="selectionStateProvider">The ISelectionStateProvider object that is used to determine when the sound effects are played.</param>
	public WidgetSelectionStateAudio(ISelectionStateProvider selectionStateProvider)
	{
		if (selectionStateProvider == null)
		{
			throw new ArgumentNullException("selectionStateProvider");
		}
		SelectionStateProvider = selectionStateProvider;
	}

	/// <summary>
	/// Copies settings from the specified WidgetSelectionStateAudio.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetSelectionStateAudio other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		SelectedSound = other.SelectedSound;
		DeselectedSound = other.DeselectedSound;
		AudioGroup = other.AudioGroup;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		WeakEventHandler.Subscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Selected", OnSelected);
		WeakEventHandler.Subscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Deselected", OnDeselected);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		WeakEventHandler.Unsubscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Selected", OnSelected);
		WeakEventHandler.Unsubscribe<ISelectionStateProvider, EventArgs>(SelectionStateProvider, "Deselected", OnDeselected);
	}

	/// <summary>
	/// Called when the widget is selected.
	/// </summary>
	private void OnSelected(object? sender, EventArgs e)
	{
		if (SelectedSound != null)
		{
			App.Audio.Play(SelectedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}

	/// <summary>
	/// Called when the widget is deselected.
	/// </summary>
	private void OnDeselected(object? sender, EventArgs e)
	{
		if (DeselectedSound != null)
		{
			App.Audio.Play(DeselectedSound, AudioGroup ?? Root?.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}
}
