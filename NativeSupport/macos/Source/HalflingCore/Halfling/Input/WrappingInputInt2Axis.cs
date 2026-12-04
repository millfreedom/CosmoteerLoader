using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputInt2Axis by wrapping two existing InputIntAxis objects.
/// </summary>
public class WrappingInputInt2Axis : InputInt2Axis
{
	private readonly InputManager _im;

	/// <summary>
	/// Gets the X axis or its value.
	/// </summary>
	public override InputIntAxis X { get; }

	/// <summary>
	/// Gets the Y axis or its value.
	/// </summary>
	public override InputIntAxis Y { get; }

	/// <summary>
	/// Creates a new WrappingInputInt2Axis for the specified InputManager.
	/// </summary>
	/// <param name="x">The InputIntAxis to use for the X axis.</param>
	/// <param name="y">The InputIntAxis to use for the Y axis.</param>
	public WrappingInputInt2Axis(InputManager im, InputIntAxis x, InputIntAxis y)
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
	/// Returns the InputManager for this InputInt2Axis.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
