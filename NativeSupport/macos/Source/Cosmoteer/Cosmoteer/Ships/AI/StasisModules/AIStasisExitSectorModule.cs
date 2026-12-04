using System;
using System.Linq;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Ships.AI.StrategyModules;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Ships.AI.StasisModules;

/// <summary>
/// An AI stasis module that causes the ship to leave the sector.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AIStasisExitSectorModule : AIStasisModule
{
	private StasisSpawner.DestAvoidanceState _avoidState;

	/// <summary>
	/// Gets the rules for this.
	/// </summary>
	public AIStasisExitSectorModuleRules Rules { get; }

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
	/// Creates a new AIStasisExitSectorModule.
	/// </summary>
	public AIStasisExitSectorModule(AIStasisExitSectorModuleRules rules)
	{
		if (rules == null)
		{
			throw new ArgumentNullException("rules");
		}
		Rules = rules;
		IsActivated = rules.IsActivated;
	}

	/// <summary>
	/// Gets the integrity hash for this Stasis Module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		DestinationID.GetValueOrDefault().GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called to update the StasisSpawner to which this module is attached.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool StasisUpdate(SimRoot sim, StasisSpawner spawner, AIParameters? parameters, Time interval)
	{
		if (!IsActivated)
		{
			return false;
		}
		MetaShip? dest = MetaShip.GetInSim(sim, DestinationID);
		if (!dest.HasValue)
		{
			using TempList<MetaShip> dests = TempList<MetaShip>.Alloc();
			foreach (MetaFtlGate gate2 in FtlGate.GetGates(sim))
			{
				dests.Add(gate2.MetaShip);
			}
			dest = dests.MinBy((MetaShip d) => d.DetWorldCenter.DistanceSquaredTo(spawner.Location));
			DestinationID = dest?.UniqueID;
		}
		if (!dest.HasValue)
		{
			return false;
		}
		Vector2 destPoint = dest.Value.DetWorldBoundingCircle.ClampPoint(spawner.Location);
		float speed = parameters?.StasisSpeed ?? Rules.DefaultStasisSpeed;
		spawner.MoveTowards(destPoint, speed, sim, interval, Rules.AvoidableDoodadTags, nebulaPathfinding: true, ref _avoidState, Rules.AvoidableDoodadBuffer);
		if (spawner.Location == destPoint)
		{
			sim.EnqueueDeterministic(spawner.ReservedObjectID, () =>
			{
				sim.Stasis.RemoveStasisSpawner(spawner);
			});
		}
		return true;
	}

	/// <summary>
	/// Called after this module is created for a ship that is entering stasis.
	/// </summary>
	/// <param name="alreadyActioned">True if another stasis module already performed actions that should override this module's actions.</param>
	/// <returns>Whether this module performed any actions that should override other modules.</returns>
	public override bool OnEnteringStasis(Ship ship, StasisSpawner spawner, SimRoot sim, bool alreadyActioned)
	{
		ShipAI? aI = ship.AI;
		AIExitSectorModule esm = ((aI != null) ? aI.StrategyModules.OfType<AIExitSectorModule>().FirstOrDefault() : null);
		if (esm != null)
		{
			DestinationID = esm.DestinationID;
			IsActivated = esm.IsActivated;
		}
		return false;
	}

	/// <summary>
	/// Called when a ship in stasis with this module is leaving stasis.
	/// </summary>
	/// <param name="alreadyActioned">True if another stasis module already performed actions that should override this module's actions.</param>
	/// <returns>Whether this module performed any actions that should override other modules.</returns>
	public override bool OnLeavingStasis(Ship ship, StasisSpawner spawner, bool alreadyActioned)
	{
		foreach (AIExitSectorModule esm in ship.AI.StrategyModules.OfType<AIExitSectorModule>())
		{
			esm.DestinationID = DestinationID;
			esm.IsActivated = IsActivated;
		}
		if (!alreadyActioned)
		{
			ship.Physics.Body.LinearVelocity = Vector2.FromAngle(ship.DetWorldFlightDirection) * Rules.DefaultStasisSpeed;
			return true;
		}
		return false;
	}
}
