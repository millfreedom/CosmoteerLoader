using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part value proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ValueProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartValueProxyRules : PartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	[Serialize(Optional = true)]
	[PortableHash]
	public float ValueWhenNotConnected;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartValueProxy(this);
	}
}
