using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputAxis using a simpling float value that can be updated.
/// </summary>
public class SimpleInputAxis : InputAxis
{
	private readonly InputManager _im;

	private float _value;

	private float _prevValue;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override float Value => _value;

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override float PrevValue => _prevValue;

	/// <summary>
	/// Creates a new SimpleInputAxis for the specified InputManager.
	/// </summary>
	public SimpleInputAxis(InputManager im, float value = 0f, float prevValue = 0f)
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
	/// Updates the state of this SimpleInputAxis.
	/// PrevValue will become Value, and Value will become the specified value.
	/// </summary>
	public void Update(float value)
	{
		_prevValue = _value;
		_value = value;
	}

	/// <summary>
	/// Updates the state of this SimpleInputAxis.
	/// </summary>
	public void Update(float value, float prevValue)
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
