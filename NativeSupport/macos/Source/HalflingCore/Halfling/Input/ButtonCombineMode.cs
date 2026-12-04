namespace Halfling.Input;

/// <summary>
/// Specifies how multiple input buttons will be combined to output a state.
/// </summary>
public enum ButtonCombineMode
{
	/// <summary>
	/// All of the inputs must be true to output true.
	/// </summary>
	All,
	/// <summary>
	/// At least one of the inputs must be true to output true.
	/// </summary>
	Any,
	/// <summary>
	/// Exactly one of the inputs must be true to output true.
	/// </summary>
	One,
	/// <summary>
	/// Exactly zero of the inputs must be true to output true.
	/// </summary>
	None
}
