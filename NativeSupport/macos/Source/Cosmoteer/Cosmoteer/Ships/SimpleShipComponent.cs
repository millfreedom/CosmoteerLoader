using System;
using Cosmoteer.Game;
using Cosmoteer.Simulation;
using Halfling.Random;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// The base class for simple ship components that are forever associated with a single ship but don't need to be full scene components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class SimpleShipComponent
{
	/// <summary>
	/// Gets the ship to which this component is attached.
	/// </summary>
	public Ship Ship { get; }

	/// <summary>
	/// Gets the simulation that contains the ship, or null if it is not contained by a simulation.
	/// </summary>
	public SimRoot? Sim => Ship.Sim;

	/// <summary>
	/// Gets the game that contains the ship, or null if it is not contained by a game.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the ship's deterministic random number generator.
	/// </summary>
	public FastRand Rand => Ship.Rand ?? throw new InvalidOperationException("Not attached to a ship.");

	/// <summary>
	/// Initializes a new SimpleShipComponent associated with the specified ship.
	/// </summary>
	protected SimpleShipComponent(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		Ship = ship;
	}
}
