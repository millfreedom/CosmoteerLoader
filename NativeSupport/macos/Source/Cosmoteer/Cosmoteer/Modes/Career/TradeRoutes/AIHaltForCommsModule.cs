using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Simulation;
using Halfling;
using Halfling.Geometry;
using Halfling.Serialization;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// An AI strategy modules that causes the ship to halt movement whenever it has an open comms channel with a player ship.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIHaltForCommsModule : AIStrategyModule
{
	/// <summary>
	/// Gets the rules for this AIHaltForCommsModule;
	/// </summary>
	public AIHaltForCommsModuleRules Rules { get; }

	/// <summary>
	/// Creates a new AIHaltForCommsModule.
	/// </summary>
	public AIHaltForCommsModule(AIHaltForCommsModuleRules rules)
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
		CareerSimModeManager mode = (CareerSimModeManager)sim.Mode;
		TradeRoutesManager trm = mode.TradeRoutes;
		if (_ShouldHalt())
		{
			if (ship.Commands.CurConfirmedCommand != null)
			{
				ship.Commands.Clear();
			}
			return true;
		}
		return false;
		bool _ShouldHalt()
		{
			Command c = ship.Commands.CurConfirmedCommand;
			if (c != null)
			{
				Vector2 detWorldCenter = ship.DetWorldCenter;
				(Vector2, Direction?) destination = c.GetDestination();
				if (detWorldCenter.DistanceSquaredTo(in destination.Item1) <= trm.Rules.DestinationReachedDistance.Squared())
				{
					return false;
				}
			}
			if (mode.OpenComms.TryGetValue(ship, out HashSet<Ship> callers) && callers.Count > 0)
			{
				return true;
			}
			if (Rules.HaltForTrade)
			{
				if (ship.Resources.HasPendingPrePurchasedResources)
				{
					return true;
				}
				if (ResourceTransferJob.HasManualTransferJobsFor(ship, MPValueType.Confirmed, (ResourceTransferJob j) => j.TradeType != TradeType.None))
				{
					return true;
				}
				if (ship.Crew.OffShipAssigned.Count > 0)
				{
					return true;
				}
				if (ship.Crew.OnShipUnassigned.Any())
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIHaltForCommsModule(Rules);
	}
}
