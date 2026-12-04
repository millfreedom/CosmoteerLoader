using Cosmoteer.Ships.Parts;
using Cosmoteer.Ships.Parts.Resources;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Networks;

/// <summary>
/// Rules for <see cref="T:Cosmoteer.Ships.Networks.PartNetworkResourceInput" /> components.
/// <para /> (<inheritdoc cref="T:Cosmoteer.Ships.Networks.PartNetworkResourceInput" />)
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[ReflectivePortableHashing(Explicit = true)]
[SerialDerivedType(TypeName = "NetworkResourceInput")]
internal class PartNetworkResourceInputRules : BaseResourceStorageRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public MultiResourceStorageMode Mode = MultiResourceStorageMode.DistributeEvenly;

	[Serialize(Optional = true, Alias = "")]
	[PortableHash]
	public PartNetworkFilter NetworkFilter;

	public override PartComponent CreateComponent()
	{
		return new PartNetworkResourceInput(this);
	}
}
