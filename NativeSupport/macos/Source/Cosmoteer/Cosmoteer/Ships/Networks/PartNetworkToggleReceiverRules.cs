using System;
using Cosmoteer.Data;
using Cosmoteer.Game;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkToggleReceiver" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkToggleReceiver" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkToggleReceiver")]
internal class PartNetworkToggleReceiverRules : OperationalPartComponentRules, IBlueprintComponentToggle
{
	[Serialize]
	[PortableHash]
	public MultiToggleMode Mode;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool Invert;

	[Serialize(Optional = true, Alias = "")]
	[PortableHash]
	public PartNetworkFilter NetworkFilter;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInPhysical = true;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInBlueprints;

	public override bool HasPhysicalComponent => IncludeInPhysical;

	public override bool HasBlueprintComponent => IncludeInBlueprints;

	public override bool IncludeInLightweightBlueprintUpdates => true;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkToggleReceiver(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkToggleReceiver(this);
	}

	public bool IsBlueprintToggleOn(PartRules partRules, Func<ID<PartToggleGuiRules>, int?> getToggleMode)
	{
		return false;
	}
}
