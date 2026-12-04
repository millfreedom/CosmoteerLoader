using Cosmoteer.Game;

namespace Cosmoteer.Simulation;

/// <summary>
/// Exposes a method that allows a SimObject to delete itself.
/// </summary>
internal interface IDeletableSimObject
{
	/// <summary>
	/// Gets the ObjectID that uniquely identifies this SimObject within the game simulation.
	/// </summary>
	ObjectID UniqueID { get; }

	/// <summary>
	/// Causes this object to remove itself from the game simulation.
	/// </summary>
	void DeleteSelf();
}
