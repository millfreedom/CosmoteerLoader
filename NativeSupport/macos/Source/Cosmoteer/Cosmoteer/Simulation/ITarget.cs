using Cosmoteer.Ships;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics.Drag;

namespace Cosmoteer.Simulation;

/// <summary>
/// Exposes methods and properties that allow information about an object targetted by a weapon to be retrieved.
/// </summary>
internal interface ITarget
{
	/// <summary>
	/// Gets the target's deterministic world-relative center.
	/// </summary>
	Vector2 DetWorldCenter { get; }

	/// <summary>
	/// Gets the target's visually-interpolated world-relative center.
	/// </summary>
	Vector2 WorldCenter { get; }

	/// <summary>
	/// Gets the target's deterministic world-relative rotation.
	/// </summary>
	Direction DetWorldRotation { get; }

	/// <summary>
	/// Gets the target's visually-interpolated world-relative rotation.
	/// </summary>
	Direction WorldRotation { get; }

	/// <summary>
	/// Gets the target's world-relative velocity.
	/// </summary>
	Vector2 WorldVelocity { get; }

	/// <summary>
	/// Gets the target's angular velocity.
	/// </summary>
	Angle AngularVelocity { get; }

	/// <summary>
	/// Gets the target's current world-relative acceleration.
	/// </summary>
	Vector2 WorldAcceleration { get; }

	/// <summary>
	/// Gets the target's current world-relative angular acceleration.
	/// </summary>
	Angle AngularAcceleration { get; }

	/// <summary>
	/// Gets the target's world-relative center of mass.
	/// </summary>
	Vector2 WorldCenterOfMass { get; }

	/// <summary>
	/// Gets the target's linear drag solver.
	/// </summary>
	ILinearDragSolver? LinearDragSolver { get; }

	/// <summary>
	/// Gets the target's angular drag solver.
	/// </summary>
	IAngularDragSolver? AngularDragSolver { get; }

	/// <summary>
	/// Gets the simulation in which this target exists.
	/// </summary>
	SimRoot? Sim { get; }

	/// <summary>
	/// Gets the ship of which this target is a a subset. This can be null.
	/// </summary>
	Ship? Ship { get; }

	/// <summary>
	/// Gets the object to use for determining whether multiple weapons share the same target.
	/// </summary>
	object OverlappingTargetKey => this;

	/// <summary>
	/// Gets whether this target's ship should always be treated as the explicit target ship.
	/// </summary>
	bool AlwaysTreatAsExplicitTarget => false;

	/// <summary>
	/// Gets whether this target is inside a nebula that hides it to outside observers not within the same index.
	/// </summary>
	int? IsHiddenToSight { get; }

	/// <summary>
	/// Returns whether this target exists in the specified simulation.
	/// </summary>
	bool ExistsInSim(SimRoot? sim, bool allowNullSim = false);

	/// <summary>
	/// Returns whether this target can be attacked by the specified ship.
	/// </summary>
	/// <param name="allowSelfTarget">If true, the ship can target itself if the game mode allows ships to target same-player ships.</param>
	bool CanBeAttackedBy(Ship ship, bool allowSelfTarget = false);

	/// <summary>
	/// Returns whether this target is enemies with the specified ship.
	/// </summary>
	bool IsEnemiesWith(Ship ship);

	/// <summary>
	/// Returns whether this target is within sight of any of the specified team's ships.
	/// </summary>
	bool IsWithinSightOfTeam(int team);

	/// <summary>
	/// Returns whether this target is within radar range of any of the specified team's ships.
	/// </summary>
	bool IsWithinRadarOfTeam(int team);
}
