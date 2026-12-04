using System.Collections.Generic;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;

namespace Cosmoteer.Ships.Formations;

/// <summary>
/// The base class for ship formations.
/// </summary>
internal abstract class Formation
{
	/// <summary>
	/// Creates an MPEnqueueCommandsInput that puts the specified ships into formation.
	/// </summary>
	public abstract MPInput MakeFormationInput(IEnumerable<Ship> ships, CollisionAvoidanceFlags collisionAvoidance, bool playSound);
}
