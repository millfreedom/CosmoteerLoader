using System.Collections.Generic;

namespace Halfling.Input;

/// <summary>
/// Contains a list of different inputs that should be blocked.
/// </summary>
public class BlockingInputFilter : BaseInputFilter
{
	/// <summary>
	/// Gets a modifiable collection of InputButtonIDs that should be blocked.
	/// </summary>
	public HashSet<InputButtonID> InputButtonIDs { get; } = new HashSet<InputButtonID>();

	/// <summary>
	/// Gets a modifiable collection of InputAxisIDs that should be blocked.
	/// </summary>
	public HashSet<InputAxisID> InputAxisIDs { get; } = new HashSet<InputAxisID>();

	/// <summary>
	/// Gets a modifiable collection of InputIntAxisIDs that should be blocked.
	/// </summary>
	public HashSet<InputIntAxisID> InputIntAxisIDs { get; } = new HashSet<InputIntAxisID>();

	/// <summary>
	/// Gets a modifiable collection of InputButton objects that should be blocked.
	/// Note that this will only work for the low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </summary>
	public HashSet<InputButton> InputButtons { get; } = new HashSet<InputButton>();

	/// <summary>
	/// Gets a modifiable collection of InputAxis objects that should be blocked.
	/// Note that this will only work for the low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </summary>
	public HashSet<InputAxis> InputAxises { get; } = new HashSet<InputAxis>();

	/// <summary>
	/// Gets a modifiable collection of InputIntAxis objects that should be blocked.
	/// Note that this will only work for the low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </summary>
	public HashSet<InputIntAxis> InputIntAxises { get; } = new HashSet<InputIntAxis>();

	/// <summary>
	/// Called whenever the "IsDown" or "WasDown" state of an input button is checked.
	/// </summary>
	/// <remarks>
	/// This is only called for low-level inputs exposed by InputManager, Mouse, and Keyboard.
	/// </remarks>
	/// <param name="id">The ID of the button being checked.</param>
	/// <param name="btn">The InputButton object representing the button being checked.</param>
	/// <param name="down">Modify this to change the "IsDown" or "WasDown" state of the input button.</param>
	protected override void FilterIsDownOrWasDown(InputButtonID id, InputButton btn, ref bool down)
	{
		if ((down && InputButtonIDs.Contains(id)) || InputButtons.Contains(btn))
		{
			down = false;
		}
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
	protected override void FilterValueOrPrevValue(InputAxisID id, InputAxis axis, ref float value)
	{
		if ((!value.Equals(0f) && InputAxisIDs.Contains(id)) || InputAxises.Contains(axis))
		{
			value = 0f;
		}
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
	protected override void FilterValueOrPrevValue(InputIntAxisID id, InputIntAxis axis, ref int value)
	{
		if ((!value.Equals(0) && InputIntAxisIDs.Contains(id)) || InputIntAxises.Contains(axis))
		{
			value = 0;
		}
	}
}
