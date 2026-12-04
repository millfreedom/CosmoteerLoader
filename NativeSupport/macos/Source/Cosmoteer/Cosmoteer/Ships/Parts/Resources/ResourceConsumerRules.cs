using System.Collections.Generic;
using System.Linq;
using Cosmoteer.Data;
using Cosmoteer.Localization;
using Cosmoteer.Resources;
using Cosmoteer.Ships.Roles;
using Halfling.Geometry;
using Halfling.Gui.Components.Text;
using Halfling.PortableHashing;
using Halfling.Serialization;
using Halfling.Serialization.Generic;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// Stores rules for part components that consume resources.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceConsumer")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceConsumerRules : OperationalPartComponentRules
{
	[Serialize]
	[PortableHash]
	public ID<ResourceRules> ResourceType;

	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> Storage;

	[Serialize]
	[PortableHash]
	public int DefaultPriority;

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
	public int ResupplyThreshold = 1;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowNonOperationalMinPriorityDelivery = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool AllowNonContiguousCrewSearch;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool OverrideExclusiveCrewAssignment;

	[Serialize(Optional = true)]
	public Vector2? ConsumptionToggleButtonOffset;

	[Serialize(Optional = true)]
	public AccessWarningLevel AccessWarningLevel = AccessWarningLevel.Strong;

	public readonly PriorityKey PriorityKey;

	[PortableHash]
	public bool HasConsumptionToggle => ConsumptionToggleButtonOffset.HasValue;

	/// <summary>
	/// Gets whether parts with this component can be targeted by a CrewSource.
	/// </summary>
	public override bool CanBeCrewSourceTarget => true;

	/// <summary>
	/// Gets the resource types that parts with this component can be targeted by matching suppliers.
	/// </summary>
	public override IEnumerable<ID<ResourceRules>> CanBeResourceSupplierTargetForTypes
	{
		get
		{
			yield return ResourceType;
		}
	}

	/// <summary>
	/// Deserializes a ResourceConsumerRules and adds its job priority info to its part.
	/// </summary>
	[GenericConstructor]
	public ResourceConsumerRules(GenericSerialReader reader)
	{
		DisableWhenDeconstructing = true;
		reader.ReflectiveRead(this);
		PriorityKey = new PriorityKey(OverridePriorityPart ?? PartRules.ID, OverridePriorityKey ?? ID);
		if (!OverridePriorityPart.HasValue && PartRules.PriorityInfos.All((PriorityInfo pi) => pi.Key != PriorityKey))
		{
			ResourceRules rr = ResourceType.GetResourceRules();
			List<PriorityInfo> priorityInfos = PartRules.PriorityInfos;
			PriorityKey priorityKey = PriorityKey;
			ITextProvider overridePriorityName = OverridePriorityName;
			priorityInfos.Add(new PriorityInfo(priorityKey, overridePriorityName ?? Strings.KeyStringFmt("JobNames/ResourceFetchFmt", rr.NameKey), DefaultPriority, 1));
		}
	}

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ResourceConsumer(this);
	}
}
