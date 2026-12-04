using System;
using Cosmoteer.Game;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// An AI stasis module that causes the ship to follow the fleet leader.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIStasisFollowFleetLeaderModule : AIStasisModule
{
	private StasisSpawner.DestAvoidanceState _avoidState;

	/// <summary>
	/// Gets the rules for this AIStasisFollowFleetLeaderModule.
	/// </summary>
	public AIStasisFollowFleetLeaderModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIStasisFollowFleetLeaderModule with the specified rules.
	/// </summary>
	public AIStasisFollowFleetLeaderModule(AIStasisFollowFleetLeaderModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
	}

	/// <summary>
	/// Called to update the StasisSpawner to which this module is attached.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool StasisUpdate(SimRoot sim, StasisSpawner spawner, AIParameters? parameters, Time interval)
	{
		ObjectID? objectID = parameters?.FleetLeader;
		ObjectID leaderID;
		if (objectID.HasValue)
		{
			leaderID = objectID.GetValueOrDefault();
			Vector2? vector = _GetLeaderLoc();
			if (vector.HasValue)
			{
				Vector2 leaderLoc = vector.GetValueOrDefault();
				float speed = parameters.StasisSpeed ?? Rules.DefaultStasisSpeed;
				spawner.MoveTowards(leaderLoc, speed, sim, interval, Rules.AvoidableDoodadTags, nebulaPathfinding: true, ref _avoidState, Rules.AvoidableDoodadBuffer);
				return true;
			}
			return false;
		}
		return false;
		Vector2? _GetLeaderLoc()
		{
			Ship leaderShip = sim.Ships[leaderID];
			if (leaderShip != null)
			{
				return leaderShip.DetWorldCenter;
			}
			return sim.Stasis[leaderID]?.Location;
		}
	}
}
