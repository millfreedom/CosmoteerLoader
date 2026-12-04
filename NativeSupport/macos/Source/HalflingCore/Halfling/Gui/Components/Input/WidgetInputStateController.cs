using System;
using Halfling.Events;
using Halfling.Input;
using Halfling.Serialization;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Controls the state of a widget according to its user input.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
public class WidgetInputStateController : WidgetComponent, IInputStateProvider
{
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
	/// Gets whether the InputState is either Pressed or HotkeyPressed.
	/// </summary>
	public bool IsPressed
	{
		get
		{
			if (InputState != InputState.Pressed)
			{
				return InputState == InputState.HotkeyPressed;
			}
			return true;
		}
	}

	/// <summary>
	/// Gets or sets whether user input to widgets underneath will be blocked.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool BlocksInput { get; set; } = true;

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
				Widget.UnregisterMouseButtonReleased(field, OnMouseButtonReleased);
			}
			field = value;
			if (IsActive)
			{
				Widget.RegisterMouseButtonPressed(field, OnMouseButtonPressed);
				Widget.RegisterMouseButtonReleased(field, OnMouseButtonReleased);
			}
		}
	} = Halfling.Gui.Widget.GlobalDefaultInteractionButton;

	/// <summary>
	/// Gets or sets the IInputButton (or combination of buttons) which will put the widget into a "HotkeyPressed" state.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public IInputButton? Hotkey
	{
		get;
		set
		{
			if (field != null && IsActive)
			{
				Widget.AfterFrameInput -= OnHandleHotkeys;
			}
			field = value;
			if (field != null && IsActive)
			{
				Widget.AfterFrameInput += OnHandleHotkeys;
			}
		}
	}

	/// <summary>
	/// If not null, overrides the attached widget's IsInputActive state for the purposes of this WidgetInputStateController.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool? OverrideInputActive
	{
		get;
		set
		{
			if (field != value)
			{
				field = value;
				if (IsInputActive)
				{
					InputState = (IsActive ? InputState.Normal : InputState.Inactive);
				}
				else
				{
					InputState = (IsActive ? InputState.Disabled : InputState.InactiveDisabled);
				}
			}
		}
	}

	/// <summary>
	/// Gets whether this WidgetInputStateController will respond to user input when it is active, which
	/// will match the attached widget's IsInputActive state unless OverrideInputActive is not null.
	/// </summary>
	public bool IsInputActive => OverrideInputActive ?? Widget?.IsInputActive ?? false;

	/// <summary>
	/// Gets or sets whether the widget is allowed to be in the "Highlighted" input state.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowHighlighted { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the widget is allowed to be in the "Pressed" input state.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowPressed { get; set; } = true;

	/// <summary>
	/// Gets or sets whether the widget is allowed to be in the "HotkeyPressed" input state.
	/// This property will be copied by the CopySettingsFrom() method.
	/// </summary>
	[Serialize(Optional = true)]
	public bool AllowHotkeyPressed { get; set; } = true;

	/// <summary>
	/// Invoked when the InputState of the widget has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<InputState>>? InputStateChanged;

	/// <summary>
	/// Copies settings from the specified WidgetInputStateController.
	/// All properties that will be copied are documented as such; any other properties will not be copied.
	/// </summary>
	public void CopySettingsFrom(WidgetInputStateController other)
	{
		if (other == null)
		{
			throw new ArgumentNullException("other");
		}
		CopySettingsFrom((WidgetComponent)other);
		BlocksInput = other.BlocksInput;
		MouseButton = other.MouseButton;
		Hotkey = other.Hotkey;
		AllowHighlighted = other.AllowHighlighted;
		AllowPressed = other.AllowPressed;
		AllowHotkeyPressed = other.AllowHotkeyPressed;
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
		InputState = (IsActive ? InputState.Disabled : InputState.InactiveDisabled);
	}

	/// <summary>
	/// Called when this WidgetComponent has been activated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentActivated()
	{
		Widget.RegisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
		Widget.RegisterMouseButtonReleased(MouseButton, OnMouseButtonReleased);
		if (Hotkey != null)
		{
			Widget.AfterFrameInput += OnHandleHotkeys;
		}
		InputState = (IsInputActive ? InputState.Normal : InputState.Disabled);
	}

	/// <summary>
	/// Called when this WidgetComponent has been deactivated.
	/// This method will be called before events are fired.
	/// </summary>
	protected override void OnComponentDeactivated()
	{
		Widget.UnregisterMouseButtonPressed(MouseButton, OnMouseButtonPressed);
		Widget.UnregisterMouseButtonReleased(MouseButton, OnMouseButtonReleased);
		if (Hotkey != null)
		{
			Widget.AfterFrameInput -= OnHandleHotkeys;
		}
		InputState = (IsInputActive ? InputState.Inactive : InputState.InactiveDisabled);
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
		if (IsInputActive && InputState != InputState.HotkeyPressed && !MouseButton.IsDown && AllowHighlighted)
		{
			InputState = InputState.Highlighted;
		}
		return BlocksInput;
	}

	/// <summary>
	/// Called when the mouse leaves the boundaries of the widget.
	/// </summary>
	protected internal override void OnMouseLeft()
	{
		if (InputState != InputState.HotkeyPressed && IsInputActive)
		{
			InputState = (IsActive ? InputState.Normal : InputState.Inactive);
		}
	}

	/// <summary>
	/// Called when a mouse button is pressed within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonPressed(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (IsInputActive && AllowPressed)
		{
			InputState = InputState.Pressed;
		}
	}

	/// <summary>
	/// Called when a mouse button is released within the boundaries of the widget.
	/// </summary>
	private void OnMouseButtonReleased(object? sender, InputButtonEventArgs inputButtonEventArgs)
	{
		if (IsInputActive)
		{
			InputState = ((!AllowHighlighted) ? InputState.Normal : InputState.Highlighted);
		}
	}

	/// <summary>
	/// Called when hotkeys should be handled.
	/// </summary>
	private void OnHandleHotkeys(object? sender, EventArgs e)
	{
		if (IsInputActive)
		{
			if (Hotkey.WasPressed && AllowHotkeyPressed)
			{
				InputState = InputState.HotkeyPressed;
			}
			else if (InputState == InputState.HotkeyPressed && Hotkey.WasReleased)
			{
				InputState = (IsActive ? InputState.Normal : InputState.Inactive);
			}
		}
	}
}
