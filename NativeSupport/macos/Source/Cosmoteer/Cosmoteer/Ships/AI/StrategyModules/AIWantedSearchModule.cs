using System;
using Cosmoteer.Modes.Career;
using Cosmoteer.Ships.Commands;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to search within nearby wanted areas.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIWantedSearchModule : AIStrategyModule
{
	/// <summary>
	/// Gets the rules for this AIWantedSearchModule.
	/// </summary>
	public AIWantedSearchModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIWantedSearchModule with the specified rules.
	/// </summary>
	public AIWantedSearchModule(AIWantedSearchModuleRules rules)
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
		if (!(ship.Sim.Mode is CareerSimModeManager mode))
		{
			return false;
		}
		Circle? closestWantedSearchArea = mode.Wanted.GetClosestWantedSearchArea(ship.Metadata.PlayerIndex, ship.DetWorldCenter);
		Circle searchArea;
		if (closestWantedSearchArea.HasValue)
		{
			searchArea = closestWantedSearchArea.GetValueOrDefault();
			if (!_HasValidSearchCommand())
			{
				Vector2 dest = ship.Rand.PointInside(searchArea);
				ship.Sim.Mode.ClampAIDestination(ship, ref dest);
				if (!ship.Sim.ShouldAIAvoidLocation(dest, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
				{
					ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), dest, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
				}
				if (ship.Sensors.DetWorldSightCircle.Contains(in dest))
				{
					mode.Wanted.SwitchToSearching(ship.Metadata.PlayerIndex, dest);
				}
			}
			return true;
		}
		return false;
		bool _HasValidSearchCommand()
		{
			if (ship.Commands.CurConfirmedCommand is MoveCommand { Location: { } loc } mc && searchArea.Contains(in loc))
			{
				return !mc.IsSatisfied();
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIWantedSearchModule(Rules);
	}
}
