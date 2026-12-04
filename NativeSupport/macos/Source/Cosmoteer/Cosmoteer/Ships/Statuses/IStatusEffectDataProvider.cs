using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Cosmoteer.Ships.Buffs;
using Cosmoteer.Ships.Parts;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Statuses;

/// <summary>
/// Exposes methods for retrieval of data for performing status effects.
/// </summary>
[SerialBaseType]
internal interface IStatusEffectDataProvider<TLocation>
{
	/// <summary>
	/// Attempts to retrieve the <typeparamref name="TLocation" /> at <paramref name="cellLocation" />, and returns whether successful.
	/// </summary>
	bool TryGetLocationAtCell(IntVector2 cellLocation, Ship ship, [NotNullWhen(true)] out TLocation? location);

	/// <summary>
	/// Returns the local-space rect for a <paramref name="location" />.
	/// </summary>
	IntRect GetLocalRect(TLocation location, Ship ship);

	/// <summary>
	/// Returns the local-space center for a <paramref name="location" />.
	/// </summary>
	Vector2 GetLocalCenter(TLocation location, Ship ship);

	/// <summary>
	/// Returns the local-space direction for a location.
	/// </summary>
	Direction GetLocalDirection(TLocation location, Ship ship);

	/// <summary>
	/// Returns the world-space location for the specified <paramref name="status" />.
	/// </summary>
	Vector2 GetWorldCenter(Status<TLocation> status, Ship ship);

	/// <summary>
	/// Returns the deterministic world-space location for the specified <paramref name="status" />.
	/// </summary>
	Vector2 GetDetWorldCenter(Status<TLocation> status, Ship ship);

	/// <summary>
	/// Returns the world-space direction for the specified <paramref name="status" />.
	/// </summary>
	Direction GetWorldDirection(Status<TLocation> status, Ship ship);

	/// <summary>
	/// Returns the deterministic world-space direction for the specified <paramref name="status" />.
	/// </summary>
	Direction GetDetWorldDirection(Status<TLocation> status, Ship ship);

	/// <summary>
	/// Returns the collection of buffs applicable to the specified <paramref name="status" />.
	/// </summary>
	IReadOnlyDictionary<BuffType, float>? GetBuffs(Status<TLocation> status, Ship ship);

	/// <summary>
	/// Populates a dictionary of status values with statuses applicable to the specified <paramref name="status" />.
	/// </summary>
	void PopulateStatuses(Status<TLocation> status, Ship ship, Dictionary<StatusType, StatusLocationValueSource> statusDict);

	/// <inheritdoc cref="M:Cosmoteer.Ships.Statuses.IStatusEffectDataProvider`1.PopulateStatuses(Cosmoteer.Ships.Statuses.Status{`0},Cosmoteer.Ships.Ship,System.Collections.Generic.Dictionary{Cosmoteer.Ships.Statuses.StatusType,Cosmoteer.Ships.Statuses.StatusLocationValueSource})" />
	void PopulateStatuses(Status<TLocation> status, Ship ship, Dictionary<StatusType, IStatusLocationInfo> statusDict);

	/// <summary>
	/// Returns the part 'hit' by the specified <paramref name="status" />.
	/// </summary>
	Part? GetHitPart(Status<TLocation> status, Ship ship);

	/// <summary>
	/// Returns the part associated with a location, if it exists.
	/// </summary>
	Part? GetPartAtLocation(TLocation location, Ship ship);
}
