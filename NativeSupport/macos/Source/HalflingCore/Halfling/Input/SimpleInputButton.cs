using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputButton using a simple boolean value that can be updated.
/// </summary>
public class SimpleInputButton : InputButton
{
	private readonly InputManager _im;

	private bool _isDown;

	private bool _wasDown;

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public override bool IsDown => _isDown;

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override bool WasDown => _wasDown;

	/// <summary>
	/// Creates a new SimpleInputButton for the specified InputManager and with the specified current and previous states.
	/// </summary>
	public SimpleInputButton(InputManager im, bool isDown = false, bool wasDown = false)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
		_isDown = isDown;
		_wasDown = wasDown;
	}

	/// <summary>
	/// Updates the state of this SimpleInputButton.
	/// WasDown will become IsDown, and IsDown will become the specified value.
	/// </summary>
	public void Update(bool isDown)
	{
		_wasDown = _isDown;
		_isDown = isDown;
	}

	/// <summary>
	/// Updates the state of this SimpleInputButton.
	/// </summary>
	public void Update(bool isDown, bool wasDown)
	{
		_isDown = isDown;
		_wasDown = wasDown;
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
