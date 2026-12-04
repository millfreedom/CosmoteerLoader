using System;
using Halfling.Audio;
using Halfling.Events;
using Halfling.Serialization;

namespace Halfling.Gui.Components.DragAndDrop;

/// <summary>
/// Allows the attached widget to be "drag-and-dropped" onto from another widget.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetDragAndDropTarget : WidgetComponent, IDragAndDropStateProvider
{
	/// <summary>
	/// Gets the current DragAndDropState.
	/// This will be Dragging if any drag-and-drop operation is in progress that is compatible with this target.
	/// This will be Hovering if any drag-and-drop operation is in progress that is compatible with this target and hovering over it.
	/// Otherwise, it will be none.
	/// </summary>
	public DragAndDropState DragAndDropState
	{
		get;
		private set
		{
			if (value != field)
			{
				DragAndDropState old = field;
				field = value;
				DragAndDropStateChanged?.Invoke(this, new ValueChangedEventArgs<DragAndDropState>(old, value));
			}
		}
	} = DragAndDropState.None;

	/// <summary>
	/// Gets or sets the condition, if any, that determines whether the attached widget can be
	/// dropped onto from another widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public DragAndDropCondition? DropCondition { get; set; }

	/// <summary>
	/// Gets or sets the sound effect, if any, to play when a drag-and-drop operation successfully completes on this target.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public ISoundEffect? DropSound { get; set; }

	/// <summary>
	/// Gets or sets the AudioGroup in which the DropSound will be played. If null, the GuiRoot's DefaultAudioGroup will be used.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public AudioGroup? AudioGroup { get; set; }

	/// <summary>
	/// Invoked when a drag-and-drop operation has completed by dropping onto the attached widget.
	/// </summary>
	public event EventHandler<DragAndDropEventArgs>? ReceivedDrop;

	/// <summary>
	/// Invoked when the DragAndDropState property has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<DragAndDropState>>? DragAndDropStateChanged;

	/// <summary>
	/// Creates a new WidgetDragAndDropTarget.
	/// </summary>
	/// <param name="dropCondition">
	/// The condition, if any, that determines whether the attached widget can be
	/// dropped onto from another widget.
	/// </param>
	public WidgetDragAndDropTarget(DragAndDropCondition? dropCondition = null)
	{
		DropCondition = dropCondition;
	}

	/// <summary>
	/// Copies settings from the specified WidgetDragAndDropTarget.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetDragAndDropTarget other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		DropCondition = other.DropCondition;
		DropSound = other.DropSound;
		AudioGroup = other.AudioGroup;
	}

	/// <summary>
	/// Can receive a drag-and-drop operation from the specified source widget with the specified data.
	/// </summary>
	public bool CanReceiveDropFrom(Widget source, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		if (!IsActive || !Widget.IsInputActive)
		{
			return false;
		}
		return DropCondition?.Invoke(source, data) ?? true;
	}

	/// <summary>
	/// Receives a completed drag-and-drop operation.
	/// </summary>
	public void ReceiveDrop(Widget source, object? data)
	{
		if (source == null)
		{
			throw new ArgumentNullException("source");
		}
		ReceivedDrop?.Invoke(this, new DragAndDropEventArgs(source, Widget, data));
		if (DropSound != null)
		{
			App.Audio.Play(DropSound, AudioGroup ?? Root.DefaultAudioGroup ?? GuiRoot.GlobalDefaultAudioGroup);
		}
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Root.DragAndDropStarted += OnDragAndDropInProgress;
		Root.DragAndDropMoved += OnDragAndDropInProgress;
		Root.DragAndDropEnded += OnDragAndDropEnded;
		Widget.InputDeactivated += OnInputDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Root.DragAndDropStarted -= OnDragAndDropInProgress;
		Root.DragAndDropMoved -= OnDragAndDropInProgress;
		Root.DragAndDropEnded -= OnDragAndDropEnded;
		Widget.InputDeactivated -= OnInputDeactivated;
		DragAndDropState = DragAndDropState.None;
	}

	/// <summary>
	/// Called when a drag-and-drop operation is in-progress.
	/// </summary>
	private void OnDragAndDropInProgress(object? sender, DragAndDropEventArgs e)
	{
		if (Widget.IsInputActive && CanReceiveDropFrom(e.SourceWidget, e.Data))
		{
			DragAndDropState = ((e.TargetWidget == Widget) ? DragAndDropState.Hovering : DragAndDropState.Dragging);
		}
	}

	/// <summary>
	/// Called when a drag-and-drop operation has ended.
	/// </summary>
	private void OnDragAndDropEnded(object? sender, DragAndDropEventArgs e)
	{
		if (Widget.IsInputActive && CanReceiveDropFrom(e.SourceWidget, e.Data))
		{
			DragAndDropState = DragAndDropState.None;
		}
	}

	/// <summary>
	/// Called when the attached widget's input has been deactivated.
	/// </summary>
	private void OnInputDeactivated(object? sender, EventArgs e)
	{
		DragAndDropState = DragAndDropState.None;
	}
}
