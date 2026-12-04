namespace Halfling.Input;

/// <summary>
/// A convenient base class for implementing the IInputFilter interface.
/// </summary>
public abstract class BaseInputFilter : IInputFilter
{
	/// <summary>
	/// Called whenever the "IsDown" state of an input button is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the button being checked.</param>
	/// <param name="btn">The InputButton object representing the button being checked.</param>
	/// <param name="isDown">Modify this to change the "IsDown" state of the input button.</param>
	public virtual void FilterIsDown(InputButtonID id, InputButton btn, ref bool isDown)
	{
		FilterIsDownOrWasDown(id, btn, ref isDown);
	}

	/// <summary>
	/// Called whenever the "WasDown" state of an input button is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the button being checked.</param>
	/// <param name="btn">The InputButton object representing the button being checked.</param>
	/// <param name="wasDown">Modify this to change the "WasDown" state of the input button.</param>
	public virtual void FilterWasDown(InputButtonID id, InputButton btn, ref bool wasDown)
	{
		FilterIsDownOrWasDown(id, btn, ref wasDown);
	}

	/// <summary>
	/// Called whenever the "Value" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="value">Modify this to change the "Value" state of the input axis.</param>
	public virtual void FilterValue(InputAxisID id, InputAxis axis, ref float value)
	{
		FilterValueOrPrevValue(id, axis, ref value);
	}

	/// <summary>
	/// Called whenever the "PrevValue" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="prevValue">Modify this to change the "PrevValue" state of the input axis.</param>
	public virtual void FilterPrevValue(InputAxisID id, InputAxis axis, ref float prevValue)
	{
		FilterValueOrPrevValue(id, axis, ref prevValue);
	}

	/// <summary>
	/// Called whenever the "Value" state of an input int-axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="value">Modify this to change the "Value" state of the input axis.</param>
	public virtual void FilterValue(InputIntAxisID id, InputIntAxis axis, ref int value)
	{
		FilterValueOrPrevValue(id, axis, ref value);
	}

	/// <summary>
	/// Called whenever the "PrevValue" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="prevValue">Modify this to change the "PrevValue" state of the input axis.</param>
	public virtual void FilterPrevValue(InputIntAxisID id, InputIntAxis axis, ref int prevValue)
	{
		FilterValueOrPrevValue(id, axis, ref prevValue);
	}

	/// <summary>
	/// Called whenever the "IsDown" or "WasDown" state of an input button is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the button being checked.</param>
	/// <param name="btn">The InputButton object representing the button being checked.</param>
	/// <param name="down">Modify this to change the "IsDown" or "WasDown" state of the input button.</param>
	protected virtual void FilterIsDownOrWasDown(InputButtonID id, InputButton btn, ref bool down)
	{
	}

	/// <summary>
	/// Called whenever the "Value" or "PrevValue" state of an input axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="value">Modify this to change the "Value" or "PrevValue" state of the input axis.</param>
	protected virtual void FilterValueOrPrevValue(InputAxisID id, InputAxis axis, ref float value)
	{
	}

	/// <summary>
	/// Called whenever the "Value" or "PrevValue" state of an input int-axis is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the axis being checked.</param>
	/// <param name="axis">The InputAxis object representing the axis being checked.</param>
	/// <param name="value">Modify this to change the "Value" or "PrevValue" state of the input axis.</param>
	protected virtual void FilterValueOrPrevValue(InputIntAxisID id, InputIntAxis axis, ref int value)
	{
	}
}
