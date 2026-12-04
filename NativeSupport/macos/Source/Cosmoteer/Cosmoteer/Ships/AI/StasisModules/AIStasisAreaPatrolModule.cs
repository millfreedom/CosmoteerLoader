using System;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// An AI stasis module that causes the ship to patrol in a circular area around the ship's spawn location or world origin.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIStasisAreaPatrolModule : AIStasisModule
{
	[Serialize(Optional = true)]
	private Vector2? _origin;

	[Serialize(Optional = true)]
	private Vector2? _dest;

	private StasisSpawner.DestAvoidanceState _avoidState;

	/// <summary>
	/// Gets the rules for this AIStasisAreaPatrolModule.
	/// </summary>
	public AIStasisAreaPatrolModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIStasisAreaPatrolModule with the specified rules.
	/// </summary>
	public AIStasisAreaPatrolModule(AIStasisAreaPatrolModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Called after this module is created for a ship that is entering stasis.
	/// </summary>
	public override bool OnEnteringStasis(Ship ship, StasisSpawner spawner, SimRoot sim, bool alreadyActioned)
	{
		_origin = ship.AI.PreferredOrigin;
		if (!alreadyActioned && ship.Commands.CurConfirmedCommand is MoveCommand { Location: { } dest })
		{
			_dest = dest;
			return true;
		}
		_dest = null;
		return false;
	}

	/// <summary>
	/// Called when a ship in stasis with this module is leaving stasis.
	/// </summary>
	public override bool OnLeavingStasis(Ship ship, StasisSpawner spawner, bool alreadyActioned)
	{
		Vector2? origin = _origin;
		if (origin.HasValue)
		{
			Vector2 origin2 = origin.GetValueOrDefault();
			ship.AI.Origin = origin2;
		}
		if (!alreadyActioned)
		{
			origin = _dest;
			if (origin.HasValue)
			{
				Vector2 dest = origin.GetValueOrDefault();
				ship.Physics.Body.LinearVelocity = Vector2.FromAngle(ship.DetWorldFlightDirection) * Rules.DefaultStasisSpeed;
				ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), dest, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Called to update the StasisSpawner to which this module is attached.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool StasisUpdate(SimRoot sim, StasisSpawner spawner, AIParameters? parameters, Time interval)
	{
		AIParameters parameters2 = parameters;
		AIStasisAreaPatrolModule aIStasisAreaPatrolModule = this;
		SimRoot sim2 = sim;
		StasisSpawner spawner2 = spawner;
		Vector2 valueOrDefault = _origin.GetValueOrDefault();
		Vector2 vector;
		if (!_origin.HasValue)
		{
			valueOrDefault = parameters2?.PatrolOrigin ?? spawner2.Location;
			_origin = valueOrDefault;
			vector = valueOrDefault;
		}
		else
		{
			vector = valueOrDefault;
		}
		Vector2 origin = vector;
		if (_dest.HasValue)
		{
			valueOrDefault = spawner2.Location;
			Vector2? dest = _dest;
			if (!dest.HasValue || !(valueOrDefault == dest.GetValueOrDefault()))
			{
				goto IL_00d7;
			}
		}
		_dest = _PickNewPatrolDestination();
		goto IL_00d7;
		IL_00d7:
		if (_dest.HasValue)
		{
			float speed = parameters2?.StasisSpeed ?? Rules.DefaultStasisSpeed;
			spawner2.MoveTowards(_dest.Value, speed, sim2, interval, Rules.AvoidableDoodadTags, nebulaPathfinding: true, ref _avoidState, Rules.AvoidableDoodadBuffer);
		}
		return true;
		Vector2? _PickNewPatrolDestination()
		{
			float radius = parameters2?.PatrolRadius ?? Rules.DefaultPatrolRadius;
			float? minRadius = parameters2?.MinPatrolRadius;
			Circle patrolArea = new Circle(in origin, radius);
			Vector2 dest2 = sim2.Rand.PointInside(patrolArea);
			if (minRadius.HasValue)
			{
				Circle minRadiusCircle = new Circle(in origin, minRadius.Value);
				if (!minRadiusCircle.Contains(spawner2.Location) && new Line(spawner2.Location, in dest2).IntersectsWith(in minRadiusCircle))
				{
					return null;
				}
			}
			sim2.Mode.ClampAIDestination(null, ref dest2);
			if (!sim2.ShouldAIAvoidLocation(dest2, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
			{
				return dest2;
			}
			return null;
		}
	}
}
