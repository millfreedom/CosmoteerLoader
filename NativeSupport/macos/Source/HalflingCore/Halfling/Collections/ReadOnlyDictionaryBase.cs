using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Halfling.Collections;

/// <summary>
/// ReadOnlyDictionaryBase is a base class that can be used to more easily implement the
/// generic IDictionary&lt;T&gt; and non-generic IDictionary interfaces.
/// </summary>
/// <remarks>
/// <para>To use ReadOnlyDictionaryBase as a base class, the derived class must override
/// Count, TryGetValue, GetEnumerator. </para>
/// </remarks>
/// <typeparam name="TKey">The key type of the dictionary.</typeparam>
/// <typeparam name="TValue">The value type of the dictionary.</typeparam>
[Serializable]
[DebuggerDisplay("{DebuggerDisplayString()}")]
public abstract class ReadOnlyDictionaryBase<TKey, TValue> : ReadOnlyCollectionBase<KeyValuePair<TKey, TValue>>, IDictionary<TKey, TValue>, ICollection<KeyValuePair<TKey, TValue>>, IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable, IDictionary, ICollection
{
	/// <summary>
	/// A private class that implements ICollection&lt;TKey&gt; and ICollection for the
	/// Keys collection. The collection is read-only.
	/// </summary>
	[Serializable]
	private sealed class KeysCollection : ReadOnlyCollectionBase<TKey>
	{
		private readonly ReadOnlyDictionaryBase<TKey, TValue> _myDictionary;

		public override int Count => _myDictionary.Count;

		/// <summary>
		/// Constructor.
		/// </summary>
		/// <param name="myDictionary">The dictionary this is associated with.</param>
		public KeysCollection(ReadOnlyDictionaryBase<TKey, TValue> myDictionary)
		{
			_myDictionary = myDictionary;
		}

		public override IEnumerator<TKey> GetEnumerator()
		{
			foreach (KeyValuePair<TKey, TValue> item in _myDictionary)
			{
				yield return item.Key;
			}
		}

		public override bool Contains(TKey key)
		{
			return _myDictionary.ContainsKey(key);
		}
	}

	/// <summary>
	/// A private class that implements ICollection&lt;TKey&gt; and ICollection for the
	/// Values collection. The collection is read-only.
	/// </summary>
	[Serializable]
	private sealed class ValuesCollection : ReadOnlyCollectionBase<TValue>
	{
		private readonly ReadOnlyDictionaryBase<TKey, TValue> _myDictionary;

		public override int Count => _myDictionary.Count;

		public ValuesCollection(ReadOnlyDictionaryBase<TKey, TValue> myDictionary)
		{
			_myDictionary = myDictionary;
		}

		public override IEnumerator<TValue> GetEnumerator()
		{
			foreach (KeyValuePair<TKey, TValue> item in _myDictionary)
			{
				yield return item.Value;
			}
		}
	}

	/// <summary>
	/// A class that wraps a IDictionaryEnumerator around an IEnumerator that
	/// enumerates KeyValuePairs. This is useful in implementing IDictionary, because
	/// IEnumerator can be implemented with an iterator, but IDictionaryEnumerator cannot.
	/// </summary>
	[Serializable]
	private class DictionaryEnumeratorWrapper : IDictionaryEnumerator, IEnumerator
	{
		private readonly IEnumerator<KeyValuePair<TKey, TValue>> _enumerator;

		public DictionaryEntry Entry
		{
			get
			{
				KeyValuePair<TKey, TValue> pair = _enumerator.Current;
				DictionaryEntry entry = default;
				if (pair.Key != null)
				{
					entry.Key = pair.Key;
				}
				entry.Value = pair.Value;
				return entry;
			}
		}

		public object Key => _enumerator.Current.Key;

		public object Value => _enumerator.Current.Value;

		public object Current => Entry;

		/// <summary>
		/// Constructor.
		/// </summary>
		/// <param name="enumerator">The enumerator of KeyValuePairs that is being wrapped.</param>
		public DictionaryEnumeratorWrapper(IEnumerator<KeyValuePair<TKey, TValue>> enumerator)
		{
			_enumerator = enumerator;
		}

		public void Reset()
		{
			throw new NotSupportedException(Strings.ResetNotSupported);
		}

		public bool MoveNext()
		{
			return _enumerator.MoveNext();
		}
	}

	/// <summary>
	/// The indexer of the dictionary. The set accessor throws an NotSupportedException
	/// stating the dictionary is read-only.
	/// </summary>
	/// <remarks>The get accessor is implemented by calling TryGetValue.</remarks>
	/// <param name="key">Key to find in the dictionary.</param>
	/// <returns>The value associated with the key.</returns>
	/// <exception cref="T:System.NotSupportedException">Always thrown from the set accessor, indicating
	/// that the dictionary is read only.</exception>
	/// <exception cref="T:System.Collections.Generic.KeyNotFoundException">Thrown from the get accessor if the key
	/// was not found.</exception>
	public virtual TValue this[TKey key]
	{
		get
		{
			if (TryGetValue(key, out var value))
			{
				return value;
			}
			throw new KeyNotFoundException(Strings.KeyNotFound);
		}
		set
		{
			MethodModifiesCollection();
		}
	}

	/// <summary>
	/// Returns a collection of the keys in this dictionary. 
	/// </summary>
	/// <value>A read-only collection of the keys in this dictionary.</value>
	public virtual ICollection<TKey> Keys => new KeysCollection(this);

	/// <summary>
	/// Returns a collection of the values in this dictionary. The ordering of 
	/// values in this collection is the same as that in the Keys collection.
	/// </summary>
	/// <value>A read-only collection of the values in this dictionary.</value>
	public virtual ICollection<TValue> Values => new ValuesCollection(this);

	/// <summary>
	/// Returns whether this dictionary is fixed size. 
	/// </summary>
	/// <value>Always returns true.</value>
	bool IDictionary.IsFixedSize => true;

	/// <summary>
	/// Returns if this dictionary is read-only. 
	/// </summary>
	/// <value>Always returns true.</value>
	bool IDictionary.IsReadOnly => true;

	/// <summary>
	/// Returns a collection of all the keys in the dictionary. The values in this collection will
	/// be enumerated in the same order as the (overridden) GetEnumerator method.
	/// </summary>
	/// <value>The collection of keys.</value>
	ICollection IDictionary.Keys => new KeysCollection(this);

	/// <summary>
	/// Returns a collection of all the values in the dictionary. The values in this collection will
	/// be enumerated in the same order as the (overridden) GetEnumerator method.
	/// </summary>
	/// <value>The collection of values.</value>
	ICollection IDictionary.Values => new ValuesCollection(this);

	/// <summary>
	/// Gets the value associated with a given key. When getting a value, if this
	/// key is not found in the collection, then null is returned. If the key is not of the correct type 
	/// for this dictionary, null is returned.
	/// </summary>
	/// <value>The value associated with the key, or null if the key was not present.</value>
	/// <exception cref="T:System.NotSupportedException">Always thrown from the set accessor, indicating
	/// that the dictionary is read only.</exception>
	object IDictionary.this[object key]
	{
		get
		{
			if (key is TKey || key == null)
			{
				TKey theKey = (TKey)key;
				if (TryGetValue(theKey, out var theValue))
				{
					return theValue;
				}
				return null;
			}
			return null;
		}
		set
		{
			MethodModifiesCollection();
		}
	}

	/// <summary>
	/// Throws an NotSupportedException stating that this collection cannot be modified.
	/// </summary>
	private void MethodModifiesCollection()
	{
		throw new NotSupportedException(string.Format(Strings.CannotModifyCollection, Util.SimpleClassName(GetType())));
	}

	/// <summary>
	/// Adds a new key-value pair to the dictionary. Always throws an exception
	/// indicating that this method is not supported in a read-only dictionary.
	/// </summary>
	/// <param name="key">Key to add.</param>
	/// <param name="value">Value to associated with the key.</param>
	/// <exception cref="T:System.NotSupportedException">Always thrown.</exception>
	void IDictionary<TKey, TValue>.Add(TKey key, TValue value)
	{
		MethodModifiesCollection();
	}

	/// <summary>
	/// Removes a key from the dictionary. Always throws an exception
	/// indicating that this method is not supported in a read-only dictionary.
	/// </summary>
	/// <param name="key">Key to remove from the dictionary.</param>
	/// <returns>True if the key was found, false otherwise.</returns>
	/// <exception cref="T:System.NotSupportedException">Always thrown.</exception>
	public virtual bool Remove(TKey key)
	{
		MethodModifiesCollection();
		return false;
	}

	/// <summary>
	/// Determines whether a given key is found
	/// in the dictionary.
	/// </summary>
	/// <remarks>The default implementation simply calls TryGetValue and returns
	/// what it returns.</remarks>
	/// <param name="key">Key to look for in the dictionary.</param>
	/// <returns>True if the key is present in the dictionary.</returns>
	public virtual bool ContainsKey(TKey key)
	{
		TValue dummy;
		return TryGetValue(key, out dummy);
	}

	/// <summary>
	/// Determines if this dictionary contains a key equal to <paramref name="key" />. If so, the value
	/// associated with that key is returned through the value parameter. This method must be overridden 
	/// in the derived class.
	/// </summary>
	/// <param name="key">The key to search for.</param>
	/// <param name="value">Returns the value associated with key, if true was returned.</param>
	/// <returns>True if the dictionary contains key. False if the dictionary does not contain key.</returns>
	public abstract bool TryGetValue(TKey key, out TValue value);

	/// <summary>
	/// Shows the string representation of the dictionary. The string representation contains
	/// a list of the mappings in the dictionary.
	/// </summary>
	/// <returns>The string representation of the dictionary.</returns>
	public override string ToString()
	{
		bool firstItem = true;
		StringBuilder builder = new StringBuilder();
		builder.Append("{");
		using (IEnumerator<KeyValuePair<TKey, TValue>> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				KeyValuePair<TKey, TValue> pair = enumerator.Current;
				if (!firstItem)
				{
					builder.Append(", ");
				}
				if (pair.Key == null)
				{
					builder.Append("null");
				}
				else
				{
					builder.Append(pair.Key.ToString());
				}
				builder.Append("->");
				if (pair.Value == null)
				{
					builder.Append("null");
				}
				else
				{
					builder.Append(pair.Value.ToString());
				}
				firstItem = false;
			}
		}
		builder.Append("}");
		return builder.ToString();
	}

	/// <summary>
	/// Determines if a dictionary contains a given KeyValuePair. This implementation checks to see if the
	/// dictionary contains the given key, and if the value associated with the key is equal to (via object.Equals)
	/// the value.
	/// </summary>
	/// <param name="item">A KeyValuePair containing the Key and Value to check for.</param>
	/// <returns></returns>
	public override bool Contains(KeyValuePair<TKey, TValue> item)
	{
		if (ContainsKey(item.Key))
		{
			return object.Equals(this[item.Key], item.Value);
		}
		return false;
	}

	/// <summary>
	/// Adds a key-value pair to the collection. Always throws an exception
	/// indicating that this method is not supported in a read-only dictionary.
	/// </summary>
	/// <param name="key">Key to add to the dictionary.</param>
	/// <param name="value">Value to add to the dictionary.</param>
	/// <exception cref="T:System.NotSupportedException">Always thrown.</exception>
	void IDictionary.Add(object key, object value)
	{
		MethodModifiesCollection();
	}

	/// <summary>
	/// Clears this dictionary. Always throws an exception
	/// indicating that this method is not supported in a read-only dictionary.
	/// </summary>
	/// <exception cref="T:System.NotSupportedException">Always thrown.</exception>
	void IDictionary.Clear()
	{
		MethodModifiesCollection();
	}

	/// <summary>
	/// Determines if this dictionary contains a key equal to <paramref name="key" />. The dictionary
	/// is not changed. Calls the (overridden) ContainsKey method. If key is not of the correct
	/// TKey for the dictionary, false is returned.
	/// </summary>
	/// <param name="key">The key to search for.</param>
	/// <returns>True if the dictionary contains key. False if the dictionary does not contain key.</returns>
	bool IDictionary.Contains(object key)
	{
		if (key is TKey || key == null)
		{
			return ContainsKey((TKey)key);
		}
		return false;
	}

	/// <summary>
	/// Removes the key (and associated value) from the collection that is equal to the passed in key. Always throws an exception
	/// indicating that this method is not supported in a read-only dictionary.
	/// </summary>
	/// <param name="key">The key to remove.</param>
	/// <exception cref="T:System.NotSupportedException">Always thrown.</exception>
	void IDictionary.Remove(object key)
	{
		MethodModifiesCollection();
	}

	/// <summary>
	/// Returns an enumerator that enumerates all the entries in the dictionary. Each entry is 
	/// returned as a DictionaryEntry.
	/// The entries are enumerated in the same orders as the (overridden) GetEnumerator
	/// method.
	/// </summary>
	/// <returns>An enumerator for enumerating all the elements in the OrderedDictionary.</returns>		
	IDictionaryEnumerator IDictionary.GetEnumerator()
	{
		return new DictionaryEnumeratorWrapper(GetEnumerator());
	}

	/// <summary>
	/// Returns an enumerator that enumerates all the entries in the dictionary. Each entry is 
	/// returned as a DictionaryEntry.
	/// The entries are enumerated in the same orders as the (overridden) GetEnumerator
	/// method.
	/// </summary>
	/// <returns>An enumerator for enumerating all the elements in the OrderedDictionary.</returns>		
	IEnumerator IEnumerable.GetEnumerator()
	{
		return ((IDictionary)this).GetEnumerator();
	}

	/// <summary>
	/// Display the contents of the dictionary in the debugger. This is intentionally private, it is called
	/// only from the debugger due to the presence of the DebuggerDisplay attribute. It is similar
	/// format to ToString(), but is limited to 250-300 characters or so, so as not to overload the debugger.
	/// </summary>
	/// <returns>The string representation of the items in the collection, similar in format to ToString().</returns>
	internal new string DebuggerDisplayString()
	{
		bool firstItem = true;
		StringBuilder builder = new StringBuilder();
		builder.Append("{");
		using (IEnumerator<KeyValuePair<TKey, TValue>> enumerator = GetEnumerator())
		{
			while (enumerator.MoveNext())
			{
				KeyValuePair<TKey, TValue> pair = enumerator.Current;
				if (builder.Length >= 250)
				{
					builder.Append(", ...");
					break;
				}
				if (!firstItem)
				{
					builder.Append(", ");
				}
				if (pair.Key == null)
				{
					builder.Append("null");
				}
				else
				{
					builder.Append(pair.Key.ToString());
				}
				builder.Append("->");
				if (pair.Value == null)
				{
					builder.Append("null");
				}
				else
				{
					builder.Append(pair.Value.ToString());
				}
				firstItem = false;
			}
		}
		builder.Append("}");
		return builder.ToString();
	}
}
