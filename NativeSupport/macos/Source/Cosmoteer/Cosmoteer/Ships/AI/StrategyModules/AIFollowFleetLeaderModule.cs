using Cosmoteer.Game;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to follow its fleet leader.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIFollowFleetLeaderModule : AIStrategyModule
{
	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		ObjectID? objectID = ai.Parameters?.FleetLeader;
		Ship leaderShip;
		StasisSpawner leaderSS;
		if (objectID.HasValue)
		{
			ObjectID leaderID = objectID.GetValueOrDefault();
			SimRoot sim = ship.Sim;
			leaderShip = sim.Ships[leaderID];
			if (leaderShip != null)
			{
				Command leaderCmd = leaderShip.Commands.CurConfirmedCommand;
				if (leaderCmd != null)
				{
					leaderCmd.MatchArrivalTimesOfFormationFollowers = true;
				}
				if (!_HasValidFollowCommand())
				{
					ship.Commands.EnqueueCommand(new FollowCommand(ship, ship.Commands.AllocGlobalCommandID(), leaderShip, CollisionAvoidanceFlags.All, isTentative: false)
					{
						RotationMode = FollowRotationMode.TargetRotationRelative,
						Rotation = (float)leaderShip.FlightDirection - ship.FlightDirection
					}, append: false, confirmed: true);
				}
				return true;
			}
			leaderSS = sim.Stasis[leaderID];
			if (leaderSS != null)
			{
				if (!_HasValidMoveCommand())
				{
					ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), leaderSS.Location, null, CollisionAvoidanceFlags.All, isTentative: false), append: false, confirmed: true);
				}
				return true;
			}
			return false;
		}
		return false;
		bool _HasValidFollowCommand()
		{
			if (ship.Commands.CurConfirmedCommand is FollowCommand fc)
			{
				return fc.Target == leaderShip;
			}
			return false;
		}
		bool _HasValidMoveCommand()
		{
			if (ship.Commands.CurConfirmedCommand is MoveCommand { Location: var location })
			{
				Vector2 v = leaderSS.Location;
				if (!location.HasValue)
				{
					return false;
				}
				return location.GetValueOrDefault() == v;
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIFollowFleetLeaderModule();
	}
}
