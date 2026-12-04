using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Pooling;

namespace Halfling.Collections;

/// <summary>
/// Contains a collection of values sorted into buckets identified by integers.
/// </summary>
public class BucketList<T> : MultiDictionaryBase<int, T>
{
	private readonly List<int> _sortedBucketKeys = new List<int>();

	private readonly Dictionary<int, TempList<T>> _bucketsByKey = new Dictionary<int, TempList<T>>();

	private int _count;

	/// <summary>
	/// Gets the number of values in the BucketList.
	/// </summary>
	public override int Count => _count;

	/// <summary>
	/// Clears the dictionary. This method must be overridden in the derived class.
	/// </summary>
	public override void Clear()
	{
		foreach (TempList<T> bucket in _bucketsByKey.Values)
		{
			bucket.Dispose();
		}
		_sortedBucketKeys.Clear();
		_bucketsByKey.Clear();
		_count = 0;
	}

	/// <summary>
	/// Adds a new bucket-value pair to the BucketList.
	/// </summary>
	/// <param name="bucket">Bucket to to which value will be assigned..</param>
	/// <param name="value">Value to be added to the bucket.</param>
	public override void Add(int bucket, T value)
	{
		if (!_bucketsByKey.TryGetValue(bucket, out TempList<T> b))
		{
			b = TempList<T>.Alloc();
			_bucketsByKey.Add(bucket, b);
			int insertIndex = ~_sortedBucketKeys.BinarySearch(bucket);
			_sortedBucketKeys.Insert(insertIndex, bucket);
		}
		b.Add(value);
		_count++;
	}

	/// <summary>
	/// Removes a bucket and all of the values in it.
	/// </summary>
	/// <returns>True if the bucket was found, false otherwise.</returns>
	public override bool Remove(int bucket)
	{
		if (_bucketsByKey.TryGetValue(bucket, out TempList<T> b))
		{
			_sortedBucketKeys.RemoveAt(_sortedBucketKeys.BinarySearch(bucket));
			_bucketsByKey.Remove(bucket);
			_count -= b.Count;
			b.Dispose();
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes a bucket-value pair from the BucketList.
	/// </summary>
	/// <param name="bucket">Bucket from which the value will be removed..</param>
	/// <param name="value">Associated value to remove.</param>
	/// <returns>True if the bucket-value pair was found, false otherwise.</returns>
	public override bool Remove(int bucket, T value)
	{
		if (_bucketsByKey.TryGetValue(bucket, out TempList<T> b) && b.Remove(value))
		{
			_count--;
			if (b.Count == 0)
			{
				_sortedBucketKeys.RemoveAt(_sortedBucketKeys.BinarySearch(bucket));
				_bucketsByKey.Remove(bucket);
				b.Dispose();
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Determines if this BucketList contains a bucket-value pair equal to <paramref name="bucket" /> and <paramref name="value" />.
	/// </summary>
	/// <param name="bucket">The bucket to search for.</param>
	/// <param name="value">The value to search for.</param>
	/// <returns>True if the BucketList has associated <paramref name="value" /> with <paramref name="bucket" />.</returns>
	public override bool Contains(int bucket, T value)
	{
		if (_bucketsByKey.TryGetValue(bucket, out TempList<T> b))
		{
			return b.Contains(value);
		}
		return false;
	}

	/// <summary>
	/// Determines whether a given bucket with at least one value is found in the BucketList.
	/// </summary>
	/// <param name="bucket">Bucket to look for in the BucketList.</param>
	/// <returns>True if the bucket is present in the BucketList.</returns>
	public override bool ContainsKey(int bucket)
	{
		return _bucketsByKey.ContainsKey(bucket);
	}

	/// <summary>
	/// Returns the list used to store the items in the specified bucket.
	/// Throws an exception if that bucket is empty.
	/// Note that, once the returned list is emptied, it should no longer be used because it may be reused.
	/// </summary>
	public List<T> GetBucket(int bucket)
	{
		return _bucketsByKey[bucket];
	}

	/// <summary>
	/// Attempts to retrieve the list used to store items in the specified bucket.
	/// If there are no items in that bucket, returns false.
	/// </summary>
	public bool TryGetBucket(int bucket, [MaybeNullWhen(false)] out List<T> list)
	{
		if (_bucketsByKey.TryGetValue(bucket, out TempList<T> b))
		{
			list = b;
			return true;
		}
		list = null;
		return false;
	}

	/// <summary>
	/// Enumerate all the keys in the dictionary. This method must be overridden by a derived
	/// class.
	/// </summary>
	/// <returns>An IEnumerator&lt;TKey&gt; that enumerates all of the keys in the collection that
	/// have at least one value associated with them.</returns>
	protected override IEnumerator<int> EnumerateKeys()
	{
		int i = 0;
		while (i < _sortedBucketKeys.Count)
		{
			int bucketKey = _sortedBucketKeys[i];
			yield return bucketKey;
			if (i >= _sortedBucketKeys.Count || bucketKey != _sortedBucketKeys[i])
			{
				int index = _sortedBucketKeys.BinarySearch(bucketKey);
				i = ((index < 0) ? (~index) : (index + 1));
			}
			else
			{
				i++;
			}
		}
	}

	/// <summary>
	/// Enumerate all of the values associated with a given key. This method must be overridden
	/// by the derived class. If the key exists and has values associated with it, an enumerator for those
	/// values is returned throught <paramref name="values" />. If the key does not exist, false is returned.
	/// </summary>
	/// <param name="key">The key to get values for.</param>
	/// <param name="values">If true is returned, this parameter receives an enumerators that
	/// enumerates the values associated with that key.</param>
	/// <returns>True if the key exists and has values associated with it. False otherwise.</returns>
	protected override bool TryEnumerateValuesForKey(int key, [MaybeNullWhen(false)] out IEnumerator<T> values)
	{
		if (_bucketsByKey.TryGetValue(key, out TempList<T> b))
		{
			values = b.GetEnumerator();
			return true;
		}
		values = null;
		return false;
	}

	/// <summary>
	/// Gets a count of the number of values associated with a key. The
	/// default implementation is slow; it enumerators all of the values
	/// (using TryEnumerateValuesForKey) to count them. A derived class
	/// may be able to supply a more efficient implementation.
	/// </summary>
	/// <param name="key">The key to count values for.</param>
	/// <returns>The number of values associated with <paramref name="key" />.</returns>
	protected override int CountValues(int key)
	{
		if (_bucketsByKey.TryGetValue(key, out TempList<T> b))
		{
			return b.Count;
		}
		return 0;
	}

	/// <summary>
	/// Gets a total count of values in the collection. This default implementation
	/// is slow; it enumerates all of the keys in the dictionary and calls CountValues on each.
	/// A derived class may be able to supply a more efficient implementation.
	/// </summary>
	/// <returns>The total number of values associated with all keys in the dictionary.</returns>
	protected override int CountAllValues()
	{
		return _count;
	}
}
