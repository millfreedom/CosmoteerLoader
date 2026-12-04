using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputIntAxis using a simpling int value that can be updated.
/// </summary>
public class SimpleInputIntAxis : InputIntAxis
{
	private readonly InputManager _im;

	private int _value;

	private int _prevValue;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override int Value => _value;

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override int PrevValue => _prevValue;

	/// <summary>
	/// Creates a new SimpleInputIntAxis for the specified InputManager.
	/// </summary>
	public SimpleInputIntAxis(InputManager im, int value = 0, int prevValue = 0)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		_im = im;
		_value = value;
		_prevValue = prevValue;
	}

	/// <summary>
	/// Updates the state of this SimpleInputIntAxis.
	/// PrevValue will become Value, and Value will become the specified value.
	/// </summary>
	public void Update(int value)
	{
		_prevValue = _value;
		_value = value;
	}

	/// <summary>
	/// Updates the state of this SimpleInputIntAxis.
	/// </summary>
	public void Update(int value, int prevValue)
	{
		_value = value;
		_prevValue = prevValue;
	}

	/// <summary>
	/// Returns the InputManager for this InputAxis.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
