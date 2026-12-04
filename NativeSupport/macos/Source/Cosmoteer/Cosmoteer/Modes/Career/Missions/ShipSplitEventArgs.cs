using System;
using System.Collections.Generic;
using Cosmoteer.Ships;

namespace Cosmoteer.Modes.Career.Missions;

/// <summary>
/// Stores data for an event that is invoked when a ship splits into multiple pieces.
/// </summary>
internal class ShipSplitEventArgs(Ship ship, IReadOnlyList<Ship> newShips) : EventArgs
{
	/// <summary>
	/// Gets the original ship.
	/// </summary>
	public Ship OldShip { get; } = ship;

	/// <summary>
	/// Gets the new ships into which the original ship split.
	/// </summary>
	public IReadOnlyList<Ship> NewShips { get; } = newShips;
}
