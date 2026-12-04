namespace Halfling.Input;

/// <summary>
/// Exposes the state of two input axises.
/// </summary>
public interface IInput2Axis<out T>
{
	/// <summary>
	/// Gets the X axis.
	/// </summary>
	IInputAxis<T> X { get; }

	/// <summary>
	/// Gets the Y axis.
	/// </summary>
	IInputAxis<T> Y { get; }
}
