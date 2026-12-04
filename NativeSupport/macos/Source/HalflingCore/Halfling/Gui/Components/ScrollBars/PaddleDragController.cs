using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Events;
using Halfling.Geometry;
using Halfling.Gui.Components.Input;
using Halfling.Gui.Components.Values;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.ScrollBars;

/// <summary>
/// Controls the dragging of a ScrollBar's paddle to adjust its value.
/// Also acts as an IInputStateProvider.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class PaddleDragController : WidgetComponent, IInputStateProvider
{
	private bool _isDragging;

	private Vector2 _paddleRelativeDragOffset;

	private IModifiableValueProvider<float> p_valueProvider;

	private PaddleRectController p_rectController;

	/// <summary>
	/// Gets or sets the IModifiableValueProvider that is used to set the value when dragging the paddle.
	/// </summary>
	public IModifiableValueProvider<float> ValueProvider
	{
		get
		{
			return p_valueProvider;
		}
		[MemberNotNull("p_valueProvider")]
		set
		{
			p_valueProvider = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Gets or sets the PaddleRectController that is used to determine what value to set the ValueProvider to when dragging the paddle.
	/// </summary>
	public PaddleRectController RectController
	{
		get
		{
			return p_rectController;
		}
		[MemberNotNull("p_rectController")]
		set
		{
			p_rectController = value ?? throw new ArgumentNullException("value");
		}
	}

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
			Widget?.UnregisterMouseButtonPressed(field, OnMouseButtonPressed);
			field = value;
			Widget?.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Invoked when the user has just pressed the mouse button over the paddle.
	/// </summary>
	public event EventHandler<EventArgs>? DragStarted;

	/// <summary>
	/// Invoked when the user has moved the paddle.
	/// </summary>
	public event EventHandler<EventArgs>? DragMoved;

	/// <summary>
	/// Invoked when the user has finished dragging the paddle.
	/// </summary>
	public event EventHandler<EventArgs>? DragEnded;

	/// <summary>
	/// Invoked when the InputState of the widget has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<InputState>>? InputStateChanged;

	/// <summary>
	/// Creates a new PaddleDragController.
	/// </summary>
	/// <param name="valueProvider">The IModifiableValueProvider that is used to set the value when dragging the paddle.</param>
	/// <param name="rectController">The PaddleRectController that is used to determine what value to set the ValueProvider to when dragging the paddle.</param>
	public PaddleDragController(IModifiableValueProvider<float> valueProvider, PaddleRectController rectController)
	{
		if (valueProvider == null)
		{
			throw new ArgumentNullException("valueProvider");
		}
		if (rectController == null)
		{
			throw new ArgumentNullException("rectController");
		}
		ValueProvider = valueProvider;
		RectController = rectController;
	}

	/// <summary>
	/// Copies settings from the specified PaddleDragController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(PaddleDragController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		MouseButton = other.MouseButton;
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
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
		EndDrag();
		InputState = (Widget.IsInputActive ? InputState.Inactive : InputState.InactiveDisabled);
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
			InputState = (IsActive ? InputState.Normal : InputState.Inactive);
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
			_paddleRelativeDragOffset = Root.UIMouseLocation - Widget.ScreenRect.Location;
			_isDragging = true;
			InputState = InputState.Pressed;
			DragStarted?.Invoke(this, EventArgs.Empty);
		}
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
		if (MouseButton.IsDown)
		{
			Vector2 paddleTopLeft = Root.UIMouseLocation - _paddleRelativeDragOffset;
			float newValue = RectController.GetValueFromPaddleLocation(paddleTopLeft);
			if (!newValue.Equals(ValueProvider.Value))
			{
				ValueProvider.Value = newValue;
				DragMoved?.Invoke(this, EventArgs.Empty);
			}
		}
		else
		{
			EndDrag();
		}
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
			DragEnded?.Invoke(this, EventArgs.Empty);
		}
	}
}
