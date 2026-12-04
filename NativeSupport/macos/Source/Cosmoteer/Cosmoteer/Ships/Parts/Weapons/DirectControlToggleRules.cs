using Cosmoteer.Data;
using Halfling.PortableHashing;
using Halfling.Serialization;

namespace Cosmoteer.Ships.Parts.Weapons;

/// <summary>
/// Stores rules for DirectControlToggle components.
/// </summary>
[ReflectiveSerialization(Explicit = true)]
[SerialDerivedType(TypeName = "DirectControlToggle")]
[ReflectivePortableHashing(Explicit = true)]
internal class DirectControlToggleRules : PartComponentRules
{
	[Serialize(Optional = true)]
	[PortableHash]
	public ID<PartComponentRules>? Weapon;

	[Serialize(Optional = true)]
	[PortableHash]
	public bool RequireWeaponBindingPressed;

	/// <summary>
	/// Creates a new component using these rules.
	/// </summary>
	public override PartComponent CreateComponent()
	{
		return new DirectControlToggle(this);
	}
}
