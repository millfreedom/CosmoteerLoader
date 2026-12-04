using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Scene2D;
using Halfling.Serialization;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Manages all of the trade routes in an career mode game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
internal class TradeRoutesManager : CareerSimComponent
{
	[Serialize(Optional = true, ReadContentOnly = true)]
	private readonly List<ObjectID> _tradeShips = new List<ObjectID>();

	[Serialize(Optional = true)]
	private Time _untilNextSpawn;

	/// <summary>
	/// Gets the TradeRoutesRules.
	/// </summary>
	public new TradeRoutesRules Rules { get; }

	/// <summary>
	/// Creates the TradeRoutesManager for the specified SimRoot.
	/// </summary>
	public TradeRoutesManager(SimRoot sim, TradeRoutesRules rules)
		: base(sim)
	{
		Rules = rules;
		FixedUpdateBucket = -27;
		_untilNextSpawn = Rules.TradeShipSpawnInterval.Min;
	}

	/// <summary>
	/// Gets the integrity hash for the trade routes and ships.
	/// </summary>
	public void GetIntegrityHash(IntegrityHash iHash)
	{
		_tradeShips.Count.GetIntegrityHash(iHash);
		foreach (ObjectID tradeShip in _tradeShips)
		{
			tradeShip.GetIntegrityHash(iHash);
		}
		_untilNextSpawn.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public void InitSimRoot()
	{
		List<MetaShip> endpoints = new List<MetaShip>();
		foreach (MetaFtlGate gate in FtlGate.GetGates(Sim))
		{
			endpoints.Add(gate.MetaShip);
		}
		foreach (MetaSpaceStation station in SpaceStation.GetStations(Sim, onlyOperating: true))
		{
			endpoints.Add(station.MetaShip);
		}
		int maxShips = GetMaxTradeShips();
		while (_tradeShips.Count < maxShips)
		{
			_GetEndpointPair(out var from, out var to);
			ID<TradeShipRules> id = PickRandomTradeShip();
			if (_TryGetSpawnLocation(from.DetWorldCenter, to.DetWorldCenter, base.Rules.TradeShips[id], out var loc))
			{
				Direction dir = from.DetWorldCenter.DirectionTo(to.DetWorldCenter);
				SpawnStasisTradeShip(id, loc, dir, to);
			}
		}
		void _GetEndpointPair(out MetaShip p1, out MetaShip p2)
		{
			p1 = Rand.SelectElement(endpoints);
			do
			{
				p2 = Rand.SelectElement(endpoints);
			}
			while (p1 == p2);
		}
		bool _TryGetSpawnLocation(Vector2 p1, Vector2 p2, TradeShipRules tsr, out Vector2 reference)
		{
			p1 = p1.TranslateToward(in p2, Rules.MinTradeShipSpawnDistFromEndpoints);
			p2 = p2.TranslateToward(in p1, Rules.MinTradeShipSpawnDistFromEndpoints);
			reference = Rand.PointBetween(p1, p2);
			return !Sim.ShouldAIAvoidLocation(reference, tsr.AvoidableDoodadTags, tsr.AvoidableDoodadBuffer);
		}
	}

	/// <summary>
	/// Given the specified current destination, picks the next trade destination for a trade ship,
	/// or null if there are now available trade destinations.
	/// </summary>
	public MetaShip? PickNextTradeDestination(MetaShip? comingFrom)
	{
		using TempList<MetaShip> dests = TempList<MetaShip>.Alloc();
		foreach (MetaSpaceStation station in SpaceStation.GetStations(Sim, onlyOperating: true))
		{
			if (station.MetaShip != comingFrom)
			{
				dests.Add(station.MetaShip);
			}
		}
		foreach (MetaFtlGate gate in FtlGate.GetGates(Sim))
		{
			if (gate.MetaShip != comingFrom)
			{
				dests.Add(gate.MetaShip);
			}
		}
		return (dests.Count > 0) ? new MetaShip?(Rand.SelectElement(dests)) : ((MetaShip?)null);
	}

	/// <summary>
	/// Returns whether the specified ship is a valid destination for a trade ship.
	/// </summary>
	public bool IsValidTradeDestination(MetaShip ship)
	{
		if (!ship.ExistsInSim(Sim))
		{
			return false;
		}
		if (MetaFtlGate.GetGate(ship).HasValue)
		{
			return true;
		}
		if (!ship.IsSignificant)
		{
			return false;
		}
		if (MetaSpaceStation.GetStation(ship, onlyOperating: true).HasValue)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Performs an instant resource trade between the specified ships.
	/// </summary>
	public void DoInstantResourceTrade(MetaShip sourceShip, MetaShip sinkShip)
	{
		TempDictionary<ID<ResourceRules>, int> tradeDeltas = TempDictionary<ID<ResourceRules>, int>.Alloc();
		GetDesiredTradeDeltas(sourceShip, sinkShip, tradeDeltas);
		StationResourceRules[] stationResourceTradeDeltas = Rules.StationResourceTradeDeltas;
		foreach (StationResourceRules srr in stationResourceTradeDeltas)
		{
			int delta = tradeDeltas.GetCount(srr.ResourceType);
			if (delta > 0)
			{
				int removed = sourceShip.RemoveResources(srr.ResourceType, delta);
				int added = sinkShip.AddResources(srr.ResourceType, delta);
			}
			else if (delta < 0)
			{
				int removed2 = sinkShip.RemoveResources(srr.ResourceType, -delta);
				int added2 = sourceShip.AddResources(srr.ResourceType, -delta);
			}
		}
	}

	/// <summary>
	/// Performs an instant crew trade between the specified ships.
	/// </summary>
	public void DoInstantCrewTrade(MetaShip sourceShip, MetaShip sinkShip, float transferableCrewFraction)
	{
		int stayingCount = (int)Mathx.Ceiling((float)sourceShip.CrewCapacity * (1f - transferableCrewFraction));
		int storedCrew = sourceShip.CrewCount;
		int transferCount = Mathx.Max(Mathx.Min(storedCrew - stayingCount, sinkShip.RemainingCrewCapacity), 0);
		using TempQueue<CrewSoul> souls = TempQueue<CrewSoul>.Alloc();
		int removed = sourceShip.RemoveCrew(transferCount, souls);
		int added = sinkShip.AddCrew(souls);
	}

	/// <summary>
	/// Fills the specified 'tradeDeltas' dictionary with the resources to sell to (positive) or buy from (negative) the 'sinkShip'.
	/// </summary>
	public void GetDesiredTradeDeltas(MetaShip sourceShip, MetaShip sinkShip, Dictionary<ID<ResourceRules>, int> tradeDeltas)
	{
		using (TempDictionary<ID<ResourceRules>, int> sourceShipResources = TempDictionary<ID<ResourceRules>, int>.Alloc())
		{
			using TempDictionary<ID<ResourceRules>, int> sourceShipCapacities = TempDictionary<ID<ResourceRules>, int>.Alloc();
			sourceShip.GetTotalTradeResources(Rules, sourceShipResources, sourceShipCapacities);
			using TempDictionary<ID<ResourceRules>, int> sinkShipResources = TempDictionary<ID<ResourceRules>, int>.Alloc();
			using TempDictionary<ID<ResourceRules>, int> sinkShipCapacities = TempDictionary<ID<ResourceRules>, int>.Alloc();
			sinkShip.GetTotalTradeResources(Rules, sinkShipResources, sinkShipCapacities);
			using TempDictionary<ID<ResourceRules>, int> sinkTypedTilesCount = TempDictionary<ID<ResourceRules>, int>.Alloc();
			sinkShip.GetTypedTiles(sinkTypedTilesCount);
			int sinkUntypedTileCount = sinkShip.GetUntypedTileCount();
			int emptySourceTiles = sourceShipCapacities.GetCount(default);
			int emptySinkTiles = sinkShipCapacities.GetCount(default);
			StationResourceRules[] stationResourceTradeDeltas = Rules.StationResourceTradeDeltas;
			foreach (StationResourceRules srr in stationResourceTradeDeltas)
			{
				float minTypedTiles = srr.PercentOfTypedTiles.Min * (float)sinkTypedTilesCount.GetValueOrDefault(srr.ResourceType);
				float maxTypedTiles = srr.PercentOfTypedTiles.Max * (float)sinkTypedTilesCount.GetValueOrDefault(srr.ResourceType);
				float desiredTotalTypedTiles = Rand.Single(minTypedTiles, maxTypedTiles);
				float minUntypedTiles = srr.PercentOfUntypedTiles.Min * (float)sinkUntypedTileCount;
				float maxUntypedTiles = srr.PercentOfUntypedTiles.Max * (float)sinkUntypedTileCount;
				float desiredTotalUntypedTiles = Rand.Single(minUntypedTiles, maxUntypedTiles);
				int desiredDelta = (int)((desiredTotalTypedTiles + desiredTotalUntypedTiles) * (float)srr.ResourceType.GetResourceRules().MaxStackSize) - sinkShipResources.GetCount(srr.ResourceType);
				if (desiredDelta > 0)
				{
					int delta = _LimitTransfer(srr.ResourceType, desiredDelta, sourceShipResources.GetCount(srr.ResourceType), sinkShipResources.GetCount(srr.ResourceType), sinkShipCapacities.GetCount(srr.ResourceType), ref emptySinkTiles);
					if (delta != 0)
					{
						tradeDeltas.Add(srr.ResourceType, delta);
					}
				}
				else if (desiredDelta < 0)
				{
					int delta2 = _LimitTransfer(srr.ResourceType, -desiredDelta, sinkShipResources.GetCount(srr.ResourceType), sourceShipResources.GetCount(srr.ResourceType), sourceShipCapacities.GetCount(srr.ResourceType), ref emptySourceTiles);
					if (delta2 != 0)
					{
						tradeDeltas.Add(srr.ResourceType, -delta2);
					}
				}
			}
		}
		static int _LimitTransfer(ID<ResourceRules> resourceType, int amount, int sourceResources, int sinkResources, int sinkCapacity, ref int sinkUntypedTiles)
		{
			amount = Mathx.Min(amount, sourceResources);
			int remainingTypedCapacity = Mathx.Max(sinkCapacity - sinkResources, 0);
			int extraAmount = Mathx.Max(amount - remainingTypedCapacity, 0);
			amount -= extraAmount;
			if (extraAmount > 0)
			{
				int stackSize = resourceType.GetResourceRules().MaxStackSize;
				int untypedTilesNeeded = (extraAmount + stackSize - 1) / stackSize;
				int untypedTilesUsed = Mathx.Min(untypedTilesNeeded, sinkUntypedTiles);
				int untypedCapacity = untypedTilesUsed * stackSize;
				amount += Mathx.Min(extraAmount, untypedCapacity);
				sinkUntypedTiles -= untypedTilesUsed;
			}
			return amount;
		}
	}

	/// <summary>
	/// Returns the number of physical trade ships currently trading with the specified station.
	/// </summary>
	public int CountTradeShipsAtStation(ObjectID stationID)
	{
		int count = 0;
		foreach (ObjectID shipID in _tradeShips)
		{
			Ship ship = Sim.Ships[shipID];
			if (ship == null)
			{
				continue;
			}
			ShipAI ai = ship.AI;
			if (ai == null)
			{
				continue;
			}
			foreach (AITradeShipModule tradeModule in ai.StrategyModules.OfType<AITradeShipModule>())
			{
				if (tradeModule.TradeInProgress && tradeModule.DestinationID == stationID)
				{
					count++;
				}
			}
		}
		return count;
	}

	/// <summary>
	/// Updates this component at a fixed rate. By overriding this method, this component will be automatically
	/// inserted into the SceneRoot's FixedUpdateables collection.
	/// </summary>
	protected override void FixedUpdate(FixedUpdater fixedUpdater, SceneRoot root)
	{
		_tradeShips.RemoveAll((ObjectID shipID) =>
		{
			MetaShip? inSim = MetaShip.GetInSim(Sim, shipID);
			return !inSim.HasValue || inSim.GetValueOrDefault().PlayerIndex == -3;
		});
		if (_tradeShips.Count < GetMaxTradeShips())
		{
			_untilNextSpawn -= fixedUpdater.Interval;
			if (_untilNextSpawn <= 0f)
			{
				SpawnTradeShip();
				_untilNextSpawn = Rand.Time(Rules.TradeShipSpawnInterval);
			}
		}
	}

	/// <summary>
	/// Spawns a single new trade ship.
	/// </summary>
	private void SpawnTradeShip()
	{
		ID<TradeShipRules> id = PickRandomTradeShip();
		using TempList<MetaFtlGate> gates = TempList<MetaFtlGate>.Alloc(FtlGate.GetGates(Sim));
		MetaFtlGate gate = Rand.SelectElement(gates);
		StasisFtlGate stasisGate = gate.StasisGate;
		if (stasisGate != null)
		{
			SpawnStasisTradeShip(id, stasisGate);
		}
		else
		{
			SpawnPhysicalTradeShip(id, gate.Gate);
		}
	}

	/// <summary>
	/// Spawns a trade ship as a StasisShipSpawner representation.
	/// </summary>
	private void SpawnStasisTradeShip(ID<TradeShipRules> id, StasisFtlGate gate)
	{
		Direction jumpInDir = gate.StasisSpawner.Direction + Angle.OneEighty;
		Vector2 loc = Sim.GetFtlJumpInLocation(Circle.Zero, gate, jumpInDir);
		MetaShip? dest = PickNextTradeDestination(gate.StasisSpawner);
		SpawnStasisTradeShip(id, loc, jumpInDir, dest);
	}

	/// <summary>
	/// Spawns a trade ship as a StasisShipSpawner representation.
	/// </summary>
	private void SpawnStasisTradeShip(ID<TradeShipRules> id, Vector2 loc, Direction dir, MetaShip? dest)
	{
		TradeShipRules tsr = base.Rules.TradeShips[id];
		FactionRules fr = GameApp.Rules.GetFactionRules(tsr.Faction);
		StasisTradeShip stasisShip = new StasisTradeShip(Sim, id, loc, dir, fr.CivilianPlayerIndex, dest, Rand.UInt64());
		using TempFastRand rand = TempFastRand.Alloc(Rand.UInt64());
		PopulateStasisTradeShipResources(stasisShip, tsr, rand);
		Sim.Stasis.AddStasisSpawner(stasisShip);
		_tradeShips.Add(stasisShip.ReservedObjectID);
	}

	/// <summary>
	/// Spawns a physical trade ship directly into the simulation, skipping stasis.
	/// </summary>
	private async void SpawnPhysicalTradeShip(ID<TradeShipRules> id, FtlGate gate)
	{
		TradeShipRules tsr = base.Rules.TradeShips[id];
		FactionRules fr = GameApp.Rules.GetFactionRules(tsr.Faction);
		ulong shipSeed = Rand.UInt64();
		Task<Ship> task = Task.Run(() =>
		{
			Ship ship2 = tsr.ShipFile.LoadFullShip(fr.CivilianPlayerIndex, blueprintsOnly: false, centerOnZero: false, spawnWithCrew: true, initializeToMax: true, builtByPlayer: false, shipSeed);
			ship2.AI = new ShipAI(GameApp.Rules.ShipAIs[tsr.AI]);
			return ship2;
		});
		using (Game?.BlockGameSaving())
		{
			await Sim.UntilLogicalTimeElapsed(tsr.MultiThreadedSpawnDelay);
		}
		Ship ship = task.Result;
		Direction jumpInDir = gate.Ship.DetRotation + (Angle)gate.Ship.FlightDirection + Angle.OneEighty;
		ship.WorldRotation = jumpInDir - (Angle)ship.FlightDirection;
		ship.WorldCenter = Sim.GetFtlJumpInLocation(ship, gate, jumpInDir);
		Sim.Ships.Add(ship);
		using TempFastRand rand = TempFastRand.Alloc(Rand.UInt64());
		PopulateTradeShipResources(ship, tsr, rand);
		MetaShip? dest = PickNextTradeDestination(gate.Ship);
		if (ship.AI != null)
		{
			foreach (AITradeShipModule tsm in ship.AI.StrategyModules.OfType<AITradeShipModule>())
			{
				tsm.DestinationID = dest?.UniqueID;
			}
		}
		StasisTradeShip sts = new StasisTradeShip(Sim, id, ship.DetWorldCenter, ship.DetWorldFlightDirection, ship.Metadata.PlayerIndex, dest, 0uL);
		sts.ReservedObjectID = ship.UniqueID;
		ship.AddSpecialComponent(new StasisShipSpawner.StasisHandler(sts));
		_tradeShips.Add(ship.UniqueID);
		ship.Renderer.AnimateFtlJumpIn(jumpInDir, gate.Ship);
	}

	/// <summary>
	/// Returns the number and type of resources that should be spawned in a single storage tile of a trade ship.
	/// </summary>
	/// <param name="resourceType">The type of resource designated for that tile.</param>
	private static (int, ID<ResourceRules>) GetTileSpawnResources(ID<ResourceRules>? resourceType, TradeShipRules tsr, Rand rand)
	{
		TradeShipResourceRules tsrr;
		if (!resourceType.HasValue)
		{
			tsrr = ((!(rand.Single() < tsr.EmptyTileChance)) ? tsr.ResourcesCarried.PickRandom(rand).Object : null);
		}
		else
		{
			ID<ResourceRules> rt = resourceType.GetValueOrDefault();
			tsrr = tsr.ResourcesCarried.Select((WeightedObject<TradeShipResourceRules, float> wo) => wo.Object).FirstOrDefault((TradeShipResourceRules o) => o.ResourceType == rt);
		}
		if (tsrr == null || tsrr.ResourceType == default(ID<ResourceRules>))
		{
			return (0, default);
		}
		ResourceRules rr = tsrr.ResourceType.GetResourceRules();
		int quantityLow = (int)Mathx.Ceiling(tsrr.RandomQuantity.Min * (float)rr.MaxStackSize);
		int quantityHigh = (int)Mathx.Floor(tsrr.RandomQuantity.Max * (float)rr.MaxStackSize);
		int quantity = rand.Int32(quantityLow, quantityHigh);
		return (quantity, tsrr.ResourceType);
	}

	/// <summary>
	/// Populates the specified ship with its initial resource loadout.
	/// </summary>
	private static void PopulateTradeShipResources(Ship ship, TradeShipRules tsr, Rand rand)
	{
		foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile in frg)
			{
				var (amount, type) = GetTileSpawnResources(tile.PreferredResourceType.Confirmed, tsr, rand);
				tile.SetResources(amount, type);
			}
		}
	}

	/// <summary>
	/// Populates the specified StasisTradeShip with its initial resource loadout.
	/// </summary>
	private static void PopulateStasisTradeShipResources(StasisTradeShip sts, TradeShipRules tsr, Rand rand)
	{
		sts.ResourcesMemory = new StoredResourcesMemory();
		foreach (var (part, componentID, resourceType, capacity) in tsr.StorageCapacities.RegularStorages)
		{
			sts.ResourcesMemory.SetRegularStorage(part, componentID, resourceType, capacity, capacity);
		}
		foreach (var typedResourceGridCell in tsr.StorageCapacities.TypedResourceGridCells)
		{
			IntVector2 cell = typedResourceGridCell.Cell;
			ID<ResourceRules> resourceType2 = typedResourceGridCell.ResourceType;
			int capacity2 = resourceType2.GetResourceRules().MaxStackSize;
			sts.ResourcesMemory.SetTypedGridCell(cell, resourceType2, capacity2);
		}
		foreach (var (cell2, preferredResourceType) in tsr.StorageCapacities.FlexResourceGridCells)
		{
			var (amount, type) = GetTileSpawnResources(preferredResourceType, tsr, rand);
			sts.ResourcesMemory.SetFlexGridCell(cell2, type, amount);
		}
		sts.ResourcesMemory.CrewCapacity = sts.Rules.StorageCapacities.Crew;
		sts.ResourcesMemory.AddCrew(_GetCrewSeeds());
		IEnumerable<uint> _GetCrewSeeds()
		{
			while (true)
			{
				yield return rand.UInt32();
			}
		}
	}

	/// <summary>
	/// Picks a random trade ship to spawn in.
	/// </summary>
	private ID<TradeShipRules> PickRandomTradeShip()
	{
		ID<FactionRules> faction = PickRandomFaction();
		int tier = Rand.Int32(SimMode.MapNodeData.TierRange ?? new Range<int>(1));
		FloatRouletteWheel<ID<TradeShipRules>> ships = new FloatRouletteWheel<ID<TradeShipRules>>();
		foreach (var (id, tsr) in base.Rules.TradeShips.OrderBy((KeyValuePair<ID<TradeShipRules>, TradeShipRules> kvp) => kvp.Key))
		{
			if (tsr.RandomWeight > 0f && tsr.Faction == faction && tier >= tsr.TierRange.Min && tier <= tsr.TierRange.Max)
			{
				ships.Add(id, tsr.RandomWeight);
			}
		}
		return ships.PickRandom(Rand).Object;
	}

	/// <summary>
	/// Picks a random faction for a new trade ship.
	/// </summary>
	private ID<FactionRules> PickRandomFaction()
	{
		FloatRouletteWheel<ID<FactionRules>> factions = new FloatRouletteWheel<ID<FactionRules>>();
		FactionRules[] factions2 = GameApp.Rules.Factions;
		foreach (FactionRules fr in factions2)
		{
			float str = Sim.MapNode.GetFactionStrength(fr.ID);
			if (str > 0f)
			{
				factions.Add(fr.ID, str);
			}
		}
		return factions.PickRandom(Rand).Object;
	}

	/// <summary>
	/// Returns the maximum number of trade ships (including both physical and stasis) that should be active at once.
	/// </summary>
	private int GetMaxTradeShips()
	{
		int endpointCount = FtlGate.GetGateCount(Sim) + SpaceStation.GetStationCount(Sim, onlyOperating: true);
		if (endpointCount < 2)
		{
			return 0;
		}
		return (int)Mathx.Ceiling((float)endpointCount * Rules.MaxTradeShipsPerEndpoint);
	}
}
