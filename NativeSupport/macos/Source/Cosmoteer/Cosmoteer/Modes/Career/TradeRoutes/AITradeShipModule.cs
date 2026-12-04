using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// An AI strategy module that causes the ship to fly trade routes.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class AITradeShipModule : AIStrategyModule
{
	[Serialize(Optional = true)]
	private Time? _ftlRemoveAt;

	/// <summary>
	/// Gets or sets the ID of the station or FTL gate to which the trade ship is flying.
	/// </summary>
	[Serialize(Optional = true)]
	public ObjectID? DestinationID { get; set; }

	/// <summary>
	/// Gets whether there is currently a trade in-progress.
	/// </summary>
	[Serialize(Optional = true)]
	public bool TradeInProgress { get; private set; }

	/// <summary>
	/// Generates the integrity hash for this module.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		DestinationID.GetValueOrDefault().GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Called when the AI's ship is entering stasis.
	/// </summary>
	public override void OnEnteringStasis(Ship ship)
	{
		base.OnEnteringStasis(ship);
		DestinationID = null;
	}

	/// <summary>
	/// Called to update the commands of the specified ship.
	/// </summary>
	/// <returns>True if this module activated and should thus override any previous modules.</returns>
	public override bool OnAITick(Ship ship, ShipAI ai)
	{
		SimRoot sim = ship.Sim;
		TradeRoutesManager trm = ((CareerSimModeManager)sim.Mode).TradeRoutes;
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
		if (!dest.HasValue || !trm.IsValidTradeDestination(dest.Value))
		{
			dest = trm.PickNextTradeDestination(dest);
			DestinationID = dest?.UniqueID;
		}
		if (!dest.HasValue)
		{
			return true;
		}
		Ship physicalShip = dest.Value.Ship;
		if (physicalShip != null)
		{
			if (FtlGate.GetGate(physicalShip) != null)
			{
				UpdateForPhysicalGate(sim, trm, ship, physicalShip);
			}
			else if (SpaceStation.GetStation(physicalShip, onlyOperating: true) != null)
			{
				UpdateForPhysicalStation(trm, ship, physicalShip);
			}
		}
		else
		{
			StasisSpawner spawner = dest.Value.Spawner;
			if (StasisFtlGate.GetGate(spawner) != null)
			{
				UpdateForStasisGate(ship, spawner);
			}
			else if (StasisSpaceStation.GetStation(spawner, onlyOperating: true) != null)
			{
				UpdateForStasisStation(trm, ship, spawner);
			}
		}
		return true;
	}

	/// <summary>
	/// Creates a new object that is a copy of the current instance.
	/// </summary>
	public override AIStrategyModule Clone(AIParameters? parameters)
	{
		return new AITradeShipModule
		{
			DestinationID = DestinationID
		};
	}

	/// <summary>
	/// Updates the AI when its current destination is a physical FTL gate.
	/// </summary>
	private void UpdateForPhysicalGate(SimRoot sim, TradeRoutesManager trm, Ship ship, Ship gateShip)
	{
		if (ship.Commands.CurConfirmedCommand is FtlGateJumpCommand fjc && fjc.Target == gateShip)
		{
			if (fjc.PreparingToJump && ship.Ftl.IsReadyToJump)
			{
				ship.Renderer.AnimateFtlJumpOut(gateShip.WorldFlightDirection, gateShip);
				_ftlRemoveAt = sim.LogicalTime + trm.Rules.FtlRemoveDelay;
			}
		}
		else
		{
			ship.Commands.EnqueueCommand(new FtlGateJumpCommand(ship, ship.Commands.AllocGlobalCommandID(), gateShip, CollisionAvoidanceFlags.All, isTentative: false, waitForCrew: true), append: false, confirmed: true);
			_ftlRemoveAt = null;
		}
		TradeInProgress = false;
	}

	/// <summary>
	/// Updates the AI when its current destination is a physical space station.
	/// </summary>
	private void UpdateForPhysicalStation(TradeRoutesManager trm, Ship ship, Ship stationShip)
	{
		if (ship.Commands.CurConfirmedCommand is FollowCommand fc && fc.Target == stationShip)
		{
			if (TradeInProgress)
			{
				if (!ship.Resources.HasManualExternalTransferJobs() && ship.Crew.OffShipAssigned.Count == 0 && !ship.Crew.OnShipUnassigned.Any())
				{
					DestinationID = trm.PickNextTradeDestination(stationShip)?.UniqueID;
					TradeInProgress = false;
				}
			}
			else
			{
				Vector2 detWorldCenter = ship.DetWorldCenter;
				(Vector2, Direction?) destination = fc.GetDestination();
				if (detWorldCenter.DistanceSquaredTo(in destination.Item1) <= trm.Rules.DestinationReachedDistance.Squared() && ship.Physics.Body.LinearVelocity.LengthSquared() <= trm.Rules.DestinationReachedSpeed)
				{
					if (trm.CountTradeShipsAtStation(DestinationID.Value) < trm.Rules.MaxSimultaneousTradeShipsPerStation)
					{
						InitiateTrade(ship, stationShip, trm);
						TradeInProgress = true;
					}
					else
					{
						DestinationID = trm.PickNextTradeDestination(stationShip)?.UniqueID;
						TradeInProgress = false;
					}
				}
			}
		}
		else
		{
			ship.Commands.EnqueueCommand(new FollowCommand(ship, ship.Commands.AllocGlobalCommandID(), stationShip, CollisionAvoidanceFlags.All, isTentative: false, waitForCrew: true), append: false, confirmed: true);
			TradeInProgress = false;
		}
		_ftlRemoveAt = null;
	}

	/// <summary>
	/// Updates the AI when its current destination is a StasisSpawner for an FTL gate.
	/// </summary>
	private void UpdateForStasisGate(Ship ship, StasisSpawner gateSpawner)
	{
		if (ship.Commands.CurConfirmedCommand is MoveCommand { TargetObjectID: var targetObjectID } && targetObjectID == gateSpawner.ReservedObjectID)
		{
			if (ship.DetWorldBoundingCircle.Contains(gateSpawner.Location))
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
		TradeInProgress = false;
	}

	/// <summary>
	/// Updates the AI when its current destination is a StasisSpawner for a space station.
	/// </summary>
	private void UpdateForStasisStation(TradeRoutesManager trm, Ship ship, StasisSpawner stationSpawner)
	{
		if (ship.Commands.CurConfirmedCommand is MoveCommand { TargetObjectID: var targetObjectID } && targetObjectID == stationSpawner.ReservedObjectID)
		{
			if (ship.DetWorldBoundingCircle.Contains(stationSpawner.Location))
			{
				trm.DoInstantResourceTrade(ship, stationSpawner);
				if (ship.SpecialStasisHandler is StasisShipSpawner.StasisHandler { OriginalSpawner: StasisTradeShip sts })
				{
					trm.DoInstantCrewTrade(ship, stationSpawner, sts.Rules.TransferableCrew);
				}
				DestinationID = trm.PickNextTradeDestination(stationSpawner)?.UniqueID;
			}
		}
		else
		{
			ship.Commands.EnqueueCommand(new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), stationSpawner.Location, null, CollisionAvoidanceFlags.All, isTentative: false, forceDestinationRotation: false, waitForCrew: true)
			{
				TargetObjectID = stationSpawner.ReservedObjectID
			}, append: false, confirmed: true);
		}
		_ftlRemoveAt = null;
		TradeInProgress = false;
	}

	/// <summary>
	/// Initiates a trade between the ship and its destination station.
	/// </summary>
	private static void InitiateTrade(Ship ship, Ship station, TradeRoutesManager trm)
	{
		using (TempDictionary<ID<ResourceRules>, int> tradeDeltas = TempDictionary<ID<ResourceRules>, int>.Alloc())
		{
			trm.GetDesiredTradeDeltas(ship, station, tradeDeltas);
			StationResourceRules[] stationResourceTradeDeltas = trm.Rules.StationResourceTradeDeltas;
			foreach (StationResourceRules srr in stationResourceTradeDeltas)
			{
				int amount = tradeDeltas.GetCount(srr.ResourceType);
				if (amount > 0)
				{
					DoTrade(srr.ResourceType, amount, ship, station, ship);
				}
				else if (amount < 0)
				{
					DoTrade(srr.ResourceType, -amount, station, ship, ship);
				}
			}
		}
		if (!(ship.SpecialStasisHandler is StasisShipSpawner.StasisHandler { OriginalSpawner: StasisTradeShip sts }))
		{
			return;
		}
		int stayingCount = (int)Mathx.Ceiling((float)ship.Crew.TotalCrewCapacity * (1f - sts.Rules.TransferableCrew));
		int transferCount = Mathx.Max(Mathx.Min(ship.Crew.Assigned.Count - stayingCount, station.Crew.RemainingCrewCapacity), 0);
		using TempList<CrewSoul> crewToTransfer = TempList<CrewSoul>.Alloc();
		ship.Crew.GetLowPriorityAssignedCrew(transferCount, crewToTransfer);
		foreach (CrewSoul c in crewToTransfer)
		{
			ship.Crew.UnassignCrew(c, killed: false);
			station.Crew.AssignCrew(c);
		}
	}

	/// <summary>
	/// Transfers the specified amount of resources between the specified ships.
	/// </summary>
	private static void DoTrade(ID<ResourceRules> resourceType, int amount, Ship fromShip, Ship toShip, Ship jobOwner)
	{
		TempList<(IResourceSource Source, int AnticipatedResources, float Distance)> sources = TempList<(IResourceSource, int, float)>.Alloc();
		TempList<(IResourceSink Sink, int AnticipatedCapacity, float Distance)> sinks;
		try
		{
			fromShip.Resources.SearchAllAvailableResourceSources(toShip, resourceType, MPValueType.Confirmed, sources);
			sources.Sort(_CompareSources);
			sinks = TempList<(IResourceSink, int, float)>.Alloc();
			try
			{
				toShip.Resources.SearchAllAvailableResourceSinks(fromShip, resourceType, MPValueType.Confirmed, sinks);
				sinks.Sort(_CompareSinks);
				IResourceSource source;
				IResourceSink sink;
				int max;
				while (amount > 0 && sources.Count > 0 && sinks.Count > 0 && _TryGetSourceSinkPair(out source, out sink, out max))
				{
					int toMove = Mathx.Min(amount, max);
					jobOwner.Resources.ManualResourceTransfer(source, sink, toMove, sticky: false, TradeType.NpcTrade, 0, autoCancel: false, confirmed: true, jobOwner.Jobs.AllocGlobalJobID());
					amount -= toMove;
				}
			}
			finally
			{
				if (sinks != null)
				{
					((IDisposable)sinks).Dispose();
				}
			}
		}
		finally
		{
			if (sources != null)
			{
				((IDisposable)sources).Dispose();
			}
		}
		static int _CompareSinks((IResourceSink Sink, int AnticipatedCapacity, float Distance) s1, (IResourceSink Sink, int AnticipatedCapacity, float Distance) s2)
		{
			int p1 = s1.Sink.GetSortPriority(externalDelivery: true, MPValueType.Confirmed);
			int ret = s2.Sink.GetSortPriority(externalDelivery: true, MPValueType.Confirmed).CompareTo(p1);
			if (ret != 0)
			{
				return ret;
			}
			return s1.Distance.CompareTo(s2.Distance);
		}
		static int _CompareSources((IResourceSource Source, int AnticipatedResources, float Distance) s1, (IResourceSource Source, int AnticipatedResources, float Distance) s2)
		{
			int ret = s1.Source.SortPriority.CompareTo(s2.Source.SortPriority);
			if (ret != 0)
			{
				return ret;
			}
			return s1.Distance.CompareTo(s2.Distance);
		}
		bool _TryGetSourceSinkPair([MaybeNullWhen(false)] out IResourceSource reference, [MaybeNullWhen(false)] out IResourceSink reference2, out int reference3)
		{
			for (int srcI = 0; srcI < sources.Count; srcI++)
			{
				(IResourceSource, int, float) src = sources[srcI];
				for (int snkI = 0; snkI < sinks.Count; snkI++)
				{
					(IResourceSink, int, float) snk = sinks[snkI];
					if (src.Item1.IsSinkReachable(snk.Item1, allowDifferentShips: true, allowAirlockTraversal: true))
					{
						reference = src.Item1;
						reference2 = snk.Item1;
						int srcResources = src.Item2;
						int snkCapacity = snk.Item2;
						reference3 = Mathx.Min(srcResources, snkCapacity);
						srcResources -= reference3;
						if (srcResources <= 0)
						{
							sources.RemoveAt(srcI);
						}
						else
						{
							sources[srcI] = (src.Item1, srcResources, src.Item3);
						}
						snkCapacity -= reference3;
						if (snkCapacity <= 0)
						{
							sinks.RemoveAt(snkI);
						}
						else
						{
							sinks[snkI] = (snk.Item1, snkCapacity, snk.Item3);
						}
						return true;
					}
				}
			}
			reference = null;
			reference2 = null;
			reference3 = 0;
			return false;
		}
	}
}
