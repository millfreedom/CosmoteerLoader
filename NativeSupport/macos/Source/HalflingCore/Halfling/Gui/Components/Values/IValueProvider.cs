using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Values;

/// <summary>
/// Provides a value and an event that is invoked when the value changes.
/// </summary>
public interface IValueProvider<TValue>
{
	/// <summary>
	/// Gets the current value.
	/// </summary>
	TValue Value { get; }

	/// <summary>
	/// Invoked when the Value property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<TValue>> ValueChanged;
}
