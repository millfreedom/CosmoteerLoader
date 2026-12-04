using Cosmoteer.Ships.Parts.Logic;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Resources;

/// <summary>
/// The rules for ResourceStorageProxy components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ResourceStorageProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class ResourceStorageProxyRules : BaseResourceStorageRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	[Serialize(Optional = true)]
	public int LimitMaxResources = int.MaxValue;

	/// <summary>
	/// The amount to scale the proxied storage's quantities by.
	/// 1 resource in the proxied storage is worth <see cref="F:Cosmoteer.Ships.Parts.Resources.ResourceStorageProxyRules.QuantityScale" /> resources in the proxy.
	/// Any resource operations on the proxy are divided by the scale and rounded away from 0.
	/// </summary>
	[Serialize(Optional = true)]
	public float QuantityScale = 1f;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ResourceStorageProxy(this);
	}
}
