using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Ships.Rendering;
using Halfling.Geometry;
using Halfling.Gui;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;
using Halfling.Timing;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for TypedResourceGrid components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TypedResourceGrid")]
[ReflectivePortableHashing(Explicit = true)]
internal class TypedResourceGridRules : BaseResourceStorageRules
{
	[Serialize]
	[PortableHash]
	public IntRect GridRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public HashSet<IntVector2>? DisableCells;

	[Serialize]
	public ID<ShipRenderLayerRules> Layer;

	[Serialize(Optional = true)]
	[PortableHash]
	public Borders SpriteInset;

	[Serialize(Optional = true)]
	public bool RandomSpriteRotation;

	[Serialize(Optional = true)]
	[PortableHash]
	public int StartingResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? InitToMaxResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public Time DelayBeforeReadyToUse;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool DrainOnFtlJump;

	/// <summary>
	/// Gets the maximum number of resources that this component can hold.
	/// </summary>
	public int MaxResources => (GridRect.Area - (DisableCells?.Count ?? 0)) * ResourceTypeRules.MaxStackSize;

	/// <summary>
	/// Reads a new TypedResourceGridRules from the specified reader.
	/// </summary>
	[GenericConstructor]
	protected TypedResourceGridRules(GenericSerialReader reader)
	{
		IsDrainable = true;
		reader.ReflectiveRead(this);
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new TypedResourceGrid(this);
	}

	/// <summary>
	/// Returns all of the atlas sprites for this type of part component.
	/// </summary>
	public override IEnumerable<AtlasSprite> GetAtlasSprites(ID<ShipRenderLayerRules> layerID)
	{
		if (layerID == Layer)
		{
			IEnumerable<AtlasSprite> stackSprites = ResourceType.GetResourceRules().StackSprites;
			return stackSprites ?? Enumerable.Empty<AtlasSprite>();
		}
		return Enumerable.Empty<AtlasSprite>();
	}

	/// <summary>
	/// Outputs the unconditional and conditional costs for resources stored by this component.
	/// </summary>
	public override void GetStoredResourcesCosts(out int unconditionalCost, out ConditionalResourceCost? conditionalCost)
	{
		unconditionalCost = (InitToMaxResources ?? MaxResources) * ResourceTypeRules.BuyPrice;
		conditionalCost = null;
	}
}
