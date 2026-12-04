using System;
using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Gui;
using Cosmoteer.Localization;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Statuses;
using Cosmoteer.Simulation;
using Cosmoteer.Simulation.HitEffects;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.Graphics;
using Halfling.Graphics.Text;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Resources;

/// <summary>
/// Stores the rules for a particular type of resource.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceRules
{
	/// <summary>
	/// Stores the nugget drop chances for various situations.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class NuggetDropRates
	{
		[Serialize(Optional = true)]
		[PortableHash]
		public float PartDestroyed;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? PlayerPartDestroyed;

		[Serialize(Optional = true)]
		[PortableHash]
		public float PartSalvaged;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? PlayerPartSalvaged;

		[Serialize(Optional = true)]
		[PortableHash]
		public float StorageDestroyed;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? PlayerStorageDestroyed;

		[Serialize(Optional = true)]
		[PortableHash]
		public float StorageSalvaged;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? PlayerStorageSalvaged;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? CrewKilled;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? PlayerCrewKilled;

		[Serialize(Optional = true)]
		[PortableHash]
		public float PartRepairCost;

		[Serialize(Optional = true)]
		[PortableHash]
		public float? PlayerPartRepairCost;
	}

	/// <summary>
	/// Base class for rules defining resource responses to local events.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public abstract class BaseResponseRules
	{
		/// <summary>
		/// The hit effects to perform, if any.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public MultiHitEffectRules? HitEffects;

		/// <summary>
		/// The media effects to play, if any.
		/// </summary>
		[Serialize(Optional = true)]
		public MultiMediaEffectRules? MediaEffects;

		/// <summary>
		/// Whether the responding resources should be removed on a successful response.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool RemoveOnResponse = true;
	}

	/// <summary>
	/// Defines a resource's reaction to its containing ship part or tile being hit.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class HitResponseRules : BaseResponseRules
	{
		public record struct ChanceData(float BaseChance, float ChancePerNDamage, float NDamage);

		/// <summary>
		/// Stores overridden response values for a specific damage type.
		/// </summary>
		[ReflectiveSerialization(Explicit = true)]
		[ReflectivePortableHashing(Explicit = true)]
		public class DamageTypeOverrideData
		{
			/// <summary>
			/// When set, overrides the default <see cref="F:Cosmoteer.Resources.ResourceRules.HitResponseRules.Chance" /> value.
			/// </summary>
			[Serialize(Optional = true)]
			[PortableHash]
			public float? Chance;

			/// <summary>
			/// When set, overrides the default <see cref="F:Cosmoteer.Resources.ResourceRules.HitResponseRules.ChancePerNDamage" /> value.
			/// </summary>
			[Serialize(Optional = true)]
			[PortableHash]
			public float? ChancePerNDamage;

			/// <summary>
			/// When set, overrides the default <see cref="F:Cosmoteer.Resources.ResourceRules.HitResponseRules.NDamage" /> value.
			/// </summary>
			[Serialize(Optional = true)]
			[PortableHash]
			public float? NDamage;
		}

		/// <summary>
		/// The default base chance to respond to a hit.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public float Chance;

		/// <summary>
		/// The chance added per <see cref="F:Cosmoteer.Resources.ResourceRules.HitResponseRules.NDamage" /> in a hit.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public float ChancePerNDamage;

		/// <summary>
		/// The quantity of damage in a hit that adds a response chance of <see cref="F:Cosmoteer.Resources.ResourceRules.HitResponseRules.ChancePerNDamage" />.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public float NDamage = 1f;

		/// <summary>
		/// Per-damage-type response overrides.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public Dictionary<ID<DamageType>, DamageTypeOverrideData>? DamageTypeOverrides;

		/// <summary>
		/// Whether triggering a response requires a specified <see cref="P:Cosmoteer.Ships.Parts.PartHitArgs.HitArea" /> that includes the resource's location.
		/// </summary>
		[Serialize(Optional = true)]
		[PortableHash]
		public bool RequireDirectHit;

		/// <summary>
		/// Returns whether a hit is valid for this response and has a non-zero chance.
		/// </summary>
		public bool CanRespondTo(IntVector2 resourceLocation, PartHitArgs hitArgs)
		{
			float chance;
			return CanRespondTo(resourceLocation, hitArgs, out chance);
		}

		/// <summary>
		/// <inheritdoc cref="M:Cosmoteer.Resources.ResourceRules.HitResponseRules.CanRespondTo(Halfling.Geometry.IntVector2,Cosmoteer.Ships.Parts.PartHitArgs)" />
		/// Outputs the total chance.
		/// </summary>
		public bool CanRespondTo(IntVector2? resourceLocation, PartHitArgs hitArgs, out float chance)
		{
			chance = 0f;
			if (HitEffects == null && MediaEffects == null)
			{
				return false;
			}
			if (RequireDirectHit)
			{
				if (resourceLocation.HasValue)
				{
					IntRect? hitArea = hitArgs.HitArea;
					if (hitArea.HasValue && hitArea.GetValueOrDefault().Contains(resourceLocation.Value))
					{
						goto IL_005d;
					}
				}
				return false;
			}
			goto IL_005d;
			IL_005d:
			chance = GetCombinedChance(GetChanceData(hitArgs), hitArgs);
			return chance > 0f;
		}

		/// <summary>
		/// Returns the total chance for a hit to trigger the response.
		/// </summary>
		public float GetCombinedChance(in ChanceData data, PartHitArgs hitArgs)
		{
			return data.BaseChance + data.ChancePerNDamage / data.NDamage * (float)hitArgs.Damage;
		}

		/// <summary>
		/// Returns the <see cref="T:Cosmoteer.Resources.ResourceRules.HitResponseRules.ChanceData" /> values relevant to a hit.
		/// </summary>
		public ChanceData GetChanceData(PartHitArgs hitArgs)
		{
			ID<DamageType>? damageType = hitArgs.DamageType;
			if (damageType.HasValue)
			{
				ID<DamageType> dt = damageType.GetValueOrDefault();
				Dictionary<ID<DamageType>, DamageTypeOverrideData>? damageTypeOverrides = DamageTypeOverrides;
				if (damageTypeOverrides != null && damageTypeOverrides.TryGetValue(dt, out DamageTypeOverrideData data))
				{
					return new ChanceData(data.Chance ?? Chance, data.ChancePerNDamage ?? ChancePerNDamage, data.NDamage ?? NDamage);
				}
			}
			return new ChanceData(Chance, ChancePerNDamage, NDamage);
		}
	}

	/// <summary>
	/// Defines a resource's reaction to its containing ship part or tile gaining a status.
	/// </summary>
	[ReflectiveSerialization(Explicit = true)]
	[ReflectivePortableHashing(Explicit = true)]
	public class StatusResponseRules : BaseResponseRules
	{
		[ReflectiveSerialization(Explicit = true)]
		[ReflectivePortableHashing(Explicit = true)]
		public class StatusTriggerData
		{
			[Serialize]
			[PortableHash]
			public ID<StatusType> StatusType;

			[Serialize(Optional = true)]
			[PortableHash]
			public Range<float> ValueRange = new Range<float>(float.NegativeInfinity, float.PositiveInfinity);
		}

		[PortableHash]
		public StatusTriggerData[] StatusTriggers;

		[GenericConstructor]
		protected StatusResponseRules(GenericSerialReader reader)
		{
			reader.ReflectiveRead(this);
			if (!reader.TryReadFromPath<StatusTriggerData[]>("StatusTriggers", out StatusTriggers))
			{
				StatusTriggers = new StatusTriggerData[1] { reader.Read<StatusTriggerData>() };
			}
		}

		public bool CanRespondTo(StatusLocationEventArgs args)
		{
			if (!args.LocationInfo.IsValueValid)
			{
				return false;
			}
			StatusTriggerData[] statusTriggers = StatusTriggers;
			foreach (StatusTriggerData triggerData in statusTriggers)
			{
				if (!(triggerData.StatusType != args.LocationInfo.StatusType.ID))
				{
					return triggerData.ValueRange.Contains(args.LocationInfo.CombinedValue);
				}
			}
			return false;
		}
	}

	/// <summary>
	/// An ID that represents all stackable resource types.
	/// </summary>
	public static readonly ID<ResourceRules> Stackable = new ID<ResourceRules>("__stackable");

	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ID;

	[Serialize]
	public KeyString NameKey;

	[Serialize(Optional = true)]
	public KeyString? PluralNameKey;

	[Serialize(Optional = true)]
	public KeyString? DescriptionKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public int BuyPrice;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? SellPrice;

	[Serialize(Optional = true)]
	public ISprite? Icon;

	[Serialize(Optional = true)]
	public float IconButtonVerticalOffset;

	[Serialize(Optional = true)]
	public ISprite? Overlay;

	[Serialize(Optional = true)]
	public float QuantityDisplayDivisor = 1f;

	[Serialize(Optional = true)]
	public string QuantityDisplayFormat = "n0";

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxPerNugget = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public float CarrySpeed = 1f;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MaxStackSize;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool ReturnToStorage = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool LoseExcessOnDelivery;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules> FlexGridPriorityKey;

	[Serialize(Optional = true)]
	[PortableHash]
	public int FlexGridDefaultPriority = 1;

	[Serialize(Optional = true, ReadContentOnly = true)]
	[PortableHash]
	public readonly NuggetDropRates DropRates = new NuggetDropRates();

	public readonly AtlasSprite[][]? NuggetSprites;

	[Serialize(Optional = true)]
	public AtlasSprite[]? StackSprites;

	[Serialize(Optional = true)]
	public int ResourcesPerStackSprite = 1;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? StackReceiveMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? StackPickupMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? NuggetPickupMediaEffects;

	[Serialize(Optional = true)]
	[PortableHash]
	public MultiHitEffectRules? DeathHitEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? DeathMediaEffects;

	/// <summary>
	/// Defines the response to the resource's containing part being hit.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public HitResponseRules? HitResponse;

	/// <summary>
	/// Defines the response to status additions/changes on the resource's containing part.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public StatusResponseRules? StatusResponse;

	[Serialize(Optional = true)]
	public ID<ResourceRarity> Rarity = new ID<ResourceRarity>("Common");

	public CrewQuadStatic[][]? BaseResourceQuads;

	/// <summary>
	/// Gets whether resources of this type can be stored in stacks.
	/// </summary>
	public bool IsStackable => MaxStackSize > 0;

	/// <summary>
	/// Gets the total cost of an entire stack of resources of this type.
	/// </summary>
	public int StackCost => MaxStackSize * BuyPrice;

	/// <summary>
	/// Gets the name of this resource's text icon.
	/// </summary>
	public string? TextIconName { get; }

	/// <summary>
	/// Gets the text formatting XML that can be used to insert the icon for this resource into a text string.
	/// </summary>
	public string? TextIconXml
	{
		get
		{
			if (TextIconName == null)
			{
				return null;
			}
			return "<img name='" + TextIconName + "'/>";
		}
	}

	/// <summary>
	/// Reads a new ResourceRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	public ResourceRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		if (IsStackable && FlexGridPriorityKey == default(ID<PartComponentRules>))
		{
			throw new InvalidOperationException($"Resource type {ID} is stackable (MaxStackSize > 0) but does not specify a FlexGridPriorityKey.");
		}
		Dictionary<ID<ResourceRules>, ResourceRules> rulesById = SerialState.CurrentOperation.GetCustomObject<Dictionary<ID<ResourceRules>, ResourceRules>>();
		lock (rulesById)
		{
			if (rulesById.ContainsKey(ID))
			{
				throw new DeserializeException($"Duplicate resource ID '{ID}'.");
			}
			rulesById.Add(ID, this);
		}
		AtlasSprite[] sprites;
		AtlasSprite[][] nestedSprites;
		if (reader.TryReadFromPath<AtlasSprite>("NuggetSprite", out var sprite))
		{
			NuggetSprites = new AtlasSprite[1][] { new AtlasSprite[1] { sprite } };
		}
		else if (reader.TryReadFromPath<AtlasSprite[]>("NuggetSprites", out sprites))
		{
			NuggetSprites = new AtlasSprite[1][] { sprites };
		}
		else if (reader.TryReadFromPath<AtlasSprite[][]>("NestedNuggetSprites", out nestedSprites))
		{
			NuggetSprites = nestedSprites;
		}
		if (Icon != null)
		{
			TextIconName = $"resource.{ID}";
			Sprite textSprite = new Sprite(Icon)
			{
				Size = Vector2.One
			};
			TextAssetLibrary.AddImage(TextIconName, textSprite, proportionalSize: true);
		}
		bool returnToStorage = ReturnToStorage;
		bool flag = returnToStorage;
		if (flag)
		{
			AtlasSprite[][] nuggetSprites = NuggetSprites;
			flag = ((nuggetSprites == null || nuggetSprites.Length == 0) ? true : false);
		}
		if (flag)
		{
			throw new DeserializeException($"Resource '{ID.ToString()}' must define '{"NuggetSprites"}' when '{"ReturnToStorage"}' is true.");
		}
	}

	/// <summary>
	/// Returns the KeyString to use for plural names of this resource.
	/// </summary>
	public KeyString GetPluralNameKey()
	{
		return PluralNameKey ?? NameKey;
	}

	/// <summary>
	/// Returns the string to use for plural names of this resource.
	/// </summary>
	public string GetPluralName()
	{
		return GetPluralNameKey().Text;
	}

	/// <summary>
	/// Returns the static crew quad to use for the specified quantity of resources of this type.
	/// </summary>
	public ref CrewQuadStatic GetBaseResourceQuad(int quantity)
	{
		int i = (quantity - 1) * BaseResourceQuads.Length / MaxPerNugget;
		int iResources = i * MaxPerNugget / BaseResourceQuads.Length;
		float i2Resources = (float)((i + 1) * MaxPerNugget) / (float)BaseResourceQuads.Length;
		int j = (int)((float)((quantity - iResources - 1) * BaseResourceQuads[i].Length) / (i2Resources - (float)iResources));
		return ref BaseResourceQuads[i][j];
	}

	/// <summary>
	/// Returns the atlas sprite to use for the specified quantity of resources of this type.
	/// </summary>
	public AtlasSprite GetAtlasSprite(int quantity)
	{
		int i = (quantity - 1) * BaseResourceQuads.Length / MaxPerNugget;
		int iResources = i * MaxPerNugget / BaseResourceQuads.Length;
		int i2Resources = (i + 1) * MaxPerNugget / BaseResourceQuads.Length;
		int j = (quantity - iResources - 1) * BaseResourceQuads[i].Length / (i2Resources - iResources);
		return NuggetSprites[i][j];
	}

	/// <summary>
	/// Returns the string describing the specified quantity of this type of resource with its icon.
	/// </summary>
	public string GetXmlResourceString(int quantity)
	{
		return $"{TextIconXml}{quantity:n0}";
	}

	/// <summary>
	/// Returns the string describing the specified cost of this type of resource with its icon.
	/// </summary>
	public string GetXmlResourceCostString(int cost)
	{
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"{TextIconXml}+{-cost:n0}");
		}
		return $"{TextIconXml}{cost:n0}";
	}

	/// <summary>
	/// Returns the string describing the specified cost of this type of resource with its icon.
	/// </summary>
	public string GetXmlResourceCostString(int cost, int maxCost)
	{
		if (cost < 0)
		{
			return WidgetRules.Instance.MoneyRefundTextColor.FormatWithXml($"{TextIconXml}+{-cost:n0}");
		}
		if (cost == 0 || cost <= maxCost)
		{
			return $"{TextIconXml}{cost:n0}";
		}
		return WidgetRules.Instance.InsufficientMoneyTextColor.FormatWithXml($"{TextIconXml}{cost:n0}");
	}

	/// <summary>
	/// Returns the value text to display on this resource's tooltips.
	/// </summary>
	public string GetTooltipValueText(SimRoot sim)
	{
		int buyValue = sim.Mode.GetResourceBuyCost(ID, sim.Game?.LocalPlayerIndex);
		int sellValue = sim.Mode.GetResourceSellRefund(ID, sim.Game?.LocalPlayerIndex);
		if (buyValue == sellValue)
		{
			return buyValue.ToXmlCostString();
		}
		return Strings.FormatText("ResourcesBox/BuySellCostFmt", buyValue.ToXmlCostString(), sellValue.ToXmlCostString());
	}
}
