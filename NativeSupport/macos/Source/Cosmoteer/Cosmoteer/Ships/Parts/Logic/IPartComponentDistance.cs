namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Exposes a property that provides a distance.
/// </summary>
internal interface IPartComponentDistance
{
	/// <summary>
	/// Gets the distance to the target.
	/// </summary>
	float Distance { get; }

	/// <summary>
	/// Attempts to retrieve the distance from this component's ship to the target ship, if this
	/// component is targeting the specified ship. Returns false if this component is not targeting the specified ship.
	/// </summary>
	bool TryGetShipToShipDistance(Ship targetShip, out float distance);
}
