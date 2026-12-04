using Cosmoteer.Ships.Blueprints;
using Cosmoteer.Ships.Blueprints.Logic.Values;
using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkValueReceiver" /> components.
/// <para />(<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkValueReceiver" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkValueReceiver")]
internal class PartNetworkValueReceiverRules : OperationalPartComponentRules
{
	/// <summary>
	/// The combination mode for the retrieved values.
	/// </summary>
	[Serialize]
	[PortableHash]
	public MultiValueMode Mode;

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
		return new PartNetworkValueReceiver(this);
	}

	public override BlueprintPartComponent CreateBlueprintComponent()
	{
		return new BlueprintPartNetworkValueReceiver(this);
	}
}
