using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Logic;

/// <summary>
/// Stores rules for a component presence toggle.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "ComponentPresenceToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class ComponentPresenceToggleRules : PartComponentRules
{
	[Serialize(Alias = "")]
	public ProxyRules ProxyRules;

	/// <summary>
	/// Creates a new component using these rules.
	/// Can return null if no component should be created.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new ComponentPresenceToggle(this);
	}
}
