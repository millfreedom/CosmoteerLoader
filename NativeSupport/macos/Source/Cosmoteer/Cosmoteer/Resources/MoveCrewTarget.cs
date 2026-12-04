using System;
using Cosmoteer.Crew;
using Cosmoteer.Ships;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Serialization;

namespace Cosmoteer.Resources;

/// <summary>
/// Implements ITarget as of MoveCrew
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class MoveCrewTarget : ITarget
{
	/// <summary>
	/// Gets the MoveCrew being collected.
	/// </summary>
	public SpaceCrew SpaceCrew => CrewSoul.SpaceCrew ?? throw new InvalidOperationException("CrewSoul.SpaceCrew is null.");

	[Serialize]
	public CrewSoul CrewSoul { get; private set; }

	/// <summary>
	/// Gets the target's deterministic world-relative center.
	/// </summary>
	Vector2 ITarget.DetWorldCenter => ((ITarget)SpaceCrew).DetWorldCenter;

	/// <summary>
	/// Gets the target's visually-interpolated world-relative center.
	/// </summary>
	Vector2 ITarget.WorldCenter => ((ITarget)SpaceCrew).WorldCenter;

	/// <summary>
	/// Gets the target's deterministic world-relative rotation.
	/// </summary>
	Direction ITarget.DetWorldRotation => ((ITarget)SpaceCrew).DetWorldRotation;

	/// <summary>
	/// Gets the target's visually-interpolated world-relative rotation.
	/// </summary>
	Direction ITarget.WorldRotation => ((ITarget)SpaceCrew).WorldRotation;

	/// <summary>
	/// Gets the target's world-relative velocity.
	/// </summary>
	Vector2 ITarget.WorldVelocity => ((ITarget)SpaceCrew).WorldVelocity;

	/// <summary>
	/// Gets the target's angular velocity.
	/// </summary>
	Angle ITarget.AngularVelocity => ((ITarget)SpaceCrew).AngularVelocity;

	/// <summary>
	/// Gets the target's current world-relative acceleration.
	/// </summary>
	Vector2 ITarget.WorldAcceleration => ((ITarget)SpaceCrew).WorldAcceleration;

	/// <summary>
	/// Gets the target's current world-relative angular acceleration.
	/// </summary>
	Angle ITarget.AngularAcceleration => ((ITarget)SpaceCrew).AngularAcceleration;

	/// <summary>
	/// Gets the target's world-relative center of mass.
	/// </summary>
	Vector2 ITarget.WorldCenterOfMass => ((ITarget)SpaceCrew).WorldCenterOfMass;

	/// <summary>
	/// Gets the linear drag acting on the target.
	/// </summary>
	ILinearDragSolver? ITarget.LinearDragSolver => ((ITarget)SpaceCrew).LinearDragSolver;

	/// <summary>
	/// Gets the angular drag acting on the target.
	/// </summary>
	IAngularDragSolver? ITarget.AngularDragSolver => ((ITarget)SpaceCrew).AngularDragSolver;

	/// <summary>
	/// Gets the simulation in which this target exists.
	/// </summary>
	SimRoot? ITarget.Sim => ((ITarget)SpaceCrew).Sim;

	/// <summary>
	/// Gets the ship of which this target is a a subset. This can be null.
	/// </summary>
	Ship? ITarget.Ship
	{
		get
		{
			if (CrewSoul.SpaceCrew == null)
			{
				return null;
			}
			return ((ITarget)SpaceCrew).Ship;
		}
	}

	/// <summary>
	/// Gets the object to use for determining whether multiple weapons share the same target.
	/// </summary>
	object ITarget.OverlappingTargetKey => SpaceCrew;

	/// <summary>
	/// Gets whether this target is inside a nebula that hides it to outside observers not within the same index.
	/// </summary>
	int? ITarget.IsHiddenToSight => SpaceCrew.IsHiddenToSight;

	/// <summary>
	/// Creates a new MoveCrewTarget.
	/// </summary>
	public MoveCrewTarget(SpaceCrew spaceCrew)
	{
		if (spaceCrew == null)
		{
			throw new ArgumentNullException("spaceCrew");
		}
		CrewSoul = spaceCrew.Soul;
	}

	/// <summary>
	/// Checks if the move crew target is a viable target for the specified ship.
	/// </summary>
	public static bool IsViableTarget(Ship ship, SpaceCrew spaceCrew)
	{
		if (ship.IsAlliesWith(spaceCrew.Soul.PlayerIndex) && spaceCrew.Soul.HomeShip != null)
		{
			if (spaceCrew.Soul.Job != null)
			{
				return spaceCrew.Soul.Job.CanAssistWithManipulator(spaceCrew);
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this target exists in the specified simulation.
	/// </summary>
	bool ITarget.ExistsInSim(SimRoot? sim, bool allowNullSim)
	{
		if (sim == null && !allowNullSim)
		{
			return false;
		}
		if (CrewSoul.SpaceCrew != null)
		{
			return SpaceCrew.Sim == sim;
		}
		return false;
	}

	/// <summary>
	/// Returns whether this target can be attacked by the specified ship.
	/// </summary>
	/// <param name="allowSelfTarget">If true, the ship can target itself if the game mode allows ships to target same-player ships.</param>
	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		return IsViableTarget(ship, SpaceCrew);
	}

	/// <summary>
	/// Returns whether this target is enemies with the specified ship.
	/// </summary>
	bool ITarget.IsEnemiesWith(Ship ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether this target is within sight of any of the specified team's ships.
	/// </summary>
	bool ITarget.IsWithinSightOfTeam(int team)
	{
		return ((ITarget)SpaceCrew).IsWithinSightOfTeam(team);
	}

	/// <summary>
	/// Returns whether this target is within radar range of any of the specified team's ships.
	/// </summary>
	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return ((ITarget)SpaceCrew).IsWithinRadarOfTeam(team);
	}
}
