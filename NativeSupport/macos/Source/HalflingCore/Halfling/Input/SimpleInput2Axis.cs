using System;
using Halfling.Geometry;

namespace Halfling.Input;

/// <summary>
/// Implements Input2Axis using a simple Vector2 value that can be updated.
/// </summary>
public class SimpleInput2Axis : Input2Axis
{
	private readonly InputManager _im;

	private readonly SimpleInputAxis _x;

	private readonly SimpleInputAxis _y;

	/// <summary>
	/// Gets the X axis or its value.
	/// </summary>
	public override InputAxis X => _x;

	/// <summary>
	/// Gets the Y axis or its value.
	/// </summary>
	public override InputAxis Y => _y;

	/// <summary>
	/// Creates a new SimpleInput2Axis for the specified InputManager and with the specified initial current and previous values.
	/// </summary>
	public SimpleInput2Axis(InputManager im, Vector2 value = default(Vector2), Vector2 prevValue = default(Vector2))
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
		_x = new SimpleInputAxis(im, value.X, prevValue.X);
		_y = new SimpleInputAxis(im, value.Y, prevValue.Y);
	}

	/// <summary>
	/// Updates the state of this SimpleInput2Axis.
	/// PrevValue will become Value, and Value will become the specified value.
	/// </summary>
	public void Update(Vector2 value)
	{
		_x.Update(value.X);
		_y.Update(value.Y);
	}

	/// <summary>
	/// Updates the state of this SimpleInput2Axis.
	/// </summary>
	public void Update(Vector2 value, Vector2 prevValue)
	{
		_x.Update(value.X, prevValue.X);
		_y.Update(value.Y, prevValue.Y);
	}

	/// <summary>
	/// Returns the InputManager for this Input2Axis.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
