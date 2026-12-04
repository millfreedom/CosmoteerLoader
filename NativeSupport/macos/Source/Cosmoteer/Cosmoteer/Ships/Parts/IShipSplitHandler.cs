using System;

namespace Cosmoteer.Ships.Parts;

/// <summary>
/// Implements handling related to splitting of parts onto new ships.
/// </summary>
internal interface IShipSplitHandler : IDisposable
{
	/// <summary>
	/// Prepares for a <paramref name="part" /> to be removed from the source ship and added to a <paramref name="destinationShip" />.
	/// </summary>
	void OnPartSplitting(Part part, Ship destinationShip);

	/// <summary>
	/// Finalises a previously prepared <paramref name="part" /> that has now been split to a <paramref name="destinationShip" />.
	/// </summary>
	void OnPartSplit(Part part, Ship destinationShip);
}
