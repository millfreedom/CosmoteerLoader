using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputButton by delegating the IsDown and WasDown properties to callback methods.
/// </summary>
public class DelegatedInputButton : InputButton
{
	private readonly InputManager _im;

	private readonly Func<bool> _isDown;

	private readonly Func<bool> _wasDown;

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public override bool IsDown => _isDown();

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override bool WasDown => _wasDown();

	/// <summary>
	/// Creates a new DelegatedInputButton that delegates the IsDown and WasDown properties to the specified callbacks.
	/// </summary>
	public DelegatedInputButton(InputManager im, Func<bool> isDown, Func<bool> wasDown)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		if (isDown == null)
		{
			throw new ArgumentNullException("isDown");
		}
		if (wasDown == null)
		{
			throw new ArgumentNullException("wasDown");
		}
		_im = im;
		_isDown = isDown;
		_wasDown = wasDown;
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
