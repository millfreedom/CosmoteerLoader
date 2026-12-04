using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputButton by combining together inputs of multiple other IInputButton objects.
/// </summary>
public class MultiInputButton : InputButton
{
	private readonly InputManager _im;

	private readonly ButtonCombineMode _mode;

	private readonly IInputButton[] _inputs;

	/// <summary>
	/// Gets whether this button is currently held down as of the latest call to InputManager.Poll().
	/// </summary>
	public override bool IsDown
	{
		get
		{
			int count = 0;
			IInputButton[] inputs = _inputs;
			foreach (IInputButton btn in inputs)
			{
				if (btn.IsDown)
				{
					count++;
				}
			}
			return GetStateForCount(count);
		}
	}

	/// <summary>
	/// Gets whether this button was held down as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override bool WasDown
	{
		get
		{
			int count = 0;
			IInputButton[] inputs = _inputs;
			foreach (IInputButton btn in inputs)
			{
				if (btn.WasDown)
				{
					count++;
				}
			}
			return GetStateForCount(count);
		}
	}

	/// <summary>
	/// Creates a new MultiInputButton that combines the specified inputs.
	/// </summary>
	/// <param name="mode">How the inputs will be combined to produce the output state.</param>
	public MultiInputButton(InputManager im, ButtonCombineMode mode, params IInputButton[] inputs)
	{
		if (im == null)
		{
			throw new ArgumentNullException("im");
		}
		if (inputs == null)
		{
			throw new ArgumentNullException("inputs");
		}
		_im = im;
		_mode = mode;
		_inputs = (IInputButton[])inputs.Clone();
	}

	/// <summary>
	/// Returns the input state for the specified number of inputs that are down.
	/// </summary>
	private bool GetStateForCount(int countDown)
	{
		return _mode switch
		{
			ButtonCombineMode.All => countDown == _inputs.Length, 
			ButtonCombineMode.Any => countDown >= 1, 
			ButtonCombineMode.One => countDown == 1, 
			ButtonCombineMode.None => countDown == 0, 
			_ => throw new NotSupportedException($"Unknown ButtonCombineMode '{_mode}'."), 
		};
	}

	/// <summary>
	/// Returns the InputManager for this InputButton.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
