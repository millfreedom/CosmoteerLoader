using Cosmoteer.Game;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation;
using Halfling.Random;

namespace Cosmoteer.Ships;

internal interface IPartComponent<out TPart>
{
	/// <summary>
	/// Gets the part that contains this part component.
	/// </summary>
	TPart? Part { get; }

	/// <summary>
	/// Gets the ship that contains the part containing this part component.
	/// </summary>
	Ship? Ship { get; }

	/// <summary>
	/// Gets the simulation containing the ship that contains this part component.
	/// </summary>
	SimRoot? Sim { get; }

	/// <summary>
	/// Gets the game containing the ship that contains this part component.
	/// </summary>
	GameRoot? Game { get; }

	/// <summary>
	/// Gets the ship's random number generator.
	/// </summary>
	Rand Rand { get; }

	/// <summary>
	/// Gets the rules for this part component.
	/// </summary>
	PartComponentRules Rules { get; }
}
