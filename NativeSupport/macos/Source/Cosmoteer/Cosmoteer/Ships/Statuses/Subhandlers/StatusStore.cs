using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Halfling.Collections;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Stores <see cref="T:Cosmoteer.Ships.Statuses.Status`1" /> instances, keyed by their location.
/// </summary>
internal class StatusStore<TLocation> : IStatusStore<TLocation>, IEnumerable<Status<TLocation>>, IEnumerable where TLocation : notnull
{
	private readonly Dictionary<TLocation, StatusList<TLocation>> _statuses = new Dictionary<TLocation, StatusList<TLocation>>();

	public StatusType StatusType { get; }

	public event Action<TLocation, StatusList<TLocation>>? StatusListCreated;

	public StatusStore(StatusType statusType)
	{
		StatusType = statusType;
	}

	/// <summary>
	/// Returns whether a <paramref name="location" /> has any applied statuses.
	/// </summary>
	public bool HasStatuses(TLocation location)
	{
		if (_statuses.TryGetValue(location, out StatusList<TLocation> statusList))
		{
			return statusList.Count > 0;
		}
		return false;
	}

	/// <summary>
	/// Returns all stored statuses.
	/// </summary>
	public IEnumerable<Status<TLocation>> GetAllStatuses()
	{
		foreach (StatusList<TLocation> statusList in _statuses.Values)
		{
			foreach (Status<TLocation> item in statusList)
			{
				yield return item;
			}
		}
	}

	/// <summary>
	/// Returns the statuses occupying a <paramref name="location" />.
	/// </summary>
	public IEnumerable<Status<TLocation>> GetStatuses(TLocation location)
	{
		if (!_statuses.TryGetValue(location, out StatusList<TLocation> statuses))
		{
			return Enumerable.Empty<Status<TLocation>>();
		}
		return statuses;
	}

	/// <summary>
	/// Adds the statuses occupying a <paramref name="location" /> to a <paramref name="results" /> list.
	/// </summary>
	public void GetStatuses(TLocation location, ICollection<Status<TLocation>> results)
	{
		if (_statuses.TryGetValue(location, out StatusList<TLocation> statuses))
		{
			results.AddRange(statuses);
		}
	}

	public IEnumerable<StatusList<TLocation>> GetAllStatusLists()
	{
		return _statuses.Values;
	}

	public bool TryGetStatusList(TLocation location, [NotNullWhen(true)] out StatusList<TLocation>? statusList)
	{
		return _statuses.TryGetValue(location, out statusList);
	}

	public StatusList<TLocation>? GetStatusList(TLocation location)
	{
		return _statuses.GetValueOrDefault(location);
	}

	/// <summary>
	/// Returns the internal status list for a <paramref name="location" />, creating one if it does not exist.
	/// </summary>
	public StatusList<TLocation> GetOrCreateStatusList(TLocation location)
	{
		if (!_statuses.TryGetValue(location, out StatusList<TLocation> statuses))
		{
			statuses = new StatusList<TLocation>(StatusType);
			_statuses.Add(location, statuses);
			StatusListCreated?.Invoke(location, statuses);
		}
		return statuses;
	}

	/// <summary>
	/// Returns the total number of statuses stored.
	/// </summary>
	public int CountStatuses()
	{
		int total = 0;
		foreach (StatusList<TLocation> list in _statuses.Values)
		{
			total += list.Count;
		}
		return total;
	}

	public IEnumerator<Status<TLocation>> GetEnumerator()
	{
		foreach (StatusList<TLocation> statusList in _statuses.Values)
		{
			foreach (Status<TLocation> item in statusList)
			{
				yield return item;
			}
		}
	}

	IEnumerator IEnumerable.GetEnumerator()
	{
		foreach (StatusList<TLocation> statusList in _statuses.Values)
		{
			foreach (Status<TLocation> item in statusList)
			{
				yield return item;
			}
		}
	}
}
