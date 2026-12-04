namespace Cosmoteer.Crew;

/// <summary>
/// Identifies the type of destination.
/// </summary>
internal enum DestinationType
{
	/// <summary>
	/// There is no destination.
	/// </summary>
	None,
	/// <summary>
	/// The destination is a part on a ship, with possibly an optional final point.
	/// </summary>
	Part,
	/// <summary>
	/// The destination is a resource nugget.
	/// </summary>
	Nugget,
	/// <summary>
	/// The destination is a point in space, not tied to any specific object.
	/// </summary>
	SpacePoint,
	/// <summary>
	/// The destination is a point in space relative to a ship.
	/// </summary>
	ShipRelativeSpacePoint
}
