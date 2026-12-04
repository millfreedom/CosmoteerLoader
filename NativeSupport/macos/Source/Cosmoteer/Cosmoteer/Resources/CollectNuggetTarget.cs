using System;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Physics2D.Dynamics.Drag;
using Halfling.Serialization;

namespace Cosmoteer.Resources;

/// <summary>
/// Implements ITarget as a pair of nugget and destination sink.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class CollectNuggetTarget : ITarget
{
	/// <summary>
	/// Gets the resource Nugget being collected.
	/// </summary>
	[Serialize]
	public Nugget Nugget { get; private set; }

	/// <summary>
	/// Gets the sink to which the nugget is being delivered.
	/// </summary>
	[Serialize]
	public IResourceSink Sink { get; private set; }

	/// <summary>
	/// Gets the target's deterministic world-relative center.
	/// </summary>
	Vector2 ITarget.DetWorldCenter => ((ITarget)Nugget).DetWorldCenter;

	/// <summary>
	/// Gets the target's visually-interpolated world-relative center.
	/// </summary>
	Vector2 ITarget.WorldCenter => ((ITarget)Nugget).WorldCenter;

	/// <summary>
	/// Gets the target's deterministic world-relative rotation.
	/// </summary>
	Direction ITarget.DetWorldRotation => ((ITarget)Nugget).DetWorldRotation;

	/// <summary>
	/// Gets the target's visually-interpolated world-relative rotation.
	/// </summary>
	Direction ITarget.WorldRotation => ((ITarget)Nugget).WorldRotation;

	/// <summary>
	/// Gets the target's world-relative velocity.
	/// </summary>
	Vector2 ITarget.WorldVelocity => ((ITarget)Nugget).WorldVelocity;

	/// <summary>
	/// Gets the target's angular velocity.
	/// </summary>
	Angle ITarget.AngularVelocity => ((ITarget)Nugget).AngularVelocity;

	/// <summary>
	/// Gets the target's current world-relative acceleration.
	/// </summary>
	Vector2 ITarget.WorldAcceleration => ((ITarget)Nugget).WorldAcceleration;

	/// <summary>
	/// Gets the target's current world-relative angular acceleration.
	/// </summary>
	Angle ITarget.AngularAcceleration => ((ITarget)Nugget).AngularAcceleration;

	/// <summary>
	/// Gets the target's world-relative center of mass.
	/// </summary>
	Vector2 ITarget.WorldCenterOfMass => ((ITarget)Nugget).WorldCenterOfMass;

	/// <summary>
	/// Gets the linear drag acting on the target.
	/// </summary>
	ILinearDragSolver? ITarget.LinearDragSolver => ((ITarget)Nugget).LinearDragSolver;

	/// <summary>
	/// Gets the angular drag acting on the target.
	/// </summary>
	IAngularDragSolver? ITarget.AngularDragSolver => ((ITarget)Nugget).AngularDragSolver;

	/// <summary>
	/// Gets the simulation in which this target exists.
	/// </summary>
	SimRoot? ITarget.Sim => ((ITarget)Nugget).Sim;

	/// <summary>
	/// Gets the ship of which this target is a a subset. This can be null.
	/// </summary>
	Ship? ITarget.Ship => ((ITarget)Nugget).Ship;

	/// <summary>
	/// Gets whether this target is currently hidden inside a nebula.
	/// </summary>
	int? ITarget.IsHiddenToSight => ((ITarget)Nugget).IsHiddenToSight;

	/// <summary>
	/// Gets the object to use for determining whether multiple weapons share the same target.
	/// </summary>
	object ITarget.OverlappingTargetKey => Nugget;

	/// <summary>
	/// Creates a new CollectNuggetTarget.
	/// </summary>
	public CollectNuggetTarget(Nugget nugget, IResourceSink sink)
	{
		if (nugget == null)
		{
			throw new ArgumentNullException("nugget");
		}
		if (sink == null)
		{
			throw new ArgumentNullException("sink");
		}
		Nugget = nugget;
		Sink = sink;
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
		if (Nugget.Sim == sim && Sink.Sim == sim)
		{
			return !IsSinkBlocked(Sink);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this target can be attacked by the specified ship.
	/// </summary>
	/// <param name="allowSelfTarget">If true, the ship can target itself if the game mode allows ships to target same-player ships.</param>
	bool ITarget.CanBeAttackedBy(Ship ship, bool allowSelfTarget)
	{
		if (Sink.Ship == ship)
		{
			return ResourceTransferJob.GetTransferJobsFor(Nugget, MPValueType.Confirmed).Any((ResourceTransferJob rtj) => rtj.Sink == Sink);
		}
		return false;
	}

	/// <summary>
	/// Returns whether this target is enemies with the specified ship.
	/// </summary>
	bool ITarget.IsEnemiesWith(Ship ship)
	{
		return ((ITarget)Nugget).IsEnemiesWith(ship);
	}

	/// <summary>
	/// Returns whether this target is within sight of any of the specified team's ships.
	/// </summary>
	bool ITarget.IsWithinSightOfTeam(int team)
	{
		return ((ITarget)Nugget).IsWithinSightOfTeam(team);
	}

	/// <summary>
	/// Returns whether this target is within radar range of any of the specified team's ships.
	/// </summary>
	bool ITarget.IsWithinRadarOfTeam(int team)
	{
		return ((ITarget)Nugget).IsWithinRadarOfTeam(team);
	}

	/// <summary>
	/// Returns whether delivery of nuggets to the specified sink is currently blocked.
	/// </summary>
	public static bool IsSinkBlocked(IResourceSink sink)
	{
		if (sink is QueuedPartConstruction.PartConstructionSink pcs)
		{
			QueuedPartConstruction qpc = pcs.Ship.ConstructionManager.GetQueuedConstruction(pcs.Owner.Part);
			if (qpc != null)
			{
				return qpc.IsBlocked;
			}
		}
		return false;
	}
}
