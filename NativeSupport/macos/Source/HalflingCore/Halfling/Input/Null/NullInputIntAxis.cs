using System;

namespace Halfling.Input.Null;

/// <summary>
/// Implementation of InputIntAxis whose value is always 0.
/// </summary>
public class NullInputIntAxis : InputIntAxis
{
	private readonly InputManager _im;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override int Value => 0;

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override int PrevValue => 0;

	/// <summary>
	/// Creates a new NullInputAxis.
	/// </summary>
	public NullInputIntAxis(InputManager im)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
	}

	/// <summary>
	/// Returns the InputManager for this InputIntAxis.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
