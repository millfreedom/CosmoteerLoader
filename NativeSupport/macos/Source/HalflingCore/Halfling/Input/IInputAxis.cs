using System;

namespace Halfling.Input;

/// <summary>
/// Exposes the state of a single input axis.
/// </summary>
public interface IInputAxis<out T>
{
	/// <summary>
	/// Gets the value of this axis as of the latest call to InputManager.Poll().
	/// </summary>
	T Value { get; }

	/// <summary>
	/// Gets the value of this axis as of the 2nd-latest call to InputManager.Poll().
	/// </summary>
	T PrevValue { get; }

	/// <summary>
	/// Invoked during InputManager.Poll() when the Value changes.
	/// </summary>
	event EventHandler<EventArgs> Changed;
}
