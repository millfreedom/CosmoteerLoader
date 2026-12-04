using System;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to patrol in a circular area around the ship's spawn location or world origin.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIAreaPatrolModule : AIStrategyModule
{
	/// <summary>
	/// Gets the rules for this AIAreaPatrolModule.
	/// </summary>
	public AIAreaPatrolModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIAreaPatrolModule with the specified rules.
	/// </summary>
	public AIAreaPatrolModule(AIAreaPatrolModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		SimRoot sim = ship.Sim;
		Vector2 origin = ai.PreferredOrigin;
		float radius = ai.Parameters?.PatrolRadius ?? Rules.DefaultPatrolRadius;
		Circle patrolArea = new Circle(in origin, radius);
		float? minRadius = ai.Parameters?.MinPatrolRadius;
		if (!_HasValidPatrolCommand())
		{
			Vector2 dest = ship.Rand.PointInside(patrolArea);
			sim.Mode.ClampAIDestination(ship, ref dest);
			bool minRadiusCheck = true;
			if (minRadius.HasValue)
			{
				Circle minRadiusCircle = new Circle(in origin, minRadius.Value);
				minRadiusCheck = minRadiusCircle.Contains(ship.DetWorldCenter) || !new Line(ship.DetWorldCenter, in dest).IntersectsWith(in minRadiusCircle);
			}
			if (minRadiusCheck && _IsValidPatrolLoc(dest))
			{
				if (ship.Commands.CurConfirmedCommand is MoveCommand mc)
				{
					mc.Location = dest;
				}
				else
				{
					ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), dest, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
				}
			}
		}
		return true;
		bool _HasValidPatrolCommand()
		{
			if (ship.Commands.CurConfirmedCommand is MoveCommand { Location: { } loc } mc2 && patrolArea.Contains(in loc) && _IsValidPatrolLoc(loc))
			{
				return !mc2.IsSatisfied();
			}
			return false;
		}
		bool _IsValidPatrolLoc(Vector2 point)
		{
			if (!sim.ShouldAIAvoidLocation(point, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
			{
				if (ship.Sensors.DetWorldSightCircle.Contains(in point))
				{
					return !sim.Ships.DetHasIntersectingWith(new Circle(in point, ship.WorldBoundingRadius), approximate: true);
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIAreaPatrolModule(Rules);
	}
}
