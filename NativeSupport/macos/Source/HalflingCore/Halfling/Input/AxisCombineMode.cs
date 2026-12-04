namespace Halfling.Input;

/// <summary>
/// Specifies how multiple input axises will be combined to output a value.
/// </summary>
public enum AxisCombineMode
{
	/// <summary>
	/// The values of each input will be added together to produce the output.
	/// </summary>
	Add,
	/// <summary>
	/// The values of each input will be multiplied together to produce the output.
	/// </summary>
	Multiply,
	/// <summary>
	/// The output will be the minimum value of all of the inputs.
	/// </summary>
	Min,
	/// <summary>
	/// The output will be the maximum value of all of the inputs.
	/// </summary>
	Max,
	/// <summary>
	/// The output will be the value of the first input whose value is not zero.
	/// </summary>
	FirstNonZero
}
