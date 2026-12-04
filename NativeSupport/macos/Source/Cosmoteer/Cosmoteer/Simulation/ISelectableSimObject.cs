using Cosmoteer.Game;
using Halfling.Geometry;

namespace Cosmoteer.Simulation;

/// <summary>
/// Exposes methods and properties that allow a SimObject to be selected with the select tool.
/// </summary>
internal interface ISelectableSimObject
{
	/// <summary>
	/// Gets the ObjectID that uniquely identifies this SimObject within the game simulation.
	/// </summary>
	ObjectID UniqueID { get; }

	/// <summary>
	/// Gets the world-relative selection rectangle that should be rendered when this object is selected.
	/// </summary>
	RotRect SelectionRect { get; }

	/// <summary>
	/// Returns whether this object intersects with the specified world-relative RotRect.
	/// </summary>
	bool IntersectsWith(RotRect rr);
}
