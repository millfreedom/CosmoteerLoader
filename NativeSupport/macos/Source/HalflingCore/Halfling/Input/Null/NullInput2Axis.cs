namespace Halfling.Input.Null;

/// <summary>
/// Implementation of Input2Axis whose value is always (0,0).
/// </summary>
public class NullInput2Axis : WrappingInput2Axis
{
	/// <summary>
	/// Creates a new NullInput2Axis.
	/// </summary>
	public NullInput2Axis(InputManager im)
		: base(im, new NullInputAxis(im), new NullInputAxis(im))
	{
	}
}
