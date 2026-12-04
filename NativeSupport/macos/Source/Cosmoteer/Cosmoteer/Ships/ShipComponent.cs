using System;
using Cosmoteer.Game;
using Cosmoteer.Simulation;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;

namespace Cosmoteer.Ships;

/// <summary>
/// The base class for ship components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal abstract class ShipComponent : SceneComponent
{
	/// <summary>
	/// Gets the ship node to which this component is currently attached.
	/// </summary>
	public Ship? Ship { get; private set; }

	/// <summary>
	/// Gets the simulation that contains the ship, or null if it is not contained by a simulation.
	/// </summary>
	public SimRoot? Sim => RootNode as SimRoot;

	/// <summary>
	/// Gets the game that contains the ship, or null if it is not contained by a game.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Gets the ship's deterministic random number generator.
	/// </summary>
	public FastRand Rand => Ship?.Rand ?? throw new InvalidOperationException("Not attached to a ship.");

	/// <summary>
	/// Called when this SceneComponent is about to be attached to a SceneNode.
	/// This method will be called after events are fired.
	/// </summary>
	protected sealed override void OnComponentAttaching(SceneNode node)
	{
		if (!(node is Ship ship))
		{
			throw new InvalidOperationException("Attempted to attach a ShipComponent to a non-ship node.");
		}
		OnShipComponentAttaching(ship);
		Ship = ship;
	}

	/// <summary>
	/// Called when this ShipComponent is about to be attached to a ship.
	/// This method will be called before events are fired.
	/// </summary>
	protected virtual void OnShipComponentAttaching(Ship ship)
	{
	}

	/// <summary>
	/// Called when this SceneComponent has been detached from a SceneNode.
	/// This method will be called before events are fired.
	/// </summary>
	protected sealed override void OnComponentDetached(SceneNode node)
	{
		Ship oldShip = Ship;
		Ship = null;
		OnShipComponentDetached(oldShip);
	}

	/// <summary>
	/// Called when this ShipComponent has been detached from a ship.
	/// This method will be called after events are fired.
	/// </summary>
	protected virtual void OnShipComponentDetached(Ship ship)
	{
	}
}
