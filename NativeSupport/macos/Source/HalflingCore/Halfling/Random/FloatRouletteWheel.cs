using System;
using System.Collections.Generic;
using Halfling.Collections;

namespace Halfling.Random;

/// <summary>
/// Stores a collection of objects where each object has a weighted chance of being selected from among the collection.
/// </summary>
public class FloatRouletteWheel<T> : CollectionBase<WeightedObject<T, float>>
{
	private readonly List<WeightedObject<T, float>> _objects;

	private float _totalWeight;

	/// <summary>
	/// Gets the number of WeightedObjects in this FloatRouletteWheel.
	/// </summary>
	public override int Count => _objects.Count;

	/// <summary>
	/// Creates a new empty FloatRouletteWheel.
	/// </summary>
	public FloatRouletteWheel()
	{
		_objects = new List<WeightedObject<T, float>>();
	}

	/// <summary>
	/// Creates a new FloatRouletteWheel initialized with the specified objects.
	/// </summary>
	public FloatRouletteWheel(IEnumerable<WeightedObject<T, float>> objects)
	{
		if (objects == null)
		{
			throw new ArgumentNullException("objects");
		}
		_objects = new List<WeightedObject<T, float>>(objects);
	}

	/// <summary>
	/// Randomly selects a WeightedObject from this FloatRouletteWheel.
	/// </summary>
	/// <returns>The randomly selected object.</returns>
	public WeightedObject<T, float> PickRandom(Rand rand)
	{
		return _objects[FindRandomIndex(rand)];
	}

	/// <summary>
	/// Randomly selects and removes a WeightedObject from this FloatRouletteWheel.
	/// </summary>
	/// <returns>The randomly selected object.</returns>
	public WeightedObject<T, float> RemoveRandom(Rand rand)
	{
		int index = FindRandomIndex(rand);
		WeightedObject<T, float> ret = _objects[index];
		_objects.RemoveAt(index);
		_totalWeight -= ret.Weight;
		return ret;
	}

	/// <summary>
	/// Returns an enumerator that iterates through the WeightedObjects in this FloatRouletteWheel.
	/// </summary>
	public override IEnumerator<WeightedObject<T, float>> GetEnumerator()
	{
		return _objects.GetEnumerator();
	}

	/// <summary>
	/// Adds a WeightedObject to this FloatRouletteWheel.
	/// </summary>
	public override void Add(WeightedObject<T, float> obj)
	{
		if (obj.Weight > 0f)
		{
			_totalWeight += obj.Weight;
			_objects.Add(obj);
		}
	}

	/// <summary>
	/// Adds a WeightedObject to this FloatRouletteWheel.
	/// </summary>
	/// <param name="obj">Object to add.</param>
	/// <param name="weight">Weight of object.</param>
	public void Add(T obj, float weight)
	{
		Add(new WeightedObject<T, float>(obj, weight));
	}

	/// <summary>
	/// Removes all WeightedObjects from this FloatRouletteWheel.
	/// </summary>
	public override void Clear()
	{
		_objects.Clear();
		_totalWeight = 0f;
	}

	/// <summary>
	/// Returns whether this FloatRouletteWheel contains the specified WeightedObject.
	/// </summary>
	public bool Contains(T obj, float weight)
	{
		return Contains(new WeightedObject<T, float>(obj, weight));
	}

	/// <summary>
	/// Removes the first occurrence of specified WeightedObject from this FloatRouletteWheel.
	/// </summary>
	/// <returns>Whether a WeightedObject was removed.</returns>
	public override bool Remove(WeightedObject<T, float> obj)
	{
		if (_objects.Remove(obj))
		{
			_totalWeight -= obj.Weight;
			return true;
		}
		return false;
	}

	/// <summary>
	/// Removes the first occurrence of specified WeightedObject from this FloatRouletteWheel.
	/// </summary>
	/// <returns>Whether a WeightedObject was removed.</returns>
	public bool Remove(T obj, float weight)
	{
		return Remove(new WeightedObject<T, float>(obj, weight));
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
			throw new InvalidOperationException("The specified FloatRouletteWheel is empty.");
		}
		float num = rand.Single(0f, _totalWeight);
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
