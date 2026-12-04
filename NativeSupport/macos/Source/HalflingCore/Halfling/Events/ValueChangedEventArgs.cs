using System;

namespace Halfling.Events;

/// <summary>
/// Stores data for an event that is signalled when a value changes.
/// </summary>
public class ValueChangedEventArgs<TValue> : EventArgs
{
	/// <summary>
	/// Gets the value as it existed immediately before it was changed.
	/// </summary>
	public TValue OldValue { get; }

	/// <summary>
	/// Gets the new value.
	/// </summary>
	public TValue NewValue { get; }

	/// <summary>
	/// Creates a new ValueChangedEventArgs.
	/// </summary>
	public ValueChangedEventArgs(TValue oldValue, TValue newValue)
	{
		OldValue = oldValue;
		NewValue = newValue;
	}
}
