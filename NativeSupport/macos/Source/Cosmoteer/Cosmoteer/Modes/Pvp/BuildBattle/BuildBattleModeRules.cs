using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships;
using Cosmoteer.Ships.AI;
using Cosmoteer.Ships.Parts;
using Halfling.Graphics;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Modes.Pvp.BuildBattle;

/// <summary>
/// Stores rules for multiplayer Build and Battle mode.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class BuildBattleModeRules : PvpModeRules
{
	[Serialize]
	public ISprite Icon;

	[Serialize]
	public ISprite VictoryPointIcon;

	[Serialize]
	public ISprite VictoryPointWonIcon;

	[Serialize]
	public ISprite RefundIcon;

	[Serialize]
	public ISprite StashIcon;

	[Serialize]
	public ISprite SendToStashIcon;

	[Serialize]
	[PortableHash]
	public float BuildGameSpeed;

	[Serialize]
	[PortableHash]
	public Time CapturePointIncomeInterval;

	[Serialize]
	[PortableHash]
	public Time BaseCountdownInterval;

	[Serialize]
	[PortableHash]
	public Time FastCountdownStart;

	[Serialize]
	[PortableHash]
	public Time FastCountdownInterval;

	[Serialize]
	[PortableHash]
	public Time FastestCountdownStart;

	[Serialize]
	[PortableHash]
	public ID<ShipRules> ShipRules;

	[Serialize]
	[PortableHash]
	public ID<ShipAIRules> AIRules;

	[Serialize]
	[PortableHash]
	public int RandomOfferingsPerRound;

	[Serialize]
	[PortableHash]
	public int ExtraFirstRoundOfferings;

	[Serialize]
	[PortableHash]
	public List<(ID<BuildBattleTechCategory>, int Count)> TechOfferingsPerRound;

	[Serialize]
	[PortableHash]
	public BuildBattleTechRules[] Techs;

	[Serialize]
	[PortableHash]
	public ID<PartRules>[] PartsWhitelist;

	public readonly HashSet<ID<PartRules>> WhitelistedPartIDs = new HashSet<ID<PartRules>>();

	public readonly Dictionary<ID<BuildBattleTechRules>, BuildBattleTechRules> TechsByID = new Dictionary<ID<BuildBattleTechRules>, BuildBattleTechRules>();

	public readonly Dictionary<ID<PartRules>, BuildBattleTechRules> TechsByPart = new Dictionary<ID<PartRules>, BuildBattleTechRules>();

	public readonly Dictionary<ID<ResourceRules>, BuildBattleTechRules> TechsByResource = new Dictionary<ID<ResourceRules>, BuildBattleTechRules>();

	public readonly Dictionary<ID<BuildBattleTechRules>, HashSet<BuildBattleTechRules.ToggleChoice>> ToggleChoicesUnlockedByTech = new Dictionary<ID<BuildBattleTechRules>, HashSet<BuildBattleTechRules.ToggleChoice>>();

	public readonly Dictionary<ID<BuildBattleTechCategory>, HashSet<ID<BuildBattleTechRules>>> TechsByCategory = new Dictionary<ID<BuildBattleTechCategory>, HashSet<ID<BuildBattleTechRules>>>();

	[Serialize]
	[PortableHash]
	public CapturePointRules CapturePointRules;

	[Serialize]
	[PortableHash]
	public BuildAreaRules BuildAreaRules;

	/// <summary>
	/// Gets the total number of tech offerings per round, including both random offerings and categorized offerings.
	/// </summary>
	public int TotalOfferingsPerRound { get; }

	[GenericConstructor]
	public BuildBattleModeRules(GenericSerialReader reader, ProgressTracker? pt)
	{
		reader.ReflectiveRead(this, forceNoOption: false, pt);
		TotalOfferingsPerRound = RandomOfferingsPerRound;
		foreach (var (category, count) in TechOfferingsPerRound)
		{
			if (!TechsByCategory.TryAdd(category, new HashSet<ID<BuildBattleTechRules>>()))
			{
				throw new InvalidOperationException($"Duplicate tech category {category}.");
			}
			TotalOfferingsPerRound += count;
		}
		BuildBattleTechRules[] techs = Techs;
		foreach (BuildBattleTechRules tr in techs)
		{
			if (!TechsByID.TryAdd(tr.ID, tr))
			{
				throw new InvalidOperationException($"Duplicate tech ID {tr.ID}.");
			}
			if (tr.PartsUnlocked != null)
			{
				foreach (ID<PartRules> part in tr.PartsUnlocked)
				{
					TechsByPart.TryAdd(part, tr);
				}
			}
			if (tr.ResourcesUnlocked != null)
			{
				foreach (ID<ResourceRules> resource in tr.ResourcesUnlocked)
				{
					TechsByResource.TryAdd(resource, tr);
				}
			}
			if (tr.ToggleChoicesUnlocked != null)
			{
				foreach (BuildBattleTechRules.ToggleChoice choice in tr.ToggleChoicesUnlocked)
				{
					if (!ToggleChoicesUnlockedByTech.TryGetValue(tr.ID, out HashSet<BuildBattleTechRules.ToggleChoice> set))
					{
						ToggleChoicesUnlockedByTech.Add(tr.ID, set = new HashSet<BuildBattleTechRules.ToggleChoice>());
					}
					set.Add(choice);
				}
			}
			if (tr.Category == null)
			{
				continue;
			}
			foreach (ID<BuildBattleTechCategory> category2 in tr.Category)
			{
				TechsByCategory[category2].Add(tr.ID);
			}
		}
		ID<PartRules>[] partsWhitelist = PartsWhitelist;
		foreach (ID<PartRules> whitelistedPart in partsWhitelist)
		{
			WhitelistedPartIDs.Add(whitelistedPart);
		}
	}
}
