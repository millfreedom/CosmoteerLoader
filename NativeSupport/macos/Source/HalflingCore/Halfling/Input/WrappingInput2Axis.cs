using System;

namespace Halfling.Input;

/// <summary>
/// Implements Input2Axis by wrapping two existing InputAxis objects.
/// </summary>
public class WrappingInput2Axis : Input2Axis
{
	private readonly InputManager _im;

	/// <summary>
	/// Gets the X axis or its value.
	/// </summary>
	public override InputAxis X { get; }

	/// <summary>
	/// Gets the Y axis or its value.
	/// </summary>
	public override InputAxis Y { get; }

	/// <summary>
	/// Creates a new WrappingInput2Axis for the specified InputManager.
	/// </summary>
	/// <param name="x">The InputAxis to use for the X axis.</param>
	/// <param name="y">The InputAxis to use for the Y axis.</param>
	public WrappingInput2Axis(InputManager im, InputAxis x, InputAxis y)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		if (x == null)
		{
			throw new ArgumentNullException("x");
		}
		if (y == null)
		{
			throw new ArgumentNullException("y");
		}
		_im = im;
		X = x;
		Y = y;
	}

	/// <summary>
	/// Returns the InputManager for this Input2Axis.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
