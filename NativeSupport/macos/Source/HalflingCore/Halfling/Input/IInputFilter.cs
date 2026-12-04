namespace Halfling.Input;

/// <summary>
/// Allows an object to modify the states of various inputs as their states are being retrieved.
/// </summary>
public interface IInputFilter
{
	/// <summary>
	/// Called whenever the "IsDown" state of an input button is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-leve' inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the button being checked.</param>
	/// <param name="btn">The InputButton object representing the button being checked.</param>
	/// <param name="isDown">Modify this to change the "IsDown" state of the input button.</param>
	void FilterIsDown(InputButtonID id, InputButton btn, ref bool isDown);

	/// <summary>
	/// Called whenever the "WasDown" state of an input button is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the button being checked.</param>
	/// <param name="btn">The InputButton object representing the button being checked.</param>
	/// <param name="wasDown">Modify this to change the "WasDown" state of the input button.</param>
	void FilterWasDown(InputButtonID id, InputButton btn, ref bool wasDown);

	/// <summary>
	/// Called whenever the "Value" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="value">Modify this to change the "Value" state of the input axis.</param>
	void FilterValue(InputAxisID id, InputAxis axis, ref float value);

	/// <summary>
	/// Called whenever the "PrevValue" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="prevValue">Modify this to change the "PrevValue" state of the input axis.</param>
	void FilterPrevValue(InputAxisID id, InputAxis axis, ref float prevValue);

	/// <summary>
	/// Called whenever the "Value" state of an input int-axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="value">Modify this to change the "Value" state of the input axis.</param>
	void FilterValue(InputIntAxisID id, InputIntAxis axis, ref int value);

	/// <summary>
	/// Called whenever the "PrevValue" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="prevValue">Modify this to change the "PrevValue" state of the input axis.</param>
	void FilterPrevValue(InputIntAxisID id, InputIntAxis axis, ref int prevValue);
}
