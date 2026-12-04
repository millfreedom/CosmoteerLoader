using Cosmoteer.Data;
using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkValue" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkValue" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkValue")]
internal class PartNetworkValueRules : OperationalPartComponentRules
{
	/// <summary>
	/// The ID of the <see cref="T:Cosmoteer.Ships.Parts.Logic.IPartComponentValue" /> that this exposes to the network.
	/// </summary>
	[Serialize]
	[PortableHash]
	public ID<PartComponentRules> ValueSource;

	/// <summary>
	/// The network categories of the value.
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
		return new PartNetworkValue(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkValue(this);
	}
}
