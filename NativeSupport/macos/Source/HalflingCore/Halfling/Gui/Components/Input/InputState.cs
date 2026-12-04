using System;

namespace Halfling.Gui.Components.Input;

/// <summary>
/// Specifies which "state" a widget is in according to user input.
/// Can be OR'ed together to indicate multiple states.
/// </summary>
[Flags]
public enum InputState
{
	/// <summary>
	/// The widget is not disabled and the mouse cursor is not over the widget.
	/// </summary>
	Normal = 1,
	/// <summary>
	/// The widget is not disabled and the mouse cursor is over the widget or is otherwise being highlighted, but the mouse button hasn't been pressed.
	/// </summary>
	Highlighted = 2,
	/// <summary>
	/// The widget is not disabled and the mouse button has been pressed while the cursor is over the widget.
	/// </summary>
	Pressed = 4,
	/// <summary>
	/// The widget is not disabled and its hotkey combination has been pressed.
	/// </summary>
	HotkeyPressed = 8,
	/// <summary>
	/// The widget is disabled.
	/// </summary>
	Disabled = 0x10,
	/// <summary>
	/// The widget is not active.
	/// </summary>
	Inactive = 0x20,
	/// <summary>
	/// The widget is not active and also disabled.
	/// </summary>
	InactiveDisabled = 0x40,
	/// <summary>
	/// All of the input state flags combined.
	/// </summary>
	All = Normal | Highlighted | Pressed | HotkeyPressed | Disabled | Inactive | InactiveDisabled
}
