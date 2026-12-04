namespace Halfling.Input;

/// <summary>
/// Implements InputInt2Axis by combining together multiple other IInput2Axis objects.
/// </summary>
public class MultiInputInt2Axis : WrappingInputInt2Axis
{
	/// <summary>
	/// Creates a new MultiInputInt2Axis that combines the specified inputs.
	/// </summary>
	/// <param name="mode">How the inputs will be combined to produce the output value.</param>
	public MultiInputInt2Axis(InputManager im, AxisCombineMode mode, params IInput2Axis<int>[] inputs)
		: base(im, CreateXInputAxis(im, mode, inputs), CreateYInputAxis(im, mode, inputs))
	{
	}

	/// <summary>
	/// Creates the InputIntAxis object for the X axis.
	/// </summary>
	private static InputIntAxis CreateXInputAxis(InputManager im, AxisCombineMode mode, IInput2Axis<int>[] inputs)
	{
		IInputAxis<int>[] xInputs = new IInputAxis<int>[inputs.Length];
		for (int i = 0; i < inputs.Length; i++)
		{
			xInputs[i] = inputs[i].X;
		}
		return new MultiInputIntAxis(im, mode, xInputs);
	}

	/// <summary>
	/// Creates the InputAxis object for the Y axis.
	/// </summary>
	private static InputIntAxis CreateYInputAxis(InputManager im, AxisCombineMode mode, IInput2Axis<int>[] inputs)
	{
		IInputAxis<int>[] yInputs = new IInputAxis<int>[inputs.Length];
		for (int i = 0; i < inputs.Length; i++)
		{
			yInputs[i] = inputs[i].Y;
		}
		return new MultiInputIntAxis(im, mode, yInputs);
	}
}
