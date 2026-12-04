using System;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Input;
using Halfling.Serialization;
using Halfling.Windows;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// The base class for components that allow widgets to be dragged.
/// Also acts as an IInputStateProvider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class BaseWidgetDragController : WidgetComponent, IInputStateProvider
{
	private bool _isDragging;

	private Vector2 _dragCursorStartLoc;

	/// <summary>
	/// Gets the current InputState of the widget.
	/// </summary>
	public InputState InputState
	{
		get;
		private set
		{
			if (value != field)
			{
				InputState prev = field;
				field = value;
				InputStateChanged?.Invoke(this, new ValueChangedEventArgs<InputState>(prev, InputState));
			}
		}
	} = InputState.Inactive;

	/// <summary>
	/// Gets or sets the mouse IInputButton to which the widget will respond.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton MouseButton
	{
		get;
		set
		{
			if (value == null)
			{
				throw new ArgumentNullException("value");
			}
			if (IsActive)
			{
				Widget.UnregisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
			field = value;
			if (IsActive)
			{
				Widget.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
			}
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Gets the Cursor to show when the mouse is over the attached Widget.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public Cursor? DragCursor { get; set; }

	/// <summary>
	/// Invoked when the user has just pressed the mouse button over the attached Widget.
	/// </summary>
	public event EventHandler<EventArgs>? DragStarted;

	/// <summary>
	/// Invoked when the user has moved the target Widget.
	/// </summary>
	public event EventHandler<EventArgs>? DragMoved;

	/// <summary>
	/// Invoked when the user has finished dragging the target Widget.
	/// </summary>
	public event EventHandler<EventArgs>? DragEnded;

	/// <summary>
	/// Invoked when the InputState of the widget has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<InputState>>? InputStateChanged;

	/// <summary>
	/// Copies settings from the specified BaseWidgetDragController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(BaseWidgetDragController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		MouseButton = other.MouseButton;
		DragCursor = other.DragCursor;
	}

	/// <summary>
	/// Called when this WidgetComponent has been attached to a Widget.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentAttached(Widget widget)
	{
		Widget.InputActivated += OnWidgetInputActivated;
		Widget.InputDeactivated += OnWidgetInputDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent is about to be detached from a Widget.
	/// This method will be called after events are fired.
	/// </summary>
	protected override void OnComponentDetaching(Widget widget)
	{
		Widget.InputActivated -= OnWidgetInputActivated;
		Widget.InputDeactivated -= OnWidgetInputDeactivated;
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		InputState = (Widget.IsInputActive ? InputState.Normal : InputState.Disabled);
		Widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		EndDrag();
		InputState = (Widget.IsInputActive ? InputState.Inactive : InputState.InactiveDisabled);
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
	}

	/// <summary>
	/// Called when the widget's input is enabled.
	/// </summary>
	private void OnWidgetInputActivated(object? sender, EventArgs e)
	{
		InputState = (IsActive ? InputState.Normal : InputState.Inactive);
	}

	/// <summary>
	/// Called when the widget's input is disabled.
	/// </summary>
	private void OnWidgetInputDeactivated(object? sender, EventArgs e)
	{
		EndDrag();
		InputState = (IsActive ? InputState.Disabled : InputState.InactiveDisabled);
	}

	/// <summary>
	/// Called when the mouse enters the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseEntered(ref bool childReacted)
	{
		return OnMouseStayed(ref childReacted);
	}

	/// <summary>
	/// Called when the mouse has stayed inside the boundaries of the widget.
	/// </summary>
	/// <returns>Whether this widget reacted to the event.</returns>
	protected internal override bool OnMouseStayed(ref bool childReacted)
	{
		if (Widget.IsInputActive)
		{
			if (!_isDragging && !MouseButton.IsDown)
			{
				InputState = InputState.Highlighted;
			}
			if (DragCursor != null)
			{
				Root.Cursor = DragCursor;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of the widget.
	/// </summary>
	protected internal override void OnMouseLeft()
	{
		if (!_isDragging && Widget.IsInputActive)
		{
			InputState = InputState.Normal;
		}
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (Widget.IsInputActive)
		{
			StartDrag();
		}
	}

	/// <summary>
	/// Should be called to start dragging the object.
	/// </summary>
	private void StartDrag()
	{
		if (!_isDragging)
		{
			Widget.BeforeFrameInput += ContinueDrag;
			_dragCursorStartLoc = Root.UIMouseLocation;
			_isDragging = true;
			InputState = InputState.Pressed;
			OnDragStarted(_dragCursorStartLoc);
			DragStarted?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when the user has started to drag the Widget.
	/// </summary>
	/// <param name="cursorStartLoc">The current location of the mouse cursor.</param>
	protected virtual void OnDragStarted(Vector2 cursorStartLoc)
	{
	}

	/// <summary>
	/// Should be called to continue dragging the object.
	/// </summary>
	private void ContinueDrag(object? sender, EventArgs eventArgs)
	{
		if (!_isDragging)
		{
			return;
		}
		if (MouseButton.IsDown && IsActive)
		{
			Vector2 cursorDelta = Root.UIMouseLocation - _dragCursorStartLoc;
			if (OnDragContinued(_dragCursorStartLoc, cursorDelta))
			{
				DragMoved?.Invoke(this, EventArgs.Empty);
			}
			if (DragCursor != null)
			{
				Root.Cursor = DragCursor;
			}
		}
		else
		{
			EndDrag();
		}
	}

	/// <summary>
	/// Called as the user continues to drag the Widget.
	/// </summary>
	/// <param name="cursorStartLoc">The location of the mouse cursor when the drag was started.</param>
	/// <param name="totalCursorDelta">The difference between the current cursor location and its location when the drag was started.</param>
	/// <returns>Whether the drag caused a movement.</returns>
	protected virtual bool OnDragContinued(Vector2 cursorStartLoc, Vector2 totalCursorDelta)
	{
		return true;
	}

	/// <summary>
	/// Should be called to end dragging the object.
	/// </summary>
	private void EndDrag()
	{
		if (_isDragging)
		{
			Widget.BeforeFrameInput -= ContinueDrag;
			_isDragging = false;
			InputState = ((!Widget.IsMouseOver) ? InputState.Normal : InputState.Highlighted);
			Vector2 cursorDelta = Root.UIMouseLocation - _dragCursorStartLoc;
			OnDragEnded(_dragCursorStartLoc, cursorDelta);
			DragEnded?.Invoke(this, EventArgs.Empty);
		}
	}

	/// <summary>
	/// Called when the user stops dragging the Widget.
	/// </summary>
	/// <param name="cursorStartLoc">The location of the mouse cursor when the drag was started.</param>
	/// <param name="totalCursorDelta">The difference between the current cursor location and its location when the drag was started.</param>
	protected virtual void OnDragEnded(Vector2 cursorStartLoc, Vector2 totalCursorDelta)
	{
	}
}
