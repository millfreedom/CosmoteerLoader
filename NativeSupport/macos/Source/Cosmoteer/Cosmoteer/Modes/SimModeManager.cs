using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Text;
using Cosmoteer.Bullets.Targeting;
using Cosmoteer.Crew;
using Cosmoteer.Data;
using Cosmoteer.GalaxyMap;
using Cosmoteer.Game;
using Cosmoteer.Game.Multiplayer;
using Cosmoteer.Input;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Construction;
using Cosmoteer.Ships.Crew;
using Cosmoteer.Ships.Crew.Jobs;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Defenses;
using Cosmoteer.Ships.Parts.Weapons;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.Stasis;
using Cosmoteer.Steamworks;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Gui.Components.Text;
using Halfling.Gui.Quick;
using Halfling.Network;
using Halfling.Pooling;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes;

/// <summary>
/// The base class for an object that implements mode-specific functionality for a SimRoot.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialBaseType(Explicit = true, TypeFieldName = "Class", ValueFieldName = "")]
[SerialDerivedType(TypeName = "None")]
internal class SimModeManager : IDisposable, IGenericSerializable
{
	/// <summary>
	/// Gets the SimRoot that this SimModeManager controls.
	/// </summary>
	public SimRoot Sim { get; }

	/// <summary>
	/// Gets the galaxy map.
	/// </summary>
	public MapRoot? Map => Game?.Map;

	/// <summary>
	/// Gets the GameRoot that contains the simulation and this SimModeManager.
	/// </summary>
	public GameRoot? Game => Sim.Game;

	/// <summary>
	/// Returns whether the final part of a ship may be deleted.
	/// </summary>
	public virtual bool AllowLastPartDeletion => false;

	/// <summary>
	/// Gets the amount of time remaining in the multiplayer game, or null if there is no time limit.
	/// </summary>
	public virtual Time? TimeRemaining => null;

	/// <summary>
	/// Gets a dictionary mapping players to the ship that they have locked for culling.
	/// </summary>
	public Dictionary<MessengerID, Ship?> CullLocks { get; } = new Dictionary<MessengerID, Ship>();

	/// <summary>
	/// Gets whether the player is in a free build mode.
	/// </summary>
	public virtual bool AllowFreeBuild => false;

	/// <summary>
	/// Creates a new SimModeManager for the specified SimRoot.
	/// </summary>
	public SimModeManager(SimRoot sim)
	{
		if (sim == null)
		{
			throw new ArgumentNullException("sim");
		}
		Sim = sim;
	}

	/// <summary>
	/// Releases any unmanaged resources allocated by this sim mode.
	/// </summary>
	public virtual void Dispose()
	{
	}

	/// <summary>
	/// Initializes the current SimRoot.
	/// </summary>
	public virtual void InitSimRoot()
	{
	}

	/// <summary>
	/// Called after a new simulation has been created and initialized, or after a simulation has been loaded.
	/// </summary>
	/// <param name="loaded">True if the simulation was loaded from an existing saved simulation, otherwise false.</param>
	public virtual void OnSimStarting(bool loaded)
	{
	}

	/// <summary>
	/// Called by the SimRoot to handle any mode-specific user input after the simulation handles input.
	/// </summary>
	public virtual void Input()
	{
	}

	/// <summary>
	/// Called by the SimRoot once per network input tick. Can be used to handle deterministic logic that needs to run in real-world time.
	/// </summary>
	public virtual void OnInputTick(Time dt)
	{
	}

	/// <summary>
	/// Called by the SimRoot to update any mode-specific logic after the simulation updates.
	/// </summary>
	public virtual void Update()
	{
	}

	/// <summary>
	/// Called by the SimRoot to update any mode-specific logic at a fixed rate after the simulation updates.
	/// </summary>
	public virtual void FixedUpdate()
	{
	}

	/// <summary>
	/// Called by the SimRoot to handle any mode-specific rendering after the simulation renders.
	/// </summary>
	public virtual void Draw()
	{
	}

	/// <summary>
	/// Returns the integrity hash for this game mode.
	/// </summary>
	public virtual void GetIntegrityHash(IntegrityHash iHash)
	{
	}

	/// <summary>
	/// Returns whether the specified ship should be included in the game simulation's integrity hash.
	/// </summary>
	public virtual bool IncludeInIntegrityHash(Ship ship)
	{
		return ship.IsSignificant;
	}

	/// <summary>
	/// Returns whether the specified players are enemies.
	/// </summary>
	public virtual bool AreEnemies(int player1, int player2)
	{
		if (player1 == -3 || player2 == -3)
		{
			return false;
		}
		if (player1 == -2 || player2 == -2)
		{
			return true;
		}
		if (player1 == -1 || player2 == -1)
		{
			return false;
		}
		if (player1 == -4 || player2 == -4)
		{
			return false;
		}
		int team1 = Game?.GetPlayerState(player1, deterministic: false).Team ?? player1;
		int team2 = Game?.GetPlayerState(player2, deterministic: false).Team ?? player2;
		if (team1 == -5 || team2 == -5)
		{
			return false;
		}
		return team1 != team2;
	}

	/// <summary>
	/// Returns whether the specified players are allies.
	/// This is not strictly the inverse set of enemies.
	/// </summary>
	public virtual bool AreAllies(int player1, int player2)
	{
		if (player1 == -4 || player2 == -4)
		{
			return true;
		}
		if (player1 == -3 || player2 == -3 || player1 == -2 || player2 == -2 || player1 == -1 || player2 == -1 || player1 == -5 || player2 == -5)
		{
			return false;
		}
		int team1 = GetTeamFromPlayerIndex(player1);
		int team2 = GetTeamFromPlayerIndex(player2);
		return team1 == team2;
	}

	public int GetTeamFromPlayerIndex(int playerIndex)
	{
		return Game?.GetTeamFromPlayerIndex(playerIndex) ?? playerIndex;
	}

	/// <summary>
	/// Returns whether the two players should be considered the "same player".
	/// This is usually true if the players have the same index, but will be false
	/// if that number is negative (a special player index).
	/// </summary>
	public virtual bool AreSamePlayer(int player1, int player2)
	{
		if (player1 >= 0)
		{
			return player1 == player2;
		}
		return false;
	}

	/// <summary>
	/// Returns whether 'sourcePlayer' can damage the ships of 'targetPlayer'.
	/// </summary>
	/// <param name="healthType">The type of health being damaged, or null if unknown to use the most permissive type of health.</param>
	/// <param name="isExplicitlyTargeted">True if the player has explicitly targeted the target.</param>
	/// <param name="isSameShip">True if the ship is potentially damaging itself.</param>
	public virtual bool CanDamage(int sourcePlayer, int targetPlayer, HealthType? healthType, bool isExplicitlyTargeted, bool isSameShip)
	{
		if ((isSameShip || !AreEnemies(sourcePlayer, targetPlayer)) && (targetPlayer != -3 || isSameShip))
		{
			if (isExplicitlyTargeted)
			{
				return CanAttack(sourcePlayer, targetPlayer);
			}
			return false;
		}
		return true;
	}

	/// <summary>
	/// Returns whether 'sourcePlayer' can attack the ships of 'targetPlayer'.
	/// </summary>
	public virtual bool CanAttack(int sourcePlayer, int targetPlayer)
	{
		return true;
	}

	/// <summary>
	/// Returns whether the specified player can salvage the specified ship.
	/// </summary>
	public virtual bool CanSalvage(int sourcePlayer, Ship ship, bool allowSalvageOwnShip)
	{
		if (!allowSalvageOwnShip || (sourcePlayer != -4 && ship.Metadata.PlayerIndex != sourcePlayer))
		{
			return ship.IsJunk;
		}
		return true;
	}

	/// <summary>
	/// Returns whether a fire can be started on the specified ship.
	/// </summary>
	public virtual bool CanStartFire(Ship ship)
	{
		return true;
	}

	/// <summary>
	/// Returns whether, for the purposes of this game mode, the specified ship is significant.
	/// </summary>
	public virtual bool IsShipSignificant(Ship ship)
	{
		bool? flag = ship.SpecialSignificanceProvider?.IsSignificant;
		if (flag.HasValue)
		{
			return flag == true;
		}
		if (ship.Commands.HasSignificantCommandParts && ship.Crew.Assigned.Count > 0)
		{
			return true;
		}
		ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
		if (optionalConstructionManager != null && optionalConstructionManager.HasAnyQueued)
		{
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether and why construction is legal or illegal for the specified ship.
	/// </summary>
	public virtual ConstructionLegality GetConstructionLegality(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (ship.IsSelfDestructing)
		{
			return ConstructionLegality.IllegalSelfDestructing;
		}
		return ConstructionLegality.Legal;
	}

	/// <summary>
	/// Returns the text to display when construction is illegal for the specified ship.
	/// </summary>
	public ITextProvider GetConstructionIllegalityText(Ship ship)
	{
		ConstructionLegality legality = GetConstructionLegality(ship);
		return Strings.KeyString($"ConstructionLegality/{legality}");
	}

	/// <summary>
	/// Returns whether the specified player is allowed to start a new ship at the specified location.
	/// </summary>
	/// <param name="errorText">The text to display to the player describing why they can't create a new ship at that location.</param>
	public virtual bool AllowStartNewShip(int playerIndex, Vector2 worldLoc, [MaybeNullWhen(true)] out string errorText)
	{
		errorText = null;
		return true;
	}

	/// <summary>
	/// Returns how construction and repairs for the specified ship should be performed and paid for.
	/// </summary>
	public virtual ConstructionMode GetConstructionMode(Ship ship)
	{
		return ship.Rules.OverrideConstructionMode ?? ConstructionMode.CrewResources;
	}

	/// <summary>
	/// Returns whether the specified helper ship can help the specified under-construction ship with construction activities.
	/// </summary>
	public virtual bool CanShipHelpWithConstruction(Ship helper, Ship underConstruction)
	{
		return helper.Metadata.ConstructionAssistance.Confirmed switch
		{
			ConstructionAssistMode.Off => false, 
			ConstructionAssistMode.Owned => helper.IsSamePlayerAs(underConstruction), 
			ConstructionAssistMode.Allied => helper.IsAlliesWith(underConstruction), 
			_ => throw new ArgumentOutOfRangeException(), 
		};
	}

	/// <summary>
	/// Returns whether it should be possible to construct the specified ship without having enough resources.
	/// </summary>
	public virtual bool AllowInsufficientResources(Ship ship)
	{
		return GetConstructionMode(ship) == ConstructionMode.CrewResources;
	}

	/// <summary>
	/// Returns the amount of money that will be refunded when selling the specified <see cref="T:Cosmoteer.Ships.IRefundable" />.
	/// </summary>
	public virtual int GetSaleRefund(IRefundable ware, bool isPlayer)
	{
		return ware.Cost;
	}

	/// <summary>
	/// Returns the total cost to spawn the resources for the specified part.
	/// </summary>
	public virtual int GetSpawnedResourceCost(PartRules part, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		return 0;
	}

	/// <summary>
	/// Returns the total cost to spawn the specified type of resource in a flex storage tile.
	/// </summary>
	public virtual int GetSpawnedFlexResourceCost(ResourceRules resourceType)
	{
		return 0;
	}

	/// <summary>
	/// Returns the total cost to spawn the resources for the specified part.
	/// </summary>
	public int GetSpawnedResourceCost(PartInfo part, Ship ship, bool blueprintMode)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		PartSaveData psd = new PartSaveData(part);
		return GetSpawnedResourceCost(part.Rules, _GetToggleMode);
		int? _GetToggleMode(ID<PartToggleGuiRules> toggleID)
		{
			return ship.Metadata.PartUIToggleStates.Get((psd, toggleID), blueprintMode);
		}
	}

	/// <summary>
	/// Returns the amount of money that it will cost to buy the specified type of resource.
	/// </summary>
	public virtual int GetResourceBuyCost(ID<ResourceRules> resourceType, int? sourcePlayerIndex)
	{
		return resourceType.GetResourceRules().BuyPrice;
	}

	/// <summary>
	/// Returns the amount of money that will be refunded when selling the specified type of resource.
	/// </summary>
	public virtual int GetResourceSellRefund(ID<ResourceRules> resourceType, int? destPlayerIndex)
	{
		ResourceRules rr = resourceType.GetResourceRules();
		return rr.SellPrice ?? rr.BuyPrice;
	}

	/// <summary>
	/// Returns whether resources are allowed to be traded for money from the specified source ship to the specified sink ship.
	/// </summary>
	public virtual bool AllowResourceTrade(Ship caller, Ship callee)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship will allow the specified crew to refill its O2 supply at its airlocks.
	/// </summary>
	public virtual bool AllowO2Refill(Ship ship, CrewSoul crew)
	{
		return ship.IsAlliesWith(crew.PlayerIndex);
	}

	/// <summary>
	/// Returns whether the specified crew is allowed to delete the resource it is carrying.
	/// </summary>
	public virtual bool AllowDeleteCarriedResource(CrewSoul crew)
	{
		return !crew.CarriedResource.TypeRules.ReturnToStorage;
	}

	/// <summary>
	/// Returns the chance (between 0 and 1) that a resource nugget should be dropped.
	/// </summary>
	public virtual float GetNuggetDropChance(ResourceRules rr, NuggetDropSource dropSource, float salvageFraction, bool isPlayer, Ship? sourceShip)
	{
		if (rr == null)
		{
			throw new ArgumentNullException("rr");
		}
		ResourceRules.NuggetDropRates rates = rr.DropRates;
		float destroyedChance = dropSource switch
		{
			NuggetDropSource.Part => (!isPlayer) ? rates.PartDestroyed : (rates.PlayerPartDestroyed ?? rates.PartDestroyed), 
			NuggetDropSource.Storage => (!isPlayer) ? rates.StorageDestroyed : (rates.PlayerStorageDestroyed ?? rates.StorageDestroyed), 
			NuggetDropSource.Crew => (!isPlayer) ? (rates.CrewKilled ?? rates.StorageDestroyed) : (rates.PlayerCrewKilled ?? rates.CrewKilled ?? rates.PlayerStorageDestroyed ?? rates.StorageDestroyed), 
			_ => throw new ArgumentOutOfRangeException("dropSource", dropSource, null), 
		};
		return Mathx.Lerp(destroyedChance, dropSource switch
		{
			NuggetDropSource.Part => (!isPlayer) ? rates.PartSalvaged : (rates.PlayerPartSalvaged ?? rates.PartSalvaged), 
			NuggetDropSource.Storage => (!isPlayer) ? rates.StorageSalvaged : (rates.PlayerStorageSalvaged ?? rates.StorageSalvaged), 
			NuggetDropSource.Crew => destroyedChance, 
			_ => throw new ArgumentOutOfRangeException("dropSource", dropSource, null), 
		}, salvageFraction);
	}

	/// <summary>
	/// Returns whether the specified part will only provide a partial refund when deconstructed.
	/// </summary>
	public virtual bool IsPartialDeconstructionRefund(Part part)
	{
		return false;
	}

	/// <summary>
	/// Returns the amount by which damage should be scaled.
	/// </summary>
	public virtual float GetDamageFactor(int? sourcePlayer, int? hitPlayer)
	{
		return 1f;
	}

	/// <summary>
	/// Returns the amount by which damage should be scaled.
	/// </summary>
	public float GetDamageFactor(Ship? sourceShip, Ship hitShip)
	{
		return GetDamageFactor(sourceShip?.Metadata.PlayerIndex, hitShip.Metadata.PlayerIndex);
	}

	/// <summary>
	/// Returns the amount by which damage should be scaled.
	/// </summary>
	public float GetDamageFactor(Ship? sourceShip, BulletTargetable hitBullet)
	{
		return GetDamageFactor(sourceShip?.Metadata.PlayerIndex, hitBullet.Bullet.SourceShip?.Metadata.PlayerIndex);
	}

	/// <summary>
	/// Returns the amount by which damage should be scaled.
	/// </summary>
	public float GetDamageFactor(Ship? sourceShip, SpaceCrew hitCrew)
	{
		Ship? homeShip = hitCrew.Soul.HomeShip;
		if (homeShip != null && homeShip.IsInvulnerable)
		{
			return 0f;
		}
		return GetDamageFactor(sourceShip?.Metadata.PlayerIndex, hitCrew.Soul.PlayerIndex);
	}

	/// <summary>
	/// Returns whether the specified ship is invulnerable.
	/// </summary>
	public virtual bool IsInvulnerable(Ship ship)
	{
		return false;
	}

	/// <summary>
	/// Returns the amount by which resource drains should be scaled.
	/// </summary>
	public virtual float GetResourceDrainFactor(int? sourcePlayer, int hitPlayer)
	{
		return 1f;
	}

	/// <summary>
	/// Returns the amount by which resource drains should be scaled.
	/// </summary>
	public float GetResourceDrainFactor(Ship? sourceShip, Ship hitShip)
	{
		return GetResourceDrainFactor(sourceShip?.Metadata.PlayerIndex, hitShip.Metadata.PlayerIndex);
	}

	/// <summary>
	/// Returns the scaling factors for a status type applied by <paramref name="sourcePlayer" /> to <paramref name="hitPlayer" />.
	/// </summary>
	public virtual StatusFactors GetStatusFactors(ID<StatusType> statusType, int? sourcePlayer, int hitPlayer)
	{
		return new StatusFactors();
	}

	/// <summary>
	/// Returns the scaling factors for a status type applied by <paramref name="sourceShip" /> to <paramref name="hitShip" />.
	/// </summary>
	public StatusFactors GetStatusFactors(ID<StatusType> statusType, Ship? sourceShip, Ship hitShip)
	{
		return GetStatusFactors(statusType, sourceShip?.Metadata.PlayerIndex, hitShip.Metadata.PlayerIndex);
	}

	/// <summary>
	/// Returns the amount of resources needed to repair a part.
	/// </summary>
	public virtual int GetRepairCost(ResourceRules rr, int buildCost, float damageFraction, bool isPlayer)
	{
		if (rr == null)
		{
			throw new ArgumentNullException("rr");
		}
		ResourceRules.NuggetDropRates rates = rr.DropRates;
		float fractionalRepairCost = ((!isPlayer) ? rates.PartRepairCost : (rates.PlayerPartRepairCost ?? rates.PartRepairCost));
		int baseRepairCost = (int)Mathx.Ceiling((float)buildCost * damageFraction * fractionalRepairCost);
		float dropRate = GetNuggetDropChance(rr, NuggetDropSource.Part, 1f - damageFraction, isPlayer, null);
		int expectedDrop = (int)Mathx.Ceiling((float)buildCost * dropRate);
		int rebuildCost = buildCost - expectedDrop;
		return Mathx.Min(baseRepairCost, rebuildCost);
	}

	/// <summary>
	/// Returns whether it should be possible to add crew to the specified ship from within the crew UI.
	/// </summary>
	public virtual bool AllowAddCrew(Ship ship, bool automatic)
	{
		return false;
	}

	/// <summary>
	/// Returns whether it should be possible to remove crew from the specified ship from within the crew UI.
	/// </summary>
	public virtual bool AllowRemoveCrew(Ship ship, bool automatic, out bool givesRefund)
	{
		givesRefund = false;
		return false;
	}

	/// <summary>
	/// Returns whether repairing the specified ship will automatically replace any killed crew.
	/// </summary>
	public virtual bool RepairHiresCrew(Ship ship)
	{
		return AllowAddCrew(ship, automatic: true);
	}

	/// <summary>
	/// Returns the maximum number of additional crew that can be given to the specified player.
	/// </summary>
	public virtual int GetMaxAdditionalPlayerCrew(int playerIndex)
	{
		return int.MaxValue;
	}

	/// <summary>
	/// Returns whether the specified ship is a human-player-controlled ship.
	/// </summary>
	public bool IsHumanPlayerShip(Ship ship)
	{
		int shipIndex = ship.Metadata.PlayerIndex;
		return IsHumanPlayerAllegiance(shipIndex);
	}

	/// <summary>
	/// Returns whether the specified player index is a human player.
	/// </summary>
	public virtual bool IsHumanPlayerAllegiance(int playerIndex)
	{
		if (Game == null)
		{
			return false;
		}
		IReadOnlyList<int> indexes = Game.HumanPlayersIndexes;
		int count = indexes.Count;
		for (int i = 0; i < count; i++)
		{
			int humanIndex = indexes[i];
			if (humanIndex == playerIndex || humanIndex == -4)
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship should *not* use player nuggets for construction.
	/// </summary>
	public virtual bool DontUsePlayerNuggetsForConstruction(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship can see.
	/// </summary>
	public virtual bool DoesShipHaveSight(Ship ship)
	{
		if (ship.ExistsInSim(Sim, falseIfNoParts: false))
		{
			if (ship.IsJunk)
			{
				return ship.IsSignificant;
			}
			return true;
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specified ship is legal for removal from the game.
	/// </summary>
	public virtual bool AllowCullShip(Ship ship)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		return !CullLocks.Values.Contains(ship);
	}

	/// <summary>
	/// Returns whether the specified ship should be saved to "lost ships".
	/// </summary>
	public virtual bool ShouldSaveLostShip(Ship ship)
	{
		if (Game != null)
		{
			return ship.Commands.IsCommandableBy(Game.LocalPlayerIndex);
		}
		return false;
	}

	/// <summary>
	/// Returns whether the specific ship should rotate when performing an FTL jump.
	/// </summary>
	public virtual bool ShouldFtlJumpRotate(Ship ship)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified homeless crew is allowed to be culled from the game.
	/// </summary>
	public virtual bool AllowCullHomelessCrew(CrewSoul crew)
	{
		return false;
	}

	/// <summary>
	/// Returns the stasis mode for the specified ship.
	/// </summary>
	public virtual StasisMode GetShipStasisMode(Ship ship)
	{
		return StasisMode.Exempt;
	}

	/// <summary>
	/// Returns the xml-formatted text to display on the specified ship on mouse-over.
	/// </summary>
	public virtual string GetShipMouseOverText(Ship ship, Color? overrideColor = null)
	{
		string name = ship.SpecialShipIndicator?.XmlIndicatorName ?? (ship.IsWithinSightOfLocalPlayer ? ship.Metadata.XmlShipName : Strings.GetText("Hud/UnknownContact"));
		Color color = overrideColor ?? ship.SpecialShipIndicator?.IndicatorColor ?? ship.GetAllegianceColor();
		color *= Sim.Rules.SimGui.ShipTextColorFactor;
		StringBuilder sb;
		using (TempStringBuilder.Alloc(out sb))
		{
			MetadataPlayerKey playerKey = Game?.Mode.LocalMetadataPlayerKey ?? default(MetadataPlayerKey);
			if (ship.Metadata.ControlGroupsByPlayer.TryGetValue(playerKey, out HashSet<int> controlGroups))
			{
				for (int i = 0; i < 10; i++)
				{
					if (!controlGroups.Contains(i))
					{
						continue;
					}
					CustomInputInfo cii = Inputs.ControlGroups.SelectShipGroup[i].Primary ?? Inputs.ControlGroups.SelectShipGroup[i].Secondary;
					if (cii != null)
					{
						if (sb.Length == 0)
						{
							StringBuilder stringBuilder = sb;
							StringBuilder stringBuilder2 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder);
							handler.AppendLiteral("\n");
							handler.AppendFormatted(cii);
							stringBuilder2.Append(ref handler);
						}
						else
						{
							StringBuilder stringBuilder = sb;
							StringBuilder stringBuilder3 = stringBuilder;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 1, stringBuilder);
							handler.AppendLiteral(", ");
							handler.AppendFormatted(cii);
							stringBuilder3.Append(ref handler);
						}
					}
				}
			}
			return "<s20>" + color.FormatWithXml(name) + "</s20>" + sb;
		}
	}

	/// <summary>
	/// Called when the specified ship is spawned via a ShipSpawner or StasisShipSpawner.
	/// </summary>
	public virtual void OnShipSpawned(Ship ship, bool isInitSpawn)
	{
	}

	/// <summary>
	/// Called when a part is damaged.
	/// </summary>
	public virtual void OnPartDamaged(Ship ship, Part part, int damage)
	{
	}

	/// <summary>
	/// Called when a part is destroyed.
	/// This will be called in addition to OnPartDamaged().
	/// </summary>
	public virtual void OnPartDestroyed(Ship ship, Part part)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (part == null)
		{
			throw new ArgumentNullException("part");
		}
		ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
		if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true))
		{
			int newAllegience = GetAllegianceForReducedShip(ship, null, out var updateCrewAllegiance);
			CheckForSeenDeath(ship, newAllegience);
			SetReducedShipAllegiance(ship, newAllegience, updateCrewAllegiance);
		}
	}

	/// <summary>
	/// Checks if the death should be reported on steam timelines, and if so, marks it with a tag
	/// </summary>
	private void CheckForSeenDeath(Ship ship, int newAllegience)
	{
		if (newAllegience == -3 && newAllegience != ship.Metadata.PlayerIndex && ship.IsWithinSightOfLocalPlayer)
		{
			Steam.MarkTimelineShipDeath(ship.Metadata.PlainShipName);
		}
	}

	/// <summary>
	/// Called by <paramref name="part" /> when <see cref="P:Cosmoteer.Ships.Parts.Part.IsSignificant" /> becomes false.
	/// </summary>
	public virtual void OnPartInsignificance(Ship ship, Part part)
	{
		ArgumentNullException.ThrowIfNull(ship, "ship");
		ArgumentNullException.ThrowIfNull(part, "part");
		ConstructionManager? optionalConstructionManager = ship.OptionalConstructionManager;
		if (optionalConstructionManager == null || !optionalConstructionManager.IsDeconstructionQueued(part, includeUnderlying: true))
		{
			SetReducedShipAllegiance(ship, GetAllegianceForReducedShip(ship, null, out var updateCrewAllegiance), updateCrewAllegiance);
		}
	}

	/// <summary>
	/// Called when a shield is damaged.
	/// </summary>
	public virtual void OnShieldDamaged(Ship ship, ArcShield shield, int damage)
	{
	}

	/// <summary>
	/// Called when a ship is split into multiple ships.
	/// </summary>
	public virtual void OnShipSplit(Ship oldShip, IReadOnlyList<Ship> newShips)
	{
		if (oldShip == null)
		{
			throw new ArgumentNullException("oldShip");
		}
		if (newShips == null)
		{
			throw new ArgumentNullException("newShips");
		}
		SetReducedShipAllegiance(oldShip, GetAllegianceForReducedShip(oldShip, null, out var updateCrewAllegiance), updateCrewAllegiance);
		foreach (Ship newShip in newShips)
		{
			SetReducedShipAllegiance(newShip, GetAllegianceForReducedShip(newShip, oldShip, out updateCrewAllegiance), updateCrewAllegiance);
		}
	}

	/// <summary>
	/// Called when a crew is killed.
	/// </summary>
	public virtual void OnCrewKilled(CrewSoul crew, Vector2 worldLoc, Ship? wasOnShip, Ship? wasAssignedToShip)
	{
		if (crew == null)
		{
			throw new ArgumentNullException("crew");
		}
		if (wasAssignedToShip != null)
		{
			int newAllegience = GetAllegianceForReducedShip(wasAssignedToShip, null, out var updateCrewAllegiance);
			CheckForSeenDeath(wasAssignedToShip, newAllegience);
			SetReducedShipAllegiance(wasAssignedToShip, newAllegience, updateCrewAllegiance);
		}
	}

	/// <summary>
	/// Returns the updated allegiance for a ship that has just lost a part or crew.
	/// </summary>
	public virtual int GetAllegianceForReducedShip(Ship ship, Ship? originalShip, out int? updateCrewAllegiance)
	{
		updateCrewAllegiance = null;
		if (ship.IsSignificant)
		{
			return ship.Metadata.PlayerIndex;
		}
		if (ship.Crew.Assigned.Count == 0 || (!ship.Commands.HasSignificantCommandParts && !_HasSignificantWeapons()))
		{
			return -3;
		}
		return ship.Metadata.PlayerIndex;
		bool _HasSignificantWeapons()
		{
			return ship.Weapons.Any((Weapon w) => w.Part.IsSignificant && !w.Rules.IsDefensiveOnly);
		}
	}

	/// <summary>
	/// Returns the location near which the player's ships will appear after an FTL jump into the current sector if there is no entrance gate.
	/// </summary>
	public virtual Vector2 GetNoGateFtlJumpInLocation()
	{
		return Vector2.Zero;
	}

	/// <summary>
	/// Returns whether the specified team has unlimited sight range.
	/// </summary>
	public virtual bool TeamHasUnlimitedSightRange(int team)
	{
		return TeamSeesHiddenObjects(team);
	}

	/// <summary>
	/// Returns whether the specified team can hidden objects.
	/// </summary>
	public virtual bool TeamSeesHiddenObjects(int team)
	{
		return false;
	}

	/// <summary>
	/// Returns whether the specified team has unlimited radar.
	/// </summary>
	public virtual bool TeamHasUnlimitedRadar(int team)
	{
		return TeamHasUnlimitedSightRange(team);
	}

	/// <summary>
	/// Returns whether the specified landmark should be visible on radar of the specified team, or null to use the default behavior.
	/// </summary>
	public virtual bool? IsLandmarkOnRadarOfTeam(bool isDiscovered, int team)
	{
		return true;
	}

	/// <summary>
	/// Fills the specified collection with any custom sight circles for the specified team.
	/// </summary>
	public virtual void GetCustomSightCircles(int team, ICollection<(Circle Circle, object Source)> sightCircles)
	{
	}

	/// <summary>
	/// Fills the specified collection with any custom radar circles for the specified team.
	/// </summary>
	public virtual void GetCustomRadarCircles(int team, ICollection<(Circle Circle, object Source)> radarCircles)
	{
		GetCustomSightCircles(team, radarCircles);
	}

	/// <summary>
	/// Possibly modifies the specified destination location to prevent the ship from accidentally entering dangerous territory.
	/// </summary>
	public virtual void ClampAIDestination(Ship? ship, ref Vector2 avoidanceLoc)
	{
	}

	/// <summary>
	/// Returns whether the A.I. can attack the specified ship.
	/// </summary>
	public virtual bool AllowAIToAttack(Ship sourceShip, Ship targetShip)
	{
		return true;
	}

	/// <summary>
	/// Potentially modifies the A.I. attack value of the specified ship.
	/// </summary>
	public virtual void ModifyAIAttackValue(Ship sourceShip, Ship targetShip, ref float value)
	{
	}

	/// <summary>
	/// Returns whether the player should be able to self-destruct ships and parts even if they don't have command.
	/// </summary>
	public virtual bool AllowUnlimitedSelfDestruct()
	{
		return false;
	}

	/// <summary>
	/// Returns whether the player is allowed to go into debt to buy fuel.
	/// </summary>
	public virtual bool AllowBuyFuelDebt(int playerIndex)
	{
		return false;
	}

	/// <summary>
	/// Returns any mode-specific world-space rectangles that should be visible in the minimap.
	/// </summary>
	public virtual IEnumerable<RotRect> GetMinimapViewRects(Direction minimapRot)
	{
		return Enumerable.Empty<RotRect>();
	}

	/// <summary>
	/// Draws any mode-specific game objects onto the minimap in world space.
	/// </summary>
	public virtual void DrawMinimapObjects(Color colorScale, RotRect viewRect, float pixelScale, RotRect minimapWorldBounds)
	{
	}

	/// <summary>
	/// Draws the state immediately before the scene is drawn.
	/// </summary>
	public virtual void DrawUnderlay()
	{
	}

	/// <summary>
	/// Should be called when resources have been picked up as part of a trade.
	/// </summary>
	public virtual void OnResourceTradePickup(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
	}

	/// <summary>
	/// Should be called when resources have been delivered as part of a trade.
	/// </summary>
	public virtual void OnResourceTradeDelivery(TradeType tradeType, ID<ResourceRules> resourceType, int amount, CrewSoul crew, Ship? sourceShip, Ship? sinkShip)
	{
	}

	/// <summary>
	/// Called deterministically when the specified player has left the game.
	/// </summary>
	public virtual void OnPlayerLeft(int playerIndex, MessengerID playerID)
	{
	}

	/// <summary>
	/// Outputs the texture and world-to-UV transformation matrix for the "unexplored areas", if any.
	/// </summary>
	public virtual void GetUnexploredTexture(out Texture? tex, out Matrix worldToUVTransform)
	{
		tex = null;
		worldToUVTransform = Matrix.Identity;
	}

	/// <summary>
	/// Returns the factor that changes the size of the nebula triangle grid.
	/// </summary>
	public virtual float GetNebulaSizeFactor()
	{
		return 1f;
	}

	/// <summary>
	/// Called when the debug menus for the game mode should be added to the developer console.
	/// </summary>
	public virtual void OnDebugMenus(QuickGui gui)
	{
	}

	/// <summary>
	/// Writes this object to the specified GenericSerialWriter.
	/// </summary>
	void IGenericSerializable.WriteTo(GenericSerialWriter writer, ProgressTracker? progressTracker, MemberInfo? member)
	{
		WriteTo(writer);
	}

	/// <summary>
	/// Writes the current state of this SimModeManager to the specified GenericSerialWriter.
	/// </summary>
	protected virtual void WriteTo(GenericSerialWriter writer)
	{
		if (writer == null)
		{
			throw new ArgumentNullException("writer");
		}
		writer.ReflectiveWrite(this);
	}

	/// <summary>
	/// Will be called when a ship's allegiance is potentially changed during reduction to set the allegiance of the specified ship.
	/// Should handle any other actions that should happen when a ship is reduced.
	/// </summary>
	protected virtual void SetReducedShipAllegiance(Ship ship, int allegiance, int? updateCrew)
	{
		if (allegiance == ship.Metadata.PlayerIndex)
		{
			return;
		}
		TempList<CrewSoul> crew = null;
		if (updateCrew.HasValue)
		{
			crew = TempList<CrewSoul>.Alloc(ship.Crew.Assigned);
		}
		if (allegiance == -3)
		{
			OnShipJunked(ship, ship.Metadata.PlayerIndex);
		}
		ship.Metadata.PlayerIndex = allegiance;
		if (!updateCrew.HasValue)
		{
			return;
		}
		int crewAllegiance = updateCrew.GetValueOrDefault();
		foreach (CrewSoul c in crew)
		{
			c.PlayerIndex = crewAllegiance;
		}
	}

	/// <summary>
	/// Will be called when the specified ship becomes junk.
	/// </summary>
	protected virtual void OnShipJunked(Ship ship, int oldAllegiance)
	{
		ship.Resources.ClearAllManualTransferJobs();
		ship.Resources.ClearAllSalvageJobs();
		while (ship.Crew.Assigned.Count > 0)
		{
			ShipCrewManager crew = ship.Crew;
			IReadOnlyList<CrewSoul> assigned = ship.Crew.Assigned;
			crew.UnassignCrew(assigned[assigned.Count - 1], killed: false);
		}
		ship.AI = null;
	}
}
