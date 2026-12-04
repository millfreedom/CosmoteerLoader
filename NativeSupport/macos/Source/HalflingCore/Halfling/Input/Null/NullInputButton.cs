using System;

namespace Halfling.Input.Null;

/// <summary>
/// Implementation of InputButton whose state is never 'down'.
/// </summary>
public class NullInputButton : InputButton
{
	private readonly InputManager _im;

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public override bool IsDown => false;

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override bool WasDown => false;

	/// <summary>
	/// Creates a new NullInputButton.
	/// </summary>
	public NullInputButton(InputManager im)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
