namespace Halfling.Input;

/// <summary>
/// Implements Input2Axis by combining together multiple other IInput2Axis objects.
/// </summary>
public class MultiInput2Axis : WrappingInput2Axis
{
	/// <summary>
	/// Creates a new MultiInput2Axis that combines the specified inputs.
	/// </summary>
	/// <param name="mode">How the inputs will be combined to produce the output value.</param>
	public MultiInput2Axis(InputManager im, AxisCombineMode mode, params IInput2Axis<float>[] inputs)
		: base(im, CreateXInputAxis(im, mode, inputs), CreateYInputAxis(im, mode, inputs))
	{
	}

	/// <summary>
	/// Creates the InputAxis object for the X axis.
	/// </summary>
	private static InputAxis CreateXInputAxis(InputManager im, AxisCombineMode mode, IInput2Axis<float>[] inputs)
	{
		IInputAxis<float>[] xInputs = new IInputAxis<float>[inputs.Length];
		for (int i = 0; i < inputs.Length; i++)
		{
			xInputs[i] = inputs[i].X;
		}
		return new MultiInputAxis(im, mode, xInputs);
	}

	/// <summary>
	/// Creates the InputAxis object for the Y axis.
	/// </summary>
	private static InputAxis CreateYInputAxis(InputManager im, AxisCombineMode mode, IInput2Axis<float>[] inputs)
	{
		IInputAxis<float>[] yInputs = new IInputAxis<float>[inputs.Length];
		for (int i = 0; i < inputs.Length; i++)
		{
			yInputs[i] = inputs[i].Y;
		}
		return new MultiInputAxis(im, mode, yInputs);
	}
}
