using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputAxis by combining together multiple other IInputAxis objects.
/// </summary>
public class MultiInputAxis : InputAxis
{
	private readonly InputManager _im;

	private readonly AxisCombineMode _mode;

	private readonly IInputAxis<float>[] _inputs;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override float Value
	{
		get
		{
			float val = ((_inputs.Length != 0) ? _inputs[0].Value : 0f);
			for (int i = 1; i < _inputs.Length; i++)
			{
				UpdateValue(ref val, _inputs[i].Value, out var stop);
				if (stop)
				{
					break;
				}
			}
			return val;
		}
	}

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	public override float PrevValue
	{
		get
		{
			float val = ((_inputs.Length != 0) ? _inputs[0].PrevValue : 0f);
			for (int i = 1; i < _inputs.Length; i++)
			{
				UpdateValue(ref val, _inputs[i].PrevValue, out var stop);
				if (stop)
				{
					break;
				}
			}
			return val;
		}
	}

	/// <summary>
	/// Creates a new MultiInputAxis that combines the specified inputs.
	/// </summary>
	/// <param name="mode">How the inputs will be combined to produce the output value.</param>
	public MultiInputAxis(InputManager im, AxisCombineMode mode, params IInputAxis<float>[] inputs)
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
		_inputs = (IInputAxis<float>[])inputs.Clone();
	}

	/// <summary>
	/// Updates an in-progress value with the next input value.
	/// </summary>
	private void UpdateValue(ref float curValue, float nextValue, out bool stop)
	{
		switch (_mode)
		{
		case AxisCombineMode.Add:
			curValue += nextValue;
			break;
		case AxisCombineMode.Multiply:
			curValue *= nextValue;
			break;
		case AxisCombineMode.Min:
			curValue = Mathx.Min(curValue, nextValue);
			break;
		case AxisCombineMode.Max:
			curValue = Mathx.Max(curValue, nextValue);
			break;
		case AxisCombineMode.FirstNonZero:
			if (!nextValue.Equals(0f))
			{
				curValue = nextValue;
				stop = true;
				return;
			}
			break;
		default:
			throw new NotSupportedException($"Unknown AxisCombineMode '{_mode}'.");
		}
		stop = false;
	}

	/// <summary>
	/// Returns the InputManager for this InputAxis.
	/// </summary>
	protected sealed override InputManager GetInputManager()
	{
		return _im;
	}
}
