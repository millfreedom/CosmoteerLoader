using System;

namespace Halfling.Input;

/// <summary>
/// Implements InputIntAxis by combining together multiple other IInputAxis objects.
/// </summary>
public class MultiInputIntAxis : InputIntAxis
{
	private readonly InputManager _im;

	private readonly AxisCombineMode _mode;

	private readonly IInputAxis<int>[] _inputs;

	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	public override int Value
	{
		get
		{
			int val = ((_inputs.Length != 0) ? _inputs[0].Value : 0);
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
	public override int PrevValue
	{
		get
		{
			int val = ((_inputs.Length != 0) ? _inputs[0].PrevValue : 0);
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
	/// Creates a new MultiInputIntAxis that combines the specified inputs.
	/// </summary>
	/// <param name="mode">How the inputs will be combined to produce the output value.</param>
	public MultiInputIntAxis(InputManager im, AxisCombineMode mode, params IInputAxis<int>[] inputs)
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
		_inputs = (IInputAxis<int>[])inputs.Clone();
	}

	/// <summary>
	/// Updates an in-progress value with the next input value.
	/// </summary>
	private void UpdateValue(ref int curValue, int nextValue, out bool stop)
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
			if (nextValue != 0)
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
