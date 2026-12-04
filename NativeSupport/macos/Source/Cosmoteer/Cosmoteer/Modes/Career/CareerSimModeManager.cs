using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using Cosmoteer.Bullets;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.Factions;
using Cosmoteer.Game;
using Cosmoteer.Game.Gui.Resources;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Generators.Simulation;
using Cosmoteer.Localization;
using Cosmoteer.Modes.Career.Comms;
using Cosmoteer.Modes.Career.Map;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.Missions.Objectives;
using Cosmoteer.Modes.Career.Missions.Rewards;
using Cosmoteer.Modes.Career.TradeRoutes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.AI.CommsModules;
using Cosmoteer.Ships.Commands;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Resources;
using Cosmoteer.Ships.Resources;
using Cosmoteer.Ships.Special;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Doodads;
using Cosmoteer.Simulation.Stasis;
using Halfling;
using Halfling.Async;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Hierarchy;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Implements career-mode-specific functionality on top of the base game.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "CareerMode")]
internal class CareerSimModeManager : SimModeManager
{
	/// <summary>
	/// Stores information about the fame awarded when the player destroys the attached ship.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType]
	private class ShipFameInfo : SpecialShipComponent
	{
		[Serialize]
		public int Fame;

		[Serialize]
		public int MaxFame;

		public ShipFameInfo(int fame, int maxFame)
		{
			Fame = fame;
			MaxFame = maxFame;
		}
	}

	/// <summary>
	/// Stores information needed to track a ship's reduction in value over time.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[SerialDerivedType]
	private class ShipValueInfo : SpecialShipComponent
	{
		[Serialize]
		public int PrevValue;

		[Serialize]
		public ID<FactionRules> Faction;

		[Serialize]
		public bool IsCivilian;

		public ShipValueInfo(Ship ship, FactionRules fr)
		{
			PrevValue = GetReputationValue(ship);
			Faction = fr.ID;
			IsCivilian = ship.Metadata.PlayerIndex == fr.CivilianPlayerIndex;
		}

		/// <summary>
		/// Returns the value of the specified ship for the purposes of calculating reputation loss.
		/// </summary>
		public static int GetReputationValue(Ship ship)
		{
			if (ship.IsJunk)
			{
				return 0;
			}
			return ship.BasePhysicalValue + ship.Crew.TotalMoneyValue;
		}
	}

	/// <summary>
	/// Stores cached data for a single ship.
	/// </summary>
	private class CachedShipData
	{
		private static readonly ConditionalWeakTable<Ship, CachedShipData> s_data = new ConditionalWeakTable<Ship, CachedShipData>();

		public Time LastConstructionLegalCheckTime = Time.MinValue;

		public bool ConstructionLegalCheckResult;

		/// <summary>
		/// Private constructor to enforce usage of the GetFor() method.
		/// </summary>
		private CachedShipData()
		{
		}

		/// <summary>
		/// Returns the CachedShipData for the specified ship, creating it if necessary.
		/// </summary>
		public static CachedShipData GetFor(Ship ship)
		{
			if (ship == null)
			{
				throw new ArgumentNullException("ship");
			}
			return s_data.GetValue(ship, (Ship _) => new CachedShipData());
		}
	}

	/// <summary>
	/// Stores information about a truce between the player, and an AI ship.  Stores the old AI index for when it gets set to negative for truce.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class Truce
	{
		[Serialize]
		public ObjectID AIShipID;

		[Serialize]
		public ObjectID PlayerShipID;

		[Serialize(Optional = true)]
		public Time? TruceStartTime;

		[Serialize(Optional = true)]
		public float? TruceDuration;

		[Serialize(Optional = true)]
		public Vector2? Position;

		public Time? TruceEndTime
		{
			get
			{
				if (!TruceStartTime.HasValue || !TruceDuration.HasValue)
				{
					return null;
				}
				return TruceStartTime + TruceDuration;
			}
		}

		public Truce(ObjectID aiShipId, ObjectID playerShipID, Time truceStartTime, float truceDuration, Vector2? position = null)
		{
			AIShipID = aiShipId;
			PlayerShipID = playerShipID;
			TruceStartTime = truceStartTime;
			TruceDuration = truceDuration;
			Position = position;
		}
	}

	/// <summary>
	/// Stores information about a ProtectionAgreement between an attacker, and a ships that the player is protecting.  Made when AI surrenders to player so they don't keep doing naughty things.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	private class ProtectionAgreement
	{
		[Serialize]
		public HashSet<int> DefenderPlayerIndexs;

		[Serialize]
		public Time ProtectionEndTime;

		public ProtectionAgreement(HashSet<int> defenderPlayerIndexs, Time protectionEndTime)
		{
			DefenderPlayerIndexs = defenderPlayerIndexs;
			ProtectionEndTime = protectionEndTime;
		}
	}

	[Serialize(Optional = true)]
	private Time? _nextDeliveryMissionRefresh;

	[Serialize(Optional = true)]
	private int _nextUniquePlayerIndex = 100000;

	[Serialize(Optional = true)]
	private List<Truce> _truces = new List<Truce>();

	[Serialize(Optional = true)]
	private Dictionary<ObjectID, Time> _invincibleAiShips = new Dictionary<ObjectID, Time>();

	[Serialize(Optional = true)]
	private Dictionary<int, ProtectionAgreement> _protectionAgreements = new Dictionary<int, ProtectionAgreement>();

	[Serialize(Optional = true)]
	private bool _playerBrokeFavoredTruce;

	/// <summary>
	/// Tracks all the ship surrendering to and from AI ships
	/// </summary>
	[Serialize(Optional = true)]
	public HashSet<ObjectID> SurrenderedAIs = new HashSet<ObjectID>();

	[Serialize(Optional = true)]
	public HashSet<ObjectID> SurrenderedToAIs = new HashSet<ObjectID>();

	/// <summary>
	/// Gets the CareerModeRules object.
	/// </summary>
	public CareerModeRules Rules => GameApp.Rules.CareerMode;

	/// <summary>
	/// Gets the rules for the current combat difficulty level.
	/// </summary>
	public CombatDifficultyRules CombatDifficulty => GameMode.CombatDifficulty;

	/// <summary>
	/// Gets the rules for the current economic difficulty level.
	/// </summary>
	public EconDifficultyRules EconDifficulty => GameMode.EconDifficulty;

	/// <summary>
	/// Gets the CareerGameModeManager for the current game.
	/// </summary>
	public CareerGameModeManager GameMode => (CareerGameModeManager)Game.Mode;

	/// <summary>
	/// Gets the MapNodeData for the attached SimRoot.
	/// </summary>
	public CareerGameModeManager.MapNodeData MapNodeData => GameMode.GetMapNodeData(Sim.MapNode);

	/// <summary>
	/// Gets the SectorTypeRules for the attached MapNode sector.
	/// </summary>
	public SectorTypeRules SectorType => field ?? (field = MapNodeData.SectorType);

	/// <summary>
	/// Gets the ExplorationManager for the simulation.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public ExplorationManager Exploration { get; private set; }

	/// <summary>
	/// Gets the TradeRoutesManager for the simulation.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public TradeRoutesManager TradeRoutes { get; private set; }

	/// <summary>
	/// Gets the TierFieldManager for the simulation.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public TierFieldManager TierFields { get; private set; }

	/// <summary>
	/// Gets the WantedManager for the simulation.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public WantedManager Wanted { get; private set; }

	/// <summary>
	/// Gets the list of missions that are available through the simulation instance.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public MissionList SimGlobalAvailableMissions { get; private set; } = new MissionList();

	/// <summary>
	/// Gets a modifiable list of missions that are pending reward delivery from any station in this system.
	/// </summary>
	public MissionList SimGlobalPendingRewards { get; } = new MissionList();

	/// <summary>
	/// Gets a dictionary mapping all open comms channels. The AI ships are the keys and the player ships are the values.
	/// </summary>
	public Dictionary<Ship, HashSet<Ship>> OpenComms { get; } = new Dictionary<Ship, HashSet<Ship>>();

	/// <summary>
	/// Gets a dictionary mapping all the hailing ships. The Player indexs are the keys and the AI Hailing ships with their expiry time are the values.
	/// </summary>
	[Serialize(ReadContentOnly = true, Optional = true)]
	public Dictionary<int, List<(Ship, Time)>> ShipsHailingPlayer { get; } = new Dictionary<int, List<(Ship, Time)>>();

	/// <summary>
	/// Gets whether the player is in a free build mode.
	/// </summary>
	public override bool AllowFreeBuild => EconDifficulty.ConstructionMode == ConstructionMode.InstantFree;

	/// <summary>
	/// Creates a new CareerSimModeManager for the specified SimRoot.
	/// </summary>
	public CareerSimModeManager(SimRoot sim)
		: base(sim)
	{
		SetupSimComponents();
	}

	/// <summary>
	/// Creates a new CareerSimModeManager from the specified GenericSerialReader.
	/// </summary>
	[GenericConstructor]
	protected CareerSimModeManager(GenericSerialReader reader)
		: base(SerialState.CurrentOperation.GetCustomObject<SimRoot>())
	{
		SetupSimComponents();
		using SerialState state = SerialState.BeginOperation();
		state.SetCustomObject((SimModeManager?)this);
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this sim mode.
	/// </summary>
	public override void Dispose()
	{
		base.Dispose();
		Exploration.Dispose();
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public override void GetIntegrityHash(IntegrityHash iHash)
	{
		base.GetIntegrityHash(iHash);
		TradeRoutes.GetIntegrityHash(iHash);
		Wanted.GetIntegrityHash(iHash);
		TierFields.GetIntegrityHash(iHash);
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public override void InitSimRoot()
	{
		CareerGameModeManager.MapNodeData nodeData = MapNodeData;
		Sim.Rand.Reseed(nodeData.RandomSeed);
		SimulationGenerator systemGenerator = SectorType.SystemGenerator;
		SimRoot sim = Sim;
		FastRand rand = Sim.Rand;
		HashSet<ID<SimSpawner.SpawnFlag>> spawnFlags = GetSpawnFlags();
		systemGenerator.Generate(sim, rand, loadInstantly: true, default, 0f, addExistingSpawnTags: false, null, spawnFlags);
		TradeRoutes.InitSimRoot();
		AddResourceDeliveryMissions(Sim.Rand, SectorType.ResourceDeliveryMissions.SimultaneousMissionsPerStation);
	}

	/// <summary>
	/// Returns the spawn flags to use for spawners in this star system.
	/// </summary>
	public HashSet<ID<SimSpawner.SpawnFlag>> GetSpawnFlags()
	{
		HashSet<ID<SimSpawner.SpawnFlag>> ret = new HashSet<ID<SimSpawner.SpawnFlag>>();
		if (SectorType.SpawnFlags != null)
		{
			ret.AddRange(SectorType.SpawnFlags);
		}
		if (GameMode.DisableNebulas.Confirmed)
		{
			ret.Add(new ID<SimSpawner.SpawnFlag>("disable_nebulas"));
		}
		return ret;
	}

	/// <summary>
	/// Called after a new simulation has been created and initialized, or after a simulation has been loaded.
	/// </summary>
	/// <param name="loaded">True if the simulation was loaded from an existing saved simulation, otherwise false.</param>
	public override void OnSimStarting(bool loaded)
	{
		RedistributeOrphanedPlayerShips();
	}

	/// <summary>
	/// Called by the SimRoot to update any mode-specific logic at a fixed rate after the simulation updates.
	/// </summary>
	public override void FixedUpdate()
	{
		base.FixedUpdate();
		foreach (SightCircle sc in Sim.Ships.GetSightCirclesForTeam(0, deterministic: true))
		{
			POIDoodad.MarkAllDiscovered(Sim, sc.Circle);
		}
		ValidateTruces();
		ValidateInvincibility();
		ValidateShipHailing();
		_protectionAgreements.RemoveAll((KeyValuePair<int, ProtectionAgreement> pd) => pd.Value.ProtectionEndTime < Sim.LogicalTime);
		if (OpenComms.Count > 0)
		{
			using TempList<Ship> calleesToRemove = TempList<Ship>.Alloc();
			foreach (var (callee, callers) in OpenComms)
			{
				if (callee.AI != null)
				{
					foreach (AICommsModule module in callee.AI.CommsModules)
					{
						module.OnAITick(callee, callee.AI);
					}
				}
				using TempList<Ship> callersToRemove = TempList<Ship>.Alloc();
				foreach (Ship caller in callers)
				{
					if (!callee.ExistsInSim(Sim) || !CanShipCallShip(caller, callee) || !WillShipAnswerCall(caller, callee))
					{
						callersToRemove.Add(caller);
					}
				}
				foreach (Ship caller2 in callersToRemove)
				{
					callers.Remove(caller2);
				}
				if (callers.Count == 0)
				{
					calleesToRemove.Add(callee);
				}
			}
			foreach (Ship callee2 in calleesToRemove)
			{
				OpenComms.Remove(callee2);
			}
		}
		Time? nextDeliveryMissionRefresh = _nextDeliveryMissionRefresh;
		if (nextDeliveryMissionRefresh.HasValue)
		{
			Time nextDeliveryMissionRefresh2;
			for (nextDeliveryMissionRefresh2 = nextDeliveryMissionRefresh.GetValueOrDefault(); Sim.LogicalTime >= nextDeliveryMissionRefresh2; nextDeliveryMissionRefresh2 += (Time)(SectorType.ResourceDeliveryMissions.TimeLimit / SectorType.ResourceDeliveryMissions.SimultaneousMissionsPerStation))
			{
				if (nextDeliveryMissionRefresh2 + SectorType.ResourceDeliveryMissions.TimeLimit > Sim.LogicalTime)
				{
					AddResourceDeliveryMissions(Sim.Rand, 1);
				}
			}
			_nextDeliveryMissionRefresh = nextDeliveryMissionRefresh2;
		}
		else
		{
			_nextDeliveryMissionRefresh = Sim.LogicalTime + SectorType.ResourceDeliveryMissions.TimeLimit / SectorType.ResourceDeliveryMissions.SimultaneousMissionsPerStation;
		}
	}

	private void ValidateShipHailing()
	{
		if (ShipsHailingPlayer.Count <= 0)
		{
			return;
		}
		using TempList<int> playersToRemove = TempList<int>.Alloc();
		foreach (var (playerIndex, aiHailers) in ShipsHailingPlayer)
		{
			using TempList<(Ship, Time)> aiToRemove = TempList<(Ship, Time)>.Alloc();
			foreach (var hailerInfo in aiHailers)
			{
				if (Sim.LogicalTime > hailerInfo.Item2 || !hailerInfo.Item1.ExistsInSim(Sim))
				{
					aiToRemove.Add(hailerInfo);
					break;
				}
				bool noShipToHail = true;
				foreach (Ship ship in Sim.Ships.GetShipsForPlayer(playerIndex))
				{
					if (CanShipCallShip(ship, hailerInfo.Item1) && WillShipAnswerCall(ship, hailerInfo.Item1))
					{
						noShipToHail = false;
						break;
					}
				}
				if (noShipToHail)
				{
					aiToRemove.Add(hailerInfo);
					break;
				}
			}
			foreach (var ai in aiToRemove)
			{
				aiHailers.Remove(ai);
			}
			if (aiHailers.Count == 0)
			{
				playersToRemove.Add(playerIndex);
			}
		}
		foreach (int player in playersToRemove)
		{
			ShipsHailingPlayer.Remove(player);
		}
	}

	/// <summary>
	/// Called when the specified ship is spawned via a ShipSpawner or StasisShipSpawner.
	/// </summary>
	public override void OnShipSpawned(Ship ship, bool isInitSpawn)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (!isInitSpawn || ship.IsHumanPlayerShip)
		{
			return;
		}
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (Rules.NpcSpawnedResourceFractions.TryGetValue(rr.ID, out var fractionRange))
			{
				_InitializeStoragesForResource(rr, fractionRange);
			}
		}
		void _AdjustResources(ISimpleResourceStorage storage, Range<float> resourceFractionRange)
		{
			float f = ship.Rand.Single(resourceFractionRange);
			storage.Resources = (int)Mathx.Round((float)storage.Resources * f);
		}
		void _InitializeStoragesForResource(ResourceRules resourceType, Range<float> resourceFractionRange)
		{
			foreach (IManagedResourceComponent managedComponent in ship.ResourceStorages.RegisteredComponents)
			{
				IManagedResourceComponent managedResourceComponent = managedComponent;
				if (!(managedResourceComponent is ISimpleResourceStorage storage))
				{
					if (managedResourceComponent is ICompositeResourceStorageContainer composite)
					{
						foreach (ISimpleResourceStorage subStorage in composite.SubStorages)
						{
							if (subStorage.ResourceType == resourceType.ID)
							{
								_AdjustResources(subStorage, resourceFractionRange);
							}
						}
					}
				}
				else if (!managedComponent.IsManualResourceSupplier)
				{
					if (storage is ICompositeResourceStorageContainer)
					{
						ISimpleResourceStorage storage2 = storage;
						if (storage2.ResourceType == resourceType.ID)
						{
							_AdjustResources(storage2, resourceFractionRange);
						}
					}
				}
				else if (storage.ResourceType == resourceType.ID)
				{
					_AdjustResources(storage, resourceFractionRange);
				}
			}
		}
	}

	/// <summary>
	/// Returns the stasis mode for the specified ship.
	/// </summary>
	public override StasisMode GetShipStasisMode(Ship ship)
	{
		if (!ship.IsJunk && ship.IsHumanPlayerShip && _ShipExists())
		{
			return StasisMode.Root;
		}
		return StasisMode.Normal;
		bool _ShipExists()
		{
			if (ship.ExistsInSim(Sim))
			{
				return true;
			}
			if (ship.Sim == Sim)
			{
				ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
				if (optionalConstructionManager != null && optionalConstructionManager.HasAnyQueued)
				{
					return true;
				}
			}
			return false;
		}
	}

	/// <summary>
	/// Returns the xml-formatted text to display on the specified ship on mouse-over.
	/// </summary>
	public override string GetShipMouseOverText(Ship ship, Color? overrideColor = null)
	{
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			if (ship.IsWithinSightOfLocalPlayer)
			{
				FactionRules faction = FactionRules.GetShipFaction(ship);
				if (faction != null)
				{
					sb.Append(faction.TextIconXml);
				}
				int? shipTier = GetShipTier(ship);
				if (shipTier.HasValue)
				{
					int tier = shipTier.GetValueOrDefault();
					sb.Append(tier.ToXmlTierString());
					sb.Append(' ');
				}
			}
			sb.Append(base.GetShipMouseOverText(ship, overrideColor));
			if (ship.IsWithinSightOfLocalPlayer)
			{
				int fame = GetShipFameReward(ship, applyDifficultyScaling: true);
				if (fame > 0)
				{
					StringBuilder stringBuilder = sb;
					StringBuilder stringBuilder2 = stringBuilder;
					StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(44, 1, stringBuilder);
					handler.AppendLiteral("<nostyle>\n<s14><fame>");
					handler.AppendFormatted(fame);
					handler.AppendLiteral("</fame></s14></nostyle>");
					stringBuilder2.Append(ref handler);
				}
			}
			ship.GetMissionAssociation(out Mission mission);
			if (mission != null)
			{
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder3 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(14, 1, stringBuilder);
				handler.AppendLiteral("\n<gray>");
				handler.AppendFormatted(mission.Name);
				handler.AppendLiteral("</gray>");
				stringBuilder3.Append(ref handler);
			}
			return sb.ToString();
		}
	}

	/// <summary>
	/// Returns how construction and repairs for the specified ship should be performed and paid for.
	/// </summary>
	public override ConstructionMode GetConstructionMode(Ship? ship)
	{
		if (ship != null && !ship.IsHumanPlayerShip)
		{
			return ConstructionMode.CrewResources;
		}
		if (AllowFreeBuild)
		{
			return ConstructionMode.InstantFree;
		}
		if (GameMode.IsSalvagingDisabled)
		{
			return ConstructionMode.InstantCredits;
		}
		if (GameMode.DisableCrewConstruction.Confirmed)
		{
			return ConstructionMode.InstantResources;
		}
		return EconDifficulty.ConstructionMode;
	}

	/// <summary>
	/// Returns whether and why construction is legal or illegal for the specified ship.
	/// </summary>
	public override ConstructionLegality GetConstructionLegality(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		ConstructionLegality baseLegality = base.GetConstructionLegality(ship);
		if (baseLegality != ConstructionLegality.Legal)
		{
			return baseLegality;
		}
		ConstructionMode mode = GetConstructionMode(ship);
		if ((uint)(mode - 1) <= 1u)
		{
			CachedShipData cached = CachedShipData.GetFor(ship);
			if ((cached.ConstructionLegalCheckResult && Sim.LogicalTime > cached.LastConstructionLegalCheckTime) || (!cached.ConstructionLegalCheckResult && Sim.LogicalTime >= cached.LastConstructionLegalCheckTime + CombatDifficulty.EnemyCombatNoBuildDuration))
			{
				Circle c = new Circle(ship.DetWorldCenter, CombatDifficulty.EnemyCombatNoBuildRadius);
				using TempList<Ship> ships = TempList<Ship>.Alloc();
				Sim.Ships.DetFindIntersectingWith(c, ships, approximate: true, null, (Ship s) => s.IsEnemiesWith(ship) && s.Weapons.LastWeaponFireTime + CombatDifficulty.EnemyCombatNoBuildDuration >= Sim.LogicalTime);
				cached.ConstructionLegalCheckResult = ships.Count == 0;
				cached.LastConstructionLegalCheckTime = Sim.LogicalTime;
			}
			if (!cached.ConstructionLegalCheckResult)
			{
				return ConstructionLegality.IllegalInCombat;
			}
			return ConstructionLegality.Legal;
		}
		return ConstructionLegality.Legal;
	}

	/// <summary>
	/// Returns whether the specified helper ship can help the specified under-construction ship with construction activities.
	/// </summary>
	public override bool CanShipHelpWithConstruction(Ship helper, Ship underConstruction)
	{
		if (!base.CanShipHelpWithConstruction(helper, underConstruction))
		{
			return helper.AI?.WillHelpWithConstruction(underConstruction) ?? false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified player is allowed to start a new ship at the specified location.
	/// </summary>
	/// <param name="errorText">The text to display to the player describing why they can't create a new ship at that location.</param>
	public override bool AllowStartNewShip(int playerIndex, Vector2 worldLoc, [MaybeNullWhen(true)] out string errorText)
	{
		int team = Game.GetPlayerState(playerIndex, deterministic: false).Team;
		if (!Sim.Ships.TeamSightCirclesContains(team, worldLoc, deterministic: true) || !Sim.Ships.Any((Ship s) => s.IsAlliesWith(playerIndex) && s.DetWorldBoundingCircle.Inflate(s.Crew.Rules.LoseHomeShipDistance).Contains(in worldLoc)))
		{
			errorText = Strings.GetText("Hud/NewShipTooFar");
			return false;
		}
		ConstructionMode mode = GetConstructionMode(null);
		if ((uint)(mode - 1) <= 1u)
		{
			Circle c = new Circle(in worldLoc, CombatDifficulty.EnemyCombatNoBuildRadius);
			if (Sim.Ships.DetHasIntersectingWith(c, approximate: true, false, (Ship s) => s.IsEnemiesWith(playerIndex)))
			{
				errorText = Strings.GetText("Hud/NewShipNearEnemies");
				return false;
			}
		}
		errorText = null;
		return true;
	}

	public override int GetSaleRefund(IRefundable ware, bool isPlayer)
	{
		if (!isPlayer)
		{
			return (int)Mathx.Floor((float)ware.Cost * ware.FractionalNonPlayerRefund);
		}
		return ware.Cost;
	}

	/// <summary>
	/// Returns the amount of money that it will cost to buy the specified type of resource.
	/// </summary>
	public override int GetResourceBuyCost(ID<ResourceRules> resourceType, int? sourcePlayerIndex)
	{
		float factor = 1f;
		if (sourcePlayerIndex.HasValue)
		{
			int spi = sourcePlayerIndex.GetValueOrDefault();
			FactionRules faction = FactionRules.GetFaction(spi);
			if (faction != null)
			{
				factor *= GameMode.GetCurrentReputationTitle(faction.ID).ResourceBuyCostFactor;
			}
		}
		return (int)Mathx.Ceiling((float)base.GetResourceBuyCost(resourceType, sourcePlayerIndex) * factor);
	}

	/// <summary>
	/// Returns the amount of money that will be refunded when selling the specified type of resources.
	/// </summary>
	public override int GetResourceSellRefund(ID<ResourceRules> resourceType, int? destPlayerIndex)
	{
		float factor = EconDifficulty.ResourceSaleRefund;
		if (destPlayerIndex.HasValue)
		{
			int dpi = destPlayerIndex.GetValueOrDefault();
			FactionRules faction = FactionRules.GetFaction(dpi);
			if (faction != null)
			{
				factor *= GameMode.GetCurrentReputationTitle(faction.ID).ResourceSellCostFactor;
			}
		}
		return (int)((float)base.GetResourceSellRefund(resourceType, destPlayerIndex) * factor);
	}

	/// <summary>
	/// Returns whether it should be possible to add crew to the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowAddCrew(Ship ship, bool automatic)
	{
		return AllowFreeBuild;
	}

	/// <summary>
	/// Returns whether it should be possible to remove crew from the specified ship from within the crew UI.
	/// </summary>
	public override bool AllowRemoveCrew(Ship ship, bool automatic, out bool givesRefund)
	{
		givesRefund = false;
		if (!AllowFreeBuild)
		{
			return !automatic;
		}
		return true;
	}

	/// <summary>
	/// Returns whether the specified homeless crew is allowed to be culled from the game.
	/// </summary>
	public override bool AllowCullHomelessCrew(CrewSoul crew)
	{
		bool flag = !GameMode.IsHumanPlayerIndex(crew.PlayerIndex);
		bool flag2 = flag;
		if (flag2)
		{
			Ship currentShip = crew.CurrentShip;
			bool flag3 = ((currentShip == null || currentShip.IsJunk) ? true : false);
			flag2 = flag3;
		}
		return flag2;
	}

	/// <summary>
	/// Returns the maximum number of additional crew that can be given to the specified player.
	/// </summary>
	public override int GetMaxAdditionalPlayerCrew(int playerIndex)
	{
		int cur = GameMode.GetTotalPlayerCrew(playerIndex);
		int max = GameMode.GetCurrentMaxCrew();
		return Mathx.Max(max - cur, 0);
	}

	/// <summary>
	/// Returns whether the specified player index is a human player.
	/// </summary>
	public override bool IsHumanPlayerAllegiance(int playerIndex)
	{
		if (playerIndex >= 0)
		{
			return playerIndex < Rules.MaxPlayers;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship should *not* use player nuggets for construction.
	/// </summary>
	public override bool DontUsePlayerNuggetsForConstruction(Ship ship)
	{
		return !IsHumanPlayerShip(ship);
	}

	/// <summary>
	/// Returns whether 'sourcePlayer' can attack the ships of 'targetPlayer'.
	/// </summary>
	public override bool CanAttack(int sourcePlayer, int targetPlayer)
	{
		if (sourcePlayer == targetPlayer)
		{
			return true;
		}
		if (GameMode.IsHumanPlayerIndex(sourcePlayer))
		{
			return !GameMode.IsHumanPlayerIndex(targetPlayer);
		}
		return true;
	}

	/// <summary>
	/// Adds a temporary truce between two teams for the specified duration.
	/// </summary>
	public void AddTruce(Ship aiShip, Ship playerShip, Time duration, Vector2? position = null)
	{
		Truce truce = GetTruce(aiShip);
		if (truce != null)
		{
			truce.TruceStartTime = Sim.LogicalTime;
			truce.TruceDuration = duration;
		}
		else
		{
			Truce newTruce = new Truce(aiShip.UniqueID, playerShip.UniqueID, Sim.LogicalTime, duration, position);
			_truces.Add(newTruce);
		}
		ClearAggressivePlayerActsToAndFromShip(aiShip);
		Game.GetPlayerState(-aiShip.Metadata.PlayerIndex, deterministic: true).Team = aiShip.Metadata.Team;
		aiShip.Metadata.PlayerIndex = -aiShip.Metadata.PlayerIndex;
	}

	/// <summary>
	/// Adds a temporary invincibility to the specified ship for the specified duration.
	/// </summary>
	public void AddInvincibleShip(Ship aiShip, Time duration)
	{
		_invincibleAiShips[aiShip.UniqueID] = Sim.LogicalTime + duration;
	}

	/// <summary>
	/// Adds a temporary protection agreement where the aiShip may not be enemies with all the ships defended by the player.
	/// </summary>
	public void AddProtectionAgreement(Ship aiShip, Ship playerShip, Time duration)
	{
		int attackerIndex = aiShip.Metadata.PlayerIndex;
		Circle protectedCheckCircle = new Circle(playerShip.DetWorldCenter, playerShip.Sensors.RadarRadius);
		using TempList<Ship> friendlyShips = TempList<Ship>.Alloc();
		Sim.Ships.DetFindIntersectingWith(protectedCheckCircle, friendlyShips, approximate: true, false, (Ship ship) => !AreEnemies(playerShip.Metadata.PlayerIndex, ship.Metadata.PlayerIndex) && AreEnemies(attackerIndex, ship.Metadata.PlayerIndex));
		HashSet<int> defenderIndexes = new HashSet<int>(friendlyShips.Select((Ship s) => s.Metadata.PlayerIndex));
		if (_protectionAgreements.TryGetValue(attackerIndex, out ProtectionAgreement protectionAgreement))
		{
			protectionAgreement.ProtectionEndTime = Sim.LogicalTime + duration;
			protectionAgreement.DefenderPlayerIndexs.UnionWith(defenderIndexes);
		}
		else
		{
			_protectionAgreements[attackerIndex] = new ProtectionAgreement(defenderIndexes, Sim.LogicalTime + duration);
		}
	}

	/// <summary>
	/// adjust the things that could break truce like fires and flying bullets
	/// </summary>
	public void ClearAggressivePlayerActsToAndFromShip(Ship aiShip)
	{
		using TempList<PlayerState> players = TempList<PlayerState>.Alloc();
		Game.GetHumanPlayerStates(players, deterministic: true);
		foreach (PlayerState playerState in players)
		{
			aiShip.Statuses.ClearPlayerSources(playerState.Index);
			aiShip.Weapons.ClearAllWeaponTargetsAtPlayerIndex(playerState.Index);
			foreach (Ship playerShip in Sim.Ships.GetShipsForPlayer(playerState.Index))
			{
				playerShip.Statuses.ClearPlayerSources(aiShip.Metadata.PlayerIndex);
				playerShip.Weapons.ClearAllWeaponTargetsAtPlayerIndex(aiShip.Metadata.PlayerIndex);
				playerShip.Commands.RemoveAll((Command c) => c is IAttackCommand attackCommand && attackCommand.Target == aiShip);
			}
		}
		foreach (Bullet bullet in Sim.Bullets.Where((Bullet b) => b.TargetShip != null && b.SourceShip != null))
		{
			if ((bullet.TargetShip == aiShip && IsHumanPlayerShip(bullet.SourceShip)) || (bullet.SourceShip == aiShip && IsHumanPlayerShip(bullet.TargetShip)))
			{
				bullet.TargetShip = null;
			}
		}
	}

	/// <summary>
	/// Removes an on going truce, making these two now potential enemies
	/// </summary>
	public void CheckIfTruceBroken(Ship aiShip)
	{
		Truce truce = GetTruce(aiShip);
		if (truce == null)
		{
			return;
		}
		if (SurrenderedAIs.Contains(aiShip.UniqueID))
		{
			_playerBrokeFavoredTruce = true;
			int fameLoss = (int)((float)Rules.Dialogue.FameLostOnTruceBreak * GameMode.GetCurrentFameTitle().FameLevelMultiplier);
			if (fameLoss > GameMode.PlayerFame)
			{
				fameLoss = GameMode.PlayerFame;
			}
			GameMode.PlayerFame -= fameLoss;
			GameMode.DoTruceBrokenAnimation(fameLoss);
		}
		using TempList<Truce> trucesToRemove = TempList<Truce>.Alloc();
		foreach (Truce t in _truces)
		{
			MetaShip? metaShip = MetaShip.GetInSim(Sim, t.AIShipID);
			if (metaShip.HasValue && AreAllies(metaShip.Value.PlayerIndex, aiShip.Metadata.PlayerIndex))
			{
				trucesToRemove.Add(t);
			}
		}
		foreach (Truce t2 in trucesToRemove)
		{
			RemoveTruce(t2);
		}
		RemoveTruce(truce);
	}

	/// <summary>
	/// Returns whether the specified players are enemies.
	/// </summary>
	public override bool AreEnemies(int player1, int player2)
	{
		if (AreTruced(player1, player2) || HasProtectionAgreement(player1, player2))
		{
			return false;
		}
		if (Wanted.IsPlayerWantedBy(player1, player2) || Wanted.IsPlayerWantedBy(player2, player1))
		{
			return true;
		}
		bool isP1CivilianOrPlayer = GameMode.IsHumanPlayerIndex(player1) || PlayerIndexes.IsFactionCivilian(player1);
		bool isP2CivilianOrPlayer = GameMode.IsHumanPlayerIndex(player2) || PlayerIndexes.IsFactionCivilian(player2);
		if (isP1CivilianOrPlayer & isP2CivilianOrPlayer)
		{
			return false;
		}
		if (PlayerIndexes.IsFactionMilitary(player1) & isP2CivilianOrPlayer)
		{
			return false;
		}
		if (PlayerIndexes.IsFactionMilitary(player2) & isP1CivilianOrPlayer)
		{
			return false;
		}
		return base.AreEnemies(player1, player2);
	}

	/// <summary>
	/// Returns whether the specified landmark should be visible on radar of the specified team, or null to use the default behavior.
	/// </summary>
	public override bool? IsLandmarkOnRadarOfTeam(bool isDiscovered, int team)
	{
		if (!isDiscovered && team == 0)
		{
			return null;
		}
		return true;
	}

	/// <summary>
	/// Returns whether a fire can be started on the specified ship.
	/// </summary>
	public override bool CanStartFire(Ship ship)
	{
		return !ship.IsJunk;
	}

	/// <summary>
	/// Called when a part is damaged.
	/// </summary>
	public override void OnPartDamaged(Ship ship, Part part, int damage)
	{
		base.OnPartDamaged(ship, part, damage);
		CheckIfWarTriggered(ship);
		AccumulateReputationLoss(ship);
	}

	/// <summary>
	/// Called when a part is destroyed.
	/// This will be called in addition to OnPartDamaged().
	/// </summary>
	public override void OnPartDestroyed(Ship ship, Part part)
	{
		base.OnPartDestroyed(ship, part);
		CheckIfWarTriggered(ship);
		AccumulateReputationLoss(ship);
	}

	/// <summary>
	/// Called when a shield is damaged.
	/// </summary>
	public override void OnShieldDamaged(Ship ship, ArcShield shield, int damage)
	{
		base.OnShieldDamaged(ship, shield, damage);
		CheckIfWarTriggered(ship);
	}

	/// <summary>
	/// Called when a crew is killed.
	/// </summary>
	public override void OnCrewKilled(CrewSoul crew, Vector2 worldLoc, Ship? wasOnShip, Ship? wasAssignedToShip)
	{
		base.OnCrewKilled(crew, worldLoc, wasOnShip, wasAssignedToShip);
		if (wasAssignedToShip != null)
		{
			AccumulateReputationLoss(wasAssignedToShip);
		}
	}

	/// <summary>
	/// Called when a ship is split into multiple ships.
	/// </summary>
	public override void OnShipSplit(Ship oldShip, IReadOnlyList<Ship> newShips)
	{
		base.OnShipSplit(oldShip, newShips);
		AccumulateReputationLoss(oldShip);
	}

	/// <summary>
	/// Returns the updated allegiance for a ship that has just lost a part or crew.
	/// </summary>
	public override int GetAllegianceForReducedShip(Ship ship, Ship? originalShip, out int? updateCrewAllegiance)
	{
		if (ship.IsHumanPlayerShip)
		{
			updateCrewAllegiance = null;
			if (ship.Crew.Assigned.Count == 0 || (!ship.Commands.HasSignificantCommandParts && ship.Crew.OnShip.Count == 0 && ship.Crew.TotalCrewCapacityWithConstruction == 0))
			{
				return -3;
			}
			return ship.Metadata.PlayerIndex;
		}
		if (ship.Crew.Assigned.Count == 0 || !_ShipHasNonJunkCategories())
		{
			updateCrewAllegiance = -1;
			return -3;
		}
		updateCrewAllegiance = null;
		return ship.Metadata.PlayerIndex;
		static bool _ShipHasAnyBlueprintPartsInCategories(HashSet<ID<PartCategory>> categories, Ship s)
		{
			foreach (ID<PartCategory> cat in categories)
			{
				if (s.BlueprintParts.HasPartsInCategory(cat))
				{
					return true;
				}
			}
			return false;
		}
		static bool _ShipHasAnySignificantPartsInCategories(HashSet<ID<PartCategory>> categories, Ship s)
		{
			foreach (ID<PartCategory> cat in categories)
			{
				if (s.Parts.HasPartsInCategory(cat, (Part p) => p.IsSignificant))
				{
					return true;
				}
			}
			return false;
		}
		bool _ShipHasNonJunkCategories()
		{
			HashSet<ID<PartCategory>>[] nonJunkShipCategorySets = Rules.NonJunkShipCategorySets;
			foreach (HashSet<ID<PartCategory>> set in nonJunkShipCategorySets)
			{
				if (_ShipHasAnyBlueprintPartsInCategories(set, originalShip ?? ship) && !_ShipHasAnySignificantPartsInCategories(set, ship))
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Returns whether the 'callee' ship can call the 'caller' ship via comms.
	/// </summary>
	public bool CanShipCallShip(Ship caller, Ship callee, bool acceptOutOfRange = false)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		if (caller.IsHumanPlayerShip && caller != callee && (acceptOutOfRange || caller.Sensors.DetWorldCommsCircle.IntersectsWith(callee.DetWorldBoundingCircle)) && (caller.IsEnemiesWith(callee) ? callee.IsWithinSightOfPlayer(caller.Metadata.PlayerIndex) : callee.IsWithinRadarOfPlayer(caller.Metadata.PlayerIndex)))
		{
			return callee.AI?.CanBeCalledBy(caller) ?? callee.IsSignificant;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the 'caller' ship will answer a call from the 'callee' ship.
	/// </summary>
	public bool WillShipAnswerCall(Ship caller, Ship callee)
	{
		if (caller.IsHumanPlayerShip && caller != callee && caller.Sensors.DetWorldCommsCircle.IntersectsWith(callee.DetWorldBoundingCircle) && callee.Commands.CanExecuteCrewCommandsFrom(callee.Metadata.PlayerIndex) && (!callee.TryGetSpecialComponent<SpaceStation>(out var station) || station.IsOperating))
		{
			if (!callee.IsHumanPlayerShip)
			{
				return callee.AI?.WillAnswerCallFrom(caller) ?? false;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether resources are allowed to be traded for money from the specified source ship to the specified sink ship.
	/// </summary>
	public override bool AllowResourceTrade(Ship caller, Ship callee)
	{
		if (caller.DetWorldBoundingCircle.Inflate(caller.Crew.Rules.LoseHomeShipWarningDistance).IntersectsWith(callee.DetWorldBoundingCircle))
		{
			return callee.AI?.WillTradeWith(caller) ?? false;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship will allow the specified crew to refill its O2 supply at its airlocks.
	/// </summary>
	public override bool AllowO2Refill(Ship ship, CrewSoul crew)
	{
		if (!base.AllowO2Refill(ship, crew))
		{
			return ship.AI?.WillAllowO2Refill(crew) ?? false;
		}
		return true;
	}

	/// <summary>
	/// Sends a hail request to a player
	/// CareerGameModeManager handles button flashing by checking hailers
	/// If they accept the hail, the reason for the hail will be re-pulled.
	/// </summary>
	public async void AIHailPlayer(Ship aiCaller, Ship playerReceiver)
	{
		if (Settings.PauseWhenHailedByEnemy && AreEnemies(aiCaller.Metadata.PlayerIndex, playerReceiver.Metadata.PlayerIndex))
		{
			Game.NetManager.EnqueueInput(new MPSetPausedInput(paused: true));
		}
		AddAIHailer(playerReceiver.Metadata.PlayerIndex, aiCaller, Rules.Dialogue.AIHailDuration);
		CommsCallWidget callWidget = new CommsCallWidget(playerReceiver, aiCaller);
		Game.Gui.RootWidget.AddChild(callWidget);
		if (playerReceiver.IsLocalPlayerShip)
		{
			App.Audio.Play(Rules.Gui.Comms.HailingSound, AudioGroups.Interface);
		}
		await App.Clock.UntilElapsed(Rules.Gui.Comms.HoldGuiOnAICallDuration);
		Game.Gui.RootWidget.Children.Remove(callWidget);
	}

	public Ship? GetDialogueLeaderAgainstPlayer(Ship aiShip, List<Ship> nearbyShips)
	{
		return nearbyShips.Where((Ship s) => aiShip.Metadata.Team == s.Metadata.Team && s.AI?.GetCommsModule<AIDialogueModule>() != null && AreEnemies(s.Metadata.PlayerIndex, Game.LocalPlayerIndex)).MaxBy((Ship s) => s.BaseBlueprintCost);
	}

	/// <summary>
	/// Attempts to have the 'caller' ship call/hail the 'callee' ship.
	/// </summary>
	public async Task<bool> TryShipCall(Ship caller, Ship callee, bool skipHail = false)
	{
		if (caller == null)
		{
			throw new ArgumentNullException("caller");
		}
		if (callee == null)
		{
			throw new ArgumentNullException("callee");
		}
		if (!skipHail)
		{
			CommsCallWidget callWidget = new CommsCallWidget(callee);
			Game.Gui.RootWidget.AddChild(callWidget);
			App.Audio.Play(Rules.Gui.Comms.HailingSound, AudioGroups.Interface);
			await App.Clock.UntilElapsed(Rules.Gui.Comms.HailingSound.Sounds[0].Duration);
			Game.Gui.RootWidget.Children.Remove(callWidget);
		}
		if (WillShipAnswerCall(caller, callee))
		{
			if (callee.IsHumanPlayerShip)
			{
				CrewAndResourceTransferWindow.OpenWindow(Game, caller, callee);
			}
			else
			{
				Game.Gui.FloatingWindows.AddChild(new CommWindow(Game, caller, callee));
			}
			App.Clock.ResetThisFrameElapsedTime();
			App.Audio.Play(Rules.Gui.Comms.HailAnsweredSound, AudioGroups.Interface);
			return true;
		}
		CommsCallFailedWidget ccfw = new CommsCallFailedWidget(callee);
		Game.Gui.RootWidget.AddChild(ccfw);
		App.Audio.Play(Rules.Gui.Comms.HailFailedSound, AudioGroups.Interface);
		await Until.Event((EventHandler<ParentEventArgs> eh) =>
		{
			ccfw.Unparented += eh;
		}, (EventHandler<ParentEventArgs> eh) =>
		{
			ccfw.Unparented -= eh;
		});
		return false;
	}

	/// <summary>
	/// Redistributes any player ships that are no longer associated with a human to one of the remaining players.
	/// </summary>
	public void RedistributeOrphanedPlayerShips()
	{
		int giveToIndex = Game.HumanPlayersIndexes.Min();
		foreach (Ship ship in Sim.Ships)
		{
			if (ship.Metadata.PlayerIndex >= 0 && ship.Metadata.PlayerIndex < Rules.MaxPlayers && !ship.IsHumanPlayerShip)
			{
				ShipMetadata metadata = ship.Metadata;
				int? originalPlayerIndex = metadata.OriginalPlayerIndex;
				int valueOrDefault = originalPlayerIndex.GetValueOrDefault();
				if (!originalPlayerIndex.HasValue)
				{
					valueOrDefault = ship.Metadata.PlayerIndex;
					int? num = (metadata.OriginalPlayerIndex = valueOrDefault);
				}
				ship.Metadata.PlayerIndex = giveToIndex;
			}
		}
	}

	/// <summary>
	/// Sets the fame and maximum fame rewarded for the specified ship.
	/// These values are *not* scaled by difficulty.
	/// </summary>
	public void SetShipFameInfo(Ship ship, int fame, int maxFame)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.TryGetSpecialComponent<ShipFameInfo>(out var info))
		{
			info.Fame = fame;
			info.MaxFame = maxFame;
		}
		else
		{
			ship.AddSpecialComponent(new ShipFameInfo(fame, maxFame));
		}
	}

	/// <summary>
	/// Outputs the fame and maximum fame awarded for the specified ship.
	/// </summary>
	public void GetShipFameInfo(Ship ship, out int fame, out int maxFame, bool applyDifficultyScaling)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.TryGetSpecialComponent<ShipFameInfo>(out var info))
		{
			fame = info.Fame;
			if (applyDifficultyScaling)
			{
				fame = (int)((float)fame * EconDifficulty.FameRewardFactor);
			}
			maxFame = info.MaxFame;
		}
		else
		{
			fame = 0;
			maxFame = 0;
		}
	}

	/// <summary>
	/// Returns the amount of fame that the player will receive for destroying the specified ship, which is influenced by their current fame.
	/// </summary>
	public int GetShipFameReward(Ship ship, bool applyDifficultyScaling)
	{
		GetShipFameInfo(ship, out var fame, out var maxFame, applyDifficultyScaling);
		if (fame > 0)
		{
			return Mathx.Min(fame, Mathx.Max(maxFame - GameMode.PlayerFame, 0));
		}
		return 0;
	}

	/// <summary>
	/// Returns the danger tier of the specified ship, or null if it doesn't have one.
	/// </summary>
	public int? GetShipTier(Ship ship)
	{
		if (ship.SpecialStasisHandler is StasisShipSpawner.StasisHandler handler)
		{
			return handler.OriginalSpawner.ObjectTier;
		}
		return null;
	}

	/// <summary>
	/// Allocates and returns a new player index that should be unique within the owning simulation instance.
	/// </summary>
	public int AllocUniquePlayerIndex()
	{
		return _nextUniquePlayerIndex++;
	}

	/// <summary>
	/// Returns the chance (between 0 and 1) that a resource nugget should be dropped.
	/// </summary>
	public override float GetNuggetDropChance(ResourceRules rr, NuggetDropSource dropSource, float salvageFraction, bool isPlayer, Ship? sourceShip)
	{
		if (GameMode.IsSalvagingDisabled && dropSource == NuggetDropSource.Part && sourceShip != null && sourceShip.Rules.SalvagingDisabledSuppressesResourceDrops)
		{
			return 0f;
		}
		float chance = base.GetNuggetDropChance(rr, dropSource, salvageFraction, isPlayer, sourceShip);
		if (dropSource == NuggetDropSource.Part)
		{
			chance = ((!isPlayer) ? (chance * EconDifficulty.EnemyResourceDropRateFactor) : (chance * Mathx.Lerp(EconDifficulty.SelfResourceDropRateFactor, 1f, salvageFraction)));
		}
		return Mathx.Min(chance, 1f);
	}

	/// <summary>
	/// Returns whether the specified part will only provide a partial refund when deconstructed.
	/// </summary>
	public override bool IsPartialDeconstructionRefund(Part part)
	{
		if ((part.Flags & PartFlags.BuiltByPlayer) != 0)
		{
			return part.Damage > part.SalvageDamage;
		}
		return true;
	}

	/// <summary>
	/// Returns the amount by which damage should be scaled.
	/// </summary>
	public override float GetDamageFactor(int? sourcePlayer, int? hitPlayer)
	{
		int num;
		if (sourcePlayer.HasValue)
		{
			int sp = sourcePlayer.GetValueOrDefault();
			num = (GameMode.IsHumanPlayerIndex(sp) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool sourceIsHuman = (byte)num != 0;
		bool hitIsHuman = false;
		bool hitIsJunk = false;
		if (hitPlayer.HasValue)
		{
			int hp = hitPlayer.GetValueOrDefault();
			hitIsHuman = GameMode.IsHumanPlayerIndex(hp);
			hitIsJunk = hp == -3;
		}
		if (!sourceIsHuman & hitIsHuman)
		{
			return CombatDifficulty.DamageFromEnemies;
		}
		if (sourceIsHuman && !hitIsHuman && !hitIsJunk)
		{
			return CombatDifficulty.DamageVsEnemies;
		}
		return 1f;
	}

	/// <summary>
	/// Returns whether the specified ship is invulnerable.
	/// </summary>
	public override bool IsInvulnerable(Ship ship)
	{
		if (ship.IsHumanPlayerShip)
		{
			return CombatDifficulty.IsPlayerInvulnerable;
		}
		return _invincibleAiShips.ContainsKey(ship.UniqueID);
	}

	/// <summary>
	/// Returns the amount by which resource drains should be scaled.
	/// </summary>
	public override float GetResourceDrainFactor(int? sourcePlayer, int hitPlayer)
	{
		int num;
		if (sourcePlayer.HasValue)
		{
			int sp = sourcePlayer.GetValueOrDefault();
			num = (GameMode.IsHumanPlayerIndex(sp) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool sourceIsHuman = (byte)num != 0;
		bool hitIsHuman = GameMode.IsHumanPlayerIndex(hitPlayer);
		if (sourceIsHuman && !hitIsHuman)
		{
			return CombatDifficulty.ResourceDrainVsEnemies;
		}
		if (!sourceIsHuman & hitIsHuman)
		{
			return CombatDifficulty.ResourceDrainFromEnemies;
		}
		return 1f;
	}

	public override StatusFactors GetStatusFactors(ID<StatusType> statusType, int? sourcePlayer, int hitPlayer)
	{
		int num;
		if (sourcePlayer.HasValue)
		{
			int sp = sourcePlayer.GetValueOrDefault();
			num = (GameMode.IsHumanPlayerIndex(sp) ? 1 : 0);
		}
		else
		{
			num = 0;
		}
		bool sourceIsHuman = (byte)num != 0;
		bool hitIsHuman = GameMode.IsHumanPlayerIndex(hitPlayer);
		if (sourceIsHuman)
		{
			if (!hitIsHuman)
			{
				return CombatDifficulty.StatusFactorsVsEnemies.GetValueOrDefault(statusType, new StatusFactors());
			}
		}
		else if (hitIsHuman)
		{
			return CombatDifficulty.StatusFactorsFromEnemies.GetValueOrDefault(statusType, new StatusFactors());
		}
		return new StatusFactors();
	}

	/// <summary>
	/// Returns whether the specific ship should rotate when performing an FTL jump.
	/// </summary>
	public override bool ShouldFtlJumpRotate(Ship ship)
	{
		return !ship.Weapons.HasNearbyEnemy;
	}

	/// <summary>
	/// Returns whether the A.I. can attack the specified ship.
	/// </summary>
	public override bool AllowAIToAttack(Ship sourceShip, Ship targetShip)
	{
		if (targetShip.IsWithinRadarOfTeam(0))
		{
			if (targetShip.IsHumanPlayerShip)
			{
				return targetShip.IsSignificant;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Potentially modifies the A.I. attack value of the specified ship.
	/// </summary>
	public override void ModifyAIAttackValue(Ship sourceShip, Ship targetShip, ref float value)
	{
		if (PlayerIndexes.IsFactionCivilian(targetShip.Metadata.PlayerIndex))
		{
			value /= 10000f;
		}
	}

	/// <summary>
	/// Add a hailer that the player can accept.  Used by the commstoolbox through IsShipHailing
	/// </summary>
	public void AddAIHailer(int? playerIndex, Ship hailer, Time hailDuration)
	{
		if (!playerIndex.HasValue)
		{
			playerIndex = Game.LocalPlayerIndex;
		}
		if (!ShipsHailingPlayer.TryGetValue(playerIndex.Value, out List<(Ship, Time)> hailingShips))
		{
			hailingShips = new List<(Ship, Time)>();
			ShipsHailingPlayer.Add(playerIndex.Value, hailingShips);
		}
		hailingShips.Add((hailer, hailDuration + Sim.LogicalTime));
	}

	public void RemoveAIHailer(Ship hailer, int playerIndex)
	{
		if (ShipsHailingPlayer.ContainsKey(playerIndex))
		{
			ShipsHailingPlayer[playerIndex].RemoveAll(((Ship, Time) hs) => hs.Item1 == hailer);
			if (ShipsHailingPlayer[playerIndex].Count == 0)
			{
				ShipsHailingPlayer.Remove(playerIndex);
			}
		}
	}

	public bool IsShipHailingLocalPlayer(Ship hailer)
	{
		return IsShipHailing(hailer, Game.LocalPlayerIndex);
	}

	public bool IsShipHailing(Ship hailer, int playerIndex)
	{
		if (!ShipsHailingPlayer.ContainsKey(playerIndex))
		{
			return false;
		}
		foreach (var item in ShipsHailingPlayer[playerIndex])
		{
			if (item.Item1 == hailer)
			{
				return true;
			}
		}
		return false;
	}

	public int? GetSurrenderForPrice(Ship surrenderer, Ship surrenderingTo)
	{
		bool aiDefaultingToAcceptSurrender;
		return GetSurrenderForPrice(surrenderer, surrenderingTo, out aiDefaultingToAcceptSurrender);
	}

	/// <summary>
	/// Gets the price that one would pay should a surrendering take place, between two ships.
	/// The AI of the exchange decides if the surrender should take place or not, and its price.
	/// Return null if it should not take place.   Called non deterministicly
	/// </summary>
	public int? GetSurrenderForPrice(Ship surrenderer, Ship surrenderingTo, out bool aiDefaultingToAcceptSurrender)
	{
		Ship playerShip = (surrenderer.IsHumanPlayerShip ? surrenderer : surrenderingTo);
		Ship aiShip = (surrenderer.IsHumanPlayerShip ? surrenderingTo : surrenderer);
		AIDialogueModule aiDialogueModule = aiShip.AI.GetCommsModule<AIDialogueModule>();
		bool isPlayerSurrendering = surrenderer.IsHumanPlayerShip;
		aiDefaultingToAcceptSurrender = false;
		bool wantedPlayerIsSurrendering = isPlayerSurrendering && Wanted.IsPlayerWantedBy(playerShip.Metadata.PlayerIndex, aiShip.Metadata.PlayerIndex);
		if (!wantedPlayerIsSurrendering)
		{
			if (!AreEnemies(surrenderer.Metadata.PlayerIndex, surrenderingTo.Metadata.PlayerIndex))
			{
				return null;
			}
			if (!isPlayerSurrendering && (_playerBrokeFavoredTruce || !aiDialogueModule.WouldConsiderSurrenderingToPlayer))
			{
				return null;
			}
		}
		Circle teamCheckCircle = new Circle(aiShip.DetWorldCenter, Rules.Dialogue.SurrenderAreaCheckRadius);
		using (TempList<Ship> nearbyShips = TempList<Ship>.Alloc())
		{
			SimShipsManager shipManager = playerShip.Sim.Ships;
			shipManager.DetFindIntersectingWith(teamCheckCircle, nearbyShips, approximate: true, false);
			Ship aiLeaderShip = GetDialogueLeaderAgainstPlayer(aiShip, nearbyShips);
			if (aiLeaderShip == null)
			{
				aiLeaderShip = aiShip;
			}
			AIDialogueModule leaderDialogueModule = aiLeaderShip.AI.GetCommsModule<AIDialogueModule>();
			if ((!wantedPlayerIsSurrendering & isPlayerSurrendering) && !leaderDialogueModule.WouldConsiderAcceptingSurrenderFromPlayer)
			{
				return null;
			}
			float surrenderingToFirepower = _getTotalFirepower(nearbyShips.Where((Ship ship) => ship.Metadata.Team == surrenderingTo.Metadata.Team && AreEnemies(ship.Metadata.PlayerIndex, surrenderer.Metadata.PlayerIndex)));
			float surrendererFirePower = _getTotalFirepower(nearbyShips.Where((Ship ship) => ship.Metadata.Team == surrenderer.Metadata.Team && AreEnemies(ship.Metadata.PlayerIndex, surrenderingTo.Metadata.PlayerIndex)));
			if (!(surrendererFirePower <= 0f) || !(surrenderingToFirepower > 0f) || SpaceStation.GetStation(surrenderer, onlyOperating: false) != null)
			{
				bool willSurrenderOutOfFear = true;
				float surrenderHealthPercent = (float)surrenderer.BasePhysicalValue / (float)surrenderer.BaseBlueprintCost;
				float surrendererPowerScore = Mathx.Pow(surrendererFirePower, Rules.Dialogue.SurrenderFirepowerWeightExponent) * Mathx.Pow(surrenderer.BaseBlueprintCost, Rules.Dialogue.SurrenderShipCostWeightExponent) * surrenderHealthPercent;
				float surrenderingToHealthPercent = (float)surrenderingTo.BasePhysicalValue / (float)surrenderingTo.BaseBlueprintCost;
				float surrenderingToPowerScore = Mathx.Pow(surrenderingToFirepower, Rules.Dialogue.SurrenderFirepowerWeightExponent) * Mathx.Pow(surrenderingTo.BaseBlueprintCost, Rules.Dialogue.SurrenderShipCostWeightExponent) * surrenderingToHealthPercent;
				float scorePercent = ((surrenderingToPowerScore == 0f) ? float.PositiveInfinity : (surrendererPowerScore / surrenderingToPowerScore));
				if (scorePercent > aiDialogueModule.ValueRatioDifferenceToSurrender)
				{
					willSurrenderOutOfFear = false;
				}
				if (!isPlayerSurrendering && (surrenderer.BasePhysicalValue == surrenderer.BaseBlueprintCost || playerShip.Weapons.LastWeaponFireTime > Sim.LogicalTime + Rules.Dialogue.LastFireTimeToBeConsideredAttacking))
				{
					willSurrenderOutOfFear = false;
				}
				if (!willSurrenderOutOfFear)
				{
					if (!isPlayerSurrendering || (!wantedPlayerIsSurrendering && !(1f / scorePercent > aiDialogueModule.ValueRatioDifferenceToSurrender)))
					{
						return null;
					}
					aiDefaultingToAcceptSurrender = true;
				}
			}
			int surrenderPayout = 0;
			if (!isPlayerSurrendering)
			{
				surrenderPayout = (int)Mathx.Floor((float)aiShip.BasePhysicalValue * aiDialogueModule.Rules.AISurrenderPayoutMultiple);
			}
			else
			{
				float playerPayout = 0f;
				foreach (Ship aiAllyShip in nearbyShips.Where((Ship s) => s.Metadata.Team == aiShip.Metadata.Team && AreEnemies(s.Metadata.PlayerIndex, playerShip.Metadata.PlayerIndex)))
				{
					playerPayout += (float)(aiAllyShip.BaseBlueprintCost - aiAllyShip.BasePhysicalValue);
				}
				playerPayout *= aiDialogueModule.Rules.PlayerSurrenderPayoutMultiple;
				playerPayout += (float)Rules.Dialogue.PlayerSurrenderBaseCost * GameMode.GetCurrentFameTitle().FameLevelMultiplier;
				if (wantedPlayerIsSurrendering)
				{
					FactionRules fr = FactionRules.GetFaction(aiShip.Metadata.Team);
					if (fr != null)
					{
						playerPayout += (float)Rules.Dialogue.PlayerWantedPayoffCost * GameMode.GetCurrentFameTitle().FameLevelMultiplier;
						playerPayout *= GameMode.GetCurrentReputationTitle(fr.ID).WantedPayoffMultiple;
					}
				}
				surrenderPayout = (int)Mathx.Floor(playerPayout);
			}
			return (int)Mathx.RoundToMult(surrenderPayout, Rules.Dialogue.SurrenderPayoutRoundToMultiple);
		}
		static float _getTotalFirepower(IEnumerable<Ship> allyShips)
		{
			float teamsFirePower = 0f;
			foreach (Ship ship in allyShips)
			{
				teamsFirePower += ship.Weapons.GetTotalFirePower();
			}
			return teamsFirePower;
		}
	}

	/// <summary>
	/// Should be called when resources have been picked up as part of a trade.
	/// </summary>
	public override void OnResourceTradePickup(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
		base.OnResourceTradePickup(tradeType, resourceType, amount, crew, sourceShip, sinkShip);
		ShipAI ai = sourceShip?.AI;
		if (ai == null)
		{
			return;
		}
		foreach (AIMissionProviderModule missionProvider in ai.CommsModules.OfType<AIMissionProviderModule>())
		{
			foreach (Mission m in missionProvider.Missions)
			{
				using TempList<DeliverResourcesObjective> objectives = TempList<DeliverResourcesObjective>.Alloc();
				m.GetObjectives(objectives);
				foreach (DeliverResourcesObjective obj in objectives)
				{
					obj.OnResourceTradePickup(this, new ResourceTradeEventArgs(tradeType, resourceType, amount, crew, sourceShip, sinkShip));
				}
			}
		}
	}

	/// <summary>
	/// Should be called when resources have been delivered as part of a trade.
	/// </summary>
	public override void OnResourceTradeDelivery(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
		base.OnResourceTradeDelivery(tradeType, resourceType, amount, crew, sourceShip, sinkShip);
		ShipAI ai = sinkShip?.AI;
		if (ai == null)
		{
			return;
		}
		foreach (AIMissionProviderModule missionProvider in ai.CommsModules.OfType<AIMissionProviderModule>())
		{
			foreach (Mission m in missionProvider.Missions)
			{
				using TempList<DeliverResourcesObjective> objectives = TempList<DeliverResourcesObjective>.Alloc();
				m.GetObjectives(objectives);
				foreach (DeliverResourcesObjective obj in objectives)
				{
					obj.OnResourceTradeDelivery(this, new ResourceTradeEventArgs(tradeType, resourceType, amount, crew, sourceShip, sinkShip));
				}
			}
		}
	}

	/// <summary>
	/// Outputs the texture and world-to-UV transformation matrix for the "unexplored areas", if any.
	/// </summary>
	public override void GetUnexploredTexture(out Texture? tex, out Matrix worldToUVTransform)
	{
		Exploration.GetUnexploredTexture(out tex, out worldToUVTransform);
	}

	/// <summary>
	/// Draws any mode-specific game objects onto the minimap in world space.
	/// </summary>
	public override void DrawMinimapObjects(Color colorScale, RotRect viewRect, float pixelScale, RotRect minimapWorldBounds)
	{
		base.DrawMinimapObjects(colorScale, viewRect, pixelScale, minimapWorldBounds);
		Exploration.DrawOnMinimap(colorScale, viewRect);
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public override void DrawUnderlay()
	{
		foreach (KeyValuePair<Ship, HashSet<Ship>> openComms in OpenComms)
		{
			foreach (Ship playerShip in openComms.Value)
			{
				DrawRadioUnderlay(playerShip.WorldBoundingCircle, openComms.Key.WorldBoundingCircle, openComms.Key.WorldBoundingRadius, Rules.Gui.Comms.HailUnderlayInCommsMaterial);
			}
		}
	}

	/// <summary>
	/// Draws the radio underlay between the specified ship circles.
	/// </summary>
	public void DrawRadioUnderlay(Circle fromCircle, Circle toCircle, float toShipRadius, IMaterial material)
	{
		Vector2 perp = (toCircle.Center - fromCircle.Center).Normalize().Perp();
		Vector2 p1 = fromCircle.Center - perp * fromCircle.Radius;
		Vector2 p2 = toCircle.Center - perp * toCircle.Radius;
		Vector2 p3 = fromCircle.Center + perp * fromCircle.Radius;
		Vector2 p4 = toCircle.Center + perp * toCircle.Radius;
		Vector2? vector = new Segment(in p1, in p4).FindIntersection(new Segment(in p3, in p2));
		if (vector.HasValue)
		{
			Vector2 intersection = vector.GetValueOrDefault();
			float d1 = p1.DistanceTo(in intersection);
			float d2 = p2.DistanceTo(in intersection);
			float d3 = p3.DistanceTo(in intersection);
			float d4 = p4.DistanceTo(in intersection);
			Quad quad = new Quad(Rect.Zero);
			quad.V1.Location = p1;
			quad.V2.Location = p2;
			quad.V3.Location = p3;
			quad.V4.Location = p4;
			quad.V1.Location.Z = (d1 + d4) / d4;
			quad.V2.Location.Z = (d2 + d3) / d3;
			quad.V3.Location.Z = (d3 + d2) / d2;
			quad.V4.Location.Z = (d4 + d1) / d1;
			App.Graphics.SetToMaterial(material);
			App.Graphics.SetVector2(ShaderConstantIDs.RadioFromLoc, fromCircle.Center);
			App.Graphics.SetFloat(ShaderConstantIDs.RadioFromRadius, fromCircle.Radius);
			App.Graphics.SetVector2(ShaderConstantIDs.RadioToLoc, toCircle.Center);
			App.Graphics.SetFloat(ShaderConstantIDs.RadioToRadius, toShipRadius);
			App.Graphics.SetFloat(ShaderConstantIDs.RadioDist, fromCircle.Center.DistanceTo(in toCircle.Center));
			App.Graphics.Draw(in quad);
		}
	}

	/// <summary>
	/// Creates and initializes any career-specific simulation scene components.
	/// </summary>
	[MemberNotNull("Exploration")]
	[MemberNotNull("TradeRoutes")]
	[MemberNotNull("Wanted")]
	[MemberNotNull("TierFields")]
	private void SetupSimComponents()
	{
		Sim.Stasis.SelfActive = true;
		Exploration = new ExplorationManager(Sim);
		TradeRoutes = new TradeRoutesManager(Sim, MapNodeData.SectorType.TradeRoutes);
		Wanted = new WantedManager(Sim);
		TierFields = new TierFieldManager(Sim);
		Sim.Nuggets.IsUsingDots = true;
		Sim.Nuggets.DotTeam = 0;
		Sim.Ships.Added += OnShipAdded;
	}

	/// <summary>
	/// Called when a ship is added to the simulation.
	/// </summary>
	private void OnShipAdded(object? sender, Ship ship)
	{
		FactionRules fr = FactionRules.GetShipFaction(ship);
		if (fr != null && !ship.TryGetSpecialComponent<ShipValueInfo>(out var _))
		{
			ship.AddSpecialComponent(new ShipValueInfo(ship, fr));
		}
	}

	/// <summary>
	/// Will be called when the specified ship becomes junk.
	/// </summary>
	protected override void OnShipJunked(Ship ship, int oldAllegiance)
	{
		base.OnShipJunked(ship, oldAllegiance);
		ship.Statuses.ClearOnShipJunked();
		ship.OptionalConstructionManager?.CancelAll(cancelPrePurchased: true);
		if (ship.IsWithinSightOfTeam(0) && Game.HumanPlayersIndexes.Any((int i) => AreEnemies(oldAllegiance, i)))
		{
			int fame = GetShipFameReward(ship, applyDifficultyScaling: true);
			if (fame > 0)
			{
				GameMode.PlayerFame += fame;
			}
		}
		SetShipFameInfo(ship, 0, 0);
	}

	/// <summary>
	/// Initializes all of the resource delivery missions.
	/// </summary>
	private void AddResourceDeliveryMissions(Rand rand, int countPerStation)
	{
		foreach (MetaSpaceStation station in SpaceStation.GetStations(Sim, onlyOperating: false))
		{
			MissionList missionList = station.GetProvidedMissions();
			if (missionList != null)
			{
				for (int i = 0; i < countPerStation; i++)
				{
					Time timeLimit = SectorType.ResourceDeliveryMissions.TimeLimit / countPerStation * (float)(i + 1);
					Mission m = CreateResourceDeliveryMission(station.MetaShip, rand, timeLimit, missionList);
					missionList.AddMission(m);
				}
			}
		}
	}

	/// <summary>
	/// Creates a new dynamic resource delivery mission with the specified time limit.
	/// </summary>
	private Mission CreateResourceDeliveryMission(MetaShip toShip, Rand rand, Time timeLimit, MissionList existingMissions)
	{
		ResourceDeliveryMissionRules rules = SectorType.ResourceDeliveryMissions;
		using TempFloatRouletteWheel<ResourceDeliveryMissionRules.DeliveryTypeRules> typeWheel = TempFloatRouletteWheel<ResourceDeliveryMissionRules.DeliveryTypeRules>.Alloc();
		ResourceDeliveryMissionRules.DeliveryTypeRules[] deliveryTypes = rules.DeliveryTypes;
		foreach (ResourceDeliveryMissionRules.DeliveryTypeRules dt in deliveryTypes)
		{
			typeWheel.Add(dt, dt.RandomWeight);
		}
		ResourceDeliveryMissionRules.DeliveryTypeRules type;
		do
		{
			type = typeWheel.RemoveRandom(rand).Object;
		}
		while (existingMissions.Any((Mission m) => m.HasObjective((Objective o) => o is DeliverResourcesObjective deliverResourcesObjective && deliverResourcesObjective.ResourceType == type.ResourceType)));
		Mission mission = new Mission(Game, rules.Metatype, FactionRules.GetShipFaction(toShip)?.ID);
		mission.ShouldCheckDeliveryCapacity = true;
		int quantity = rand.Int32(type.Quantity);
		quantity = (int)(Mathx.Round((float)quantity / (float)type.RoundQuantityToMultiple) * (float)type.RoundQuantityToMultiple);
		DeliverResourcesObjective deliveryObjective = new DeliverResourcesObjective(type.ResourceType, quantity, new ObjectiveTargetShip(Sim, toShip));
		TimeLimitObjective timeLimitObjective = new TimeLimitObjective(new DeliverResourcesObjective[1] { deliveryObjective }, Sim.LogicalTime, timeLimit);
		ReceiveRewardsObjective rewardsObjective = new ReceiveRewardsObjective(new ObjectiveTargetShip(Sim, toShip));
		SequentialObjective seqObjective = new SequentialObjective(new Objective[2] { timeLimitObjective, rewardsObjective });
		mission.AddObjective(seqObjective);
		int sellPrice = GetResourceSellRefund(type.ResourceType, toShip.PlayerIndex);
		int money = (int)Mathx.Ceiling((float)(quantity * sellPrice) * rules.RewardMoneyPerSellPrice);
		money = (int)(Mathx.Round((float)money / (float)rules.RoundRewardMoneyToMultiple) * (float)rules.RoundRewardMoneyToMultiple);
		MoneyReward reward = new MoneyReward(mission, money);
		mission.AddReward(reward);
		return mission;
	}

	/// <summary>
	/// Should be called when the specified ship is damaged to accumulate lost reputation.
	/// </summary>
	private void AccumulateReputationLoss(Ship ship)
	{
		if (!ship.TryGetSpecialComponent<ShipValueInfo>(out var info))
		{
			return;
		}
		int newValue = ShipValueInfo.GetReputationValue(ship);
		if (newValue < info.PrevValue)
		{
			ActionSourcePlayer sourcePlayer = Sim.CurrentActionSourcePlayer;
			if (sourcePlayer != null && GameMode.IsHumanPlayerIndex(sourcePlayer.PlayerId))
			{
				int valueDamage = info.PrevValue - newValue;
				GameMode.AccumulateReputationLoss(valueDamage, info.Faction, info.IsCivilian);
			}
		}
		FactionRules fr = FactionRules.GetShipFaction(ship);
		if (fr != null)
		{
			info.PrevValue = Mathx.Min(newValue, info.PrevValue);
			info.Faction = fr.ID;
			info.IsCivilian = fr.CivilianPlayerIndex == ship.Metadata.PlayerIndex;
		}
		else
		{
			ship.RemoveSpecialComponent(info);
		}
	}

	/// <summary>
	/// Called when a non enemy ship has been hit by a player
	/// </summary>
	private void CheckIfWarTriggered(Ship hitShip)
	{
		if (Game == null)
		{
			return;
		}
		ActionSourcePlayer sourcePlayer = Sim.CurrentActionSourcePlayer;
		if (sourcePlayer == null || hitShip.IsEnemiesWith(sourcePlayer.PlayerId) || sourcePlayer.IsForgivable)
		{
			return;
		}
		if (sourcePlayer.SourceInitiateTime.HasValue)
		{
			Truce truce = GetTruce(hitShip);
			if (truce != null && sourcePlayer.SourceInitiateTime < truce.TruceStartTime)
			{
				return;
			}
		}
		if (!hitShip.IsJunk && !hitShip.IsHumanPlayerShip && GameMode.IsHumanPlayerIndex(sourcePlayer.PlayerId))
		{
			Wanted.WarTriggeredByPlayer(hitShip);
			CheckIfTruceBroken(hitShip);
		}
	}

	/// <summary>
	/// Returns an on going truce between two teams if there is one, otherwise returns null
	/// </summary>
	private bool AreTruced(int player1, int player2)
	{
		if (GameMode.IsHumanPlayerIndex(player1) && player2 <= -100)
		{
			return true;
		}
		if (GameMode.IsHumanPlayerIndex(player2) && player1 <= -100)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Gets the current truce or null if there is none.  Not used by areEnemies because that uses player indexs.  Instead used for tracking the timer.
	/// We don't need a player team because players share truces
	/// </summary>
	private Truce? GetTruce(Ship aIShip)
	{
		return _truces.FirstOrDefault((Truce truce) => truce.AIShipID == aIShip.UniqueID);
	}

	private void ValidateTruces()
	{
		if (_truces.Count <= 0)
		{
			return;
		}
		using TempList<Truce> trucesToRemove = TempList<Truce>.Alloc();
		foreach (Truce truce in _truces)
		{
			if (!truce.TruceEndTime.HasValue || truce.TruceEndTime < Sim.LogicalTime)
			{
				trucesToRemove.Add(truce);
			}
			else if (truce.Position.HasValue)
			{
				MetaShip? inSim = MetaShip.GetInSim(Sim, truce.PlayerShipID);
				if (inSim.HasValue && inSim.GetValueOrDefault().DetWorldCenter.DistanceSquaredTo(truce.Position.Value) > Rules.Dialogue.PlayerSurrenderCancelDistance.Squared())
				{
					trucesToRemove.Add(truce);
				}
			}
		}
		foreach (Truce truce2 in trucesToRemove)
		{
			RemoveTruce(truce2);
		}
	}

	private void ValidateInvincibility()
	{
		if (_invincibleAiShips.Count > 0)
		{
			_invincibleAiShips.RemoveAll((KeyValuePair<ObjectID, Time> x) => x.Value < Sim.LogicalTime);
		}
	}

	private void RemoveTruce(Truce truce)
	{
		MetaShip? metaShip = MetaShip.GetInSim(Sim, truce.AIShipID);
		MetaShip? inSim = MetaShip.GetInSim(Sim, truce.AIShipID);
		if (inSim.HasValue)
		{
			MetaShip ms = inSim.GetValueOrDefault();
			if (ms.PlayerIndex <= -100)
			{
				ms.PlayerIndex = -ms.PlayerIndex;
			}
		}
		_truces.Remove(truce);
	}

	/// <summary>
	/// If the player is truced with the AI, and has a protection agreement against them protecting the nearby friendly ships.
	/// </summary>
	private bool HasProtectionAgreement(int player1, int player2)
	{
		if (_protectionAgreements.Count <= 0)
		{
			return false;
		}
		if (!_IsProtectedFrom(player1, player2))
		{
			return _IsProtectedFrom(player2, player1);
		}
		return true;
		bool _IsProtectedFrom(int attackerIndex, int defenderIndex)
		{
			if (attackerIndex > -100)
			{
				return false;
			}
			if (_protectionAgreements.TryGetValue(attackerIndex, out ProtectionAgreement protectionDeclaration1))
			{
				return protectionDeclaration1.DefenderPlayerIndexs.Contains(defenderIndex);
			}
			return false;
		}
	}
}
