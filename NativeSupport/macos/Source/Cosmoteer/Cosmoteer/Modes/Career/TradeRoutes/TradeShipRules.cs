using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career.TradeRoutes;

/// <summary>
/// Stores rules for a single trade ship that can spawn into the game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class TradeShipRules
{
	[Serialize]
	[PortableHash]
	public ID<BuiltinShipRules> ShipID;

	[Serialize]
	[PortableHash]
	public ID<FactionRules> Faction;

	[Serialize]
	[PortableHash]
	public Range<int> TierRange;

	[Serialize]
	[PortableHash]
	public ID<ShipAIRules> AI;

	[Serialize]
	[PortableHash]
	public float RandomWeight;

	[Serialize]
	[PortableHash]
	public Time MultiThreadedSpawnDelay;

	[Serialize]
	[PortableHash]
	public float StasisSpeed;

	[Serialize]
	[PortableHash]
	public Time StasisTradeTime;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<ID<SimObjectSpawner>>? AvoidableDoodadTags;

	[Serialize(Optional = true)]
	[PortableHash]
	public float AvoidableDoodadBuffer;

	[Serialize]
	[PortableHash]
	public float EmptyTileChance;

	public readonly FloatRouletteWheel<TradeShipResourceRules> ResourcesCarried = new FloatRouletteWheel<TradeShipResourceRules>();

	[Serialize]
	[PortableHash]
	public float TransferableCrew;

	[Serialize]
	[PortableHash]
	public bool RememberResourcesAndCrew;

	private Task<ResourceStorageCapacities>? _storageCapacities;

	public ShipFile ShipFile => GameApp.Rules.BuiltinShips[ShipID].File;

	/// <summary>
	/// Gets the collection of resources storages on this type of trade ship.
	/// </summary>
	/// <exception cref="T:System.InvalidOperationException"></exception>
	public ResourceStorageCapacities StorageCapacities => _storageCapacities?.Result ?? throw new InvalidOperationException("Attempting to retrieve trade ship storage capacities before beginning to load them.");

	/// <summary>
	/// Reads a new TradeShipRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected TradeShipRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		TradeShipResourceRules[] resourcesCarried = reader.ReadFromPath<TradeShipResourceRules[]>("ResourcesCarried");
		TradeShipResourceRules[] array = resourcesCarried;
		foreach (TradeShipResourceRules tsrr in array)
		{
			ResourcesCarried.Add(tsrr, tsrr.RandomWeight);
		}
	}

	/// <summary>
	/// Starts the process of loading the ship's trade metrics.
	/// This is safe to be called multiple times. Additional calls will no-op.
	/// </summary>
	public void BeginLoadTradeMetrics()
	{
		if (_storageCapacities != null)
		{
			return;
		}
		_storageCapacities = Task.Run(() =>
		{
			using Ship ship = ShipFile.LoadFullShip();
			return new ResourceStorageCapacities(ship);
		});
	}
}
