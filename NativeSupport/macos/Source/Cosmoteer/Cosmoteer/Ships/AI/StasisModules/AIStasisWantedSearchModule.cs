using System;
using Cosmoteer.Modes.Career;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// An AI stasis module that searches within nearby wanted areas.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIStasisWantedSearchModule : AIStasisModule
{
	[Serialize(Optional = true)]
	private Vector2? _dest;

	private StasisSpawner.DestAvoidanceState _avoidState;

	/// <summary>
	/// Gets the rules for this AIStasisWantedSearchModule.
	/// </summary>
	public AIStasisWantedSearchModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIStasisWantedSearchModule with the specified rules.
	/// </summary>
	public AIStasisWantedSearchModule(AIStasisWantedSearchModuleRules rules)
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
		if (!alreadyActioned && sim.Mode is CareerSimModeManager mode && ship.Commands.CurConfirmedCommand is MoveCommand { Location: { } dest })
		{
			Circle? closestWantedSearchArea = mode.Wanted.GetClosestWantedSearchArea(ship.Metadata.PlayerIndex, ship.DetWorldCenter);
			if (closestWantedSearchArea.HasValue && closestWantedSearchArea.GetValueOrDefault().Contains(in dest))
			{
				_dest = dest;
				return true;
			}
		}
		_dest = null;
		return false;
	}

	/// <summary>
	/// Called when a ship in stasis with this module is leaving stasis.
	/// </summary>
	public override bool OnLeavingStasis(Ship ship, StasisSpawner spawner, bool alreadyActioned)
	{
		if (!alreadyActioned)
		{
			Vector2? dest = _dest;
			if (dest.HasValue)
			{
				Vector2 dest2 = dest.GetValueOrDefault();
				if (ship.Sim.Mode is CareerSimModeManager mode)
				{
					Circle? closestWantedSearchArea = mode.Wanted.GetClosestWantedSearchArea(spawner.ObjectAllegiance, spawner.Location);
					if (closestWantedSearchArea.HasValue && closestWantedSearchArea.GetValueOrDefault().Contains(in dest2))
					{
						ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), dest2, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
						return true;
					}
				}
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
		if (!(sim.Mode is CareerSimModeManager mode))
		{
			return false;
		}
		Circle? closestWantedSearchArea = mode.Wanted.GetClosestWantedSearchArea(spawner.ObjectAllegiance, spawner.Location);
		if (closestWantedSearchArea.HasValue)
		{
			Circle searchArea = closestWantedSearchArea.GetValueOrDefault();
			if (!_dest.HasValue || !searchArea.Contains(_dest.Value))
			{
				Vector2 dest = sim.Rand.PointInside(searchArea);
				sim.Mode.ClampAIDestination(null, ref dest);
				if (!sim.ShouldAIAvoidLocation(dest, Rules.AvoidableDoodadTags, Rules.AvoidableDoodadBuffer))
				{
					_dest = dest;
				}
			}
			if (_dest.HasValue)
			{
				float speed = parameters?.StasisSpeed ?? Rules.DefaultStasisSpeed;
				spawner.MoveTowards(_dest.Value, speed, sim, interval, Rules.AvoidableDoodadTags, nebulaPathfinding: true, ref _avoidState, Rules.AvoidableDoodadBuffer);
				if (spawner.Location == _dest.Value)
				{
					mode.Wanted.SwitchToSearching(spawner.ObjectAllegiance, spawner.Location);
					_dest = null;
				}
			}
			return true;
		}
		return false;
	}
}
