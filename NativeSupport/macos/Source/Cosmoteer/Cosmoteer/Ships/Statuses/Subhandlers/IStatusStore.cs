using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Cosmoteer.Ships.Statuses.Subhandlers;

/// <summary>
/// Stores <see cref="T:Cosmoteer.Ships.Statuses.Status`1" /> instances, keyed by their location.
/// </summary>
internal interface IStatusStore<TLocation> : IEnumerable<Status<TLocation>>, IEnumerable where TLocation : notnull
{
	event Action<TLocation, StatusList<TLocation>>? StatusListCreated;

	/// <summary>
	/// Returns whether a <paramref name="location" /> has any applied statuses.
	/// </summary>
	bool HasStatuses(TLocation location);

	/// <summary>
	/// Returns the statuses occupying a <paramref name="location" />.
	/// </summary>
	IEnumerable<Status<TLocation>> GetStatuses(TLocation location);

	/// <summary>
	/// Adds the statuses occupying a <paramref name="location" /> to a <paramref name="results" /> list.
	/// </summary>
	void GetStatuses(TLocation location, ICollection<Status<TLocation>> results);

	/// <summary>
	/// Attempts to retrieve the status list for <paramref name="location" />, returning whether it was successful.
	/// </summary>
	bool TryGetStatusList(TLocation location, [NotNullWhen(true)] out StatusList<TLocation>? statusList);

	/// <summary>
	/// Returns the internal status list for a <paramref name="location" /> or null if it does not exist.
	/// </summary>
	StatusList<TLocation>? GetStatusList(TLocation location);

	/// <summary>
	/// Returns the internal status list for a <paramref name="location" />, creating one if it does not exist.
	/// </summary>
	StatusList<TLocation> GetOrCreateStatusList(TLocation location);

	/// <summary>
	/// Returns all existing internal status lists
	/// </summary>
	IEnumerable<StatusList<TLocation>> GetAllStatusLists();

	/// <summary>
	/// Returns the total number of statuses stored.
	/// </summary>
	int CountStatuses();
}
