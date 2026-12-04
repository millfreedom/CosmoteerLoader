using System;
using System.Collections.Generic;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Contains the input buttons and axises associated with the player's mouse and cursor.
/// </summary>
public abstract class Mouse
{
	protected readonly InputManager _im;

	/// <summary>
	/// Gets the state of the left mouse button.
	/// </summary>
	public InputButton LeftButton => _im[InputButtonID.MouseLeft];

	/// <summary>
	/// Gets the state of the right mouse button.
	/// </summary>
	public InputButton RightButton => _im[InputButtonID.MouseRight];

	/// <summary>
	/// Gets the state of the middle mouse button.
	/// </summary>
	public InputButton MiddleButton => _im[InputButtonID.MouseMiddle];

	/// <summary>
	/// Gets the state of the specified mouse button.
	/// </summary>
	public InputButton this[MouseButton mb] => _im[mb.ToInputButtonID()];

	/// <summary>
	/// Gets all of the mouse buttons provided by this Mouse.
	/// </summary>
	public IEnumerable<KeyValuePair<MouseButton, InputButton>> AllMouseButtons
	{
		get
		{
			foreach (MouseButton mb in Enum.GetValues(typeof(MouseButton)))
			{
				yield return new KeyValuePair<MouseButton, InputButton>(mb, this[mb]);
			}
		}
	}

	/// <summary>
	/// Gets the location of the mouse cursor relative to the upper-left corner of the window.
	/// </summary>
	public InputInt2Axis Location => _im[InputInt2AxisID.CursorLocation];

	/// <summary>
	/// Gets the velocity of the mouse's movement. This is *not* necessarily the same
	/// as Location.Delta since this is the velocity reported directly by the hardware.
	/// </summary>
	public Input2Axis Velocity => _im[Input2AxisID.MouseVelocity];

	/// <summary>
	/// Gets the velocity of the mouse wheel.
	/// </summary>
	public InputAxis WheelVelocity => _im[InputAxisID.MouseWheelVelocity];

	/// <summary>
	/// Creates the Mouse for the specified InputManager.
	/// </summary>
	protected Mouse(InputManager im)
	{
		_im = im;
	}

	/// <summary>
	/// Sets the location of the mouse cursor relative to the upper-left corner of the window.
	/// The value of the Mouse.Location axis will not be updated to reflect the specified value until InputManager.Poll() is called.
	/// </summary>
	public abstract void SetLocation(IntVector2 loc);

	/// <summary>
	/// Traps the mouse cursor so that it cannot leave the Window.
	/// </summary>
	public abstract void Trap();

	/// <summary>
	/// Traps the mouse cursor so that it cannot leave the specified area.
	/// </summary>
	public abstract void Trap(IntRect area);

	/// <summary>
	/// Untraps the mouse cursor so that it can move anywhere on the screen.
	/// </summary>
	public abstract void Untrap();
}
