using System;
using Halfling.Events;

namespace Halfling.Gui.Components.Values;

/// <summary>
/// Implements the IValueProvider and IModifiableValueProvider interfaces given a specific value.
/// </summary>
public class SimpleValueProvider<TValue> : IModifiableValueProvider<TValue>, IValueProvider<TValue>
{
	private readonly object _sender;

	private TValue _value;

	/// <summary>
	/// Gets or sets the provided value.
	/// </summary>
	public TValue Value
	{
		get
		{
			return _value;
		}
		set
		{
			if (!object.Equals(value, _value))
			{
				TValue oldValue = _value;
				_value = value;
				ValueChanged?.Invoke(_sender, new ValueChangedEventArgs<TValue>(oldValue, value));
			}
		}
	}

	/// <summary>
	/// Invoked when the value has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<TValue>>? ValueChanged;

	/// <summary>
	/// Creates a new SimpleValueProvider that provides the specified value.
	/// </summary>
	/// <param name="sender">The object to pass as the 'sender' parameter to invoked events, or null to pass this SimpleValueProvider.</param>
	public SimpleValueProvider(TValue value, object? sender)
	{
		_sender = sender ?? this;
		_value = value;
	}
}
