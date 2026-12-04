using System.Collections.Generic;
using Cosmoteer.Data;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Parts.Logic;
using Cosmoteer.Simulation.MediaEffects;
using Halfling;
using Halfling.Geometry;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The base rules class for part sub-components that hold resources which can be used by other sub-components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
internal abstract class BaseResourceStorageRules : PartComponentRules
{
	/// <summary>
	/// Exposes the quantity of additional resources that the storage can hold.
	/// </summary>
	public static ID<float> RemainingCapacityID = new ID<float>("RemainingCapacity");

	/// <summary>
	/// Triggers on the storage receiving resources from a crew delivery, 
	/// </summary>
	public static ID<IComponentTriggerProvider> CrewResourcesReceivedID = new ID<IComponentTriggerProvider>("CrewResourcesReceived");

	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsDrainable;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat DrainResistance = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool SuppliesResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? SuppliesResourcesToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? AllowManualReceiveToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IsIntermediateStorage;

	[Serialize(Optional = true)]
	[PortableHash]
	public int MinResourcesPickUp = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? MaxResourcesPickUp;

	[Serialize(Optional = true)]
	[PortableHash]
	public int? InitPickUp;

	[Serialize(Optional = true)]
	[PortableHash]
	public float? PickUpRate;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2? PickUpLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2? DeliveryLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2? ExternalPickUpLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public Vector2? ExternalDeliveryLocation;

	[Serialize(Optional = true)]
	[PortableHash]
	public ModifiableFloat ExpectedResourceGenerationRate = 0f;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? ExpectedResourceGenerationToggle;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>[]? AnticipateMoreResourcesFrom;

	[Serialize(Optional = true)]
	[PortableHash]
	public int ToggleOnResources = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public int ToggleOffResources;

	[Serialize(Optional = true)]
	[PortableHash]
	public Range<float> ProvidedValueRange = new Range<float>(0f, 1f);

	[Serialize(Optional = true)]
	[PortableHash]
	public float ProvidedValuePerResource;

	[Serialize(Optional = true)]
	public Vector2? SupplyToggleButtonOffset;

	[Serialize(Optional = true)]
	[PortableHash]
	public Rect? UITileRect;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowExternalPickupAndDelivery;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? ReceiveResourceMediaEffects;

	[Serialize(Optional = true)]
	public MultiMediaEffectRules? GiveResourceMediaEffects;

	[Serialize(Optional = true)]
	public AccessWarningLevel AccessWarningLevel = AccessWarningLevel.Strong;

	/// <summary>
	/// Whether the storage should do resource death effects (e.g. <see cref="F:Cosmoteer.Resources.ResourceRules.DeathHitEffects" />).
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DoResourceDeathEffects = true;

	/// <summary>
	/// Whether the storage should do resource status/hit response effects (e.g. <see cref="F:Cosmoteer.Resources.ResourceRules.HitResponse" />) if relevant.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public bool DoResourceResponseEffects = true;

	[PortableHash]
	public bool HasSupplyToggle => SupplyToggleButtonOffset.HasValue;

	/// <summary>
	/// Gets the rules for the type of resource stored by this component.
	/// </summary>
	public ResourceRules ResourceTypeRules => ResourceType.GetResourceRules();

	/// <summary>
	/// Gets whether parts with this component can be targeted by a CrewSource.
	/// </summary>
	public override bool CanBeCrewSourceTarget => SuppliesResources;

	/// <summary>
	/// Gets the resource types that parts with this component can supply.
	/// </summary>
	public override IEnumerable<ID<ResourceRules>> CanBeResourceSupplierForTypes
	{
		get
		{
			if (SuppliesResources)
			{
				yield return ResourceType;
			}
		}
	}
}
