namespace Cosmoteer.Ships;

/// <summary>
/// Specifies how multiple values will be combined to produce a single value.
/// </summary>
internal enum ValueCombineMode
{
	/// <summary>
	/// The combined value will be the largest of all the values.
	/// </summary>
	Max,
	/// <summary>
	/// The combined value will be the smallest of all the values.
	/// </summary>
	Min,
	/// <summary>
	/// The combined value will be the sum of all the values.
	/// </summary>
	Add,
	/// <summary>
	/// The combined value will be the product of all the values.
	/// </summary>
	Multiply
}
