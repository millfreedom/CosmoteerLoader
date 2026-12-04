using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Halfling.Collections;
using Halfling.Geometry;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

internal class ChunkedCellStatusStore : IStatusStore<IntVector2>, IEnumerable<Status<IntVector2>>, IEnumerable
{
	private readonly ChunkedArray2D<StatusList<IntVector2>> _statuses;

	public StatusType StatusType { get; }

	public IntRect Region { get; }

	public event Action<IntVector2, StatusList<IntVector2>>? StatusListCreated;

	public ChunkedCellStatusStore(StatusType statusType, IntRect region, int chunkSize = 20)
	{
		StatusType = statusType;
		Region = region;
		_statuses = new ChunkedArray2D<StatusList<IntVector2>>(region.Width, region.Height, chunkSize);
	}

	public bool HasStatuses(IntVector2 location)
	{
		IntVector2 index = LocationToIndex(location);
		StatusList<IntVector2> value;
		return _statuses.TryGetValue(index.X, index.Y, out value);
	}

	public IEnumerable<Status<IntVector2>> GetStatuses(IntVector2 location)
	{
		IntVector2 index = LocationToIndex(location);
		if (!_statuses.TryGetValue(index.X, index.Y, out StatusList<IntVector2> statuses))
		{
			yield break;
		}
		foreach (Status<IntVector2> item in statuses)
		{
			yield return item;
		}
	}

	public void GetStatuses(IntVector2 location, ICollection<Status<IntVector2>> results)
	{
		if (TryConvertLocationToIndex(location, out var index) && _statuses.TryGetValue(index.X, index.Y, out StatusList<IntVector2> statuses))
		{
			results.AddRange(statuses);
		}
	}

	public IEnumerable<StatusList<IntVector2>> GetAllStatusLists()
	{
		return _statuses;
	}

	public bool TryGetStatusList(IntVector2 location, [NotNullWhen(true)] out StatusList<IntVector2>? statusList)
	{
		if (TryConvertLocationToIndex(location, out var index))
		{
			return _statuses.TryGetValue(index.X, index.Y, out statusList);
		}
		statusList = null;
		return false;
	}

	public StatusList<IntVector2>? GetStatusList(IntVector2 location)
	{
		if (!TryConvertLocationToIndex(location, out var index))
		{
			return null;
		}
		_statuses.TryGetValue(index.X, index.Y, out StatusList<IntVector2> statusList);
		return statusList;
	}

	public StatusList<IntVector2> GetOrCreateStatusList(IntVector2 location)
	{
		IntVector2 index = LocationToIndex(location);
		if (!_statuses.TryGetValue(index.X, index.Y, out StatusList<IntVector2> statusList))
		{
			statusList = new StatusList<IntVector2>(StatusType);
			_statuses.Add(index.X, index.Y, statusList);
			StatusListCreated?.Invoke(location, statusList);
		}
		return statusList;
	}

	public int CountStatuses()
	{
		return _statuses.Count;
	}

	private bool TryConvertLocationToIndex(IntVector2 location, out IntVector2 index)
	{
		if (Region.Contains(in location))
		{
			index = LocationToIndex(location);
			return true;
		}
		index = default;
		return false;
	}

	private IntVector2 LocationToIndex(IntVector2 location)
	{
		return new IntVector2(location.X - Region.X, location.Y - Region.Y);
	}

	public IEnumerator<Status<IntVector2>> GetEnumerator()
	{
		foreach (StatusList<IntVector2> statusList in _statuses)
		{
			foreach (Status<IntVector2> item in statusList)
			{
				yield return item;
			}
		}
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		return GetEnumerator();
	}
}
