namespace Halfling.Input.Null;

/// <summary>
/// Implementation of InputInt2Axis whose value is always (0,0).
/// </summary>
public class NullInputInt2Axis : WrappingInputInt2Axis
{
	/// <summary>
	/// Creates a new NullInputInt2Axis.
	/// </summary>
	public NullInputInt2Axis(InputManager im)
		: base(im, new NullInputIntAxis(im), new NullInputIntAxis(im))
	{
	}
}
