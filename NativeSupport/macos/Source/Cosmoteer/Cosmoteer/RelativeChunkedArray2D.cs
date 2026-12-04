using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Collections;
using Halfling.Geometry;

namespace Cosmoteer;

/// <summary>
/// Wraps a <see cref="T:Halfling.Collections.ChunkedArray2D`1" />, transforming spatial coordinates to array indices relative to a rect region.
/// <para>(<inheritdoc cref="T:Halfling.Collections.ChunkedArray2D`1" />)</para>
/// </summary>
internal class RelativeChunkedArray2D<T> : IEnumerable<T>, IEnumerable where T : class
{
	private readonly ChunkedArray2D<T> _data;

	/// <summary>
	/// The spatial region that the array represents.
	/// </summary>
	public IntRect Region { get; }

	/// <inheritdoc cref="P:Halfling.Collections.ChunkedArray2D`1.Width" />
	public int Width => _data.Width;

	/// <inheritdoc cref="P:Halfling.Collections.ChunkedArray2D`1.Height" />
	public int Height => _data.Height;

	/// <inheritdoc cref="P:Halfling.Collections.ChunkedArray2D`1.ChunkSize" />
	public int ChunkSize => _data.ChunkSize;

	/// <inheritdoc cref="P:Halfling.Collections.ChunkedArray2D`1.Count" />
	public int Count => _data.Count;

	public T this[IntVector2 location]
	{
		get
		{
			IntVector2 index = LocationToIndex(location);
			return _data[index.X, index.Y];
		}
		set
		{
			IntVector2 index = LocationToIndex(location);
			_data[index.X, index.Y] = value;
		}
	}

	public RelativeChunkedArray2D(IntRect region, int chunkSize)
	{
		Region = region;
		_data = new ChunkedArray2D<T>(Region.Width, Region.Height, chunkSize);
	}

	/// <summary>
	/// Attempts to retrieve the <paramref name="value" /> at the index converted from <paramref name="location" /> and returns whether it was successful.
	/// </summary>
	/// <remarks>An out-of-bounds location will return null.</remarks>
	public bool TryGetValue(IntVector2 location, [NotNullWhen(true)] out T? value)
	{
		if (!TryConvertLocationToIndex(location, out var index))
		{
			value = null;
			return false;
		}
		return _data.TryGetValue(index.X, index.Y, out value);
	}

	/// <summary>
	/// Adds a value to the empty index converted from <paramref name="location" />.
	/// </summary>
	public void Add(IntVector2 location, T value)
	{
		IntVector2 index = LocationToIndex(location);
		_data.Add(index.X, index.Y, value);
	}

	/// <summary>
	/// Attempts to remove the value at the index converted from <paramref name="location" /> and returns whether the value was removed.
	/// </summary>
	public bool Remove(IntVector2 location)
	{
		IntVector2 index = LocationToIndex(location);
		return _data.Remove(index.X, index.Y);
	}

	/// <summary>
	/// <inheritdoc cref="M:Cosmoteer.RelativeChunkedArray2D`1.Remove(Halfling.Geometry.IntVector2)" />
	/// Outputs the removed value, if any.
	/// </summary>
	public bool Remove(IntVector2 location, [NotNullWhen(true)] out T? value)
	{
		IntVector2 index = LocationToIndex(location);
		return _data.Remove(index.X, index.Y, out value);
	}

	protected bool TryConvertLocationToIndex(IntVector2 location, out IntVector2 index)
	{
		if (Region.Contains(in location))
		{
			index = LocationToIndex(location);
			return true;
		}
		index = default;
		return false;
	}

	protected IntVector2 LocationToIndex(IntVector2 location)
	{
		return new IntVector2(location.X - Region.X, location.Y - Region.Y);
	}

	public IEnumerator<T> GetEnumerator()
	{
		return _data.GetEnumerator();
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return _data.GetEnumerator();
	}
}
