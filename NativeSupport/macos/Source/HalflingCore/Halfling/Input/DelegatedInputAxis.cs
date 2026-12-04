using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputAxis by delegating the Value and PrevValue properties to callback methods.
/// </summary>
public class DelegatedInputAxis : InputAxis
{
	private readonly InputManager _im;

	private readonly Func<float> _value;

	private readonly Func<float> _prevValue;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override float Value => _value();

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override float PrevValue => _prevValue();

	/// <summary>
	/// Creates a new DelegatedInputAxis that delegates the Value and PrevValue properties to the specified callbacks.
	/// </summary>
	public DelegatedInputAxis(InputManager im, Func<float> value, Func<float> prevValue)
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
	/// Returns the InputManager for this InputAxis.
	/// </summary>
	protected override InputManager GetInputManager()
	{
		return _im;
	}
}
