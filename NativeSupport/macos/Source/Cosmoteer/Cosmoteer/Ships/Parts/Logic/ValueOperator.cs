namespace Cosmoteer.Ships.Parts.Logic;

public enum ValueOperator
{
	/// <summary>
	/// Divides the first input by the second.
	/// </summary>
	Divide,
	/// <summary>
	/// Raises the first input to the power of the second.
	/// </summary>
	Power,
	/// <summary>
	/// Divides the first input by the second, outputting the remainder.
	/// </summary>
	Modulo,
	/// <summary>
	/// Subtracts the second input from the first.
	/// </summary>
	Subtract
}
