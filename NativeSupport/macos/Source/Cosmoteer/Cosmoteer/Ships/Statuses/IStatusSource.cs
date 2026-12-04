using System;
using System.Diagnostics.CodeAnalysis;
using Halfling.Geometry;
using Halfling.Random;

namespace Cosmoteer.Ships.Statuses;

internal interface IStatusSource<TLocation>
{
	int StatusCount { get; }

	event Action<Status<TLocation>> StatusAdded;

	event Action<Status<TLocation>> StatusRemoved;

	event Action<TLocation> StatusLocationPopulated;

	event Action<TLocation> StatusLocationEmptied;

	event EventHandler<StatusValueModifiedArgs<TLocation>> StatusValueModified;

	bool HasStatusAtCell(IntVector2 cell, [MaybeNullWhen(false)] out TLocation location);

	/// <summary>
	/// Attempts to retrieve the first status in a location covering a <paramref name="cell" /> and returns whether successful.
	/// </summary>
	bool TryGetStatusAtCell(IntVector2 cell, [NotNullWhen(true)] out Status<TLocation>? status);

	Status<TLocation> GetRandomStatus(Rand rand);
}
