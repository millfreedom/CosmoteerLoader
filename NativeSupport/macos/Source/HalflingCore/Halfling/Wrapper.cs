using System;
using System.Collections.Generic;
using Halfling.Events;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Halfling;

/// <summary>
/// Wraps a single value. Usually used to wrap value types to be passed by-reference or to be notified when the value changes.
/// </summary>
[ReflectivePortableHashing(Explicit = true)]
[ReflectiveSerialization(Explicit = true)]
public class Wrapper<TValue>
{
	/// <summary>
	/// The value stored in this Wrapper.
	/// </summary>
	[PortableHash]
	[Serialize(Alias = "", InheritMember = true)]
	public TValue Value
	{
		get;
		set
		{
			if (!EqualityComparer<TValue>.Default.Equals(field, value))
			{
				TValue oldValue = field;
				field = value;
				ValueChanged?.Invoke(this, new ValueChangedEventArgs<TValue>(oldValue, Value));
			}
		}
	}

	/// <summary>
	/// Invoked when the value has changed.
	/// </summary>
	public event EventHandler<ValueChangedEventArgs<TValue>>? ValueChanged;

	/// <summary>
	/// Creates a new Wrapper initialized with the default value.
	/// </summary>
	public Wrapper()
	{
	}

	/// <summary>
	/// Creates a new Wrapper initialized with the specified value.
	/// </summary>
	public Wrapper(TValue value)
	{
		Value = value;
	}

	/// <summary>
	/// Implicitly casts a Wrapper to its current value.
	/// </summary>
	public static implicit operator TValue?(Wrapper<TValue> wrapper)
	{
		return wrapper.Value;
	}
}
