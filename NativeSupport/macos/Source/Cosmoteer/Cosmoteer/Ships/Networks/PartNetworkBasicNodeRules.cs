using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Parts;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkBasicNode" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkBasicNode" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkBasicNode")]
internal class PartNetworkBasicNodeRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInPhysical;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool IncludeInBlueprints;

	public override bool HasPhysicalComponent => IncludeInPhysical;

	public override bool HasBlueprintComponent => IncludeInBlueprints;

	public override bool IncludeInLightweightBlueprintUpdates => true;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkBasicNode(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkBasicNode(this);
	}
}
