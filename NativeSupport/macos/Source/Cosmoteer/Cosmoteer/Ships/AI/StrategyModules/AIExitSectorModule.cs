using System;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StrategyModules;

/// <summary>
/// An AI strategy module that causes the ship to fly to flt gates to leave asap
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIExitSectorModule : AIStrategyModule
{
	[Serialize(Optional = true)]
	private Time? _ftlRemoveAt;

	/// <summary>
	/// Gets or sets the ID of the FTL gate to which the ship is flying.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? DestinationID { get; set; }

	/// <summary>
	/// Gets or sets if the exit module is currently in use.  If not, we just return false early
	/// </summary>
	[Serialize(Optional = true)]
	public bool IsActivated { get; set; }

	/// <summary>
	/// Creates a new AIExitSectorModule.
	/// </summary>
	public AIExitSectorModule(AIExitSectorModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		IsActivated = rules.IsActivated;
	}

	public AIExitSectorModule()
	{
	}

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		DestinationID.GetValueOrDefault().GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		if (!IsActivated)
		{
			return false;
		}
		SimRoot sim = ship.Sim;
		Time? ftlRemoveAt = _ftlRemoveAt;
		if (ftlRemoveAt.HasValue)
		{
			Time ftlRemoveAt2 = ftlRemoveAt.GetValueOrDefault();
			if (sim.LogicalTime >= ftlRemoveAt2)
			{
				sim.EnqueueDeterministic(ship.UniqueID, () =>
				{
					sim.Ships.Remove(ship, dispose: true, handleLostShip: false);
				});
			}
			return true;
		}
		MetaShip? dest = MetaShip.GetInSim(sim, DestinationID);
		if (!dest.HasValue)
		{
			using TempList<MetaShip> dests = TempList<MetaShip>.Alloc();
			foreach (MetaFtlGate gate2 in FtlGate.GetGates(sim))
			{
				dests.Add(gate2.MetaShip);
			}
			dest = dests.MinBy((MetaShip d) => d.DetWorldCenter.DistanceSquaredTo(ship.DetWorldCenter));
			DestinationID = dest?.UniqueID;
		}
		if (!dest.HasValue)
		{
			return false;
		}
		Ship physicalShip = dest.Value.Ship;
		if (physicalShip != null)
		{
			UpdateForPhysicalGate(sim, ship, physicalShip);
		}
		else
		{
			StasisSpawner spawner = dest.Value.Spawner;
			UpdateForStasisGate(ship, spawner);
		}
		return true;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AIExitSectorModule
		{
			DestinationID = DestinationID,
			IsActivated = IsActivated
		};
	}

	/// <summary>
	/// Updates the AI when its current destination is a physical FTL gate.
	/// </summary>
	private void UpdateForPhysicalGate(SimRoot sim, Ship ship, Ship gateShip)
	{
		if (ship.Commands.CurConfirmedCommand is FtlGateJumpCommand fjc && fjc.Target == gateShip)
		{
			if (fjc.PreparingToJump && ship.Ftl.IsReadyToJump)
			{
				ship.Renderer.AnimateFtlJumpOut(gateShip.WorldFlightDirection, gateShip);
				_ftlRemoveAt = sim.LogicalTime + ship.Rules.FtlEffects.TotalDuration;
			}
		}
		else
		{
			ship.Commands.EnqueueCommand(new FtlGateJumpCommand(ship, ship.Commands.AllocGlobalCommandID(), gateShip, CollisionAvoidanceFlags.All, isTentative: false, waitForCrew: true), append: false, confirmed: true);
			_ftlRemoveAt = null;
		}
	}

	/// <summary>
	/// Updates the AI when its current destination is a StasisSpawner for an FTL gate.
	/// </summary>
	private void UpdateForStasisGate(Ship ship, StasisSpawner gateSpawner)
	{
		if (ship.Commands.CurConfirmedCommand is MoveCommand { TargetObjectID: var targetObjectID } && targetObjectID == gateSpawner.ReservedObjectID)
		{
			if (ship.DetWorldCenter == gateSpawner.Location)
			{
				_ftlRemoveAt = 0f;
			}
		}
		else
		{
			ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), gateSpawner.Location, null, CollisionAvoidanceFlags.All, isTentative: false, forceDestinationRotation: false, waitForCrew: true)
			{
				TargetObjectID = gateSpawner.ReservedObjectID
			}, append: false, confirmed: true);
			_ftlRemoveAt = null;
		}
	}
}
