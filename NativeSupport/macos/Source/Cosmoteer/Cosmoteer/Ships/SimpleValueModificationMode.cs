namespace Cosmoteer.Ships;

/// <summary>
/// Specifies how a modifier value will impact the base value.
/// </summary>
internal enum SimpleValueModificationMode
{
	/// <summary>
	/// The modifier value will replace the base value.
	/// </summary>
	Replace,
	/// <summary>
	/// The modifier value will be added to the base value.
	/// </summary>
	Add,
	/// <summary>
	/// The modifier value will be subtracted from the base value.
	/// </summary>
	Subtract,
	/// <summary>
	/// The modifier value will be multiplied with the base value.
	/// </summary>
	Multiply,
	/// <summary>
	/// The base value will be divided by the modifier value.
	/// </summary>
	Divide
}
