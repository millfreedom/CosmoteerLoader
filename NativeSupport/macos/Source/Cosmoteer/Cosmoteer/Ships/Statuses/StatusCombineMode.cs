namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// The methods to resolve application of a status on top of an existing status. 
/// </summary>
public enum StatusCombineMode
{
	/// <summary>
	/// Create a new status instance, ignoring the existing one.
	/// </summary>
	ApplyNewInstance,
	/// <summary>
	/// Abort the application of the pending instance.
	/// </summary>
	AbortApplication,
	/// <summary>
	/// Combine the value of the pending instance with the existing instance, according to the <see cref="T:Cosmoteer.Ships.ValueCombineMode" />.
	/// </summary>
	CombineValue,
	/// <summary>
	/// Remove the existing instance and replace it with a new instance.
	/// </summary>
	Replace,
	/// <summary>
	/// Add the duration of the pending instance to the duration of the existing instance.
	/// </summary>
	Extend,
	/// <summary>
	/// <inheritdoc cref="F:Cosmoteer.Ships.Statuses.StatusCombineMode.Extend" />
	/// <inheritdoc cref="F:Cosmoteer.Ships.Statuses.StatusCombineMode.CombineValue" />
	/// </summary>
	ExtendAndCombineValue,
	/// <summary>
	/// Refresh the lifetime of the existing instance.
	/// </summary>
	Refresh,
	/// <summary>
	/// <inheritdoc cref="F:Cosmoteer.Ships.Statuses.StatusCombineMode.Refresh" />
	/// <inheritdoc cref="F:Cosmoteer.Ships.Statuses.StatusCombineMode.CombineValue" /> 
	/// </summary>
	RefreshAndCombineValue
}
