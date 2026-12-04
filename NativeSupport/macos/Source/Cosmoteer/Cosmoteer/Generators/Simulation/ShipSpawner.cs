using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Generators.Names;
using Cosmoteer.Modes.Career;
using Cosmoteer.Modes.Career.TradeRoutes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Special;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Geometry;
using Halfling.ObjectText;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;
using Halfling.Serialization.Generic;
using Halfling.Serialization.ObjectText;

namespace Cosmoteer.Generators.Simulation;

/// <summary>
/// Spawns ships into the game simulation.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "Ships")]
[TrackMultipleReferences]
[ReflectivePortableHashing(Explicit = true)]
internal class ShipSpawner : SimObjectSpawner
{
	/// <summary>
	/// Stores information about a type of ship to spawn.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ShipInfo
	{
		[Serialize]
		[PortableHash]
		public ID<BuiltinShipRules> ShipID;

		[Serialize(Optional = true)]
		[PortableHash]
		public float ChanceWeight = 1f;

		/// <summary>
		/// Reads a ShipInfo from the specified ObjectText node.
		/// </summary>
		[ObjectTextConstructor]
		public ShipInfo(ObjectTextSerializer s, IOTNode node)
		{
			if (node is OTFieldNode f)
			{
				ShipID = s.Read<ID<BuiltinShipRules>>(f);
			}
			else
			{
				s.ReflectiveRead(node, this);
			}
		}
	}

	/// <summary>
	/// Stores criteria for selecting what ship to spawn from the built-in database.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ShipCriteria
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public List<ID<FactionRules>>? Factions;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool UseLocalFactionWeights;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int>? Tier;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool UseLocalTier;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool UseEvenTierDistribution;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool UseTierField;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool AllowTierRangeExpansion;

		[Serialize(Optional = true)]
		[PortableHash]
		public Range<int>? Difficulty;

		[Serialize(Optional = true)]
		[PortableHash]
		public HashSet<ID<BuiltinShipTag>>? Tags;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool UseEvenShipTypeDistribution;

		[Serialize(Optional = true)]
		[KeyValuePairNames(Key = "OriginalTier", Value = "NewTiers")]
		[PortableHash]
		public Dictionary<int, int[][]>? FleetTierRemapTable;
	}

	/// <summary>
	/// Stores criteria for selecting what ship to spawn from the built-in database.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class ShipCommand
	{
		[Serialize]
		[PortableHash]
		public ShipCommandType Type;

		[Serialize]
		[PortableHash]
		public SpawnedObjectSearch TargetsTag;

		[Serialize(Optional = true)]
		[PortableHash]
		public float InitialSpeed;

		[Serialize(Optional = true)]
		[PortableHash]
		public bool SuppressNoTagTargetFound;
	}

	/// <summary>
	/// Stores information about the AI to use for a ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class AIInfo
	{
		[Serialize]
		[PortableHash]
		public ID<ShipAIRules> Type;

		[Serialize(Alias = "")]
		[PortableHash]
		public AIParameters Parameters;

		[Serialize(Optional = true)]
		[PortableHash]
		public SpawnedObjectSearch? PatrolOriginTag;

		public AIInfo(ID<ShipAIRules> type, AIParameters parameters, SpawnedObjectSearch? patrolOriginTag)
		{
			Type = type;
			Parameters = parameters;
			PatrolOriginTag = patrolOriginTag;
		}
	}

	/// <summary>
	/// Specifies what allegiance a spawned ship should have.
	/// </summary>
	public enum ShipAllegiance
	{
		Player,
		Neutral,
		Barbarian,
		Junk,
		FactionMilitary,
		FactionCivilian,
		Unique
	}

	/// <summary>
	/// Specifies what allegiance a spawned ship should have.
	/// </summary>
	public enum ShipCommandType
	{
		Follow,
		MoveToLocation,
		Attack
	}

	private readonly FloatRouletteWheel<ShipInfo>? _rouletteWheel;

	[PortableHash]
	public readonly List<ShipInfo>? Ships;

	[PortableHash]
	public readonly ShipCriteria? Criteria;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<BuiltinShipTag>, AIInfo>? AIByTag;

	[Serialize(Optional = true)]
	[PortableHash]
	public SpawnedShipFeatures Features;

	[Serialize(Optional = true)]
	[PortableHash]
	public ShipAllegiance Allegiance = ShipAllegiance.Neutral;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool InitToMax = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SpawnCrew = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RememberPhysicalState;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RememberResourcesAndCrew;

	[Serialize(Optional = true)]
	public NameGenerator? NameGenerator;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxNameLength = int.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	public int Fame;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxFame = int.MaxValue;

	[Serialize(Optional = true)]
	[PortableHash]
	[KeyValuePairNames(Key = "Tier", Value = "Fame")]
	public Dictionary<int, Range<int>>? FamePerTier;

	[Serialize(Optional = true)]
	[PortableHash]
	[KeyValuePairNames(Key = "Tier", Value = "MaxFame")]
	public Dictionary<int, Range<int>>? MaxFamePerTier;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float>? RandomHealthRange;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<ResourceTypeLoadoutRules>? ResourceLoadout;

	[Serialize(Optional = true)]
	[PortableHash]
	public List<string>? Labels;

	[Serialize(Optional = true)]
	[PortableHash]
	public Dictionary<ID<BuiltinShipTag>, ShipCommand>? InitialShipCommandByTag;

	/// <summary>
	/// Reads a ShipSpawner from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected ShipSpawner(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReadContent(this, ReadFlags.None, pt);
		List<ShipInfo> ships;
		if (reader.TryReadFromPath<ShipInfo>("Ship", out var ship))
		{
			int num = 1;
			List<ShipInfo> list = new List<ShipInfo>(num);
			CollectionsMarshal.SetCount(list, num);
			CollectionsMarshal.AsSpan(list)[0] = ship;
			Ships = list;
		}
		else if (reader.TryReadFromPath<List<ShipInfo>>("Ships", out ships))
		{
			Ships = ships;
			if (Ships.Count == 0)
			{
				throw new DeserializeException("Must specify at least one Ship or Ships.");
			}
		}
		else
		{
			if (!reader.TryReadFromPath<ShipCriteria>("ShipCriteria", out var criteria))
			{
				throw new DeserializeException("Must specify one of Ship, Ships, or ShipCriteria.");
			}
			Criteria = criteria;
		}
		if (reader.HasPath("AI"))
		{
			ID<ShipAIRules> aiID = reader.ReadFromPath<ID<ShipAIRules>>("AI/Type");
			AIParameters aiParams = reader.ReadFromPath<AIParameters>("AI");
			SpawnedObjectSearch patrolOriginTag = reader.ReadOptionalFromPath<SpawnedObjectSearch>("AI/PatrolOriginTag", null);
			if (AIByTag == null)
			{
				AIByTag = new Dictionary<ID<BuiltinShipTag>, AIInfo>();
			}
			AIByTag.Add(default, new AIInfo(aiID, aiParams, patrolOriginTag));
		}
		if (reader.TryReadFromPath<ShipCommand>("InitialShipCommand", out var shipCommand))
		{
			if (InitialShipCommandByTag == null)
			{
				InitialShipCommandByTag = new Dictionary<ID<BuiltinShipTag>, ShipCommand>();
			}
			InitialShipCommandByTag.Add(default, shipCommand);
		}
		if (Ships == null)
		{
			return;
		}
		_rouletteWheel = new FloatRouletteWheel<ShipInfo>();
		foreach (ShipInfo si in Ships)
		{
			_rouletteWheel.Add(si, si.ChanceWeight);
		}
	}

	/// <summary>
	/// Returns the location at which to spawn a ship, avoiding any other objects that might overlap it.
	/// </summary>
	public static Vector2 GetSpawnLocation(SimRoot sim, Vector2 desiredLoc, float shipRadius, Rand rand)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		Vector2 loc = desiredLoc;
		Algorithms.SeparateCircles(rand, 1, sim.Ships.Count, _GetShipCircle, _SetShipCenter, _GetShipsNormal);
		return loc;
		Circle _GetShipCircle(int i)
		{
			if (i != 0)
			{
				return sim.Ships[i - 1].DetWorldBoundingCircle;
			}
			return new Circle(in loc, shipRadius);
		}
		Vector2 _GetShipsNormal(int i1, int i2)
		{
			Vector2 p1 = ((i1 == 0) ? loc : sim.Ships[i1 - 1].DetWorldCenter);
			return (((i2 == 0) ? loc : sim.Ships[i2 - 1].DetWorldCenter) - p1).Normalize();
		}
		void _SetShipCenter(int i, Vector2 center)
		{
			loc = center;
		}
	}

	/// <summary>
	/// Simulated trading as if time has passed for the ship
	/// Must be called after resources are initialized
	/// </summary>
	public static void SimulateTrading(Ship ship, SpawnedShipFeatures features, SimRoot sim)
	{
		if ((features & SpawnedShipFeatures.Station) == 0 && (features & SpawnedShipFeatures.OperationalStation) == 0)
		{
			return;
		}
		CareerSimModeManager mode = (CareerSimModeManager)sim.Mode;
		if (mode == null)
		{
			return;
		}
		TradeRoutesRules tradeRules = mode.SectorType.TradeRoutes;
		MetaShip metaShip = new MetaShip(ship);
		int untypedTileCount = metaShip.GetUntypedTileCount();
		using TempDictionary<ID<ResourceRules>, int> typedTilesCount = TempDictionary<ID<ResourceRules>, int>.Alloc();
		metaShip.GetTypedTiles(typedTilesCount);
		StationResourceRules[] stationResourceTradeDeltas = tradeRules.StationResourceTradeDeltas;
		foreach (StationResourceRules srr in stationResourceTradeDeltas)
		{
			float minTypedTiles = srr.PercentOfTypedTiles.Min * (float)typedTilesCount.GetValueOrDefault(srr.ResourceType);
			float maxTypedTiles = srr.PercentOfTypedTiles.Max * (float)typedTilesCount.GetValueOrDefault(srr.ResourceType);
			float desiredTotalTypedTiles = ship.Rand.Single(minTypedTiles, maxTypedTiles);
			float minUntypedTiles = srr.PercentOfUntypedTiles.Min * (float)untypedTileCount;
			float maxUntypedTiles = srr.PercentOfUntypedTiles.Max * (float)untypedTileCount;
			float desiredTotalUntypedTiles = ship.Rand.Single(minUntypedTiles, maxUntypedTiles);
			int desiredDelta = (int)((desiredTotalTypedTiles + desiredTotalUntypedTiles) * (float)srr.ResourceType.GetResourceRules().MaxStackSize) - ship.Resources.GetResourceTotal(srr.ResourceType);
			if (desiredDelta > 0)
			{
				ship.Resources.AddResources(srr.ResourceType, desiredDelta);
			}
			else if (desiredDelta < 0)
			{
				ship.Resources.RemoveResources(srr.ResourceType, -desiredDelta);
			}
		}
	}

	/// <summary>
	/// Adds the specified features to the specified ship.
	/// </summary>
	public static void AddFeatures(Ship ship, SpawnedShipFeatures features)
	{
		if ((features & SpawnedShipFeatures.Station) != 0 || (features & SpawnedShipFeatures.OperationalStation) != 0)
		{
			ship.AddSpecialComponent(new SpaceStation
			{
				IsDiscovered = ((features & SpawnedShipFeatures.HideUntilDiscovered) == 0),
				IsOperating = ((features & SpawnedShipFeatures.OperationalStation) != 0)
			});
		}
		else if ((features & SpawnedShipFeatures.Landmark) != 0)
		{
			ship.AddSpecialComponent(new Landmark(default(ID<DoodadRules>))
			{
				IsDiscovered = ((features & SpawnedShipFeatures.HideUntilDiscovered) == 0)
			});
		}
		if ((features & SpawnedShipFeatures.Invulnerable) != 0)
		{
			ship.SelfInvulnerable = true;
		}
	}

	/// <summary>
	/// Sets all of the parts on the specified ship to within the specified range of health as a fraction of their max health.
	/// </summary>
	public static void SetRandomHealth(Ship ship, Range<float>? healthRange, ulong seed)
	{
		if (!healthRange.HasValue)
		{
			return;
		}
		Range<float> range = healthRange.GetValueOrDefault();
		using TempFastRand rand = TempFastRand.Alloc(seed);
		foreach (Part part in ship.Parts)
		{
			int min = Mathx.Max((int)((float)part.Rules.MaxHealth * range.Min), 1);
			int max = Mathx.Min((int)((float)part.Rules.MaxHealth * range.Max), part.Rules.MaxHealth);
			part.Health = rand.Int32(min, max);
		}
	}

	/// <summary>
	/// Fills the specified ship with its initial resource loadout.
	/// </summary>
	public static void AddResourceLoadout(Ship ship, List<ResourceTypeLoadoutRules> loadout, ulong seed)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (loadout == null)
		{
			throw new ArgumentNullException("loadout");
		}
		using TempFastRand rand = TempFastRand.Alloc(seed);
		using TempFloatRouletteWheel<ResourceTypeLoadoutRules> rw = TempFloatRouletteWheel<ResourceTypeLoadoutRules>.Alloc();
		foreach (ResourceTypeLoadoutRules rtlr in loadout)
		{
			rw.Add(rtlr, rtlr.RandomWeight);
		}
		foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile in frg)
			{
				if (!tile.PreferredResourceType.Confirmed.HasValue)
				{
					ResourceTypeLoadoutRules rtlr2 = rw.PickRandom(rand).Object;
					if (rtlr2.ResourceType != default(ID<ResourceRules>))
					{
						int quantity = rand.Int32(rtlr2.Quantity);
						tile.SetResources(quantity, rtlr2.ResourceType);
					}
				}
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ship's current resources matches its initial loadout.
	/// </summary>
	public static bool ResourcesMatchesInitialLoadout(Ship ship, List<ResourceTypeLoadoutRules> loadout, ulong seed)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (loadout == null)
		{
			throw new ArgumentNullException("loadout");
		}
		using TempFastRand rand = TempFastRand.Alloc(seed);
		using TempFloatRouletteWheel<ResourceTypeLoadoutRules> rw = TempFloatRouletteWheel<ResourceTypeLoadoutRules>.Alloc();
		foreach (ResourceTypeLoadoutRules rtlr in loadout)
		{
			rw.Add(rtlr, rtlr.RandomWeight);
		}
		foreach (FlexResourceGrid frg in FlexResourceGrid.GetAllOnShip(ship))
		{
			foreach (FlexResourceGrid.ResourceTile tile in frg)
			{
				if (tile.PreferredResourceType.Confirmed.HasValue)
				{
					continue;
				}
				ResourceTypeLoadoutRules rtlr2 = rw.PickRandom(rand).Object;
				if (rtlr2.ResourceType != default(ID<ResourceRules>))
				{
					if (tile.ResourceType != rtlr2.ResourceType)
					{
						return false;
					}
					int quantity = rand.Int32(rtlr2.Quantity);
					if (tile.Resources != quantity)
					{
						return false;
					}
				}
				else if (tile.ResourceType.HasValue)
				{
					return false;
				}
			}
		}
		return true;
	}

	/// <summary>
	/// Spawns into the specified SimRoot using the specified random number generator and at the specified location.
	/// </summary>
	protected override void DoSpawn(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, object? spawnData, Vector2 loc, List<SpawnedObject> parentTree, SpawnedObjectCollection spawnedObjects, float areaRadius, bool loadInstantly, List<(ObjectID? ObjectID, Ship? Ship, StasisSpawner? StasisSpawner, int? PlayerIndex)> spawned)
	{
		TempList<(ID<BuiltinShipRules>, IReadOnlySet<ID<BuiltinShipTag>>, ID<FactionRules>?)> toSpawn = TempList<(ID<BuiltinShipRules>, IReadOnlySet<ID<BuiltinShipTag>>, ID<FactionRules>?)>.Alloc();
		PickSpawnShips(sim, rand, wholeSpawnSeed, index, totalCount, loc, toSpawn);
		ObjectID? leadShip = null;
		foreach (var item in toSpawn)
		{
			ID<BuiltinShipRules> shipID = item.Item1;
			IReadOnlySet<ID<BuiltinShipTag>> shipTags = item.Item2;
			ID<FactionRules>? faction = item.Item3;
			int playerIndex = GetPlayerIndex(sim, faction);
			string overrideName = NameGenerator?.GenerateName(rand, MaxNameLength);
			GetFameInfo(shipID, out var fame, out var maxFame, rand);
			ulong seed = sim.Rand.UInt64();
			ObjectID valueOrDefault;
			if (sim.Stasis.SelfActive && sim.Stasis.ShouldSpawnIntoStasis(loc))
			{
				GetAIInfo(spawnedObjects, loc, rand, shipTags, out ID<ShipAIRules>? aiType, out AIParameters aiParameters, leadShip);
				StasisShipSpawner stasisSpawner = new StasisShipSpawner(sim, shipID, loc, Features, seed, Tags)
				{
					Direction = sim.Rand.Direction(),
					AI = aiType,
					AIParameters = aiParameters,
					ObjectAllegiance = playerIndex,
					InitToMax = InitToMax,
					RememberPhysicalState = RememberPhysicalState,
					RememberResourcesAndCrew = RememberResourcesAndCrew,
					SpawnCrew = SpawnCrew,
					OverrideName = overrideName,
					Fame = fame,
					MaxFame = maxFame,
					RandomHealthRange = RandomHealthRange,
					ResourceLoadout = ResourceLoadout,
					Labels = Labels
				};
				sim.Stasis.AddStasisSpawner(stasisSpawner);
				spawned.Add((stasisSpawner.ReservedObjectID, null, stasisSpawner, playerIndex));
				valueOrDefault = leadShip.GetValueOrDefault();
				if (!leadShip.HasValue)
				{
					valueOrDefault = stasisSpawner.ReservedObjectID;
					leadShip = valueOrDefault;
				}
				if (InitialShipCommandByTag != null && InitialShipCommandByTag.Count <= 0)
				{
				}
				continue;
			}
			Ship ship = GameApp.Rules.BuiltinShips[shipID].File.LoadFullShip(playerIndex, blueprintsOnly: false, centerOnZero: false, SpawnCrew, InitToMax, builtByPlayer: false, seed);
			if (overrideName != null)
			{
				ship.Metadata.PlainShipName = overrideName;
			}
			ship.WorldRotation = sim.Rand.Direction();
			ship.WorldCenter = GetSpawnLocation(sim, loc, ship.WorldBoundingRadius, sim.Rand);
			ship.Tags = ((Tags != null) ? new HashSet<ID<SimObjectSpawner>>(Tags) : null);
			SetRandomHealth(ship, RandomHealthRange, seed);
			if (Labels != null)
			{
				foreach (string label in Labels)
				{
					ship.AddLabel(label);
				}
			}
			GetAIInfo(spawnedObjects, loc, rand, shipTags, out ID<ShipAIRules>? aiType2, out AIParameters aiParameters2, leadShip);
			if (aiType2.HasValue)
			{
				ship.AI = new ShipAI(GameApp.Rules.ShipAIs[aiType2.Value], aiParameters2);
			}
			sim.Ships.Add(ship);
			if (ResourceLoadout != null)
			{
				AddResourceLoadout(ship, ResourceLoadout, seed);
			}
			else
			{
				SimulateTrading(ship, Features, sim);
			}
			sim.Mode.OnShipSpawned(ship, isInitSpawn: true);
			if (fame > 0 && sim.Mode is CareerSimModeManager mode)
			{
				mode.SetShipFameInfo(ship, fame, maxFame);
			}
			spawned.Add((ship.UniqueID, ship, null, playerIndex));
			StasisShipSpawner stasisSpawner2 = new StasisShipSpawner(sim, shipID, loc, Features, seed, Tags)
			{
				Direction = sim.Rand.Direction(),
				AI = aiType2,
				AIParameters = aiParameters2,
				ObjectAllegiance = playerIndex,
				InitToMax = InitToMax,
				RememberPhysicalState = RememberPhysicalState,
				RememberResourcesAndCrew = RememberResourcesAndCrew,
				SpawnCrew = SpawnCrew,
				OverrideName = overrideName,
				Fame = fame,
				MaxFame = maxFame,
				RandomHealthRange = RandomHealthRange,
				ResourceLoadout = ResourceLoadout,
				Labels = Labels
			};
			stasisSpawner2.ReservedObjectID = ship.UniqueID;
			ship.AddSpecialComponent(new StasisShipSpawner.StasisHandler(stasisSpawner2));
			valueOrDefault = leadShip.GetValueOrDefault();
			if (!leadShip.HasValue)
			{
				valueOrDefault = ship.UniqueID;
				leadShip = valueOrDefault;
			}
			if (InitialShipCommandByTag != null && InitialShipCommandByTag.Count > 0)
			{
				ShipCommand initialShipCommand = GetCommandForShip(shipTags);
				if (initialShipCommand != null)
				{
					SpawnedObject targetObject = spawnedObjects.FindObject(initialShipCommand.TargetsTag, loc, rand);
					ApplyCommandToShip(ship, initialShipCommand, targetObject);
				}
			}
		}
	}

	private static void ApplyCommandToShip(Ship ship, ShipCommand shipCommand, SpawnedObject targetObject)
	{
		Command command = null;
		if (shipCommand.Type == ShipCommandType.Follow || shipCommand.Type == ShipCommandType.Attack)
		{
			Ship targetShip = targetObject.Ship;
			if (targetShip != null)
			{
				command = ((shipCommand.Type == ShipCommandType.Follow) ? ((BaseFollowCommand)new FollowCommand(ship, ship.Commands.AllocLocalCommandID(), targetShip, CollisionAvoidanceFlags.All, isTentative: false)) : ((BaseFollowCommand)new AttackCommand(ship, ship.Commands.AllocLocalCommandID(), targetShip, CollisionAvoidanceFlags.All, isTentative: false, isConfirmed: true)));
				if (shipCommand.InitialSpeed > 0f)
				{
					ship.Physics.Body.LinearVelocity = (targetObject.Location.Center - ship.DetWorldCenter).Normalize() * shipCommand.InitialSpeed;
				}
			}
			else if (shipCommand.SuppressNoTagTargetFound)
			{
			}
		}
		else if (shipCommand.Type == ShipCommandType.MoveToLocation)
		{
			command = new MoveCommand(ship, ship.Commands.AllocGlobalCommandID(), targetObject.Location.Center, null, CollisionAvoidanceFlags.All, isTentative: false);
			if (shipCommand.InitialSpeed > 0f)
			{
				ship.Physics.Body.LinearVelocity = (targetObject.Location.Center - ship.DetWorldCenter).Normalize() * shipCommand.InitialSpeed;
			}
		}
		if (command != null)
		{
			ship.Commands.EnqueueCommand(command, append: false, confirmed: true);
		}
	}

	/// <summary>
	/// Returns the ID of the ship to spawn.
	/// </summary>
	private void PickSpawnShips(SimRoot sim, Rand rand, int wholeSpawnSeed, int index, int totalCount, Vector2 loc, List<(ID<BuiltinShipRules> ShipID, IReadOnlySet<ID<BuiltinShipTag>>? Tags, ID<FactionRules>? Faction)> toSpawn)
	{
		if (_rouletteWheel != null)
		{
			ID<BuiltinShipRules> id = _rouletteWheel.PickRandom(rand).Object.ShipID;
			ID<FactionRules>? faction = GameApp.Rules.BuiltinShips[id].Faction;
			toSpawn.Add((id, null, faction));
			return;
		}
		Range<int>? tier = Criteria.Tier;
		if (Criteria.UseLocalTier)
		{
			if (Criteria.UseTierField)
			{
				throw new InvalidOperationException("Cannot use both UseLocalTier and UseTierField.");
			}
			CareerGameModeManager mode = (sim.Game.Mode as CareerGameModeManager) ?? throw new InvalidOperationException("Can only use UseLocalTier with career mode.");
			Range<int> localTierRange = mode.GetMapNodeData(sim.MapNode).TierRange.Value;
			if (tier.HasValue)
			{
				Range<int> t = tier.GetValueOrDefault();
				tier = new Range<int>(t.Min + localTierRange.Min, t.Max + localTierRange.Max);
			}
			else
			{
				tier = localTierRange;
			}
		}
		else if (Criteria.UseTierField)
		{
			CareerSimModeManager mode2 = (sim.Mode as CareerSimModeManager) ?? throw new InvalidOperationException("Can only use UseTierField with career mode.");
			int fieldTier = mode2.TierFields.GetTier(loc);
			if (tier.HasValue)
			{
				Range<int> t2 = tier.GetValueOrDefault();
				tier = new Range<int>(t2.Min + fieldTier, t2.Max + fieldTier);
			}
			else
			{
				tier = fieldTier;
			}
		}
		TempList<Range<int>?> tiersToSpawn = TempList<Range<int>?>.Alloc();
		if (Criteria.FleetTierRemapTable != null)
		{
			if (tier.HasValue)
			{
				Range<int> t3 = tier.GetValueOrDefault();
				if (t3.Min == t3.Max)
				{
					if (Criteria.FleetTierRemapTable.TryGetValue(t3.Min, out int[][] newTiers))
					{
						int[] array = rand.SelectElement(newTiers);
						foreach (int newTier in array)
						{
							tiersToSpawn.Add(newTier);
						}
					}
					goto IL_020b;
				}
			}
			throw new InvalidOperationException("Cannot use FleetTierRemapTable without a definitive original tier.");
		}
		goto IL_020b;
		IL_020b:
		if (tiersToSpawn.Count == 0)
		{
			tiersToSpawn.Add(tier);
		}
		for (int j = 0; j < tiersToSpawn.Count; j++)
		{
			List<ID<FactionRules>> factions = null;
			if (SimObjectSpawner.s_synchronizedFaction.HasValue)
			{
				factions = new List<ID<FactionRules>>();
				factions.Add(SimObjectSpawner.s_synchronizedFaction.Value);
			}
			else if (Criteria.UseLocalFactionWeights)
			{
				FloatRouletteWheel<ID<FactionRules>> wheel = new FloatRouletteWheel<ID<FactionRules>>();
				FactionRules[] factions2 = GameApp.Rules.Factions;
				foreach (FactionRules fr in factions2)
				{
					float str = sim.MapNode.GetFactionStrength(fr.ID);
					if (str > 0f && (Criteria.Factions == null || Criteria.Factions.Contains(fr.ID)))
					{
						wheel.Add(fr.ID, str);
					}
				}
				factions = new List<ID<FactionRules>>();
				factions.Add(wheel.PickRandom(rand).Object);
			}
			else
			{
				factions = Criteria.Factions;
			}
			Range<int>? tierToSpawn = tiersToSpawn[j];
			if (Criteria.UseEvenTierDistribution && tierToSpawn.HasValue)
			{
				Range<int> t4 = tierToSpawn.GetValueOrDefault();
				while (t4.Min < t4.Max && !GameApp.Rules.BuiltinShips.HasMatchingShips(factions, t4.Min, Criteria.Difficulty, Criteria.Tags))
				{
					t4.Min++;
				}
				while (t4.Max > t4.Min && !GameApp.Rules.BuiltinShips.HasMatchingShips(factions, t4.Max, Criteria.Difficulty, Criteria.Tags))
				{
					t4.Max--;
				}
				int range = t4.Max - t4.Min + 1;
				int specificTier = index * range / totalCount + t4.Min;
				tierToSpawn = specificTier;
			}
			BuiltinShipRules ship;
			do
			{
				ship = ((!Criteria.UseEvenShipTypeDistribution) ? GameApp.Rules.BuiltinShips.GetRandomMatchingShip(rand, factions, tierToSpawn, Criteria.Difficulty, Criteria.Tags) : GameApp.Rules.BuiltinShips.GetMatchingShipAtLoopingIndex(index * tiersToSpawn.Count + j + wholeSpawnSeed, factions, tierToSpawn, Criteria.Difficulty, Criteria.Tags));
				if (ship != null)
				{
					continue;
				}
				if (Criteria.AllowTierRangeExpansion && tierToSpawn.HasValue)
				{
					Range<int> t5 = tierToSpawn.GetValueOrDefault();
					if (t5.Max - t5.Min < 10000)
					{
						tierToSpawn = new Range<int>(t5.Min - 1, t5.Max + 1);
						continue;
					}
				}
				StringBuilder error = new StringBuilder("Unable to find any ships that match criteria:");
				StringBuilder stringBuilder = error;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
				handler.AppendLiteral("\n\tFactions: ");
				handler.AppendFormatted((factions != null) ? string.Join(", ", factions) : "Any");
				stringBuilder2.Append(ref handler);
				stringBuilder = error;
				StringBuilder stringBuilder3 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(9, 1, stringBuilder);
				handler.AppendLiteral("\n\tTiers: ");
				string value;
				if (tierToSpawn.HasValue)
				{
					Range<int> t6 = tierToSpawn.GetValueOrDefault();
					value = $"{t6.Min} to {t6.Max}";
				}
				else
				{
					value = "Any";
				}
				handler.AppendFormatted(value);
				stringBuilder3.Append(ref handler);
				stringBuilder = error;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder);
				handler.AppendLiteral("\n\tDifficulty: ");
				Range<int>? difficulty = Criteria.Difficulty;
				string value2;
				if (difficulty.HasValue)
				{
					Range<int> d = difficulty.GetValueOrDefault();
					value2 = $"{d.Min} to {d.Max}";
				}
				else
				{
					value2 = "Any";
				}
				handler.AppendFormatted(value2);
				stringBuilder4.Append(ref handler);
				stringBuilder = error;
				StringBuilder stringBuilder5 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(8, 1, stringBuilder);
				handler.AppendLiteral("\n\tTags: ");
				HashSet<ID<BuiltinShipTag>> tags = Criteria.Tags;
				handler.AppendFormatted((tags != null) ? string.Join(", ", tags) : "Any");
				stringBuilder5.Append(ref handler);
				throw new InvalidOperationException(error.ToString());
			}
			while (ship == null);
			if (SimObjectSpawner.s_synchronizeFactionsCount > 0)
			{
				ID<FactionRules>? iD = SimObjectSpawner.s_synchronizedFaction;
				if (!iD.HasValue)
				{
					SimObjectSpawner.s_synchronizedFaction = ship.Faction;
				}
			}
			toSpawn.Add((ship.ID, ship.Tags, ship.Faction));
		}
	}

	/// <summary>
	/// Outputs the AI information to use given the specified ship tags.
	/// </summary>
	private void GetAIInfo(SpawnedObjectCollection spawnedObjects, Vector2 loc, Rand rand, IReadOnlySet<ID<BuiltinShipTag>>? tags, out ID<ShipAIRules>? type, out AIParameters? parameters, ObjectID? fleetLeader)
	{
		if (AIByTag == null || AIByTag.Count == 0)
		{
			type = null;
			parameters = null;
			return;
		}
		AIInfo info = null;
		if (tags != null)
		{
			foreach (ID<BuiltinShipTag> tag in tags)
			{
				if (AIByTag.TryGetValue(tag, out info))
				{
					break;
				}
			}
		}
		if (info == null)
		{
			AIByTag.TryGetValue(default, out info);
		}
		if (info != null)
		{
			type = info.Type;
			parameters = info.Parameters;
			SpawnedObjectSearch patrolOriginTag = info.PatrolOriginTag;
			if (patrolOriginTag != null)
			{
				parameters = parameters.Clone();
				parameters.PatrolOrigin = spawnedObjects.FindObject(patrolOriginTag, loc, rand).Location.Center;
			}
			if (fleetLeader.HasValue)
			{
				parameters = parameters.Clone();
				parameters.FleetLeader = fleetLeader;
			}
		}
		else
		{
			type = null;
			parameters = null;
		}
	}

	/// <summary>
	/// Outputs the AI information to use given the specified ship tags.
	/// </summary>
	private ShipCommand? GetCommandForShip(IReadOnlySet<ID<BuiltinShipTag>>? tags)
	{
		if (InitialShipCommandByTag == null || InitialShipCommandByTag.Count == 0)
		{
			return null;
		}
		ShipCommand shipCommand = null;
		if (tags != null)
		{
			foreach (ID<BuiltinShipTag> tag in tags)
			{
				if (InitialShipCommandByTag.TryGetValue(tag, out shipCommand))
				{
					break;
				}
			}
		}
		if (shipCommand == null)
		{
			InitialShipCommandByTag.TryGetValue(default, out shipCommand);
		}
		return shipCommand;
	}

	/// <summary>
	/// Outputs the fame reward information for the spawned ship.
	/// </summary>
	private void GetFameInfo(ID<BuiltinShipRules> shipID, out int fame, out int maxFame, Rand rand)
	{
		fame = Fame;
		maxFame = MaxFame;
		if (FamePerTier != null || MaxFamePerTier != null)
		{
			int? tier = GameApp.Rules.BuiltinShips[shipID].Tier;
			if (tier.HasValue)
			{
				int tier2 = tier.GetValueOrDefault();
				if (FamePerTier != null && FamePerTier.TryGetValue(tier2, out var fameRange))
				{
					fame += rand.Int32(fameRange);
				}
				if (MaxFamePerTier != null && MaxFamePerTier.TryGetValue(tier2, out var maxFameRange))
				{
					maxFame = Mathx.Min(maxFame, rand.Int32(maxFameRange));
				}
			}
		}
		if (GameApp.IsDemo)
		{
			maxFame = Mathx.Min(maxFame, 140);
		}
	}

	/// <summary>
	/// Returns the player index to use for a spawned ship.
	/// </summary>
	private int GetPlayerIndex(SimRoot sim, ID<FactionRules>? faction)
	{
		if (SimObjectSpawner.s_synchronizedAllegiance.HasValue)
		{
			return SimObjectSpawner.s_synchronizedAllegiance.Value;
		}
		int num;
		switch (Allegiance)
		{
		case ShipAllegiance.Player:
			num = 0;
			break;
		case ShipAllegiance.Neutral:
			num = -1;
			break;
		case ShipAllegiance.Barbarian:
			num = -2;
			break;
		case ShipAllegiance.Junk:
			num = -3;
			break;
		case ShipAllegiance.FactionMilitary:
			if (faction.HasValue)
			{
				ID<FactionRules> f2 = faction.GetValueOrDefault();
				num = GameApp.Rules.GetFactionRules(f2).MilitaryPlayerIndex;
				break;
			}
			throw new InvalidOperationException("Cannot spawn ship with 'FactionMilitary' allegiance if the ship itself has no faction.");
		case ShipAllegiance.FactionCivilian:
			if (faction.HasValue)
			{
				ID<FactionRules> f = faction.GetValueOrDefault();
				num = GameApp.Rules.GetFactionRules(f).CivilianPlayerIndex;
				break;
			}
			throw new InvalidOperationException("Cannot spawn ship with 'FactionCivilian' allegiance if the ship itself has no faction.");
		case ShipAllegiance.Unique:
			num = ((sim.Mode as CareerSimModeManager) ?? throw new InvalidOperationException("Cannot spawn ship with 'Unique' allegiance if the game mode is not Career Mode.")).AllocUniquePlayerIndex();
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		int ret = num;
		if (SimObjectSpawner.s_synchronizedAllegianceCount > 0)
		{
			num = SimObjectSpawner.s_synchronizedAllegiance.GetValueOrDefault();
			if (!SimObjectSpawner.s_synchronizedAllegiance.HasValue)
			{
				num = ret;
				SimObjectSpawner.s_synchronizedAllegiance = num;
			}
		}
		return ret;
	}
}
