using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.Collections;

/// <summary>
/// Represents a collection of objects whose values are retrieved in smallest-first order.
/// Implemented using a binary heap.
/// </summary>
public class MinQueue<T> : IEnumerable<T>, IEnumerable
{
	private readonly List<T> _list;

	private IComparer<T> p_comparer;

	/// <summary>
	/// Gets the number of objects contained in this MinQueue.
	/// </summary>
	public int Count => _list.Count;

	/// <summary>
	/// Gets or sets the total number of items the internal data structure can hold without resizing.
	/// </summary>
	public int Capacity => _list.Capacity;

	/// <summary>
	/// Gets or sets the IComparer used to compare values in this MinQueue.
	/// </summary>
	public IComparer<T> Comparer
	{
		get
		{
			return p_comparer;
		}
		[MemberNotNull("p_comparer")]
		set
		{
			p_comparer = value ?? throw new ArgumentNullException("value");
		}
	}

	/// <summary>
	/// Creates a new MinQueue that is empty and uses the default comparer to sort elements.
	/// </summary>
	public MinQueue()
	{
		Comparer = Comparer<T>.Default;
		_list = new List<T>();
	}

	/// <summary>
	/// Creates a new MinQueue that is empty, uses the default comparer to sort elements, and has
	/// the specified initial capacity.
	/// </summary>
	public MinQueue(int capacity)
	{
		Comparer = Comparer<T>.Default;
		_list = new List<T>(capacity);
	}

	/// <summary>
	/// Creates a new MinQueue that is initialized with the specified elements and uses the default comparer
	/// to sort elements.
	/// </summary>
	public MinQueue(IEnumerable<T> collection)
	{
		Comparer = Comparer<T>.Default;
		_list = new List<T>();
		EnqueueRange(collection);
	}

	/// <summary>
	/// Creates a new MinQueue that is empty and uses the specified comparer to sort elements.
	/// </summary>
	public MinQueue(IComparer<T> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		Comparer = comparer;
		_list = new List<T>();
	}

	/// <summary>
	/// Creates a new MinQueue that is empty, uses the specified comparer to sort elements, and has
	/// the specified initial capacity.
	/// </summary>
	public MinQueue(int capacity, IComparer<T> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		Comparer = comparer;
		_list = new List<T>(capacity);
	}

	/// <summary>
	/// Creates a new MinQueue that is initialized with the specified elements and uses the specified comparer
	/// to sort elements.
	/// </summary>
	public MinQueue(IEnumerable<T> collection, IComparer<T> comparer)
	{
		if (comparer == null)
		{
			throw new ArgumentNullException("comparer");
		}
		Comparer = comparer;
		_list = new List<T>();
		EnqueueRange(collection);
	}

	/// <summary>
	/// Adds the specified object into this MinQueue.
	/// </summary>
	public void Enqueue(T item)
	{
		_list.Add(item);
		int i = _list.Count - 1;
		while (i > 0)
		{
			int parentIndex = (i - 1) / 2;
			T parent = _list[parentIndex];
			if (Comparer.Compare(item, parent) < 0)
			{
				_list[i] = parent;
				_list[parentIndex] = item;
				i = parentIndex;
				continue;
			}
			break;
		}
	}

	/// <summary>
	/// Adds all of the specified objects to this MinQueue.
	/// </summary>
	public void EnqueueRange(IEnumerable<T> collection)
	{
		if (collection == null)
		{
			throw new ArgumentNullException("collection");
		}
		foreach (T item in collection)
		{
			Enqueue(item);
		}
	}

	/// <summary>
	/// Removes and returns the smallest object in this MinQueue.
	/// </summary>
	public T Dequeue()
	{
		if (Count == 0)
		{
			throw new InvalidOperationException("The specified MinQueue is empty.");
		}
		T ret = _list[0];
		RemoveAtIndex(0);
		return ret;
	}

	/// <summary>
	/// Attempts to dequeue the smallest object from this MinQueue.
	/// </summary>
	/// <param name="item">The dequeued object, if there were any to dequeue.</param>
	/// <returns>Whether there were any objects to dequeue.</returns>
	public bool TryDequeue([MaybeNullWhen(false)] out T item)
	{
		if (Count > 0)
		{
			item = _list[0];
			RemoveAtIndex(0);
			return true;
		}
		item = default;
		return false;
	}

	/// <summary>
	/// Returns the smallest object in this MinQueue without removing it.
	/// </summary>
	public T Peek()
	{
		if (Count == 0)
		{
			throw new InvalidOperationException("The specified MinQueue is empty.");
		}
		return _list[0];
	}

	/// <summary>
	/// Attempts to output the smallest object in this MinQueue without removing it.
	/// </summary>
	/// <param name="item">The smallest object, if there were any objects in the queue.</param>
	/// <returns>Whether there were any objects in the queue.</returns>
	public bool TryPeek([MaybeNullWhen(false)] out T item)
	{
		if (Count > 0)
		{
			item = _list[0];
			return true;
		}
		item = default;
		return false;
	}

	/// <summary>
	/// Removes one occurrence of the specified item from this MinQueue.
	/// </summary>
	/// <returns>Whether a matching item was found.</returns>
	public bool Remove(T item)
	{
		int i = _list.IndexOf(item);
		if (i >= 0)
		{
			RemoveAtIndex(i);
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes one occurrence of an item that matches the specified predicate.
	/// </summary>
	/// <returns>Whether a matching item was found.</returns>
	public bool RemoveWhere(Predicate<T> match)
	{
		if (match == null)
		{
			throw new ArgumentNullException("match");
		}
		for (int i = 0; i < _list.Count; i++)
		{
			if (match(_list[i]))
			{
				RemoveAtIndex(i);
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Removes all items from this MinQueue that match the specified predicate.
	/// </summary>
	/// <returns>The number of items removed.</returns>
	public int RemoveAll(Predicate<T> match)
	{
		if (match == null)
		{
			throw new ArgumentNullException("match");
		}
		int i = 0;
		int removed = 0;
		while (i < _list.Count)
		{
			if (match(_list[i]))
			{
				RemoveAtIndex(i);
				removed++;
			}
			else
			{
				i++;
			}
		}
		return removed;
	}

	/// <summary>
	/// Removes all items from this MinQueue.
	/// </summary>
	public void Clear()
	{
		_list.Clear();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the items in this MinQueue.
	/// The order of the items is mostly undefined, though the smallest item is guaranteed to be enumerated first.
	/// </summary>
	public List<T>.Enumerator GetEnumerator()
	{
		return _list.GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the items in this MinQueue.
	/// The order of the items is mostly undefined, though the smallest item is guaranteed to be enumerated first.
	/// </summary>
	IEnumerator<T> IEnumerable<T>.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns an enumerator that iterates through all of the items in this MinQueue.
	/// The order of the items is mostly undefined, though the smallest item is guaranteed to be enumerated first.
	/// </summary>
	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}

	/// <summary>
	/// Returns whether the specified item is in this MinQueue.
	/// </summary>
	public bool Contains(T item)
	{
		return _list.Contains(item);
	}

	/// <summary>
	/// Returns whether any items in this MinQueue match the specified predicate.
	/// </summary>
	public bool Exists(Predicate<T> match)
	{
		return _list.Exists(match);
	}

	/// <summary>
	/// Returns one item that matches the specified predicate, or default(T) if none can be found.
	/// If the smallest item matches the predicate then it is guaranteed to be the item returned.
	/// </summary>
	public T? Find(Predicate<T> match)
	{
		return _list.Find(match);
	}

	/// <summary>
	/// Returns a list containing all of the items matching the specified predicate.
	/// If the smallest item matches the predicate then it is guaranteed to be the first item in the list.
	/// </summary>
	public List<T> FindAll(Predicate<T> match)
	{
		return _list.FindAll(match);
	}

	/// <summary>
	/// Performs the specified action on each item in this MinQueue.
	/// The action will be applied the smallest item first.
	/// </summary>
	public void ForEach(Action<T> action)
	{
		_list.ForEach(action);
	}

	/// <summary>
	/// Returns whether every item in this MinQueue matches the specified predicate.
	/// </summary>
	public bool TrueForAll(Predicate<T> match)
	{
		return _list.TrueForAll(match);
	}

	/// <summary>
	/// Copies the contents of this MinQueue to the specified array, starting at the beginning of the target array.
	/// The order of the items is mostly undefined, though the smallest item is  guaranteed to be copied first.
	/// </summary>
	public void CopyTo(T[] array)
	{
		_list.CopyTo(array);
	}

	/// <summary>
	/// Copies the contents of this MinQueue to the specified array, starting at the specified array index.
	/// The order of the items is mostly undefined, though the smallest item is  guaranteed to be copied first.
	/// </summary>
	public void CopyTo(T[] array, int arrayIndex)
	{
		_list.CopyTo(array, arrayIndex);
	}

	/// <summary>
	/// Copies the items in this MinQueue to a new array. The smallest item is guaranteed to be the first item in the array.
	/// </summary>
	/// <returns>The new array.</returns>
	public T[] ToArray()
	{
		return _list.ToArray();
	}

	/// <summary>
	/// Sets the capacity to the actual number of items in this MinQueue.
	/// </summary>
	public void TrimExcess()
	{
		_list.TrimExcess();
	}

	/// <summary>
	/// Returns the string representation of this MinQueue.
	/// </summary>
	public override string ToString()
	{
		return Algorithms.ToString(this);
	}

	/// <summary>
	/// Removes the item at the specified index.
	/// </summary>
	private void RemoveAtIndex(int i)
	{
		List<T> list = _list;
		int index = i;
		List<T> list2 = _list;
		T listSubI = (list[index] = list2[list2.Count - 1]);
		_list.RemoveAt(_list.Count - 1);
		while (true)
		{
			int oldIndex = i;
			int childIndex1 = 2 * (i + 1) - 1;
			int childIndex2 = 2 * (i + 1);
			if (childIndex2 < _list.Count)
			{
				if (Comparer.Compare(listSubI, _list[childIndex1]) > 0)
				{
					listSubI = _list[i = childIndex1];
				}
				if (Comparer.Compare(listSubI, _list[childIndex2]) > 0)
				{
					listSubI = _list[i = childIndex2];
				}
			}
			else if (childIndex1 < _list.Count && Comparer.Compare(listSubI, _list[childIndex1]) > 0)
			{
				listSubI = _list[i = childIndex1];
			}
			if (i != oldIndex)
			{
				T temp = listSubI;
				listSubI = (_list[i] = _list[oldIndex]);
				_list[oldIndex] = temp;
				continue;
			}
			break;
		}
	}
}
