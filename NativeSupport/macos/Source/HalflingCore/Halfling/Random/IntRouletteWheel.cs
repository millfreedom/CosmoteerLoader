using System;
using System.Collections.Generic;
using Halfling.Collections;

namespace Halfling.Random;

/// <summary>
/// Stores a collection of objects where each object has a weighted chance of being selected from among the collection.
/// </summary>
public class IntRouletteWheel<T> : CollectionBase<WeightedObject<T, int>>
{
	private readonly List<WeightedObject<T, int>> _objects;

	private int _totalWeight;

	/// <summary>
	/// Gets the number of WeightedObjects in this IntRouletteWheel.
	/// </summary>
	public override int Count => _objects.Count;

	/// <summary>
	/// Creates a new empty IntRouletteWheel.
	/// </summary>
	public IntRouletteWheel()
	{
		_objects = new List<WeightedObject<T, int>>();
	}

	/// <summary>
	/// Creates a new IntRouletteWheel initialized with the specified objects.
	/// </summary>
	public IntRouletteWheel(IEnumerable<WeightedObject<T, int>> objects)
	{
		if (objects == null)
		{
			throw new ArgumentNullException("objects");
		}
		_objects = new List<WeightedObject<T, int>>(objects);
	}

	/// <summary>
	/// Randomly selects a WeightedObject from this IntRouletteWheel.
	/// </summary>
	/// <returns>The randomly selected object.</returns>
	public WeightedObject<T, int> PickRandom(Rand rand)
	{
		return _objects[FindRandomIndex(rand)];
	}

	/// <summary>
	/// Randomly selects and removes a WeightedObject from this IntRouletteWheel.
	/// </summary>
	/// <returns>The randomly selected object.</returns>
	public WeightedObject<T, int> RemoveRandom(Rand rand)
	{
		int index = FindRandomIndex(rand);
		WeightedObject<T, int> ret = _objects[index];
		_objects.RemoveAt(index);
		_totalWeight -= ret.Weight;
		return ret;
	}

	/// <summary>
	/// Returns an enumerator that iterates through the WeightedObjects in this IntRouletteWheel.
	/// </summary>
	public override IEnumerator<WeightedObject<T, int>> GetEnumerator()
	{
		return _objects.GetEnumerator();
	}

	/// <summary>
	/// Adds a WeightedObject to this IntRouletteWheel.
	/// </summary>
	public override void Add(WeightedObject<T, int> obj)
	{
		if (obj.Weight > 0)
		{
			_totalWeight += obj.Weight;
			_objects.Add(obj);
		}
	}

	/// <summary>
	/// Adds a WeightedObject to this IntRouletteWheel.
	/// </summary>
	/// <param name="obj">Object to add.</param>
	/// <param name="weight">Weight of object.</param>
	public void Add(T obj, int weight)
	{
		Add(new WeightedObject<T, int>(obj, weight));
	}

	/// <summary>
	/// Removes all WeightedObjects from this IntRouletteWheel.
	/// </summary>
	public override void Clear()
	{
		_objects.Clear();
		_totalWeight = 0;
	}

	/// <summary>
	/// Returns whether this IntRouletteWheel contains the specified WeightedObject.
	/// </summary>
	public bool Contains(T obj, int weight)
	{
		return Contains(new WeightedObject<T, int>(obj, weight));
	}

	/// <summary>
	/// Removes the first occurrence of specified WeightedObject from this IntRouletteWheel.
	/// </summary>
	/// <returns>Whether a WeightedObject was removed.</returns>
	public override bool Remove(WeightedObject<T, int> obj)
	{
		if (_objects.Remove(obj))
		{
			_totalWeight -= obj.Weight;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the first occurrence of specified WeightedObject from this IntRouletteWheel.
	/// </summary>
	/// <returns>Whether a WeightedObject was removed.</returns>
	public bool Remove(T obj, int weight)
	{
		return Remove(new WeightedObject<T, int>(obj, weight));
	}

	/// <summary>
	/// Returns the index of an object chosen at random weighted by its weight.
	/// </summary>
	private int FindRandomIndex(Rand rand)
	{
		if (rand == null)
		{
			throw new ArgumentNullException("rand");
		}
		if (_objects.Count == 0)
		{
			throw new InvalidOperationException("The specified IntRouletteWheel is empty.");
		}
		int num = rand.Int32(0, _totalWeight);
		for (int i = 0; i < _objects.Count; i++)
		{
			if (num <= _objects[i].Weight)
			{
				return i;
			}
			num -= _objects[i].Weight;
		}
		return _objects.Count - 1;
	}
}
