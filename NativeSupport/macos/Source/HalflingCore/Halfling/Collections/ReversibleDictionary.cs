using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.Collections;

/// <summary>
/// A standard Dictionary that maps keys to values, but also allows all of the keys for a specific value to be efficiently retrieved.
/// </summary>
public class ReversibleDictionary<TKey, TValue> : IDictionary<TKey, TValue>, ICollection<KeyValuePair<TKey, TValue>>, IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable, IDictionary, ICollection, IReadOnlyDictionary<TKey, TValue>, IReadOnlyCollection<KeyValuePair<TKey, TValue>> where TKey : notnull where TValue : notnull
{
	/// <summary>
	/// Provides a read-only reversed view of a ReversibleDictionary, mapping each value to a collection of keys.
	/// </summary>
	public class ReversedDictionary : IReadOnlyDictionary<TValue, IReadOnlyCollection<TKey>>, IEnumerable<KeyValuePair<TValue, IReadOnlyCollection<TKey>>>, IEnumerable, IReadOnlyCollection<KeyValuePair<TValue, IReadOnlyCollection<TKey>>>
	{
		private readonly Dictionary<TValue, HashSet<TKey>> _reverse;

		/// <summary>
		/// Gets the number of keys in this reversed dictionary.
		/// (This is the number of unique values in the original reversible dictionary.)
		/// </summary>
		public int Count => _reverse.Count;

		/// <summary>
		/// Gets the collection of keys that are mapped to the specified value in the original reversible dictionary.
		/// </summary>
		public IReadOnlyCollection<TKey> this[TValue key] => _reverse[key];

		/// <summary>
		/// Gets a collection of keys in this reversed dictionary.
		/// (These are the unique values in the original reversible dictionary.)
		/// </summary>
		public IEnumerable<TValue> Keys => _reverse.Keys;

		/// <summary>
		/// Gets a collection of values in this reversed dictionary.
		/// (These are sets of keys in the original reversible dictionary that are each mapped to a value.)
		/// </summary>
		public IEnumerable<IReadOnlyCollection<TKey>> Values => _reverse.Values;

		/// <summary>
		/// Creates a new ReversedDictionary that provides a read-only reversed view of the specified ReversibleDictionary.
		/// </summary>
		public ReversedDictionary(ReversibleDictionary<TKey, TValue> reversibleDictionary)
		{
			if (reversibleDictionary == null)
			{
				throw new ArgumentNullException("reversibleDictionary");
			}
			_reverse = reversibleDictionary._reverse;
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the key/value pairs in this reversed dictionary.
		/// (The keys are the unique values in the original reversible dictionary, and the values are collections of
		/// keys in the original reversed dictionary that map to that value.)
		/// </summary>
		public IEnumerator<KeyValuePair<TValue, IReadOnlyCollection<TKey>>> GetEnumerator()
		{
			foreach (KeyValuePair<TValue, HashSet<TKey>> kvp in _reverse)
			{
				yield return new KeyValuePair<TValue, IReadOnlyCollection<TKey>>(kvp.Key, kvp.Value);
			}
		}

		/// <summary>
		/// Returns an enumerator that iterates through all of the key/value pairs in this reversed dictionary.
		/// (The keys are the unique values in the original reversible dictionary, and the values are collections of
		/// keys in the original reversed dictionary that map to that value.)
		/// </summary>
		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		/// <summary>
		/// Returns whether this reversed dictionary contains the specified key.
		/// (This is equivalent to checking whether the original reversible dictionary contains the specified value.)
		/// </summary>
		public bool ContainsKey(TValue key)
		{
			return _reverse.ContainsKey(key);
		}

		/// <summary>
		/// Attempts to output a value matching the specified key.
		/// (The key is a value in the original reversible dictionary, and the value is a collection of
		/// keys in the original reversed dictionary that map to that original value.)
		/// </summary>
		/// <param name="value">The value matching the specified key, or null if there was no value matching the specified key.</param>
		/// <returns>True if there was a value matching the specified key; otherwise false.</returns>
		public bool TryGetValue(TValue key, [MaybeNullWhen(false)] out IReadOnlyCollection<TKey> value)
		{
			if (_reverse.TryGetValue(key, out HashSet<TKey> set))
			{
				value = set;
				return true;
			}
			value = null;
			return false;
		}
	}

	private readonly Dictionary<TKey, TValue> _forward;

	private readonly Dictionary<TValue, HashSet<TKey>> _reverse;

	/// <summary>
	/// Gets the number of key/value pairs contained in this dictionary.
	/// </summary>
	public int Count => _forward.Count;

	/// <summary>
	/// Gets or sets the value associated with the specified key.
	/// </summary>
	public TValue this[TKey key]
	{
		get
		{
			return _forward[key];
		}
		set
		{
			if (_forward.TryGetValue(key, out var oldValue))
			{
				if (!ValueComparer.Equals(value, oldValue))
				{
					_forward[key] = value;
					HashSet<TKey> oldValueKeys = _reverse[oldValue];
					bool success = oldValueKeys.Remove(key);
					if (oldValueKeys.Count == 0)
					{
						success = _reverse.Remove(oldValue);
					}
					if (!_reverse.TryGetValue(value, out HashSet<TKey> newValueKeys))
					{
						_reverse.Add(value, newValueKeys = new HashSet<TKey>(KeyComparer));
					}
					success = newValueKeys.Add(key);
				}
			}
			else
			{
				Add(key, value);
			}
		}
	}

	/// <summary>
	/// Gets or sets the value associated with the specified key.
	/// </summary>
	object? IDictionary.this[object key]
	{
		get
		{
			return this[(TKey)key];
		}
		set
		{
			TKey key2 = (TKey)key;
			TValue val = (TValue)value;
			if (val == null)
			{
				throw new ArgumentNullException("value");
			}
			this[key2] = val;
		}
	}

	/// <summary>
	/// Gets a collection containing the keys in this dictionary.
	/// </summary>
	public Dictionary<TKey, TValue>.KeyCollection Keys => _forward.Keys;

	/// <summary>
	/// Gets a collection containing the keys in this dictionary.
	/// </summary>
	ICollection<TKey> IDictionary<TKey, TValue>.Keys => Keys;

	/// <summary>
	/// Gets a collection containing the keys in this dictionary.
	/// </summary>
	ICollection IDictionary.Keys => Keys;

	/// <summary>
	/// Gets a collection containing the keys in this dictionary.
	/// </summary>
	IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => Keys;

	/// <summary>
	/// Gets a collection containing the values in this dictionary.
	/// </summary>
	public Dictionary<TKey, TValue>.ValueCollection Values => _forward.Values;

	/// <summary>
	/// Gets a collection containing the values in this dictionary.
	/// </summary>
	ICollection IDictionary.Values => Values;

	/// <summary>
	/// Gets a collection containing the values in this dictionary.
	/// </summary>
	IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => Values;

	/// <summary>
	/// Gets a collection containing the values in this dictionary.
	/// </summary>
	ICollection<TValue> IDictionary<TKey, TValue>.Values => Values;

	/// <summary>
	/// Gets whether this dictionary is read-only.
	/// </summary>
	bool ICollection<KeyValuePair<TKey, TValue>>.IsReadOnly => false;

	/// <summary>
	/// Gets whether this dictionary is read-only.
	/// </summary>
	bool IDictionary.IsReadOnly => false;

	/// <summary>
	/// Gets an object that can be used to synchronize access to this dictionary.
	/// </summary>
	object ICollection.SyncRoot => ((ICollection)_forward).SyncRoot;

	/// <summary>
	/// Gets whether access to this dictionary is thread-safe.
	/// </summary>
	bool ICollection.IsSynchronized => false;

	/// <summary>
	/// Gets whether this dictionary has a fixed size.
	/// </summary>
	bool IDictionary.IsFixedSize => false;

	/// <summary>
	/// Gets the equality comparer used to compare keys.
	/// </summary>
	public IEqualityComparer<TKey> KeyComparer => _forward.Comparer;

	/// <summary>
	/// Gets the equality comparer used to compare values.
	/// </summary>
	public IEqualityComparer<TValue> ValueComparer => _reverse.Comparer;

	/// <summary>
	/// Gets a read-only reversed view of this dictionary, mapping each value to a collection of keys.
	/// </summary>
	public ReversedDictionary Reversed
	{
		get
		{
			if (field == null)
			{
				field = new ReversedDictionary(this);
			}
			return field;
		}
	}

	/// <summary>
	/// Creates a new empty ReversibleDictionary.
	/// </summary>
	public ReversibleDictionary()
	{
		_forward = new Dictionary<TKey, TValue>();
		_reverse = new Dictionary<TValue, HashSet<TKey>>();
	}

	/// <summary>
	/// Creates a new ReversibleDictionary initialized with the contents of the specified other dictionary.
	/// </summary>
	public ReversibleDictionary(IEnumerable<KeyValuePair<TKey, TValue>> dictionary)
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
	/// Creates a new empty ReversibleDictionary that uses the specified key and value comparers.
	/// </summary>
	public ReversibleDictionary(IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
	{
		_forward = new Dictionary<TKey, TValue>(keyComparer);
		_reverse = new Dictionary<TValue, HashSet<TKey>>(valueComparer);
	}

	/// <summary>
	/// Creates a new ReversibleDictionary initialized with the contents of the specifed other dictionary and using the specified key and value comparers.
	/// </summary>
	public ReversibleDictionary(IEnumerable<KeyValuePair<TKey, TValue>> dictionary, IEqualityComparer<TKey> keyComparer, IEqualityComparer<TValue> valueComparer)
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
		_forward.Add(key, value);
		if (!_reverse.TryGetValue(value, out HashSet<TKey> keys))
		{
			_reverse.Add(value, keys = new HashSet<TKey>(KeyComparer));
		}
		bool success = keys.Add(key);
	}

	/// <summary>
	/// Adds the specified key and value to this dictionary.
	/// </summary>
	void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item)
	{
		Add(item.Key, item.Value);
	}

	/// <summary>
	/// Adds the specified key and value to this dictionary.
	/// </summary>
	void IDictionary.Add(object key, object? value)
	{
		if (value == null)
		{
			throw new ArgumentNullException("value");
		}
		Add((TKey)key, (TValue)value);
	}

	/// <summary>
	/// Removes the value with the specified key from this dictionary.
	/// </summary>
	public bool Remove(TKey key)
	{
		if (_forward.TryGetValue(key, out var value))
		{
			bool success = _forward.Remove(key);
			HashSet<TKey> keys = _reverse[value];
			success = keys.Remove(key);
			if (keys.Count == 0)
			{
				success = _reverse.Remove(value);
			}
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
			foreach (TKey key in keys)
			{
				_forward.Remove(key);
			}
			bool success = _reverse.Remove(value);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the value with the specified key from this dictionary.
	/// </summary>
	bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
	{
		if (_forward.TryGetValue(item.Key, out var value))
		{
			if (!_reverse.Comparer.Equals(value, item.Value))
			{
				throw new InvalidOperationException("The specified value did not match the value associated with the specified key.");
			}
			bool success = _forward.Remove(item.Key);
			HashSet<TKey> keys = _reverse[value];
			success = keys.Remove(item.Key);
			if (keys.Count == 0)
			{
				success = _reverse.Remove(value);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the value with the specified key from this dictionary.
	/// </summary>
	void IDictionary.Remove(object key)
	{
		Remove((TKey)key);
	}

	/// <summary>
	/// Removes all keys and values from this dictionary.
	/// </summary>
	public void Clear()
	{
		_forward.Clear();
		_reverse.Clear();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the key/value pairs in this dictionary.
	/// </summary>
	public Dictionary<TKey, TValue>.Enumerator GetEnumerator()
	{
		return _forward.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the key/value pairs in this dictionary.
	/// </summary>
	IEnumerator<KeyValuePair<TKey, TValue>> IEnumerable<KeyValuePair<TKey, TValue>>.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the key/value pairs in this dictionary.
	/// </summary>
	IDictionaryEnumerator IDictionary.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through the key/value pairs in this dictionary.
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
	bool ICollection<KeyValuePair<TKey, TValue>>.Contains(KeyValuePair<TKey, TValue> item)
	{
		if (_forward.TryGetValue(item.Key, out var value))
		{
			return _reverse.Comparer.Equals(value, item.Value);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this dictionary contains the specified key.
	/// </summary>
	bool IDictionary.Contains(object key)
	{
		return ContainsKey((TKey)key);
	}

	/// <summary>
	/// Returns a collection of the keys that map to the specified value.
	/// </summary>
	public IReadOnlyCollection<TKey> GetKeys(TValue value)
	{
		return _reverse[value];
	}

	/// <summary>
	/// Attempts to output the value associated with the specified key.
	/// </summary>
	/// <param name="value">The value associated with the specified key, or the default value for its type if there is no value associated with that key.</param>
	/// <returns>True if there was a value associated with the specified key; otherwise false.</returns>
	public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
	{
		return _forward.TryGetValue(key, out value);
	}

	/// <summary>
	/// Attempts to output the keys associated with the specified value.
	/// </summary>
	/// <param name="keys">The keys associated with the specified value, or null if there are no keys associated with that value.</param>
	/// <returns>True if there were any keys associated with the specified value; otherwise false.</returns>
	public bool TryGetKeys(TValue value, [MaybeNullWhen(false)] out IReadOnlyCollection<TKey> keys)
	{
		if (_reverse.TryGetValue(value, out HashSet<TKey> keysSet))
		{
			keys = keysSet;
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
		((ICollection<KeyValuePair<TKey, TValue>>)_forward).CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Copies the key/value pairs in this dictionary to the specified array, starting at the specified index.
	/// </summary>
	void ICollection.CopyTo(Array array, int index)
	{
		((ICollection)_forward).CopyTo(array, index);
	}
}
