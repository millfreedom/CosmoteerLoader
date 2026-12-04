using Cosmoteer.Game;
using Halfling.Scene2D;

namespace Cosmoteer.Simulation;

/// <summary>
/// A SceneNode with some additional convenience members implemented.
/// </summary>
internal class SimNode : SceneNode
{
	/// <summary>
	/// Gets the simulation that contains this object, or null if it is not contained by a simulation.
	/// </summary>
	public SimRoot? Sim => Root as SimRoot;

	/// <summary>
	/// Gets the game that contains this object, or null if it is not contained by a game.
	/// </summary>
	public GameRoot? Game => Sim?.Game;

	/// <summary>
	/// Creates a new SimNode.
	/// </summary>
	public SimNode(string name = "unnamed node")
		: base(name)
	{
	}
}
