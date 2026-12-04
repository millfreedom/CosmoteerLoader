using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Cosmoteer.Data;
using Cosmoteer.Modes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Resources;
using Halfling;
using Halfling.Geometry;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Random;
using Halfling.Serialization;
using Halfling.Serialization.DefaultSerializers;

namespace Cosmoteer.Game.Multiplayer.MPInputs;

/// <summary>
/// Updates a ship with a ShipUpdateInfo.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "UpdateShip")]
internal class MPUpdateShipInput : MPInput
{
	/// <summary>
	/// Stores event subscriptions for an MPUpdateShipInput.
	/// </summary>
	private class Events
	{
		public EventHandler<EventArgs>? ShipUpdated;
	}

	private static readonly ConditionalWeakTable<Ship, List<ShipUpdateInfo>> s_localOptimisticUpdates = new ConditionalWeakTable<Ship, List<ShipUpdateInfo>>();

	private Events? _events;

	/// <summary>
	/// Gets the ShipUpdateInfo containing the ship modifications to make.
	/// </summary>
	[Serialize]
	public ShipUpdateInfo UpdateInfo { get; private set; }

	/// <summary>
	/// Gets the configuration flags for this update.
	/// </summary>
	[Serialize]
	public UpdateShipFlags Flags { get; private set; }

	/// <summary>
	/// Gets the UI toggle states for any newly-added parts.
	/// </summary>
	[Serialize(OverrideSerializer = typeof(NullableSerializer), OverrideDeserializer = typeof(NullableSerializer))]
	public Dictionary<PartSaveData, PartMetadata>? PartMetadata { get; private set; }

	/// <summary>
	/// Gets whether this input is empty and thus does not need to even be sent or executed locally.
	/// </summary>
	public override bool IsEmpty
	{
		get
		{
			if (!UpdateInfo.HasModifications && (PartMetadata == null || PartMetadata.Count == 0))
			{
				if ((Flags & UpdateShipFlags.ApplyBlueprintMetadata) != 0)
				{
					return !UpdateInfo.Ship.Metadata.HasUnappliedBlueprintStates;
				}
				return true;
			}
			return false;
		}
	}

	/// <summary>
	/// Invoked when the ship is successfully updated.
	/// </summary>
	public event EventHandler<EventArgs> ShipUpdated
	{
		add
		{
			if (_events == null)
			{
				_events = new Events();
			}
			Events? events = _events;
			events.ShipUpdated = (EventHandler<EventArgs>)Delegate.Combine(events.ShipUpdated, value);
		}
		remove
		{
			if (_events != null)
			{
				Events? events = _events;
				events.ShipUpdated = (EventHandler<EventArgs>)Delegate.Remove(events.ShipUpdated, value);
			}
		}
	}

	/// <summary>
	/// Creates a new MPUpdateShipInput that makes the specified set of modifications.
	/// </summary>
	public MPUpdateShipInput(ShipUpdateInfo sui, UpdateShipFlags flags, Dictionary<PartSaveData, PartMetadata>? partMetadata = null)
	{
		if (sui == null)
		{
			throw new ArgumentNullException("sui");
		}
		UpdateInfo = sui.Clone();
		Flags = flags;
		PartMetadata = partMetadata;
	}

	/// <summary>
	/// Called immediately upon enqueuing an input to execute any local-side player feedback.
	/// </summary>
	public override void ExecuteLocalImmediate(GameRoot game)
	{
		ShipUpdateInfo sui = UpdateInfo;
		if ((Flags & UpdateShipFlags.Build) != 0)
		{
			sui.ApplyBlueprints();
			sui.Ship.UpdateBlueprintValidity();
		}
		sui.Retain();
		List<ShipUpdateInfo> localOptimisiticUpdates = s_localOptimisticUpdates.GetOrCreateValue(sui.Ship);
		localOptimisiticUpdates.Add(sui);
	}

	/// <summary>
	/// Executes this input on the specified game.
	/// </summary>
	/// <param name="playerIndex">The index of the player that made this input.</param>
	/// <param name="playerID">The ID of the player that made this input.</param>
	/// <param name="force">If true, the command will not check to see whether the source player is authorized to execute it.</param>
	public override void Execute(GameRoot game, int playerIndex, MessengerID playerID, bool force = false)
	{
		ShipUpdateInfo sui = UpdateInfo;
		if (!sui.HasShip || !sui.Ship.ExistsInSim(game.Sim, falseIfNoParts: false) || !sui.Ship.Commands.IsCommandableBy(playerIndex) || ((Flags & UpdateShipFlags.BlueprintsOnly) != 0 && (sui.HasPhysicalModifications || sui.HasCrewModifications)))
		{
			return;
		}
		bool isLocal = playerID == game.NetManager.LocalPlayerID;
		bool isBuild = (Flags & UpdateShipFlags.Build) != 0;
		bool isRepair = (Flags & UpdateShipFlags.Repair) != 0;
		bool destroyBlocking = (Flags & UpdateShipFlags.DestroyBlocking) != 0;
		bool clearDestroyed = (Flags & UpdateShipFlags.ClearDestroyed) != 0;
		bool autoCrew = (Flags & UpdateShipFlags.ManualCrewUpdate) == 0;
		bool allowPartialConstruction = (Flags & UpdateShipFlags.AllowPartialConstruction) != 0;
		bool builtByPlayer = game.Mode.IsHumanPlayerIndex(playerIndex);
		ConstructionMode constructionMode;
		using (TempDictionary<PartInfo, BlueprintPart> blueprintPartCache = (isBuild ? TempDictionary<PartInfo, BlueprintPart>.Alloc() : null))
		{
			using TempDictionary<DoorInfo, BlueprintDoor> blueprintDoorCache = (isBuild ? TempDictionary<DoorInfo, BlueprintDoor>.Alloc() : null);
			List<ShipUpdateInfo> localOptimisticUpdates = s_localOptimisticUpdates.GetOrCreateValue(sui.Ship);
			for (int i = localOptimisticUpdates.Count - 1; i >= 0; i--)
			{
				using ShipUpdateInfo reversed = localOptimisticUpdates[i].Reverse();
				reversed.ApplyBlueprints(blueprintPartCache, blueprintDoorCache);
			}
			if (isLocal && localOptimisticUpdates.Count > 0 && localOptimisticUpdates[0].MatchesUpdates(sui))
			{
				localOptimisticUpdates[0].Release();
				localOptimisticUpdates.RemoveAt(0);
			}
			constructionMode = game.Sim.Mode.GetConstructionMode(sui.Ship);
			if (_CanApplyUpdate())
			{
				PartSaveData key;
				PartMetadata value;
				if (PartMetadata != null)
				{
					foreach (KeyValuePair<PartSaveData, PartMetadata> partMetadatum in PartMetadata)
					{
						partMetadatum.Deconstruct(out key, out value);
						PartSaveData psd = key;
						PartMetadata metadata = value;
						metadata.ApplyPreShipUpdate(sui.Ship, psd, (Flags & UpdateShipFlags.BlueprintsOnly) != 0);
					}
				}
				if ((Flags & UpdateShipFlags.ApplyBlueprintMetadata) != 0)
				{
					sui.Ship.Metadata.ApplyAllBlueprintStates();
				}
				if (isBuild)
				{
					bool updateDestroyed = (Flags & UpdateShipFlags.UpdateDestroyed) != 0;
					sui.ApplyBlueprints(blueprintPartCache, blueprintDoorCache, updateDestroyed);
				}
				if (isBuild | isRepair)
				{
					switch (constructionMode)
					{
					case ConstructionMode.InstantFree:
					case ConstructionMode.InstantCredits:
					case ConstructionMode.InstantResources:
					{
						using (TempDictionary<ID<ResourceRules>, TempIntRouletteWheel<RotRect>> worldResourceRefundSpawnLocations = TempDictionary<ID<ResourceRules>, TempIntRouletteWheel<RotRect>>.Alloc())
						{
							using ShipCost cost2 = sui.GetTotalPhysicalCost(MPValueType.Confirmed, null, worldResourceRefundSpawnLocations, returnFinalCost: true, isBuild, refundStoredResources: true, playerIndex);
							sui.ApplyPhysical(destroyBlocking, builtByPlayer, updateDestroyed: true, refreshShip: false);
							_ApplyConstructionCosts(cost2);
							_ApplyConstructionRefunds(cost2, worldResourceRefundSpawnLocations);
							sui.RefreshShip();
						}
						break;
					}
					case ConstructionMode.CrewResources:
					{
						using (ShipCost cost = sui.GetTotalPhysicalCost(MPValueType.Confirmed, null, null, returnFinalCost: true, isBuild, refundStoredResources: true, playerIndex))
						{
							foreach (var (resourceType, amount) in cost.BoughtResources)
							{
								if (amount > 0)
								{
									int bought = sui.Ship.Resources.PrePurchaseBuyableResources(resourceType, amount, out var totalCost);
									if (totalCost > 0)
									{
										game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-totalCost);
									}
								}
								else if (amount < 0)
								{
									CostedQuantityTotal canceled = sui.Ship.Resources.CancelRefundableResources(resourceType, -amount);
									if (canceled.TotalValue > 0)
									{
										game.GetPlayerState(playerIndex, deterministic: true).AddMoney(canceled.TotalValue);
									}
								}
							}
							sui.QueuePhysical(updateDestroyed: true, isRepair, allowPartialConstruction);
						}
						break;
					}
					default:
						throw new ArgumentOutOfRangeException();
					}
				}
				if (clearDestroyed)
				{
					sui.Ship.ClearDestroyed();
				}
				if (PartMetadata != null)
				{
					foreach (KeyValuePair<PartSaveData, PartMetadata> partMetadatum2 in PartMetadata)
					{
						partMetadatum2.Deconstruct(out key, out value);
						PartSaveData psd2 = key;
						PartMetadata metadata2 = value;
						metadata2.ApplyPostShipUpdate(sui.Ship, psd2);
					}
				}
				_events?.ShipUpdated?.Invoke(this, EventArgs.Empty);
			}
			for (int j = 0; j < localOptimisticUpdates.Count; j++)
			{
				ShipUpdateInfo lou = localOptimisticUpdates[j];
				if (lou.CanApplyBlueprints())
				{
					lou.ApplyBlueprints();
					continue;
				}
				localOptimisticUpdates.RemoveAt(j);
				lou.Release();
				j--;
			}
			if (isBuild)
			{
				sui.Ship.UpdateBlueprintValidity();
			}
		}
		void _ApplyConstructionCosts(ShipCost shipCost)
		{
			if (shipCost.Credits > 0)
			{
				game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-shipCost.Credits);
			}
			ID<ResourceRules> key2;
			int value2;
			foreach (KeyValuePair<ID<ResourceRules>, int> resource in shipCost.Resources)
			{
				resource.Deconstruct(out key2, out value2);
				ID<ResourceRules> resourceType2 = key2;
				int amount2 = value2;
				if (amount2 > 0)
				{
					sui.Ship.Resources.SpendConstructionResources(resourceType2, amount2);
				}
			}
			foreach (KeyValuePair<ID<ResourceRules>, int> boughtResource in shipCost.BoughtResources)
			{
				boughtResource.Deconstruct(out key2, out value2);
				ID<ResourceRules> resourceType3 = key2;
				int amount3 = value2;
				if (amount3 > 0)
				{
					sui.Ship.Resources.RemoveBoughtConstructionResources(resourceType3, amount3);
				}
				else if (amount3 < 0)
				{
					CostedQuantityTotal canceled2 = sui.Ship.Resources.CancelRefundableResources(resourceType3, -amount3);
					if (canceled2.TotalValue > 0)
					{
						game.GetPlayerState(playerIndex, deterministic: true).AddMoney(canceled2.TotalValue);
					}
				}
			}
		}
		void _ApplyConstructionRefunds(ShipCost shipCost, Dictionary<ID<ResourceRules>, TempIntRouletteWheel<RotRect>> dictionary)
		{
			if (shipCost.Credits < 0)
			{
				game.GetPlayerState(playerIndex, deterministic: true).AddMoney(-shipCost.Credits);
			}
			foreach (var (resourceType2, amount2) in shipCost.Resources)
			{
				if (amount2 < 0)
				{
					int refund = -amount2;
					sui.Ship.Resources.ReturnConstructionResources(resourceType2, ref refund);
					if (refund > 0 && game.Sim.Mode.GetConstructionMode(sui.Ship) == ConstructionMode.InstantResources)
					{
						ResourceRules rr = resourceType2.GetResourceRules();
						TempIntRouletteWheel<RotRect> rw = dictionary[resourceType2];
						do
						{
							WeightedObject<RotRect, int> wo = rw.RemoveRandom(game.Sim.Rand);
							int toSpawn = Mathx.Min(rr.MaxPerNugget, Mathx.Min(wo.Weight, refund));
							Vector2 loc = game.Sim.Rand.PointInside(wo.Object);
							game.Sim.Nuggets.AddNugget(new Nugget(resourceType2, toSpawn, loc, game.Sim.Rand.Direction(), sui.Ship.IsHumanPlayerShip ? NuggetFlags.BelongsToPlayer : NuggetFlags.None, sui.Ship.Physics.Body.GetLinearVelocityFromWorldPoint(loc)));
							wo.Weight -= toSpawn;
							refund -= toSpawn;
							if (wo.Weight > 0)
							{
								rw.Add(wo);
							}
						}
						while (refund > 0);
					}
				}
			}
			foreach (TempIntRouletteWheel<RotRect> rw2 in dictionary.Values)
			{
				rw2.Dispose();
			}
		}
		bool _CanApplyUpdate()
		{
			if (sui.HasPhysicalModifications || sui.HasCrewModifications)
			{
				if (!sui.Ship.IsConstructionLegal)
				{
					return false;
				}
				using ShipCost cost3 = sui.GetTotalPhysicalCost(MPValueType.Confirmed, null, null, returnFinalCost: true, isBuild, refundStoredResources: false, playerIndex);
				using TempList<ID<ResourceRules>> insufficientResources = TempList<ID<ResourceRules>>.Alloc();
				bool allowInsufficientResources = allowPartialConstruction && game.Sim.Mode.AllowInsufficientResources(sui.Ship);
				if (!cost3.CanPlayerAfford(playerIndex, sui.Ship, out var _, insufficientResources, MPValueType.Confirmed) && !allowInsufficientResources && insufficientResources.Count > 0)
				{
					return false;
				}
				if (!allowInsufficientResources)
				{
					foreach (var (resourceType2, amount2) in cost3.BoughtResources)
					{
						if (amount2 > 0)
						{
							int buyable = sui.Ship.Resources.GetBuyableConstructionResourcesTotal(resourceType2);
							if (amount2 > buyable)
							{
								return false;
							}
						}
						else if (amount2 < 0)
						{
							int refundable = sui.Ship.Resources.GetRefundableConstructionResources(resourceType2);
							if (-amount2 > refundable)
							{
								return false;
							}
						}
					}
				}
				if (sui.HasCrewAdditions && !game.Sim.Mode.AllowAddCrew(sui.Ship, autoCrew))
				{
					return false;
				}
				if (sui.HasCrewRemovals && !game.Sim.Mode.AllowRemoveCrew(sui.Ship, autoCrew, out var _))
				{
					return false;
				}
			}
			if (!sui.CanApply(constructionMode))
			{
				return false;
			}
			if (isRepair && !sui.IsRepairOnly())
			{
				return false;
			}
			if (sui.HasPhysicalModifications)
			{
				if (isBuild && !sui.TestValidity(considerDestroyed: true, out var _))
				{
					return false;
				}
				if (!sui.TestBlockage(destroyBlocking))
				{
					return false;
				}
			}
			return true;
		}
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this MPInput.
	/// </summary>
	public override void Dispose()
	{
		UpdateInfo.Release();
	}

	/// <summary>
	/// If overridden, returns any local data that should be copied over to the local copy of this MPInput once executed.
	/// </summary>
	public override object? GetLocalData()
	{
		return _events;
	}

	/// <summary>
	/// Called to set the local data returned from the GetLocalData() method.
	/// </summary>
	public override void SetLocalData(object? obj)
	{
		_events = (Events)obj;
	}

	/// <summary>
	/// Returns whether there are any pending local optimistic updates for the specified ship.
	/// </summary>
	public static bool HasPendingLocalOptimisticUpdates(Ship ship, Func<ShipUpdateInfo, bool>? condition = null)
	{
		if (condition != null)
		{
			if (s_localOptimisticUpdates.TryGetValue(ship, out List<ShipUpdateInfo> updates))
			{
				return updates.Any(condition);
			}
			return false;
		}
		if (s_localOptimisticUpdates.TryGetValue(ship, out List<ShipUpdateInfo> updates2))
		{
			return updates2.Count > 0;
		}
		return false;
	}
}
