using System;

namespace Halfling.Input.Null;

/// <summary>
/// Implementation of InputAxis whose value is always 0.
/// </summary>
public class NullInputAxis : InputAxis
{
	private readonly InputManager _im;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override float Value => 0f;

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override float PrevValue => 0f;

	/// <summary>
	/// Creates a new NullInputAxis.
	/// </summary>
	public NullInputAxis(InputManager im)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
	}

	/// <summary>
	/// Returns the InputManager for this InputAxis.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
