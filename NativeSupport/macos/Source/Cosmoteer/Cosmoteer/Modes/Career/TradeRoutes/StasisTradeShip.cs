using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling.Geometry;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Represents a trade ship within the stasis system.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TradeShip")]
[TrackMultipleReferences]
[SerialBaseType]
internal class StasisTradeShip : StasisShipSpawner
{
	[Serialize(Optional = true)]
	private Time? _tradeTimeRemaining;

	private DestAvoidanceState _avoidState;

	/// <summary>
	/// The rules ID of the trade ship to spawn.
	/// </summary>
	[Serialize]
	public ID<TradeShipRules> RulesID
	{
		get;
		[MemberNotNull("Rules")]
		private set
		{
			field = value;
			if (GameApp.Rules.CareerMode.TradeShips.TryGetValue(value, out TradeShipRules rules))
			{
				Rules = rules;
				Rules.BeginLoadTradeMetrics();
				return;
			}
			throw new DeserializeAsNullException();
		}
	}

	/// <summary>
	/// Gets the TradeShipRules.
	/// </summary>
	public TradeShipRules Rules { get; private set; }

	/// <summary>
	/// Gets or sets the ID of the station or FTL gate to which the trade ship is flying.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? DestinationID { get; set; }

	/// <summary>
	/// Gets whether this StasisSpawner's StasisUpdate() method should be called while it is active.
	/// If desired, this must be true *before* being added to the SimStasisManager and must not become false until removed.
	/// </summary>
	public override bool EnableStasisUpdating => true;

	/// <summary>
	/// Creates a new StasisTradeShip.
	/// </summary>
	public StasisTradeShip(SimRoot sim, ID<TradeShipRules> id, Vector2 loc, Direction flightDir, int playerIndex, MetaShip? destination, ulong seed)
		: base(sim, GameApp.Rules.CareerMode.TradeShips[id].ShipID, loc, SpawnedShipFeatures.None, seed)
	{
		RulesID = id;
		AI = Rules.AI;
		Direction = flightDir;
		ObjectAllegiance = playerIndex;
		DestinationID = destination?.UniqueID;
		RememberResourcesAndCrew = Rules.RememberResourcesAndCrew;
	}

	/// <summary>
	/// Gets the integrity hash for this StasisSpawner.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		RulesID.GetIntegrityHash(iHash);
		ObjectAllegiance.GetIntegrityHash(iHash);
		DestinationID.GetValueOrDefault().GetIntegrityHash(iHash);
	}

	/// <summary>
	/// If EnableStasisUpdating is true, then this will be called every stasis tick while active in the SimStasisManager.
	/// </summary>
	public override void StasisUpdate(SimRoot sim, Time interval)
	{
		TradeRoutesManager trm = ((CareerSimModeManager)sim.Mode).TradeRoutes;
		MetaShip? dest = MetaShip.GetInSim(sim, DestinationID);
		if (!dest.HasValue || !trm.IsValidTradeDestination(dest.Value))
		{
			dest = trm.PickNextTradeDestination(dest);
			DestinationID = dest?.UniqueID;
		}
		if (!dest.HasValue)
		{
			return;
		}
		Vector2 destPoint = dest.Value.DetWorldBoundingCircle.ClampPoint(Location);
		MoveTowards(destPoint, Rules.StasisSpeed, sim, interval, Rules.AvoidableDoodadTags, nebulaPathfinding: true, ref _avoidState, Rules.AvoidableDoodadBuffer);
		if (Location == destPoint)
		{
			if (MetaFtlGate.GetGate(dest.Value).HasValue)
			{
				ArrivedAtGate(sim, trm);
			}
			else if (MetaSpaceStation.GetStation(dest.Value, onlyOperating: true).HasValue)
			{
				ArrivedAtStation(sim, trm, interval, dest.Value);
			}
		}
		else
		{
			_tradeTimeRemaining = null;
		}
	}

	/// <summary>
	/// Called when this ship arrives at a physical or stasis FTL gate.
	/// </summary>
	private void ArrivedAtGate(SimRoot sim, TradeRoutesManager trm)
	{
		sim.EnqueueDeterministic(default, () =>
		{
			sim.Stasis.RemoveStasisSpawner(this);
			Dispose();
		});
		_tradeTimeRemaining = null;
	}

	/// <summary>
	/// Called when this ship arrives at a physical or stasis space station.
	/// </summary>
	private void ArrivedAtStation(SimRoot sim, TradeRoutesManager trm, float interval, MetaShip stationShip)
	{
		Time? tradeTimeRemaining = _tradeTimeRemaining;
		if (tradeTimeRemaining.HasValue)
		{
			Time timeRemaining = tradeTimeRemaining.GetValueOrDefault();
			timeRemaining -= (Time)interval;
			if (timeRemaining <= 0f)
			{
				trm.DoInstantResourceTrade(this, stationShip);
				trm.DoInstantCrewTrade(this, stationShip, Rules.TransferableCrew);
				DestinationID = trm.PickNextTradeDestination(stationShip)?.UniqueID;
				_tradeTimeRemaining = null;
			}
			else
			{
				_tradeTimeRemaining = timeRemaining;
			}
		}
		else
		{
			_tradeTimeRemaining = Rules.StasisTradeTime;
		}
	}

	/// <summary>
	/// Called when the specified ship has been spawned.
	/// </summary>
	protected override void OnShipSpawned(Ship ship)
	{
		if (!_tradeTimeRemaining.HasValue)
		{
			ship.Physics.Body.LinearVelocity = Vector2.FromAngle(ship.DetWorldFlightDirection) * Rules.StasisSpeed;
		}
		if (ship.AI == null)
		{
			return;
		}
		foreach (AITradeShipModule tsm in ship.AI.StrategyModules.OfType<AITradeShipModule>())
		{
			tsm.DestinationID = DestinationID;
		}
	}

	/// <summary>
	/// Called when the specified ship is about to be "despawned" and converted back into a stasis spawner.
	/// </summary>
	protected override void OnShipDespawning(Ship ship)
	{
		ShipAI? aI = ship.AI;
		AITradeShipModule tsm = ((aI != null) ? aI.StrategyModules.OfType<AITradeShipModule>().FirstOrDefault() : null);
		bool hadTrades = tsm?.TradeInProgress ?? false;
		TradeRoutesManager trm = ((CareerSimModeManager)ship.Sim.Mode).TradeRoutes;
		DestinationID = ((!hadTrades) ? tsm?.DestinationID : trm.PickNextTradeDestination(MetaShip.GetInSim(ship.Sim, DestinationID))?.UniqueID);
	}
}
