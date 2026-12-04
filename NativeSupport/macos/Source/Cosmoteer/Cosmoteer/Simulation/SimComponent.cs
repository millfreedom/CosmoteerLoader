using System;
using Cosmoteer.Game;
using Halfling.Random;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// The base class for simulation components that are permanently attached to the SimRoot.
/// </summary>
internal abstract class SimComponent : SceneComponent
{
	/// <summary>
	/// Gets the SimRoot to which this component is attached.
	/// </summary>
	public SimRoot Sim { get; }

	/// <summary>
	/// Gets the GameRoot that owns the simulation, if any.
	/// </summary>
	public GameRoot? Game => Sim.Game;

	/// <summary>
	/// Gets the simulation's deterministic random number generator.
	/// </summary>
	public FastRand Rand => Sim.Rand;

	/// <summary>
	/// Initializes a new SimComponent that attaches itself to the specified SimRoot.
	/// </summary>
	protected SimComponent(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		Sim = sim;
	}
}
