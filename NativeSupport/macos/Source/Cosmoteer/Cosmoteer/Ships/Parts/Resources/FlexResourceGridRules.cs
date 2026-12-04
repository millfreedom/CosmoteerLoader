using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Rendering;
using Cosmoteer.Ships.Roles;
using Halfling.Collections;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for FlexResourceGrid part components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "FlexResourceGrid")]
[ReflectivePortableHashing(Explicit = true)]
internal class FlexResourceGridRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public IntRect GridRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsDrainable;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DrainResistance = 0f;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize(Optional = true)]
	[PortableHash]
	public Borders SpriteInset;

	[Serialize(Optional = true)]
	public bool RandomSpriteRotation;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartRules>? OverridePriorityPart;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? OverridePriorityKey;

	[Serialize(Optional = true)]
	public KeyString? OverridePriorityName;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowExternalPickupAndDelivery;

	[Serialize(Optional = true)]
	public AccessWarningLevel AccessWarningLevel = AccessWarningLevel.Strong;

	/// <inheritdoc cref="F:Cosmoteer.Ships.Parts.Resources.BaseResourceStorageRules.DoResourceDeathEffects" />
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DoResourceDeathEffects = true;

	/// <inheritdoc cref="F:Cosmoteer.Ships.Parts.Resources.BaseResourceStorageRules.DoResourceResponseEffects" />
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DoResourceResponseEffects = true;

	public readonly Dictionary<ID<ResourceRules>, PriorityKey> PriorityKeys = new Dictionary<ID<ResourceRules>, PriorityKey>();

	/// <summary>
	/// Gets whether parts with this component can be targeted by a CrewSource.
	/// </summary>
	public override bool CanBeCrewSourceTarget => true;

	/// <summary>
	/// Gets the resource types that parts with this component can supply.
	/// </summary>
	public override IEnumerable<ID<ResourceRules>> CanBeResourceSupplierForTypes
	{
		get
		{
			yield return ResourceRules.Stackable;
		}
	}

	/// <summary>
	/// Gets the resource types that parts with this component can be targeted by matching suppliers.
	/// </summary>
	public override IEnumerable<ID<ResourceRules>> CanBeResourceSupplierTargetForTypes
	{
		get
		{
			yield return ResourceRules.Stackable;
		}
	}

	/// <summary>
	/// Deserializes a FlexResourceGridRules and adds its job priority into to its part.
	/// </summary>
	[GenericConstructor]
	public FlexResourceGridRules(GenericSerialReader reader)
	{
		reader.ReflectiveRead(this);
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.IsStackable)
			{
				PriorityKey pk = new PriorityKey(OverridePriorityPart ?? PartRules.ID, OverridePriorityKey ?? rr.FlexGridPriorityKey);
				PriorityKeys.Add(rr.ID, pk);
				if (!OverridePriorityPart.HasValue && PartRules.PriorityInfos.All((PriorityInfo pi) => pi.Key != pk))
				{
					List<PriorityInfo> priorityInfos = PartRules.PriorityInfos;
					PriorityKey key = pk;
					ITextProvider overridePriorityName = OverridePriorityName;
					priorityInfos.Add(new PriorityInfo(key, overridePriorityName ?? Strings.KeyStringFmt("JobNames/ResourceFetchFmt", rr.NameKey), rr.FlexGridDefaultPriority, 1));
				}
			}
		}
		PartRules pr = SerialState.CurrentOperation.GetCustomObject<PartRules>();
		PartRules partRules = pr;
		if (partRules.FlexResourceGridCells == null)
		{
			partRules.FlexResourceGridCells = new HashSet<IntVector2>();
		}
		pr.FlexResourceGridCells.AddRange(GridRect);
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new FlexResourceGrid(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (!(layerID == Layer))
		{
			yield break;
		}
		ResourceRules[] resources = GameApp.Rules.Resources;
		foreach (ResourceRules rr in resources)
		{
			if (rr.IsStackable && rr.StackSprites != null)
			{
				AtlasSprite[] stackSprites = rr.StackSprites;
				for (int j = 0; j < stackSprites.Length; j++)
				{
					yield return stackSprites[j];
				}
			}
		}
	}
}
