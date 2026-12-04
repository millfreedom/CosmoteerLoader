using System;
using System.Runtime.CompilerServices;

namespace Halfling.Performance;

/// <summary>
/// Computes and stores an array of values to efficiently map an input value to an output value.
/// </summary>
public class FloatLookupTable
{
	private readonly float[] _table;

	private float _minT;

	private float _tRange;

	/// <summary>
	/// Gets or sets the input 't' value that will map to the first value in the output table.
	/// </summary>
	public float MinT
	{
		get
		{
			return _minT;
		}
		set
		{
			_minT = value;
		}
	}

	/// <summary>
	/// Gets or sets the input 't' value that will map to the last value in the output table.
	/// </summary>
	public float MaxT
	{
		get
		{
			return MinT + _tRange;
		}
		set
		{
			_tRange = value - MinT;
		}
	}

	/// <summary>
	/// Gets the number of values in the output table.
	/// </summary>
	public int TableSize => _table.Length;

	/// <summary>
	/// Gets or sets the value at the specified index in the output table.
	/// </summary>
	public float this[int index]
	{
		get
		{
			return _table[index];
		}
		set
		{
			_table[index] = value;
		}
	}

	/// <summary>
	/// Creates a new FloatLookupTable. Every value in the output table will be initialized to 0.
	/// </summary>
	/// <param name="minT">The input 't' value that will map to the first value in the output table.</param>
	/// <param name="maxT">The input 't' value that will map to the last value in the output table.</param>
	/// <param name="tableSize">The number of values to store in the output table.</param>
	public FloatLookupTable(float minT, float maxT, int tableSize)
	{
		if (tableSize < 1)
		{
			throw new ArgumentOutOfRangeException("tableSize");
		}
		MinT = minT;
		MaxT = maxT;
		_table = new float[tableSize];
	}

	/// <summary>
	/// Creates a new FloatLookupTable, using the specified map function to calculate each output value.
	/// </summary>
	/// <param name="minT">The input 't' value that will map to the first value in the output table.</param>
	/// <param name="maxT">The input 't' value that will map to the last value in the output table.</param>
	/// <param name="tableSize">The number of values to store in the output table.</param>
	/// <param name="mapFunc">The function that will be called to determine each value in the output table.</param>
	public FloatLookupTable(float minT, float maxT, int tableSize, Func<float, float> mapFunc)
		: this(minT, maxT, tableSize)
	{
		if (mapFunc == null)
		{
			throw new ArgumentNullException("mapFunc");
		}
		for (int i = 0; i < tableSize; i++)
		{
			float t = Mathx.InverseLerp(0f, tableSize - 1, i);
			_table[i] = mapFunc(t);
		}
	}

	/// <summary>
	/// Returns the value in the output table whose input value most closely matches the specified 't' value.
	/// </summary>
	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public float Lookup(float t)
	{
		float t2 = (t - _minT) / _tRange;
		int maxIndex = _table.Length - 1;
		int index = (int)(t2 * (float)maxIndex + 0.5f);
		return _table[Mathx.Clamp(index, 0, maxIndex)];
	}

	/// <summary>
	/// Returns a value calculated by picking the two values in the output table whose input values most closely
	/// match the specified 't' value and then linearly interpolating between them.
	/// </summary>
	public float LookupLerp(float t)
	{
		float t2 = (t - _minT) / _tRange;
		int maxIndex = _table.Length - 1;
		float floatIndex = t2 * (float)maxIndex;
		if (floatIndex <= 0f)
		{
			return _table[0];
		}
		if (floatIndex >= (float)maxIndex)
		{
			return _table[maxIndex];
		}
		int lowIndex = (int)Mathx.Floor(floatIndex);
		int highIndex = (int)Mathx.Ceiling(floatIndex);
		float t3 = floatIndex - (float)lowIndex;
		return Mathx.Lerp(_table[lowIndex], _table[highIndex], t3);
	}
}
