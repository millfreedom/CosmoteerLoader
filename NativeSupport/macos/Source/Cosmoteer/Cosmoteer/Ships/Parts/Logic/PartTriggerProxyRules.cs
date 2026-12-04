using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a part trigger proxy.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "TriggerProxy")]
[ReflectivePortableHashing(Explicit = true)]
internal class PartTriggerProxyRules : PartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	[Serialize(Optional = true)]
	[PortableHash]
	public ID<IComponentTriggerProvider>? TriggerID;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new PartTriggerProxy(this);
	}
}
