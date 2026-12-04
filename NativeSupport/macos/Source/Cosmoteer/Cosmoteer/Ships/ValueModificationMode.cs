namespace Cosmoteer.Ships;

/// <inheritdoc cref="T:Cosmoteer.Ships.SimpleValueModificationMode" />
internal enum ValueModificationMode
{
	/// <inheritdoc cref="F:Cosmoteer.Ships.SimpleValueModificationMode.Replace" />
	Replace,
	/// <inheritdoc cref="F:Cosmoteer.Ships.SimpleValueModificationMode.Add" />
	Add,
	/// <inheritdoc cref="F:Cosmoteer.Ships.SimpleValueModificationMode.Subtract" />
	Subtract,
	/// <inheritdoc cref="F:Cosmoteer.Ships.SimpleValueModificationMode.Multiply" />
	Multiply,
	/// <inheritdoc cref="F:Cosmoteer.Ships.SimpleValueModificationMode.Divide" />
	Divide,
	/// <summary>
	/// The new value will be calculated using the modifier value to lerp between the MinValue and MaxValue.
	/// </summary>
	Lerp,
	/// <summary>
	/// The new value will be calculated using the modifier value to lerp between the MaxValue and MinValue.
	/// </summary>
	ReverseLerp
}
