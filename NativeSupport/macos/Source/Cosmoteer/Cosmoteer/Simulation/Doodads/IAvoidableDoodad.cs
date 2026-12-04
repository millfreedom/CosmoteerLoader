using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Generators.Simulation;
using Halfling.Geometry;

namespace Cosmoteer.Simulation.Doodads;

/// <summary>
/// Exposes members that need to be implemented by doodads that should be avoided by ships.
/// </summary>
internal interface IAvoidableDoodad
{
	/// <summary>
	/// Gets the circular area that ships should avoid.
	/// </summary>
	Circle WorldCircle { get; }

	/// <summary>
	/// Gets the mass of this doodad.
	/// </summary>
	float Mass { get; }

	/// <summary>
	/// Gets the velocity at which this doodad is moving.
	/// </summary>
	Vector2 LinearVelocity { get; }

	/// <summary>
	/// Returns whether this doodad matches any of the specified tags.
	/// </summary>
	bool MatchesTags(HashSet<ID<SimObjectSpawner>>? tags);
}
