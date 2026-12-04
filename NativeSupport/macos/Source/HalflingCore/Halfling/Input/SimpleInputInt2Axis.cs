using System;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Implements InputInt2Axis using a simple IntVector2 value that can be updated.
/// </summary>
public class SimpleInputInt2Axis : InputInt2Axis
{
	private readonly InputManager _im;

	private readonly SimpleInputIntAxis _x;

	private readonly SimpleInputIntAxis _y;

	/// <summary>
	/// Gets the X axis or its value.
	/// </summary>
	public override InputIntAxis X => _x;

	/// <summary>
	/// Gets the Y axis or its value.
	/// </summary>
	public override InputIntAxis Y => _y;

	/// <summary>
	/// Creates a new SimpleInputInt2Axis for the specified InputManager and with the specified initial current and previous values.
	/// </summary>
	public SimpleInputInt2Axis(InputManager im, IntVector2 value = default(IntVector2), IntVector2 prevValue = default(IntVector2))
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
		_x = new SimpleInputIntAxis(im, value.X, prevValue.X);
		_y = new SimpleInputIntAxis(im, value.Y, prevValue.Y);
	}

	/// <summary>
	/// Updates the state of this SimpleInputInt2Axis.
	/// PrevValue will become Value, and Value will become the specified value.
	/// </summary>
	public void Update(IntVector2 value)
	{
		_x.Update(value.X);
		_y.Update(value.Y);
	}

	/// <summary>
	/// Updates the state of this SimpleInputInt2Axis.
	/// </summary>
	public void Update(IntVector2 value, IntVector2 prevValue)
	{
		_x.Update(value.X, prevValue.X);
		_y.Update(value.Y, prevValue.Y);
	}

	/// <summary>
	/// Returns the InputManager for this InputInt2Axis.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
