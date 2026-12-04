namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Specifies how multiple values will be combined into a single output value.
/// </summary>
internal enum MultiValueMode
{
	/// <summary>
	/// All the individual values will be added together to produce the output value.
	/// </summary>
	Add,
	/// <summary>
	/// All the individual values will be multiplied together to produce the output value.
	/// </summary>
	Multiply,
	/// <summary>
	/// The output value will be the smallest of the individual values.
	/// </summary>
	Min,
	/// <summary>
	/// The output value will be the largest of the individual values.
	/// </summary>
	Max,
	/// <summary>
	/// The output value will be the average of all individual values.
	/// </summary>
	Average
}
