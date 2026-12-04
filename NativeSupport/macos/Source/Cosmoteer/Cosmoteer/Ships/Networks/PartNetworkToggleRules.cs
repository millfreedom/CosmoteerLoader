using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkToggle" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkToggle" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkToggle")]
internal class PartNetworkToggleRules : OperationalPartComponentRules
{
	/// <summary>
	/// The ID of the <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentToggle" /> that this exposes to the network.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ToggleSource;

	/// <summary>
	/// The network categories of the toggle.
	/// </summary>
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartNetworkCategory>[]? Categories;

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
		return new PartNetworkToggle(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkToggle(this);
	}
}
