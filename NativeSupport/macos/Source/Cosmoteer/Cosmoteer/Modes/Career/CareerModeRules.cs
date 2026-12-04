using System;
using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Modes.Career.Map;
using Cosmoteer.Modes.Career.Missions;
using Cosmoteer.Modes.Career.TechTree;
using Cosmoteer.Modes.Career.TradeRoutes;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Doors;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Simulation.Doodads;
using Halfling;
using Halfling.Collections;
using Halfling.Graphics;
using Halfling.Pooling;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Modes.Career;

/// <summary>
/// Stores rules for the main career mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class CareerModeRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize]
	public ISprite LargeIcon;

	[Serialize]
	public CareerModeGuiRules Gui;

	[Serialize]
	public CareerModeMapRules Map;

	[Serialize]
	public StarterShipRules[] StarterShips;

	[Serialize]
	[PortableHash]
	public MapSize[] MapSizes;

	[Serialize]
	[PortableHash]
	public CombatDifficultyRules[] CombatDifficultyLevels;

	[Serialize]
	[PortableHash]
	public EconDifficultyRules[] EconDifficultyLevels;

	[Serialize]
	[PortableHash]
	public CrewScarcityRules[] CrewScarcityLevels;

	[Serialize]
	[PortableHash]
	public TechRules[] Techs;

	[Serialize]
	[PortableHash]
	public SectorTypeRules[] SectorTypes;

	[Serialize]
	[PortableHash]
	public Dictionary<ID<TradeShipRules>, TradeShipRules> TradeShips;

	[Serialize]
	[PortableHash]
	public ExplorationRules Exploration;

	[Serialize]
	[PortableHash]
	public WantedRules Wanted;

	[Serialize]
	[PortableHash]
	public DialogueRules Dialogue;

	[Serialize]
	public Dictionary<ID<MissionMetatype>, MissionMetatype> MissionMetatypes;

	[Serialize]
	public List<MissionCategory> MissionCategories;

	[Serialize]
	[PortableHash]
	public SystemVisitMissionsRules SystemVisitMissions;

	[Serialize]
	[PortableHash]
	public int MaxPlayers;

	[Serialize]
	[PortableHash]
	public HashSet<ID<ShipRules>> AllowedShipClasses;

	[Serialize]
	[PortableHash]
	public float AIStationAvoidanceDistance;

	[Serialize]
	[PortableHash]
	public float StationOperationalEnemyCheckDistance;

	[Serialize]
	[PortableHash]
	public float ReputationLossPerValueDamageMilitary;

	[Serialize]
	[PortableHash]
	public float ReputationLossPerValueDamageCivilian;

	[Serialize]
	[PortableHash]
	public float SalvagingDisabledMoneyRewardFactor;

	[Serialize]
	public HashSet<ID<PartCategory>>[] NonJunkShipCategorySets;

	[Serialize]
	public Dictionary<ID<ResourceRules>, Range<float>> NpcSpawnedResourceFractions;

	[Serialize]
	[PortableHash]
	public FameTitleRules[] FameTitles;

	[Serialize]
	[PortableHash]
	public ReputationTitleRules[] ReputationTitles;

	[Serialize]
	public ID<DoodadRules> CustomMarkerDoodad;

	[Serialize]
	public ISprite CustomMarkerIcon;

	public readonly Dictionary<ID<TechRules>, TechRules> TechsByID = new Dictionary<ID<TechRules>, TechRules>();

	public readonly Dictionary<ID<TechCategory>, List<TechRules>> TechsByCategory = new Dictionary<ID<TechCategory>, List<TechRules>>();

	public readonly Dictionary<ID<PartRules>, List<TechRules>> TechsByPart = new Dictionary<ID<PartRules>, List<TechRules>>();

	public readonly Dictionary<ID<DoorRules>, List<TechRules>> TechsByDoor = new Dictionary<ID<DoorRules>, List<TechRules>>();

	public readonly Dictionary<TechRules.ToggleChoice, List<TechRules>> TechsByToggleChoice = new Dictionary<TechRules.ToggleChoice, List<TechRules>>();

	public readonly Dictionary<ID<TechRules>, List<TechRules>> TechUpgrades = new Dictionary<ID<TechRules>, List<TechRules>>();

	public readonly Dictionary<ID<SectorTypeRules>, SectorTypeRules> SectorTypesByID = new Dictionary<ID<SectorTypeRules>, SectorTypeRules>();

	/// <summary>
	/// Reads the CareerModeRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public CareerModeRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		TechRules[] techs = Techs;
		foreach (TechRules tr in techs)
		{
			foreach (ID<TechRules> id in tr.GetAllIDs())
			{
				if (!TechsByID.TryAdd(id, tr))
				{
					throw new InvalidOperationException($"Duplicate tech ID {tr.ID}.");
				}
			}
			if (tr.Categories != null)
			{
				ID<TechCategory>[] categories = tr.Categories;
				foreach (ID<TechCategory> category in categories)
				{
					if (!TechsByCategory.TryGetValue(category, out List<TechRules> categoryTechs))
					{
						categoryTechs = (TechsByCategory[category] = new List<TechRules>());
					}
					categoryTechs.Add(tr);
				}
			}
			if (tr.PartsUnlocked != null)
			{
				foreach (ID<PartRules> part in tr.PartsUnlocked)
				{
					if (!TechsByPart.TryGetValue(part, out List<TechRules> list2))
					{
						TechsByPart.Add(part, list2 = new List<TechRules>());
					}
					list2.Add(tr);
				}
			}
			if (tr.DoorsUnlocked != null)
			{
				foreach (ID<DoorRules> door in tr.DoorsUnlocked)
				{
					if (!TechsByDoor.TryGetValue(door, out List<TechRules> list3))
					{
						TechsByDoor.Add(door, list3 = new List<TechRules>());
					}
					list3.Add(tr);
				}
			}
			if (tr.ToggleChoicesUnlocked != null)
			{
				foreach (TechRules.ToggleChoice choice in tr.ToggleChoicesUnlocked)
				{
					if (!TechsByToggleChoice.TryGetValue(choice, out List<TechRules> list4))
					{
						TechsByToggleChoice.Add(choice, list4 = new List<TechRules>());
					}
					list4.Add(tr);
				}
			}
			if (tr.UpgradedFrom == null)
			{
				continue;
			}
			foreach (ID<TechRules> upgradedFrom in tr.UpgradedFrom)
			{
				if (!TechUpgrades.TryGetValue(upgradedFrom, out List<TechRules> list5))
				{
					TechUpgrades.Add(upgradedFrom, list5 = new List<TechRules>());
				}
				list5.Add(tr);
			}
		}
		TechRules[] techs2 = Techs;
		foreach (TechRules tr2 in techs2)
		{
			if (tr2.Prerequisites == null)
			{
				continue;
			}
			foreach (ID<TechRules> prereq in new List<ID<TechRules>>(tr2.Prerequisites))
			{
				if (TechUpgrades.TryGetValue(prereq, out List<TechRules> upgrades))
				{
					tr2.Prerequisites.Remove(prereq);
					tr2.Prerequisites.AddRange(upgrades.Select((TechRules techRules) => techRules.ID));
				}
			}
		}
		SectorTypeRules[] sectorTypes = SectorTypes;
		foreach (SectorTypeRules rules in sectorTypes)
		{
			if (!SectorTypesByID.TryAdd(rules.ID, rules))
			{
				throw new InvalidOperationException($"$Duplicate sector type ID {rules.ID}.");
			}
		}
	}

	/// <summary>
	/// Returns whether the specified ship design is legal for this game mode.
	/// </summary>
	public bool IsShipDesignLegal(Ship ship)
	{
		if (!AllowedShipClasses.Contains(ship.Rules.ID))
		{
			return false;
		}
		return ship.UpdateBlueprintValidity();
	}

	/// <summary>
	/// Outputs the techs required to construct the specified ship from its blueprints.
	/// </summary>
	public void GetTechsRequired(Ship ship, HashSet<TechRules> techs)
	{
		if (ship == null)
		{
			throw new ArgumentNullException("ship");
		}
		if (techs == null)
		{
			throw new ArgumentNullException("techs");
		}
		foreach (var (toggle, mode) in ship.Metadata.PartUIToggleStates.GetMergedBlueprintStates())
		{
			_DoToggleChoice(new TechRules.ToggleChoice(toggle.Item2, mode));
			_DoToggleChoice(new TechRules.ToggleChoice(toggle.Item2, mode, toggle.Item1.ID));
		}
		foreach (BlueprintPart bp in ship.BlueprintParts)
		{
			if (!TechsByPart.TryGetValue(bp.Rules.ID, out List<TechRules> list))
			{
				continue;
			}
			foreach (TechRules tech in list)
			{
				if (techs.All((TechRules tr) =>
				{
					HashSet<ID<PartRules>>? partsUnlocked = tr.PartsUnlocked;
					return partsUnlocked == null || !partsUnlocked.Contains(bp.Rules.ID);
				}))
				{
					_AddTech(tech);
				}
			}
		}
		foreach (BlueprintDoor bd in ship.BlueprintDoors)
		{
			if (!TechsByDoor.TryGetValue(bd.Rules.ID, out List<TechRules> list2))
			{
				continue;
			}
			foreach (TechRules tech2 in list2)
			{
				if (techs.All((TechRules tr) =>
				{
					HashSet<ID<DoorRules>>? doorsUnlocked = tr.DoorsUnlocked;
					return doorsUnlocked == null || !doorsUnlocked.Contains(bd.Rules.ID);
				}))
				{
					_AddTech(tech2);
				}
			}
		}
		void _AddTech(TechRules techRules)
		{
			if (techs.Add(techRules) && techRules.Prerequisites != null)
			{
				foreach (ID<TechRules> prereq in techRules.Prerequisites)
				{
					_AddTech(TechsByID[prereq]);
				}
			}
		}
		void _DoToggleChoice(TechRules.ToggleChoice key)
		{
			if (GameApp.Rules.CareerMode.TechsByToggleChoice.TryGetValue(key, out List<TechRules> list3) && list3.Count > 0 && techs.All((TechRules tr) =>
			{
				HashSet<TechRules.ToggleChoice>? toggleChoicesUnlocked = tr.ToggleChoicesUnlocked;
				return toggleChoicesUnlocked == null || !toggleChoicesUnlocked.Contains(key);
			}))
			{
				_AddTech(list3[0]);
			}
		}
	}

	/// <summary>
	/// Returns the total cost to purchase all of the techs required to construct the specified ship from its blueprints.
	/// </summary>
	public int GetTotalTechsCost(Ship ship)
	{
		using TempHashSet<TechRules> techs = TempHashSet<TechRules>.Alloc();
		GetTechsRequired(ship, techs);
		return techs.Sum((TechRules t) => t.Cost);
	}
}
