using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Values;

/// <summary>
/// Provides a value, a min value, a max value, and events that are invoked when the value changes.
/// </summary>
public interface IRangedValueProvider<TValue> : IValueProvider<TValue>
{
	/// <summary>
	/// Gets the lower bound for the Value property.
	/// </summary>
	TValue MinValue { get; }

	/// <summary>
	/// Gets the upper bound for the value property.
	/// </summary>
	TValue MaxValue { get; }

	/// <summary>
	/// Invoked when the MinValue property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<TValue>> MinValueChanged;

	/// <summary>
	/// Invoked when the MaxValue property has changed.
	/// </summary>
	event EventHandler<ValueChangedEventArgs<TValue>> MaxValueChanged;
}
