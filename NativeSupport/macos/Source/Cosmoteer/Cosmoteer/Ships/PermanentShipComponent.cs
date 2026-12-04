using System;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// The base class for ship components that are permanently attached to the ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class PermanentShipComponent : ShipComponent
{
	/// <summary>
	/// Gets the ship to which this component is attached.
	/// </summary>
	public new Ship Ship { get; }

	/// <summary>
	/// Creates a new PermanentShipComponent that attaches itself to the specified ship.
	/// </summary>
	protected PermanentShipComponent(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
	}
}
