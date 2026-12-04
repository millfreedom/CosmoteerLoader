using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputIntAxis by delegating the Value and PrevValue properties to callback methods.
/// </summary>
public class DelegatedInputIntAxis : InputIntAxis
{
	private readonly InputManager _im;

	private readonly Func<int> _value;

	private readonly Func<int> _prevValue;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override int Value => _value();

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override int PrevValue => _prevValue();

	/// <summary>
	/// Creates a new DelegatedInputIntAxis that delegates the Value and PrevValue properties to the specified callbacks.
	/// </summary>
	public DelegatedInputIntAxis(InputManager im, Func<int> value, Func<int> prevValue)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		if (value == null)
		{
			throw new ArgumentNullException("value");
		}
		if (prevValue == null)
		{
			throw new ArgumentNullException("prevValue");
		}
		_im = im;
		_value = value;
		_prevValue = prevValue;
	}

	/// <summary>
	/// Returns the InputManager for this InputIntAxis.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
