using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace Halfling.Collections;

/// <summary>
/// The base implementation for various collections classes that use hash tables
/// as part of their implementation. This class should not (and can not) be
/// used directly by end users; it's only for internal use by the collections package. The Hash
/// does not handle duplicate values.
/// </summary>
/// <remarks>
/// The Hash manages items of type T, and uses a IComparer&lt;ItemTYpe&gt; that
/// hashes compares items to hash items into the table.
///             </remarks>
[Serializable]
internal class Hash<T> : IEnumerable<T>, IEnumerable, ISerializable, IDeserializationCallback
{
	/// <summary>
	/// The structure that has each slot in the hash table. Each slot has three parts:
	/// 1. The collision bit. Indicates whether some item visited this slot but had to
	/// keep looking because the slot was full.
	/// 2. 31-bit full hash value of the item. If zero, the slot is empty.
	/// 3. The item itself.
	/// </summary>
	private struct Slot
	{
		private uint _hashCollision;

		public T _item;

		/// <summary>
		/// The full hash value associated with the value in this slot, or zero
		/// if the slot is empty.
		/// </summary>
		public int HashValue
		{
			readonly get
			{
				return (int)(_hashCollision & 0x7FFFFFFF);
			}
			set
			{
				_hashCollision = (uint)value | (_hashCollision & 0x80000000u);
			}
		}

		/// <summary>
		/// Is this slot empty?
		/// </summary>
		public readonly bool Empty => HashValue == 0;

		/// <summary>
		/// The "Collision" bit indicates that some value hit this slot and
		/// collided, so had to try another slot.
		/// </summary>
		public bool Collision
		{
			readonly get
			{
				return (_hashCollision & 0x80000000u) != 0;
			}
			set
			{
				if (value)
				{
					_hashCollision |= 2147483648u;
				}
				else
				{
					_hashCollision &= 2147483647u;
				}
			}
		}

		/// <summary>
		/// Clear this slot, leaving the collision bit alone.
		/// </summary>
		public void Clear()
		{
			HashValue = 0;
			_item = default;
		}
	}

	private IEqualityComparer<T> _equalityComparer;

	private int _count;

	private int _usedSlots;

	private int _totalSlots;

	private float _loadFactor;

	private int _thresholdGrow;

	private int _thresholdShrink;

	private int _hashMask;

	private int _secondaryShift;

	private Slot[] _table;

	private int _changeStamp;

	private const int MINSIZE = 16;

	private SerializationInfo _serializationInfo;

	/// <summary>
	/// Get the number of items in the hash table.
	/// </summary>
	/// <value>The number of items stored in the hash table.</value>
	public int ElementCount => _count;

	/// <summary>
	/// Get the number of slots in the hash table. Exposed internally
	/// for testing purposes.
	/// </summary>
	/// <value>The number of slots in the hash table.</value>
	internal int SlotCount => _totalSlots;

	/// <summary>
	/// Get or change the load factor. Changing the load factor may cause
	/// the size of the table to grow or shrink accordingly.
	/// </summary>
	/// <value></value>
	public float LoadFactor
	{
		get
		{
			return _loadFactor;
		}
		set
		{
			if ((double)value < 0.25 || (double)value > 0.95)
			{
				throw new ArgumentOutOfRangeException("value", value, Strings.InvalidLoadFactor);
			}
			StopEnumerations();
			bool maybeExpand = value < _loadFactor;
			_loadFactor = value;
			_thresholdGrow = (int)((float)_totalSlots * _loadFactor);
			_thresholdShrink = _thresholdGrow / 3;
			if (_thresholdShrink <= 16)
			{
				_thresholdShrink = 1;
			}
			if (maybeExpand)
			{
				EnsureEnoughSlots(0);
			}
			else
			{
				ShrinkIfNeeded();
			}
		}
	}

	/// <summary>
	/// Constructor. Create a new hash table.
	/// </summary>
	/// <param name="equalityComparer">The comparer to use to compare items. </param>
	public Hash(IEqualityComparer<T> equalityComparer)
	{
		_equalityComparer = equalityComparer;
		_loadFactor = 0.7f;
	}

	/// <summary>
	/// Gets the current enumeration stamp. Call CheckEnumerationStamp later
	/// with this value to throw an exception if the hash table is changed.
	/// </summary>
	/// <returns>The current enumeration stamp.</returns>
	internal int GetEnumerationStamp()
	{
		return _changeStamp;
	}

	/// <summary>
	/// Must be called whenever there is a structural change in the tree. Causes
	/// changeStamp to be changed, which causes any in-progress enumerations
	/// to throw exceptions.
	/// </summary>
	internal void StopEnumerations()
	{
		_changeStamp++;
	}

	/// <summary>
	/// Checks the given stamp against the current change stamp. If different, the
	/// collection has changed during enumeration and an InvalidOperationException
	/// must be thrown
	/// </summary>
	/// <param name="startStamp">changeStamp at the start of the enumeration.</param>
	internal void CheckEnumerationStamp(int startStamp)
	{
		if (startStamp != _changeStamp)
		{
			throw new InvalidOperationException(Strings.ChangeDuringEnumeration);
		}
	}

	/// <summary>
	/// Gets the full hash code for an item.
	/// </summary>
	/// <param name="item">Item to get hash code for.</param>
	/// <returns>The full hash code. It is never zero.</returns>
	private int GetFullHash(T item)
	{
		uint hash = (uint)Util.GetHashCode(item, _equalityComparer);
		hash += ~(hash << 15);
		hash ^= hash >> 10;
		hash += hash << 3;
		hash ^= hash >> 6;
		hash += ~(hash << 11);
		hash ^= hash >> 16;
		hash &= 0x7FFFFFFF;
		if (hash == 0)
		{
			hash = 2147483647u;
		}
		return (int)hash;
	}

	/// <summary>
	/// Get the initial bucket number and skip amount from the full hash value.
	/// </summary>
	/// <param name="hash">The full hash value.</param>
	/// <param name="initialBucket">Returns the initial bucket. Always in the range 0..(totalSlots - 1).</param>
	/// <param name="skip">Returns the skip values. Always odd in the range 0..(totalSlots - 1).</param>
	private void GetHashValuesFromFullHash(int hash, out int initialBucket, out int skip)
	{
		initialBucket = hash & _hashMask;
		skip = ((hash >> _secondaryShift) & _hashMask) | 1;
	}

	/// <summary>
	/// Gets the full hash value, initial bucket number, and skip amount for an item.
	/// </summary>
	/// <param name="item">Item to get hash value of.</param>
	/// <param name="initialBucket">Returns the initial bucket. Always in the range 0..(totalSlots - 1).</param>
	/// <param name="skip">Returns the skip values. Always odd in the range 0..(totalSlots - 1).</param>
	/// <returns>The full hash value. This is never zero.</returns>
	private int GetHashValues(T item, out int initialBucket, out int skip)
	{
		int hash = GetFullHash(item);
		GetHashValuesFromFullHash(hash, out initialBucket, out skip);
		return hash;
	}

	/// <summary>
	/// Make sure there are enough slots in the hash table that <paramref name="additionalItems" />
	/// items can be inserted into the table.
	/// </summary>
	/// <param name="additionalItems">Number of additional items we are inserting.</param>
	private void EnsureEnoughSlots(int additionalItems)
	{
		StopEnumerations();
		if (_usedSlots + additionalItems <= _thresholdGrow)
		{
			return;
		}
		int newSize = Math.Max(_totalSlots, 16);
		while ((int)((float)newSize * _loadFactor) < _usedSlots + additionalItems)
		{
			newSize *= 2;
			if (newSize <= 0)
			{
				throw new InvalidOperationException(Strings.CollectionTooLarge);
			}
		}
		ResizeTable(newSize);
	}

	/// <summary>
	/// Check if the number of items in the table is small enough that
	/// we should shrink the table again.
	/// </summary>
	private void ShrinkIfNeeded()
	{
		if (_count >= _thresholdShrink)
		{
			return;
		}
		int newSize;
		if (_count > 0)
		{
			newSize = 16;
			while ((int)((float)newSize * _loadFactor) < _count)
			{
				newSize *= 2;
			}
		}
		else
		{
			newSize = 0;
		}
		ResizeTable(newSize);
	}

	/// <summary>
	/// Given the size of a hash table, compute the "secondary shift" value -- the shift
	/// that is used to determine the skip amount for collision resolution.
	/// </summary>
	/// <param name="newSize">The new size of the table.</param>
	/// <returns>The secondary skip amount.</returns>
	private static int GetSecondaryShift(int newSize)
	{
		int x = newSize - 2;
		int secondaryShift = 0;
		while ((x & 0x40000000) == 0)
		{
			x <<= 1;
			secondaryShift++;
		}
		return secondaryShift;
	}

	/// <summary>
	/// Resize the hash table to the given new size, moving all items into the
	/// new hash table.
	/// </summary>
	/// <param name="newSize">The new size of the hash table. Must be a power
	/// of two.</param>
	private void ResizeTable(int newSize)
	{
		Slot[] oldTable = _table;
		_totalSlots = newSize;
		_thresholdGrow = (int)((float)_totalSlots * _loadFactor);
		_thresholdShrink = _thresholdGrow / 3;
		if (_thresholdShrink <= 16)
		{
			_thresholdShrink = 1;
		}
		_hashMask = newSize - 1;
		_secondaryShift = GetSecondaryShift(newSize);
		_table = ((_totalSlots > 0) ? new Slot[_totalSlots] : null);
		if (oldTable != null && _table != null)
		{
			Slot[] array = oldTable;
			for (int i = 0; i < array.Length; i++)
			{
				Slot oldSlot = array[i];
				int hash = oldSlot.HashValue;
				GetHashValuesFromFullHash(hash, out var bucket, out var skip);
				while (!_table[bucket].Empty)
				{
					_table[bucket].Collision = true;
					bucket = (bucket + skip) & _hashMask;
				}
				_table[bucket].HashValue = hash;
				_table[bucket]._item = oldSlot._item;
			}
		}
		_usedSlots = _count;
	}

	/// <summary>
	/// Insert a new item into the hash table. If a duplicate item exists, can replace or
	/// do nothing.
	/// </summary>
	/// <param name="item">The item to insert.</param>
	/// <param name="replaceOnDuplicate">If true, duplicate items are replaced. If false, nothing
	/// is done if a duplicate already exists.</param>
	/// <param name="previous">If a duplicate was found, returns it (whether replaced or not).</param>
	/// <returns>True if no duplicate existed, false if a duplicate was found.</returns>
	public bool Insert(T item, bool replaceOnDuplicate, out T previous)
	{
		int emptyBucket = -1;
		bool duplicateMightExist = true;
		EnsureEnoughSlots(1);
		int hash = GetHashValues(item, out var bucket, out var skip);
		while (true)
		{
			if (_table[bucket].Empty)
			{
				if (emptyBucket == -1)
				{
					emptyBucket = bucket;
				}
				if (!duplicateMightExist || !_table[bucket].Collision)
				{
					break;
				}
			}
			else
			{
				if (_table[bucket].HashValue == hash && _equalityComparer.Equals(_table[bucket]._item, item))
				{
					previous = _table[bucket]._item;
					if (replaceOnDuplicate)
					{
						_table[bucket]._item = item;
					}
					return false;
				}
				if (!_table[bucket].Collision)
				{
					if (emptyBucket >= 0)
					{
						break;
					}
					_table[bucket].Collision = true;
					duplicateMightExist = false;
				}
			}
			bucket = (bucket + skip) & _hashMask;
		}
		_table[emptyBucket].HashValue = hash;
		_table[emptyBucket]._item = item;
		_count++;
		if (!_table[emptyBucket].Collision)
		{
			_usedSlots++;
		}
		previous = default;
		return true;
	}

	/// <summary>
	/// Deletes an item from the hash table.
	/// </summary>
	/// <param name="item">Item to search for and delete.</param>
	/// <param name="itemDeleted">If true returned, the actual item stored in the hash table (must be
	/// equal to <paramref name="item" />, but may not be identical.</param>
	/// <returns>True if item was found and deleted, false if item wasn't found.</returns>
	public bool Delete(T item, out T itemDeleted)
	{
		StopEnumerations();
		if (_count == 0)
		{
			itemDeleted = default;
			return false;
		}
		int hash = GetHashValues(item, out var bucket, out var skip);
		while (true)
		{
			if (_table[bucket].HashValue == hash && _equalityComparer.Equals(_table[bucket]._item, item))
			{
				itemDeleted = _table[bucket]._item;
				_table[bucket].Clear();
				_count--;
				if (!_table[bucket].Collision)
				{
					_usedSlots--;
				}
				ShrinkIfNeeded();
				return true;
			}
			if (!_table[bucket].Collision)
			{
				break;
			}
			bucket = (bucket + skip) & _hashMask;
		}
		itemDeleted = default;
		return false;
	}

	/// <summary>
	/// Find an item in the hash table. If found, optionally replace it with the
	/// finding item.
	/// </summary>
	/// <param name="find">Item to find.</param>
	/// <param name="replace">If true, replaces the equal item in the hash table
	/// with <paramref name="item" />.</param>
	/// <param name="item">Returns the equal item found in the table, if true was returned.</param>
	/// <returns>True if the item was found, false otherwise.</returns>
	public bool Find(T find, bool replace, out T item)
	{
		if (_count == 0)
		{
			item = default;
			return false;
		}
		int hash = GetHashValues(find, out var bucket, out var skip);
		while (true)
		{
			if (_table[bucket].HashValue == hash && _equalityComparer.Equals(_table[bucket]._item, find))
			{
				item = _table[bucket]._item;
				if (replace)
				{
					_table[bucket]._item = find;
				}
				return true;
			}
			if (!_table[bucket].Collision)
			{
				break;
			}
			bucket = (bucket + skip) & _hashMask;
		}
		item = default;
		return false;
	}

	/// <summary>
	/// Enumerate all of the items in the hash table. The items
	/// are enumerated in a haphazard, unpredictable order.
	/// </summary>
	/// <returns>An IEnumerator&lt;T&gt; that enumerates the items
	/// in the hash table.</returns>
	public IEnumerator<T> GetEnumerator()
	{
		if (_count <= 0)
		{
			yield break;
		}
		int startStamp = _changeStamp;
		Slot[] table = _table;
		for (int i = 0; i < table.Length; i++)
		{
			Slot slot = table[i];
			if (!slot.Empty)
			{
				yield return slot._item;
				CheckEnumerationStamp(startStamp);
			}
		}
	}

	/// <summary>
	/// Enumerate all of the items in the hash table. The items
	/// are enumerated in a haphazard, unpredictable order.
	/// </summary>
	/// <returns>An IEnumerator that enumerates the items
	/// in the hash table.</returns>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Creates a clone of this hash table.
	/// </summary>
	/// <param name="cloneItem">If non-null, this function is applied to each item when cloning. It must be the
	/// case that this function does not modify the hash code or equality function.</param>
	/// <returns>A shallow clone that contains the same items.</returns>
	public Hash<T> Clone(Converter<T, T> cloneItem)
	{
		Hash<T> clone = new Hash<T>(_equalityComparer)
		{
			_count = _count,
			_usedSlots = _usedSlots,
			_totalSlots = _totalSlots,
			_loadFactor = _loadFactor,
			_thresholdGrow = _thresholdGrow,
			_thresholdShrink = _thresholdShrink,
			_hashMask = _hashMask,
			_secondaryShift = _secondaryShift
		};
		if (_table != null)
		{
			clone._table = (Slot[])_table.Clone();
			if (cloneItem != null)
			{
				for (int i = 0; i < _table.Length; i++)
				{
					if (!_table[i].Empty)
					{
						_table[i]._item = cloneItem(_table[i]._item);
					}
				}
			}
		}
		return clone;
	}

	/// <summary>
	/// Serialize the hash table. Called from the serialization infrastructure.
	/// </summary>
	void ISerializable.GetObjectData(SerializationInfo info, StreamingContext context)
	{
		if (info == null)
		{
			throw new ArgumentNullException("info");
		}
		info.AddValue("equalityComparer", _equalityComparer, typeof(IEqualityComparer<T>));
		info.AddValue("loadFactor", _loadFactor, typeof(float));
		T[] items = new T[_count];
		int i = 0;
		Slot[] table = _table;
		for (int j = 0; j < table.Length; j++)
		{
			Slot slot = table[j];
			if (!slot.Empty)
			{
				items[i++] = slot._item;
			}
		}
		info.AddValue("items", items, typeof(T[]));
	}

	/// <summary>
	/// Called on deserialization. We cannot deserialize now, because hash codes
	/// might not be correct now. We do real deserialization in the OnDeserialization call.
	/// </summary>
	protected Hash(SerializationInfo serInfo, StreamingContext context)
	{
		_serializationInfo = serInfo;
	}

	/// <summary>
	/// Deserialize the hash table. Called from the serialization infrastructure when
	/// the object graph has finished deserializing.
	/// </summary>
	void IDeserializationCallback.OnDeserialization(object sender)
	{
		if (_serializationInfo != null)
		{
			_loadFactor = _serializationInfo.GetSingle("loadFactor");
			_equalityComparer = (IEqualityComparer<T>)_serializationInfo.GetValue("equalityComparer", typeof(IEqualityComparer<T>));
			T[] items = (T[])_serializationInfo.GetValue("items", typeof(T[]));
			EnsureEnoughSlots(items.Length);
			T[] array = items;
			foreach (T item in array)
			{
				Insert(item, replaceOnDuplicate: true, out var _);
			}
			_serializationInfo = null;
		}
	}
}
