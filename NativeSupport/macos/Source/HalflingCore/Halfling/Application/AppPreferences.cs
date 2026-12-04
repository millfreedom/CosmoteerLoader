using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Halfling.ObjectText;
using Halfling.Serialization;
using Halfling.Serialization.Base;
using Halfling.Serialization.ObjectText;

namespace Halfling.Application;

/// <summary>
/// Stores arbitrary application preferences as a map of string keynames to object values.
/// </summary>
public class AppPreferences : IDictionary<string, object?>, ICollection<KeyValuePair<string, object?>>, IEnumerable<KeyValuePair<string, object?>>, IEnumerable, IObjectTextSerializable, IBaseSerializable<ObjectTextSerializer, IOTNode>, IObjectTextContentDeserializable, IBaseContentDeserializable<ObjectTextSerializer, IOTNode>
{
	private readonly Dictionary<string, object?> _prefs = new Dictionary<string, object>();

	/// <summary>
	/// Gets the number of preferences currently stored.
	/// </summary>
	public int Count => _prefs.Count;

	/// <summary>
	/// Gets a value indicating whether the <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only.
	/// </summary>
	/// <returns>
	/// true if the <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only; otherwise, false.
	/// </returns>
	bool ICollection<KeyValuePair<string, object?>>.IsReadOnly => false;

	/// <summary>
	/// Gets or sets the element with the specified key.
	/// </summary>
	/// <returns>
	/// The element with the specified key.
	/// </returns>
	/// <param name="key">The key of the element to get or set.</param><exception cref="T:System.ArgumentNullException"><paramref name="key" /> is null.</exception><exception cref="T:System.Collections.Generic.KeyNotFoundException">The property is retrieved and <paramref name="key" /> is not found.</exception><exception cref="T:System.NotSupportedException">The property is set and the <see cref="T:System.Collections.Generic.IDictionary`2" /> is read-only.</exception>
	object? IDictionary<string, object?>.this[string key]
	{
		get
		{
			return _prefs[key];
		}
		set
		{
			_prefs[key] = value;
		}
	}

	/// <summary>
	/// Gets an <see cref="T:System.Collections.Generic.ICollection`1" /> containing the keys of the <see cref="T:System.Collections.Generic.IDictionary`2" />.
	/// </summary>
	/// <returns>
	/// An <see cref="T:System.Collections.Generic.ICollection`1" /> containing the keys of the object that implements <see cref="T:System.Collections.Generic.IDictionary`2" />.
	/// </returns>
	ICollection<string> IDictionary<string, object?>.Keys => _prefs.Keys;

	/// <summary>
	/// Gets a collection containing the keys for all of the preferences currently set.
	/// </summary>
	public Dictionary<string, object?>.KeyCollection Keys => _prefs.Keys;

	/// <summary>
	/// Gets an <see cref="T:System.Collections.Generic.ICollection`1" /> containing the values in the <see cref="T:System.Collections.Generic.IDictionary`2" />.
	/// </summary>
	/// <returns>
	/// An <see cref="T:System.Collections.Generic.ICollection`1" /> containing the values in the object that implements <see cref="T:System.Collections.Generic.IDictionary`2" />.
	/// </returns>
	ICollection<object?> IDictionary<string, object?>.Values => _prefs.Values;

	/// <summary>
	/// Sets the preference corresponding with the specified key to the specified value.
	/// </summary>
	public void Set(string key, object? value)
	{
		_prefs[key] = value;
	}

	/// <summary>
	/// Adds an element with the provided key and value to the <see cref="T:System.Collections.Generic.IDictionary`2" />.
	/// </summary>
	/// <param name="key">The object to use as the key of the element to add.</param><param name="value">The object to use as the value of the element to add.</param><exception cref="T:System.ArgumentNullException"><paramref name="key" /> is null.</exception><exception cref="T:System.ArgumentException">An element with the same key already exists in the <see cref="T:System.Collections.Generic.IDictionary`2" />.</exception><exception cref="T:System.NotSupportedException">The <see cref="T:System.Collections.Generic.IDictionary`2" /> is read-only.</exception>
	void IDictionary<string, object?>.Add(string key, object? value)
	{
		_prefs.Add(key, value);
	}

	/// <summary>
	/// Adds an item to the <see cref="T:System.Collections.Generic.ICollection`1" />.
	/// </summary>
	/// <param name="item">The object to add to the <see cref="T:System.Collections.Generic.ICollection`1" />.</param><exception cref="T:System.NotSupportedException">The <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only.</exception>
	void ICollection<KeyValuePair<string, object?>>.Add(KeyValuePair<string, object?> item)
	{
		_prefs.Add(item.Key, item.Value);
	}

	/// <summary>
	/// Removes the preference with the specified key, if any.
	/// </summary>
	/// <returns>Whether there was a preference with the specified key to be removed.</returns>
	public bool Remove(string key)
	{
		return _prefs.Remove(key);
	}

	/// <summary>
	/// Removes the first occurrence of a specific object from the <see cref="T:System.Collections.Generic.ICollection`1" />.
	/// </summary>
	/// <returns>
	/// true if <paramref name="item" /> was successfully removed from the <see cref="T:System.Collections.Generic.ICollection`1" />; otherwise, false. This method also returns false if <paramref name="item" /> is not found in the original <see cref="T:System.Collections.Generic.ICollection`1" />.
	/// </returns>
	/// <param name="item">The object to remove from the <see cref="T:System.Collections.Generic.ICollection`1" />.</param><exception cref="T:System.NotSupportedException">The <see cref="T:System.Collections.Generic.ICollection`1" /> is read-only.</exception>
	bool ICollection<KeyValuePair<string, object?>>.Remove(KeyValuePair<string, object?> item)
	{
		if (_prefs.TryGetValue(item.Key, out object value) && object.Equals(value, item.Value))
		{
			_prefs.Remove(item.Key);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all preferences.
	/// </summary>
	public void Clear()
	{
		_prefs.Clear();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the key-value preferences.
	/// </summary>
	public IEnumerator<KeyValuePair<string, object?>> GetEnumerator()
	{
		return _prefs.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the key-value preferences.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns whether there is a preference set with the specified key.
	/// </summary>
	public bool ContainsKey(string key)
	{
		return _prefs.ContainsKey(key);
	}

	/// <summary>
	/// Determines whether the <see cref="T:System.Collections.Generic.ICollection`1" /> contains a specific value.
	/// </summary>
	/// <returns>
	/// true if <paramref name="item" /> is found in the <see cref="T:System.Collections.Generic.ICollection`1" />; otherwise, false.
	/// </returns>
	/// <param name="item">The object to locate in the <see cref="T:System.Collections.Generic.ICollection`1" />.</param>
	bool ICollection<KeyValuePair<string, object?>>.Contains(KeyValuePair<string, object?> item)
	{
		if (_prefs.TryGetValue(item.Key, out object value))
		{
			return object.Equals(value, item.Value);
		}
		return false;
	}

	/// <summary>
	/// Returns the object value associated with the specified key preference, throwing a KeyNotFoundException if there
	/// is no preference with the specified key.
	/// </summary>
	public object? Get(string key)
	{
		return _prefs[key];
	}

	/// <summary>
	/// Returns the object value associated with the specified key preference, or the specified default value if there
	/// is no preference with the specified key.
	/// If there is no such preference, then one will be created with the default value.
	/// </summary>
	public object? Get(string key, object defaultValue)
	{
		if (_prefs.TryGetValue(key, out object value))
		{
			return value;
		}
		Set(key, defaultValue);
		return defaultValue;
	}

	/// <summary>
	/// Returns the object value associated with the specified key preference, throwing a KeyNotFoundException if there
	/// is no preference with the specified key or it is not of the specified type.
	/// </summary>
	public T? Get<T>(string key)
	{
		object value = _prefs[key];
		if (value is T || (value == null && !typeof(T).IsValueType))
		{
			return (T)value;
		}
		throw new KeyNotFoundException($"The value associated with key '{key}' is not of type '{typeof(T)}'.");
	}

	/// <summary>
	/// Returns the object value associated with the specified key preference, or the specified default value if there
	/// is no preference with the specified key or it is not of the specified type.
	/// If there is no such preference, then one will be created with the default value.
	/// </summary>
	public T? Get<T>(string key, T defaultValue)
	{
		if (_prefs.TryGetValue(key, out object value) && (value is T || (value == null && !typeof(T).IsValueType)))
		{
			return (T)value;
		}
		Set(key, defaultValue);
		return defaultValue;
	}

	/// <summary>
	/// Returns the object value associated with the specified key preference, or uses the specified callback to create a default value if there
	/// is no preference with the specified key or it is not of the specified type.
	/// If there is no such preference, then one will be created with the specified default value generator.
	/// </summary>
	public T? Get<T>(string key, Func<T> defaultValueGenerator)
	{
		if (defaultValueGenerator == null)
		{
			throw new ArgumentNullException("defaultValueGenerator");
		}
		if (_prefs.TryGetValue(key, out object value) && (value is T || (value == null && !typeof(T).IsValueType)))
		{
			return (T)value;
		}
		T defaultValue = defaultValueGenerator();
		Set(key, defaultValue);
		return defaultValue;
	}

	/// <summary>
	/// Attempts to output the object value associated with the specified key preference, returning true if there
	/// was a value associated with the specified key.
	/// </summary>
	public bool TryGet(string key, out object? value)
	{
		return _prefs.TryGetValue(key, out value);
	}

	/// <summary>
	/// Attempts to output the object value associated with the specified key preference, returning true if there
	/// was a value associated with the specified key and it is of the specified type.
	/// </summary>
	public bool TryGet<T>(string key, out T? value)
	{
		if (_prefs.TryGetValue(key, out object objValue) && (objValue is T || (objValue == null && !typeof(T).IsValueType)))
		{
			value = (T)objValue;
			return true;
		}
		value = default;
		return false;
	}

	/// <summary>
	/// Gets the value associated with the specified key.
	/// </summary>
	/// <returns>
	/// true if the object that implements <see cref="T:System.Collections.Generic.IDictionary`2" /> contains an element with the specified key; otherwise, false.
	/// </returns>
	/// <param name="key">The key whose value to get.</param><param name="value">When this method returns, the value associated with the specified key, if the key is found; otherwise, the default value for the type of the <paramref name="value" /> parameter. This parameter is passed uninitialized.</param><exception cref="T:System.ArgumentNullException"><paramref name="key" /> is null.</exception>
	bool IDictionary<string, object?>.TryGetValue(string key, out object? value)
	{
		return _prefs.TryGetValue(key, out value);
	}

	/// <summary>
	/// Copies the elements of the <see cref="T:System.Collections.Generic.ICollection`1" /> to an <see cref="T:System.Array" />, starting at a particular <see cref="T:System.Array" /> index.
	/// </summary>
	/// <param name="array">The one-dimensional <see cref="T:System.Array" /> that is the destination of the elements copied from <see cref="T:System.Collections.Generic.ICollection`1" />. The <see cref="T:System.Array" /> must have zero-based indexing.</param><param name="arrayIndex">The zero-based index in <paramref name="array" /> at which copying begins.</param><exception cref="T:System.ArgumentNullException"><paramref name="array" /> is null.</exception><exception cref="T:System.ArgumentOutOfRangeException"><paramref name="arrayIndex" /> is less than 0.</exception><exception cref="T:System.ArgumentException">The number of elements in the source <see cref="T:System.Collections.Generic.ICollection`1" /> is greater than the available space from <paramref name="arrayIndex" /> to the end of the destination <paramref name="array" />.</exception>
	void ICollection<KeyValuePair<string, object?>>.CopyTo(KeyValuePair<string, object?>[] array, int arrayIndex)
	{
		((ICollection<KeyValuePair<string, object>>)_prefs).CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Writes this object to the specified destination object.
	/// </summary>
	void IBaseSerializable<ObjectTextSerializer, IOTNode>.WriteTo(ObjectTextSerializer s, IOTNode dest, ProgressTracker? progressTracker, MemberInfo? member)
	{
		s.Write(dest, _prefs, WriteFlags.None, null, member);
	}

	/// <summary>
	/// Reads this object's content from the specified source object.
	/// </summary>
	void IBaseContentDeserializable<ObjectTextSerializer, IOTNode>.ReadContentFrom(ObjectTextSerializer s, IOTNode source, ProgressTracker? progressTracker, MemberInfo? member)
	{
		if (!(source is OTListNode list))
		{
			throw new DeserializeException($"Cannot deserialize AppPreferences from non-list node ${source}");
		}
		using SerialState state = SerialState.BeginOperation();
		foreach (var (child, childContext) in list.GetChildrenWithContext(state.GetOTContext()))
		{
			try
			{
				state.SetOTContext(childContext);
				KeyValuePair<string, object> kvp = s.Read<KeyValuePair<string, object>>(child, ReadFlags.None, null, member);
				_prefs.Add(kvp.Key, kvp.Value);
			}
			catch
			{
			}
		}
	}
}
