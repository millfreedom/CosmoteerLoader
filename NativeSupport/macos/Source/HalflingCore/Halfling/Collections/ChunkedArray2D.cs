using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Halfling.Collections;

/// <summary>
/// Fixed-capacity, array-backed associative collection using 2D integer indices. Minimises memory use for sparse collections by storing items in chunks.
/// </summary>
/// <remarks>The collection is not automatically trimmed.</remarks>
public class ChunkedArray2D<T> : IEnumerable<T>, IEnumerable where T : class
{
	private readonly T?[]?[] _chunks;

	private readonly int _rowChunkCount;

	/// <summary>
	/// The horizontal size of the collection.
	/// </summary>
	public int Width { get; }

	/// <summary>
	/// The vertical size of the collection.
	/// </summary>
	public int Height { get; }

	/// <summary>
	/// The edge-to-edge size of each chunk.
	/// </summary>
	public int ChunkSize { get; }

	/// <summary>
	/// The number of items in the collection.
	/// </summary>
	public int Count { get; set; }

	public T this[int x, int y]
	{
		get
		{
			return Get(x, y);
		}
		set
		{
			Set(x, y, value);
		}
	}

	public ChunkedArray2D(int width, int height, int chunkSize)
	{
		Width = width;
		Height = height;
		ChunkSize = chunkSize;
		_rowChunkCount = (int)Mathx.Ceiling((float)Width / (float)chunkSize);
		int columnChunkCount = (int)Mathx.Ceiling((float)Height / (float)chunkSize);
		_chunks = new T[_rowChunkCount * columnChunkCount][];
	}

	/// <summary>
	/// Attempts to retrieve the <paramref name="value" /> at index (<paramref name="x" />, <paramref name="y" />) and returns whether it was successful.
	/// </summary>
	public bool TryGetValue(int x, int y, [NotNullWhen(true)] out T? value)
	{
		int chunkIndex = GetChunkIndex(x, y);
		T[] chunk = _chunks[chunkIndex];
		if (chunk == null)
		{
			value = null;
			return false;
		}
		int cellIndex = GetCellIndex(x, y);
		value = chunk[cellIndex];
		return value != null;
	}

	/// <summary>
	/// Sets the <paramref name="value" /> at index (<paramref name="x" />, <paramref name="y" />), adding or overwriting as necessary.
	/// </summary>
	public void Set(int x, int y, T value)
	{
		int chunkIndex = GetChunkIndex(x, y);
		ref T[] chunk = ref _chunks[chunkIndex];
		int cellIndex = GetCellIndex(x, y);
		if (chunk == null)
		{
			if (chunk == null)
			{
				chunk = new T[ChunkSize * ChunkSize];
			}
			chunk[cellIndex] = value;
			Count++;
		}
		else
		{
			ref T cell = ref chunk[cellIndex];
			if (cell == null)
			{
				Count++;
			}
			cell = value;
		}
	}

	/// <summary>
	/// Adds a <paramref name="value" /> to the empty index (<paramref name="x" />, <paramref name="y" />).
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException">The index already contained a value.</exception>
	public void Add(int x, int y, T value)
	{
		int chunkIndex = GetChunkIndex(x, y);
		ref T[] chunk = ref _chunks[chunkIndex];
		int cellIndex = GetCellIndex(x, y);
		if (chunk == null)
		{
			if (chunk == null)
			{
				chunk = new T[ChunkSize * ChunkSize];
			}
			chunk[cellIndex] = value;
			Count++;
			return;
		}
		ref T cell = ref chunk[cellIndex];
		if (cell != null)
		{
			throw new InvalidOperationException($"Key ({x}, {y}) already exists.");
		}
		Count++;
		cell = value;
	}

	/// <summary>
	/// Attempts to remove the value at index (<paramref name="x" />, <paramref name="y" />) and returns whether the value was removed. 
	/// </summary>
	public bool Remove(int x, int y)
	{
		int chunkIndex = GetChunkIndex(x, y);
		T[] chunk = _chunks[chunkIndex];
		if (chunk == null)
		{
			return false;
		}
		int cellIndex = GetCellIndex(x, y);
		ref T cell = ref chunk[cellIndex];
		if (cell == null)
		{
			return false;
		}
		cell = null;
		Count--;
		return true;
	}

	/// <summary>
	/// <inheritdoc cref="M:Halfling.Collections.ChunkedArray2D`1.Remove(System.Int32,System.Int32)" />
	/// Outputs the removed value, if any.
	/// </summary>
	public bool Remove(int x, int y, [NotNullWhen(true)] out T? value)
	{
		int chunkIndex = GetChunkIndex(x, y);
		T[] chunk = _chunks[chunkIndex];
		value = null;
		if (chunk == null)
		{
			return false;
		}
		int cellIndex = GetCellIndex(x, y);
		ref T cell = ref chunk[cellIndex];
		if (cell == null)
		{
			return false;
		}
		value = cell;
		cell = null;
		Count--;
		return true;
	}

	private T Get(int x, int y)
	{
		int chunkIndex = GetChunkIndex(x, y);
		T[] chunk = _chunks[chunkIndex];
		if (chunk == null)
		{
			throw new KeyNotFoundException($"Key ({x}, {y}) was not set.");
		}
		int cellIndex = GetCellIndex(x, y);
		return chunk[cellIndex] ?? throw new KeyNotFoundException($"Key ({x}, {y}) was not set.");
	}

	private int GetChunkIndex(int x, int y)
	{
		return x / ChunkSize + y / ChunkSize * _rowChunkCount;
	}

	private int GetCellIndex(int x, int y)
	{
		return x % ChunkSize + y % ChunkSize * ChunkSize;
	}

	public IEnumerator<T> GetEnumerator()
	{
		for (int i = 0; i < _chunks.Length; i++)
		{
			T?[] chunk = _chunks[i];
			if (chunk == null)
			{
				continue;
			}
			foreach (T cell in chunk)
			{
				if (cell != null)
				{
					yield return cell;
				}
			}
		}
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}
}
