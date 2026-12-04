namespace Halfling.Input;

/// <summary>
/// Needs to be implemented by input classes the have state changed events so that the events get called
/// at the proper time during Poll() after all input data has been set.
/// </summary>
public interface IInputEventSource
{
	/// <summary>
	/// Invokes any input state changed events as needed.
	/// </summary>
	void InvokeEvents();
}
