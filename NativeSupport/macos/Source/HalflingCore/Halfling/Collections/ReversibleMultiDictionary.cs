using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.Collections;

/// <summary>
/// A dictionary that maps keys to lists of multiple values, also allowing all of the keys for a specific value to be efficiently retrieved.
/// </summary>
public class ReversibleMultiDictionary<TKey, TValue> : ICollection<KeyValuePair<TKey, TValue>>, IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable, ICollection, IReadOnlyCollection<KeyValuePair<TKey, TValue>> where TKey : notnull
{
	private readonly Dictionary<TKey, HashSet<TValue>> _forward;

	private readonly Dictionary<TValue, HashSet<TKey>> _reverse;

	/// <summary>
	/// Gets the number of key/value pairs contained in this dictionary.
	/// </summary>
	public int Count { get; private set; }

	/// <summary>
	/// Gets the values associated with the specified key.
	/// </summary>
	public IReadOnlyCollection<TValue> this[TKey key] => _forward[key];

	/// <summary>
	/// Gets a collection containing the keys in this dictionary.
	/// </summary>
	public IReadOnlyCollection<TKey> Keys => _forward.Keys;

	/// <summary>
	/// Gets a collection containing the values in this dictionary.
	/// </summary>
	public IReadOnlyCollection<TValue> Values => _reverse.Keys;

	/// <summary>
	/// Gets the equality comparer used to compare keys.
	/// </summary>
	public IEqualityComparer<TKey> KeyComparer => _forward.Comparer;

	/// <summary>
	/// Gets the equality comparer used to compare values.
	/// </summary>
	public IEqualityComparer<TValue> ValueComparer => _reverse.Comparer;

	/// <summary>
	/// Gets an object that can be used to synchronize access to this dictionary.
	/// </summary>
	object ICollection.SyncRoot => ((ICollection)_forward).SyncRoot;

	/// <summary>
	/// Gets whether access to this dictionary is thread-safe.
	/// </summary>
	bool ICollection.IsSynchronized => false;

	/// <summary>
	/// Gets whether this dictionary is read-only.
	/// </summary>
	bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

	/// <summary>
	/// Creates a new empty ReversibleMultiDictionary.
	/// </summary>
	public ReversibleMultiDictionary()
	{
		_forward = new Dictionary<TKey, HashSet<TValue>>();
		_reverse = new Dictionary<TValue, HashSet<TKey>>();
	}

	/// <summary>
	/// Creates a new ReversibleMultiDictionary initialized with the contents of the specified other dictionary.
	/// </summary>
	public ReversibleMultiDictionary(IEnumerable<KeyValuePair<TKey, TValue>> dictionary)
		: this()
	{
		if (dictionary == null)
		{
			throw new ArgumentNullException("dictionary");
		}
		foreach (KeyValuePair<TKey, TValue> kvp in dictionary)
		{
			Add(kvp.Key, kvp.Value);
		}
	}

	/// <summary>
	/// Creates a new empty ReversibleMultiDictionary that uses the specified key and value comparers.
	/// </summary>
	public ReversibleMultiDictionary(IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
	{
		_forward = new Dictionary<TKey, HashSet<TValue>>(keyComparer);
		_reverse = new Dictionary<TValue, HashSet<TKey>>(valueComparer);
	}

	/// <summary>
	/// Creates a new ReversibleMultiDictionary initialized with the contents of the specified other dictionary and using the specified key and value comparers.
	/// </summary>
	public ReversibleMultiDictionary(IEnumerable<KeyValuePair<TKey, TValue>> dictionary, IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
		: this(keyComparer, valueComparer)
	{
		if (dictionary == null)
		{
			throw new ArgumentNullException("dictionary");
		}
		foreach (KeyValuePair<TKey, TValue> kvp in dictionary)
		{
			Add(kvp.Key, kvp.Value);
		}
	}

	/// <summary>
	/// Adds the specified key and value to this dictionary.
	/// </summary>
	public void Add(TKey key, TValue value)
	{
		if (!_forward.TryGetValue(key, out HashSet<TValue> values))
		{
			_forward.Add(key, values = new HashSet<TValue>(ValueComparer));
		}
		if (!values.Add(value))
		{
			throw new ArgumentException("The same key/value pair already exists.");
		}
		if (!_reverse.TryGetValue(value, out HashSet<TKey> keys))
		{
			_reverse.Add(value, keys = new HashSet<TKey>(KeyComparer));
		}
		bool success = keys.Add(key);
		Count++;
	}

	/// <summary>
	/// Adds the specified key and value to this dictionary.
	/// </summary>
	void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item)
	{
		Add(item.Key, item.Value);
	}

	/// <summary>
	/// Removes the specified key/value pair from this dictionary.
	/// </summary>
	public bool Remove(TKey key, TValue value)
	{
		if (_forward.TryGetValue(key, out HashSet<TValue> values))
		{
			if (values.Remove(value))
			{
				if (values.Count == 0)
				{
					_forward.Remove(key);
				}
				HashSet<TKey> keys = _reverse[value];
				bool success = keys.Remove(key);
				if (keys.Count == 0)
				{
					_reverse.Remove(value);
				}
				Count--;
				return true;
			}
			return false;
		}
		return false;
	}

	/// <summary>
	/// Removes the specified key/value pair from this dictionary.
	/// </summary>
	bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
	{
		return Remove(item.Key, item.Value);
	}

	/// <summary>
	/// Removes the specified key and all of its associated values from this dictionary.
	/// </summary>
	public bool RemoveKey(TKey key)
	{
		if (_forward.TryGetValue(key, out HashSet<TValue> values))
		{
			bool success = _forward.Remove(key);
			foreach (TValue value in values)
			{
				HashSet<TKey> keys = _reverse[value];
				success = keys.Remove(key);
				if (keys.Count == 0)
				{
					_reverse.Remove(value);
				}
			}
			Count--;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the specified value and all of its associated keys from this dictionary.
	/// </summary>
	public bool RemoveValue(TValue value)
	{
		if (_reverse.TryGetValue(value, out HashSet<TKey> keys))
		{
			bool success = _reverse.Remove(value);
			foreach (TKey key in keys)
			{
				HashSet<TValue> values = _forward[key];
				success = values.Remove(value);
				if (values.Count == 0)
				{
					_forward.Remove(key);
				}
			}
			Count--;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes all keys and values from this dictionary.
	/// </summary>
	public void Clear()
	{
		_forward.Clear();
		_reverse.Clear();
		Count = 0;
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the key/value pairs in this dictionary.
	/// </summary>
	public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
	{
		foreach (var (key, values) in _forward)
		{
			foreach (TValue value in values)
			{
				yield return new KeyValuePair<TKey, TValue>(key, value);
			}
		}
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the key/value pairs in this dictionary.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns whether this dictionary contains the specified key.
	/// </summary>
	public bool ContainsKey(TKey key)
	{
		return _forward.ContainsKey(key);
	}

	/// <summary>
	/// Returns whether this dictionary contains the specified value.
	/// </summary>
	public bool ContainsValue(TValue value)
	{
		return _reverse.ContainsKey(value);
	}

	/// <summary>
	/// Returns whether this dictionary contains the specified key/value pair.
	/// </summary>
	public bool Contains(TKey key, TValue value)
	{
		if (_forward.TryGetValue(key, out HashSet<TValue> values))
		{
			return values.Contains(value);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this dictionary contains the specified key/value pair.
	/// </summary>
	bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item)
	{
		return Contains(item.Key, item.Value);
	}

	/// <summary>
	/// Returns a collection of the keys that map to the specified value.
	/// </summary>
	public IReadOnlyCollection<TKey> GetKeys(TValue value)
	{
		return _reverse[value];
	}

	/// <summary>
	/// Attempts to output the values associated with the specified key.
	/// </summary>
	/// <param name="values">The values associated with the specified key, or null if there are no values associated with that key.</param>
	/// <returns>True if there was at least one value associated with the specified key; otherwise false.</returns>
	public bool TryGetValues(TKey key, [MaybeNullWhen(false)] out IReadOnlyCollection<TValue> values)
	{
		if (_forward.TryGetValue(key, out HashSet<TValue> myValues))
		{
			values = myValues;
			return true;
		}
		values = null;
		return false;
	}

	/// <summary>
	/// Attempts to output the keys associated with the specified value.
	/// </summary>
	/// <param name="keys">The keys associated with the specified value, or null if there are no keys associated with that value.</param>
	/// <returns>True if there was at least one key associated with the specified value; otherwise false.</returns>
	public bool TryGetKeys(TValue value, [MaybeNullWhen(false)] out IReadOnlyCollection<TKey> keys)
	{
		if (_reverse.TryGetValue(value, out HashSet<TKey> myKeys))
		{
			keys = myKeys;
			return true;
		}
		keys = null;
		return false;
	}

	/// <summary>
	/// Copies the key/value pairs in this dictionary to the specified array, starting at the specified index.
	/// </summary>
	void ICollection<KeyValuePair<TKey, TValue>>.CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
	{
		using IEnumerator<KeyValuePair<TKey, TValue>> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			KeyValuePair<TKey, TValue> kvp = enumerator.Current;
			array[arrayIndex++] = kvp;
		}
	}

	/// <summary>
	/// Copies the key/value pairs in this dictionary to the specified array, starting at the specified index.
	/// </summary>
	void ICollection.CopyTo(Array array, int index)
	{
		using IEnumerator<KeyValuePair<TKey, TValue>> enumerator = GetEnumerator();
		while (enumerator.MoveNext())
		{
			KeyValuePair<TKey, TValue> kvp = enumerator.Current;
			array.SetValue(kvp, index++);
		}
	}
}
